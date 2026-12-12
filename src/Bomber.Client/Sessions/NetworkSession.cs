using System.Net.WebSockets;
using System.Text.Json;
using System.Threading.Channels;
using Bomber.Client.Peer;
using Bomber.Client.Diagnostics;
using Bomber.Game.Matches;
using Bomber.Game.Online;

namespace Bomber.Client.Sessions;

/// <summary>Guest-authenticated Burbuja client. Network work never calls the engine; poll DrainMessages.</summary>
public sealed partial class NetworkSession : ISession
{
    public const string DefaultServerUrl = "https://blast.burbuja-lab.dev";
    private readonly HttpClient _http;
    private readonly ConnectionHealth _health = new();
    private ConnectionJournal? _journal;
    private Task? _terminalMonitor;
    private bool _fastReceiveRecovery = true;
    private string? _lastHealthKind;
    private readonly CancellationTokenSource _lifetime = new();
    private readonly MessageBuffer _messages = new();
    private readonly MessageBuffer _wireMessages = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, byte[]> _latestPeerStates = new();
    private readonly System.Collections.Concurrent.ConcurrentQueue<byte[]> _controlOutbound = new();
    private PeerRoomClient? _peer;
    private Func<IPeerLink>? _peerFactory;
    public string PeerTransport => _peer?.Transport ?? "Relay";
    public long DirectPacketsSent => _peer?.DirectSent ?? 0;
    public long DirectPacketsReceived => _peer?.DirectReceived ?? 0;
    public int ConnectionQualitySamples => Math.Min(Volatile.Read(ref _pingCount), _peer?.QualitySamples ?? int.MaxValue);
    public JsonElement? ConnectionQuality => _peer?.LastQuality;
    private long _lastPing;
    private int _pingCount;
    private double _serverRtt = 5000;
    // Only the notification is replaceable. Payloads stay in their ordered or per-recipient queues.
    private readonly Channel<bool> _sendWake = Channel.CreateBounded<bool>(new BoundedChannelOptions(1)
        { SingleReader = true, FullMode = BoundedChannelFullMode.DropWrite });
    private readonly object _inputGate = new();
    private readonly Uri _origin;
    private ClientWebSocket? _socket;
    private Task? _worker;
    private string? _token, _lobbyId, _ticketId;
    private string _status = "Connecting";
    private PlayerInput _input;
    private InputSendCadence _cadence = new();
    private readonly Queue<(bool A, bool B, bool R, bool Aim, bool Stop)> _buttons = new();
    private long _sequence;
    /// <summary>Latest allocated outgoing input sequence; an authority ack at or
    /// beyond it establishes that a diagnostic observation is fresh.</summary>
    public long InputSequence => Volatile.Read(ref _sequence);
    private InputSendObservation? _inputSendObservation;
    /// <summary>Latest captured/successfully-sent input progress, published as one immutable value.</summary>
    public InputSendObservation? LatestInputSend=>Volatile.Read(ref _inputSendObservation);
    private int _disposed;
    private int _appearance;
    private int _appearancePending, _startPending;
    private int _peerHelloSent;
    private int _connectionGeneration, _peerResetPending;
    public int ConnectionGeneration => Volatile.Read(ref _connectionGeneration);
    private PartyStatus? _party;
    private RoomMessage? _roomMessage;
    private byte[]? _pendingRules;
    private sealed record InitialTeamRules(TeamRules Expected, TaskCompletionSource Accepted);
    private InitialTeamRules? _initialTeamRules;
    public void SetRoomSettings(SessionSettings settings)
    {
        if(!IsLeader||Party is not {Phase:"lobby",PublicRoom:false})throw new InvalidOperationException("Only a waiting private room's owner can change the rules.");
        Interlocked.Exchange(ref _pendingRules,JsonSerializer.SerializeToUtf8Bytes(new {t="party.settings",d=settings.ToWireSettings()}));
    }
    private readonly TaskCompletionSource _partyReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public PartyStatus? Party => Volatile.Read(ref _party);
    public RoomMessage? LatestRoomMessage => Volatile.Read(ref _roomMessage);
    public bool IsLeader => Party is { LeaderId: not null } party && party.LeaderId == PlayerId;
    private long _nextChat;
    public bool TrySendChat(string text)
    {
        if (Status != "Connected" || Party?.Chat != true || !RoomChat.Valid(text)) return false;
        lock (_inputGate)
        {
            long now = Environment.TickCount64;
            if (now < _nextChat) return false;
            _nextChat = now + 1000;
            QueueControl("room.chat", new { text });
            return true;
        }
    }

    public void RequestStart() { if (IsLeader && Party is {CanStart:true,PublicRoom:false}) Interlocked.Exchange(ref _startPending, 1); }
    public void ReleaseInputs()
    {
        lock (_inputGate)
        {
            if (_input == default && _buttons.Count == 0) return;
            _input = default;
            _buttons.Clear();
            WakeDedicatedInput();
        }
    }
    private void WakeDedicatedInput()
    {
        if (_cadence.CanSendEarly && Party is { Hosting: "cluster", Phase: "playing" }) _sendWake.Writer.TryWrite(true);
    }
    public int LocalPlayerCount => 1;
    public string Status => Volatile.Read(ref _status);
    /// <summary>The first socket receipt of the current room deadline, published as one
    /// immutable observation. Later statuses with the same deadline do not replace it.</summary>
    public sealed record DeadlineObservation(long? StartAt, long ReceivedAtUnixMs, long Sequence);
    private DeadlineObservation? _deadlineObservation;
    private long _partySequence;
    public DeadlineObservation? DeadlineObserved => Volatile.Read(ref _deadlineObservation);
    private readonly System.Collections.Concurrent.ConcurrentQueue<string> _connectionEvents = new();
    /// <summary>The last 64 connection transitions: generation, close status/reason,
    /// reconnects and queue overflows. Bounded; for support and QA diagnostics.</summary>
    public IReadOnlyList<string> ConnectionEvents => _connectionEvents.ToArray();
    private void NoteConnection(string text)
    {
        _connectionEvents.Enqueue($"{DateTimeOffset.UtcNow:HH:mm:ss.fff} g{ConnectionGeneration} {text}");
        _journal?.Connection(ConnectionGeneration, text);
        while (_connectionEvents.Count > 64) _connectionEvents.TryDequeue(out _);
    }
    public bool IsEnded => Status.StartsWith("Ended", StringComparison.Ordinal) || Status.StartsWith("Error:", StringComparison.Ordinal);
    public string? JoinCode { get; private set; }
    public string? PlayerId { get; private set; }
    public string? LobbyId => _lobbyId;
    public string? ConnectionRoute { get; private set; }

    private NetworkSession(Uri origin, HttpMessageHandler? handler)
    {
        if (!origin.IsAbsoluteUri || origin.Scheme is not ("http" or "https"))
            throw new ArgumentException("Server must be an absolute http(s) URL.", nameof(origin));
        _origin = origin;
        _http = handler is null ? new HttpClient() : new HttpClient(handler);
        _http.BaseAddress = origin;
        _http.Timeout = TimeSpan.FromSeconds(40);
    }

    public static async Task<NetworkSession> ConnectAsync(Uri server, string displayName, SessionSettings settings,
        NetworkMode mode = NetworkMode.CreatePrivate, string? joinCode = null, CancellationToken cancellationToken = default, int appearance = 0,
        Func<IPeerLink>? peerFactory = null, string? diagnosticsDirectory = null, bool fastReceiveRecovery = true)
    {
        if (appearance is < 0 or > 7) throw new ArgumentOutOfRangeException(nameof(appearance));
        var session = new NetworkSession(server, null) { _appearance = appearance, _peerFactory = peerFactory,
            _journal = diagnosticsDirectory is null ? null : new Bomber.Client.Diagnostics.ConnectionJournal(diagnosticsDirectory),
            _fastReceiveRecovery = fastReceiveRecovery };
        try
        {
            await session.InitializeAsync(displayName, settings, mode, joinCode, cancellationToken).ConfigureAwait(false);
            if(mode is NetworkMode.CreatePrivate or NetworkMode.QuickPlay)
            {
                try { await session._partyReady.Task.WaitAsync(TimeSpan.FromSeconds(10),cancellationToken).ConfigureAwait(false); }
                catch(TimeoutException) { throw new InvalidOperationException("The server did not return a lobby status. Try joining again."); }
            }
            if (mode == NetworkMode.CreatePrivate && settings.Teams != new TeamRules())
                await session.ApplyInitialTeamRules(settings, cancellationToken).ConfigureAwait(false);
            return session;
        }
        catch { await session.DisposeAsync().ConfigureAwait(false); throw; }
    }

    private async Task ApplyInitialTeamRules(SessionSettings settings, CancellationToken cancellationToken)
    {
        // The kernel's creation request has 16 setting slots. Keep that
        // contract and use the room's authenticated edit for Team Battle.
        // Do not hand out a join code until the room has accepted the setup.
        var initial = new InitialTeamRules(settings.Teams, new(TaskCreationOptions.RunContinuationsAsynchronously));
        Volatile.Write(ref _initialTeamRules, initial);
        try
        {
            SetRoomSettings(settings);
            await initial.Accepted.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken).ConfigureAwait(false);
        }
        catch (TimeoutException ex)
        {
            throw new InvalidOperationException("The room did not accept the Team Battle setup.", ex);
        }
        finally { Volatile.Write(ref _initialTeamRules, null); }
    }

    private async Task InitializeAsync(string name, SessionSettings settings, NetworkMode mode, string? code, CancellationToken ct)
    {
        var wireSettings = settings.ToCreationSettings();
        var guest = await RequestAsync(HttpMethod.Post, "guests", new { displayName = string.IsNullOrWhiteSpace(name)?PlayerNames.UnnamedGuest:name.Trim() }, ct);
        _token = guest.GetProperty("token").GetString()!;
        PlayerId = guest.GetProperty("playerId").GetString();
        JsonElement reservation;
        if (mode == NetworkMode.CreatePrivate)
        {
            var created = await RequestAsync(HttpMethod.Post, "lobbies", new { game = LobbyGames.PrivateRoom, visibility = "private", settings = wireSettings }, ct);
            var lobby = created.GetProperty("lobby");
            JoinCode = lobby.GetProperty("joinCode").GetString();
            _messages.Add(JsonSerializer.SerializeToElement(new { t = "sys.lobby", d = lobby }));
            reservation = created.GetProperty("reservation");
            _lobbyId = reservation.GetProperty("lobbyId").GetString();
        }
        else if (mode == NetworkMode.JoinCode)
        {
            if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Enter a join code.", nameof(code));
            JoinCode = code.Trim().ToUpperInvariant();
            reservation = await RequestAsync(HttpMethod.Post, "lobbies/join", new { code = JoinCode }, ct);
        }
        else
        {
            Volatile.Write(ref _status, "Searching for players");
            var ticket = await RequestAsync(HttpMethod.Post, "queue", new { game = LobbyGames.QuickPlay }, ct);
            _ticketId = ticket.GetProperty("ticketId").GetString();
            while (ticket.GetProperty("state").GetString() == "queued")
                ticket = await RequestAsync(HttpMethod.Get, $"queue/{Uri.EscapeDataString(_ticketId!)}?waitSeconds=10", null, ct);
            if (ticket.GetProperty("state").GetString() != "matched") throw new InvalidOperationException("Matchmaking expired or was cancelled. Try again.");
            reservation = ticket.GetProperty("reservation");
            _ticketId = null;
        }
        _lobbyId = reservation.GetProperty("lobbyId").GetString();
        _journal?.Scope(_lobbyId, PlayerId);
        await OpenSocketAsync(reservation, ct);
        // Transport I/O must not capture a UI/engine synchronization context.
        // Peer simulation and native links remain on the caller's polling thread.
        _worker = Task.Run(RunAsync);
        _terminalMonitor = Task.Run(() => MonitorSilenceAsync(_lifetime.Token));
    }

    public void SetAppearance(int index)
    {
        if(index is <0 or >7)throw new ArgumentOutOfRangeException(nameof(index));
        Volatile.Write(ref _appearance,index);Interlocked.Exchange(ref _appearancePending,1);
    }

    private void Fail(string reason)
    {
        NoteConnection("failed: " + reason);
        Volatile.Write(ref _status, "Error: " + reason);
        _messages.Add(JsonSerializer.SerializeToElement(new { t = "sys.error", d = new { code = "connection_lost", message = reason } }));
    }
    public void Advance(double deltaSeconds)
    {
        if (Volatile.Read(ref _disposed) != 0) return;
        PumpMessages();
        if (Status == "Connected") _peer?.Advance();
    }
    public void SendInput(int localPlayer, PlayerInput input) =>
        TrySendInput(localPlayer, input, ConnectionGeneration);

    public bool TrySendInput(int localPlayer, PlayerInput input, int generation)
    {
        if (localPlayer != 0) throw new ArgumentOutOfRangeException(nameof(localPlayer));
        lock (_inputGate)
        {
            if (Volatile.Read(ref _disposed) != 0 || ConnectionGeneration != generation) return false;
            if (_input == input) return true;
            if ((_input.A, _input.B, _input.R, _input.Aim, _input.Stop) != (input.A, input.B, input.R, input.Aim, input.Stop))
            {
                if (_buttons.Count == 16) _buttons.Dequeue();
                _buttons.Enqueue((input.A, input.B, input.R, input.Aim, input.Stop));
            }
            _input = input;
            WakeDedicatedInput();
            return true;
        }
    }
    public IReadOnlyList<JsonElement> DrainMessages() { PumpMessages(); return _messages.Drain(); }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        await _lifetime.CancelAsync();
        _socket?.Abort();
        if (_worker is not null) try { await _worker; } catch (OperationCanceledException) { }
        if (_terminalMonitor is not null) await _terminalMonitor;
        using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        if (_ticketId is not null)
        {
            try { await RequestAsync(HttpMethod.Delete, $"queue/{Uri.EscapeDataString(_ticketId)}", null, cleanup.Token); }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException) { }
        }
        try
        {
            // Cancellation can race a successful queue match or lobby creation before its response is read.
            // The guest identity can still find and release that seat through the real kernel contract.
            if (_lobbyId is null && _token is not null)
            {
                var me = await RequestAsync(HttpMethod.Get, "me", null, cleanup.Token);
                if (me.TryGetProperty("lobbyId", out var seat) && seat.ValueKind == JsonValueKind.String) _lobbyId = seat.GetString();
            }
            if (_lobbyId is not null)
            {
                await RequestAsync(HttpMethod.Post, $"lobbies/{Uri.EscapeDataString(_lobbyId)}/leave", new { }, cleanup.Token);
                // Leave is queued by the owner. Preserve native channels until its
                // membership update can stop peers sending to this departed seat.
                while (_peer is not null)
                {
                    var me = await RequestAsync(HttpMethod.Get, "me", null, cleanup.Token);
                    if (!me.TryGetProperty("lobbyId", out var seat) || seat.ValueKind != JsonValueKind.String || seat.GetString() != _lobbyId) break;
                    await Task.Delay(20, cleanup.Token);
                }
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException) { }
        _peer?.Dispose();
        _socket?.Dispose();
        _http.Dispose();
        NoteConnection("disposed");
        if (_journal is not null) await _journal.DisposeAsync();
        _lifetime.Dispose();
    }
}
