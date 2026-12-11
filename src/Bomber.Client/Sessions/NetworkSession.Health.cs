using System.Text.Json;
using Bomber.Client.Diagnostics;

namespace Bomber.Client.Sessions;

public sealed partial class NetworkSession
{
    private AuthorityEventCapture? _authorityEventCapture;
    private AuthorityStateCapture? _authorityStateCapture;

    /// <summary>Keep received states before the display inbox replaces them, for one scoped QA witness.</summary>
    public AuthorityStateCapture CaptureAuthorityStates()
    {
        var capture = new AuthorityStateCapture(ReleaseAuthorityStateCapture);
        if (Interlocked.CompareExchange(ref _authorityStateCapture, capture, null) is not null)
            throw new InvalidOperationException("An authority state capture is already active.");
        return capture;
    }

    private void ReleaseAuthorityStateCapture(AuthorityStateCapture capture) =>
        Interlocked.CompareExchange(ref _authorityStateCapture, null, capture);

    public sealed class AuthorityStateCapture : IDisposable
    {
        private const int Capacity = 128;
        private readonly Queue<JsonElement> _pending = new();
        private readonly Action<AuthorityStateCapture> _release;
        private bool _overflowed;

        internal AuthorityStateCapture(Action<AuthorityStateCapture> release) => _release = release;

        internal void Record(JsonElement state)
        {
            lock (_pending)
            {
                if (_pending.Count == Capacity) _overflowed = true;
                if (!_overflowed) _pending.Enqueue(state.Clone());
            }
        }

        public IReadOnlyList<JsonElement> Drain()
        {
            lock (_pending)
            {
                if (_overflowed) throw new InvalidOperationException("Authority state capture exceeded its bounded capacity.");
                var observed = _pending.ToArray();
                _pending.Clear();
                return observed;
            }
        }

        public void Dispose() => _release(this);
    }

    /// <summary>Retain short-lived authority events for a scoped QA observation
    /// while the renderer consumes only the newest full snapshot.</summary>
    public AuthorityEventCapture CaptureAuthorityEvents(JsonElement baseline)
    {
        var capture = new AuthorityEventCapture(baseline, ReleaseAuthorityEventCapture);
        if (Interlocked.CompareExchange(ref _authorityEventCapture, capture, null) is not null)
            throw new InvalidOperationException("An authority event capture is already active.");
        return capture;
    }

    private void ReleaseAuthorityEventCapture(AuthorityEventCapture capture) =>
        Interlocked.CompareExchange(ref _authorityEventCapture, null, capture);

    public sealed class AuthorityEventCapture : IDisposable
    {
        private const int Capacity = 128;
        private readonly object _gate = new();
        private readonly Queue<JsonElement> _pending = new();
        private readonly PresentationCursor _cursor = new();
        private readonly Action<AuthorityEventCapture> _release;
        private bool _overflowed;

        internal AuthorityEventCapture(JsonElement baseline, Action<AuthorityEventCapture> release)
        {
            _cursor.Read(baseline);
            _release = release;
        }

        internal void Record(JsonElement state)
        {
            lock (_gate)
            {
                if (_overflowed) return;
                foreach (var effect in _cursor.Read(state))
                {
                    if (_pending.Count == Capacity) { _overflowed = true; return; }
                    _pending.Enqueue(effect);
                }
            }
        }

        public IReadOnlyList<JsonElement> DrainThrough(long sequence)
        {
            lock (_gate)
            {
                if (_overflowed) throw new InvalidOperationException("Authority event capture exceeded its bounded capacity.");
                var observed = new List<JsonElement>();
                while (_pending.TryPeek(out var effect) && effect.GetProperty("seq").GetInt64() <= sequence)
                    observed.Add(_pending.Dequeue());
                return observed;
            }
        }

        public void Dispose() => _release(this);
    }

    public string? ConnectionLogPath => _journal?.Path;
    public string? ConnectionNotice => ReadHealth().Text;
    private ConnectionHealth.Observation ReadHealth()
    {
        var observation = _health.Read(Status);
        string? previous = Interlocked.Exchange(ref _lastHealthKind, observation.Kind);
        if (previous != observation.Kind && (previous is not null || observation.Kind is not ("healthy" or "inactive")))
            NoteConnection($"network {observation.Kind}: {observation.Reason}; stale={observation.StaleSeconds:F1}s");
        return observation;
    }
    private void ObserveAuthority(JsonElement frame)
    {
        if (!frame.TryGetProperty("t", out var type) || type.GetString() != "state" ||
                !frame.TryGetProperty("d", out var state) || !state.TryGetProperty("players", out var players) || players.ValueKind != JsonValueKind.Array) return;
        long? acknowledgment = null;
        foreach (var player in players.EnumerateArray())
            if (player.TryGetProperty("id", out var id) && id.GetString() == PlayerId &&
                    player.TryGetProperty("ack", out var ack) && ack.ValueKind == JsonValueKind.Number && ack.TryGetInt64(out long sequence))
            { acknowledgment = sequence; break; }
        _health.State(acknowledgment);
        Volatile.Read(ref _authorityEventCapture)?.Record(state);
        Volatile.Read(ref _authorityStateCapture)?.Record(state);
    }
    private async Task WatchReceiveAsync(System.Net.WebSockets.ClientWebSocket socket, CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(100));
        while (await timer.WaitForNextTickAsync(ct))
        {
            if (_health.ReceiveStall() is not { } observation) continue;
            // Let data arriving at the three-second restoration boundary run
            // before committing an otherwise avoidable reconnect.
            await Task.Delay(TimeSpan.FromMilliseconds(200), ct);
            if (_health.TryAbortReceive(observation, socket.Abort))
            {
                NoteConnection("receive watchdog: 3s without progress plus 200ms boundary settle; abort committed");
                throw new IOException("Receive watchdog: no inbound progress after the three-second deadline and boundary settle interval.");
            }
        }
    }
    private async Task MonitorSilenceAsync(CancellationToken ct)
    {
        try
        {
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(250));
            while (await timer.WaitForNextTickAsync(ct))
            {
                if (IsEnded) return;
                foreach (var sample in Bomber.Game.Diagnostics.InputSilenceTelemetry.Drain())
                    if (sample.LobbyId == _lobbyId)
                        NoteConnection($"authority input {sample.Kind}: player={sample.PlayerId}; age_ms={sample.AgeMilliseconds:F0}");
                var health = ReadHealth();
                // A terminal outage bound is independent of fast reconnect
                // tuning. Do not wait forever on a half-open TCP connection.
                if (!IsEnded && health.OutageSeconds >= 30)
                {
                    NoteConnection($"terminal outage: {health.Reason}; outage={health.OutageSeconds:F1}s");
                    Fail("Connection lost. Return to the menu to reconnect.");
                    await _lifetime.CancelAsync(); _socket?.Abort(); return;
                }
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    }
}
