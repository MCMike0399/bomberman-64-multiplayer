using System.Net.WebSockets;
using System.Text.Json;
using Bomber.Client.Peer;
using Bomber.Game.Online;

namespace Bomber.Client.Sessions;

/// <summary>Peer-hosted rooms: routes coordinator frames to the peer client and queues its packets for the socket.</summary>
public sealed partial class NetworkSession
{
    private void PumpMessages()
    {
        if (Interlocked.Exchange(ref _peerResetPending, 0) != 0) { _peer?.Dispose(); _peer = null; }
        int generation = ConnectionGeneration;
        if (_messages.Overflowed)
        { if (!IsEnded) { Fail("The game cannot keep up with room control messages."); _lifetime.Cancel(); } return; }
        foreach (var message in _wireMessages.Drain())
        {
            if (ConnectionGeneration != generation) return;
            if (_peer is null && message.GetProperty("t").GetString() == "party.status")
            {
                var status = message.GetProperty("d");
                string? hosting = status.TryGetProperty("hosting", out var mode) ? mode.GetString() : null;
                bool serverOnly = status.TryGetProperty("hostingPolicy", out var policy) &&
                    policy.ValueKind == JsonValueKind.String && policy.ValueEquals("server");
                if (hosting == "peer" || hosting == "auto" && !serverOnly)
                    _peer = new PeerRoomClient(PlayerId!, _lobbyId!, _peerFactory,
                        (type, data) => { if (ConnectionGeneration == generation) QueueControl(type, data); },
                        frame => { if (ConnectionGeneration == generation) { ObserveAuthority(frame); _messages.Add(frame); } }, TakePeerInput, () => Volatile.Read(ref _serverRtt));
            }
            if (_peer?.Handle(message) != true) _messages.Add(message);
        }
    }
    private void QueueControl(string type, object data)
    {
        var packet = JsonSerializer.SerializeToUtf8Bytes(new { t = type, d = data });
        if (type == "peer.state" && data is PeerFrameEnvelope state)
        {
            if (_latestPeerStates.Count < 8 || _latestPeerStates.ContainsKey(state.To)) _latestPeerStates[state.To] = packet;
            else { Fail("Too many pending peer routes."); _lifetime.Cancel(); }
            _sendWake.Writer.TryWrite(true);
            return;
        }
        if (_controlOutbound.Count >= 512)
        { Fail("The connection cannot keep up with reliable game messages."); _lifetime.Cancel(); return; }
        _controlOutbound.Enqueue(packet);
        _sendWake.Writer.TryWrite(true);
    }
    private byte[] TakePeerInput()
    {
        lock (_inputGate)
        {
            var input = _input;
            if (_buttons.TryDequeue(out var buttons)) input = input with { A = buttons.A, B = buttons.B, R = buttons.R, Aim = buttons.Aim, Stop = buttons.Stop };
            long sequence = Interlocked.Increment(ref _sequence);
            _health.InputSent(sequence);
            return EncodeInput(input, sequence);
        }
    }
}
