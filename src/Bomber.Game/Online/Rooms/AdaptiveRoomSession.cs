using System.Text.Json;
using System.Text.Json.Nodes;
using Burbuja.Realtime.Abstractions;
using Bomber.Game.Matches;

namespace Bomber.Game.Online.Rooms;

/// <summary>One persistent room/seat owns either a local simulation permit or a qualified peer lease.</summary>
public sealed class AdaptiveRoomSession : GameSession
{
    private readonly PartySession _server;
    private readonly PeerRoomSession _peer;
    private readonly RoomHostQuality _quality = new();
    private readonly LobbyTrace? _trace;
    private readonly LobbyServerDrain? _drain;
    private bool _draining;
    private DateTimeOffset? _restartAt;
    private readonly RoomMessageBroker _messages = new();
    private DateTimeOffset _nextDrainCheck;
    private bool _opened;
    private int? _peerAuthoritySlot;
    private DateTimeOffset? _startWaitSince;
    private readonly Dictionary<string, RealtimePlayer> _members = [];
    private readonly Dictionary<string, long> _joined = [];
    private readonly Dictionary<string, int> _connections = [];
    private readonly Dictionary<string, DateTimeOffset> _nextChat = [];
    private long _joinSerial;
    private readonly Dictionary<string, (long Window, int Bytes)> _budgets = [];
    private readonly QuickPlayLobby? _quickPlay;
    private bool IsPublic => _quickPlay is not null;
    private enum Authority { Dedicated, Player }
    private JsonObject? _serverStatus, _peerStatus;
    private Authority? _active;
    private string? _leader;
    private string _phase = "lobby", _notice = "";
    private string? _publishedStatus;
    private string _policy;
    private bool _selecting;
    private bool _startRequested;
    private int _matchSerial;
    private DateTimeOffset _retryAt;
    private int PeerEpoch => _peerStatus?["epoch"]?.GetValue<int>() ?? 0;

    public AdaptiveRoomSession(GameSessionOptions options, bool publicRoom = false, PeerHostLease? lease = null, PeerRoomTrace? trace = null, LobbyTrace? lobbyTrace = null, LobbyServerDrain? drain = null)
    {
        if (!RoomRules.TryUpdate(new MatchOptions().ToSettings(), JsonSerializer.SerializeToElement(options.Settings), out var validated))
            throw new ArgumentException("Invalid room settings.", nameof(options));
        options = options with { Settings = validated };
        _trace = lobbyTrace;
        _drain = drain;
        _quickPlay = publicRoom ? new QuickPlayLobby() : null;
        _policy = publicRoom ? "server" : options.Settings.GetValueOrDefault("hosting", "auto");
        if (_policy is not ("auto" or "server" or "peer")) throw new ArgumentException("Unknown hosting preference.");
        _server = new PartySession(options, publicRoom ? 2 : 1);
        _peer = new PeerRoomSession(options, lease, trace);
    }
    public override int? MinPlayersToStart => 1;
    public override bool AcceptsNewPlayers => !_draining && (IsPublic
        ? _active is null && _phase == "lobby"
        : _active == Authority.Player ? _peer.AcceptsNewPlayers : _server.AcceptsNewPlayers);

    public override void OnPlayerJoined(ISessionContext c, RealtimePlayer p)
    {
        if (_drain is not null) ObserveDrain(c);
        // A reservation made during the countdown can be claimed after gameplay starts.
        if (!AcceptsNewPlayers && !_members.ContainsKey(p.PlayerId))
        {
            bool maintenance = _draining;
            Trace(c, "seat_rejected", maintenance ? "server_draining" : "match_in_progress", affectedSlot: p.Slot);
            c.Kick(p.PlayerId, maintenance ? "This room is closing for a server restart. Try another room."
                : IsPublic ? "This Quick Play match has started. Use Play online to find another lobby."
                : "This match has started. Join again when the room returns to its lobby.");
            return;
        }
        CancelPendingStart(c);
        _members[p.PlayerId] = p; _joined.TryAdd(p.PlayerId, ++_joinSerial); ElectLeader(c);
        _connections[p.PlayerId] = _connections.GetValueOrDefault(p.PlayerId) + 1;
        if (!_opened) { _opened = true; Trace(c, "room_opened"); }
        Trace(c, "seat_joined", affectedSlot: p.Slot);
        if (!_draining && _active is null && _phase == "lobby") _quickPlay?.ObserveArrival(p.PlayerId, c.Now);
        RefreshPublicCountdown(c);
        _server.OnPlayerJoined(Wrap(c, false), p); _peer.OnPlayerJoined(Wrap(c, true), p);
        Publish(c);
        _messages.SendHistory(c, p.PlayerId);
    }
    public override void OnPlayerLeft(ISessionContext c, RealtimePlayer p, LeaveReason reason)
    {
        if (!_members.ContainsKey(p.PlayerId)) return;
        CancelPendingStart(c);
        _members.Remove(p.PlayerId); _joined.Remove(p.PlayerId); _quality.Remove(p.PlayerId); _budgets.Remove(p.PlayerId); ElectLeader(c);
        _connections.Remove(p.PlayerId);
        _nextChat.Remove(p.PlayerId);
        string departure = reason == LeaveReason.Disconnected ? "expired" : "left";
        Trace(c, "seat_left", departure, affectedSlot: p.Slot);
        if (_members.Count == 0) Trace(c, "room_empty");
        _quickPlay?.Depart(p.PlayerId, c.Now, departure);
        RefreshPublicCountdown(c);
        _server.OnPlayerLeft(Wrap(c, false), p, reason); _peer.OnPlayerLeft(Wrap(c, true), p, reason);
        Publish(c);
    }
    public override void OnPlayerConnectionChanged(ISessionContext c, RealtimePlayer p, bool connected)
    {
        if (!_members.ContainsKey(p.PlayerId)) return;
        CancelPendingStart(c);
        if (connected) _connections[p.PlayerId] = _connections.GetValueOrDefault(p.PlayerId) + 1;
        Trace(c, connected ? "seat_reconnected" : "seat_disconnected", affectedSlot: p.Slot);
        if (connected && !_draining && _active is null && _phase == "lobby") _quickPlay?.ObserveArrival(p.PlayerId, c.Now);
        _quality.Remove(p.PlayerId); ElectLeader(c);
        RefreshPublicCountdown(c, reconnect: connected);
        _server.OnPlayerConnectionChanged(Wrap(c, false), p, connected);
        _peer.OnPlayerConnectionChanged(Wrap(c, true), p, connected);
        Publish(c);
        if (connected) _messages.SendHistory(c, p.PlayerId);
    }
    public override void OnMatchStarted(ISessionContext c)
    { _server.OnMatchStarted(Wrap(c, false)); _peer.OnMatchStarted(Wrap(c, true)); }
    public override void OnMatchEnded(ISessionContext c, MatchResult result)
    { _server.OnMatchEnded(Wrap(c, false), result); _peer.OnMatchEnded(Wrap(c, true), result); Release(c); }
    public override void OnTick(ISessionContext c)
    {
        if (_drain is not null && (c.Now >= _nextDrainCheck || c.Now >= _restartAt)) ObserveDrain(c);
        if (_restartAt is { } restartAt && c.Now >= restartAt)
        {
            _restartAt = null;
            _messages.Post(c, RoomAlerts.Restarting);
            c.EndMatch(MatchResult.Without(RoomAlerts.RestartResult));
            return;
        }
        if (_active != Authority.Player) _server.OnTick(Wrap(c, false));
        if (_active != Authority.Dedicated) _peer.OnTick(Wrap(c, true));
        if (_active is null && _startRequested && c.Now >= _retryAt)
        { _retryAt = c.Now.AddSeconds(.5); Start(c); }
        if (!IsPublic || _active is not null || _phase != "lobby") return;
        if (RefreshPublicCountdown(c)) Publish(c);
        if (_quickPlay?.Deadline is { } deadline && c.Now >= deadline && c.Now >= _retryAt)
        { _retryAt = c.Now.AddSeconds(2); Start(c); }
    }

    public override void OnMessage(ISessionContext c, RealtimePlayer p, InboundMessage message)
    {
        if (!_members.ContainsKey(p.PlayerId) || !c.IsConnected(p.PlayerId) || message.Format != FrameFormat.Text) return;
        if (message.Data.ValueKind != JsonValueKind.Object) return;
        long window = c.Now.ToUnixTimeSeconds();
        var previous = _budgets.GetValueOrDefault(p.PlayerId);
        int bytes = System.Runtime.InteropServices.JsonMarshal.GetRawUtf8Value(message.Data).Length;
        int used = (previous.Window == window ? previous.Bytes : 0) + bytes;
        int limit = _active == Authority.Player && PeerHost(c)?.PlayerId == p.PlayerId
            ? PeerRoomSession.RelayByteLimit(_members.Keys.Count(id => id != p.PlayerId && c.IsConnected(id))) : 64 * 1024;
        _budgets[p.PlayerId] = (window, Math.Min(used, limit + 1));
        if (used > limit) return;
        if (message.Type == "room.chat")
        {
            if (c.Now < _nextChat.GetValueOrDefault(p.PlayerId) ||
                !message.Data.TryGetProperty("text", out var value) || value.ValueKind != JsonValueKind.String) return;
            string text;
            try { text = value.GetString()!; }
            catch (InvalidOperationException) { return; }
            if (!RoomChat.Valid(text)) return;
            _nextChat[p.PlayerId] = c.Now.AddMilliseconds(750);
            var sender = _members[p.PlayerId];
            c.Broadcast("room.chat", new { slot = sender.Slot, name = PlayerNames.Display(sender.DisplayName, sender.Slot), text = text.Trim() });
            return;
        }
        if (message.Type == "peer.quality")
        {
            if (message.Data.ValueKind == JsonValueKind.Object && message.Data.TryGetProperty("epoch", out var epoch) &&
                epoch.ValueKind == JsonValueKind.Number && epoch.TryGetInt32(out int version) && version == PeerEpoch)
                _quality.Record(p.PlayerId, message.Data, _members.Keys.ToHashSet(StringComparer.Ordinal), c.Now);
            return;
        }
        if (message.Type == "party.start")
        { if (!IsPublic && p.PlayerId == _leader && _active is null) { _startRequested = true; Start(c); } return; }
        if (message.Type == "party.settings")
        {
            if (IsPublic)
            { c.Send(p.PlayerId, "party.error", new { message = "Quick Play uses shared rules. Create a private room to choose your own." }); return; }
            if (p.PlayerId != _leader || _active is not null) return;
            CancelStartTrace(c, "settings_changed");
            _startRequested = false;
            _server.OnMessage(Wrap(c, false), p, message);
            _policy = _serverStatus?["settings"]?["hosting"]?.GetValue<string>() ?? "auto";
            _peer.SetLobbyRules(Wrap(c, true), _server.Rules);
            Publish(c); return;
        }
        if (message.Type == "appearance")
        { _server.OnMessage(Wrap(c, false), p, message); _peer.OnMessage(Wrap(c, true), p, message); return; }
        if (message.Type.StartsWith("peer.", StringComparison.Ordinal))
        { if (_policy != "server" || message.Type is "peer.hello" or "peer.heartbeat") _peer.OnMessage(Wrap(c, true), p, message); return; }
        if (_active == Authority.Dedicated) _server.OnMessage(Wrap(c, false), p, message);
    }

    private void ObserveDrain(ISessionContext c)
    {
        _nextDrainCheck = c.Now.AddSeconds(1);
        bool draining = _drain?.IsDraining(c.LobbyId) is true;
        if (draining == _draining) return;
        _draining = draining;
        if (draining)
        {
            _startRequested = false;
            CancelStartTrace(c, "server_draining");
            _quickPlay?.SuspendForMaintenance(c.Now);
            _restartAt = c.Now + _drain!.Notice;
            _messages.Post(c, RoomAlerts.ServerRestart, _restartAt);
            _notice = "";
        }
        else
        {
            _restartAt = null;
            _messages.Post(c, RoomAlerts.RestartCancelled);
            RefreshPublicCountdown(c);
        }
        Publish(c);
    }

    private void Start(ISessionContext c)
    {
        if (_drain is not null) ObserveDrain(c);
        if (_draining) { _startRequested = false; return; }
        if (_active is not null || _phase != "lobby" || _leader is null || !Enough(c))
        { _startRequested = false; CancelStartTrace(c, "not_ready"); return; }
        var players = Connected(c);
        var candidate = _policy == "server" ? null : _quality.Best(players, id => _peer.EligibleHost(c, id), c.Now);
        bool preferPeer = _policy == "peer" || candidate is { AllDirect: true } &&
            candidate.WorstRtt + 15 < _quality.ServerWorst(players, c.Now) * .8;
        if (!preferPeer && StartServer(c)) return;
        if (candidate is not null && c.TryReserveResource("peer-relay", 1))
        {
            _selecting = true;
            bool selected = _peer.SelectHost(Wrap(c, true), candidate.PlayerId);
            if (selected)
            {
                _active = Authority.Player; _notice = "Player hosted. The room owner still controls the rules.";
                _peer.OnMessage(Wrap(c, true), _members[candidate.PlayerId], new("party.start", JsonSerializer.SerializeToElement(new { }), null, c.Now));
            }
            _selecting = false;
            if (selected && _peerStatus?["phase"]?.GetValue<string>() == "playing")
            { _phase = "playing"; _startRequested = false; Publish(c); return; }
            Release(c); _active = null;
        }
        if (preferPeer && _policy != "peer" && StartServer(c)) return;
        _quickPlay?.BeginCapacityWait(c.Now);
        if (_trace is not null && _startWaitSince is null)
        {
            _startWaitSince = c.Now;
            Trace(c, "start_wait", _policy == "peer" && candidate is null ? "no_qualified_peer" : "capacity_or_readiness");
        }
        _notice = _policy == "server" ? "Waiting for server capacity." : "Waiting for server capacity or a suitable player connection.";
        Publish(c);
    }
    private bool StartServer(ISessionContext c)
    {
        if (!c.TryReserveResource("simulation", 1)) return false;
        _active = Authority.Dedicated; _notice = "Server hosted."; _quickPlay?.ClearDeadline();
        _server.OnMessage(Wrap(c, false), _members[_leader!], new("party.start", JsonSerializer.SerializeToElement(new { }), null, c.Now));
        if (_phase is "playing" or "starting")
        {
            _startRequested = false;
            _quickPlay?.AcceptStart(c.Now, c.IsConnected);
            return true;
        }
        Release(c); _active = null; return false;
    }
    private bool Enough(ISessionContext c)
    {
        int humans = Connected(c).Count;
        int bots = _serverStatus?["bots"]?.GetValue<int>() ?? 0;
        return humans >= (IsPublic || _policy == "peer" ? 2 : 1) && humans + bots >= 2 && _server.TeamsReady(c);
    }
    private List<string> Connected(ISessionContext c) => _members.Keys.Where(c.IsConnected).OrderBy(id => _joined[id]).ToList();
    private bool RefreshPublicCountdown(ISessionContext c, bool reconnect = false)
    {
        if (_quickPlay is null || _draining || _active is not null || _phase != "lobby" ||
            !_quickPlay.Refresh(Connected(c), c.Now, reconnect)) return false;
        CancelStartTrace(c, "roster_changed");
        _retryAt = default;
        _notice = "";
        return true;
    }
    private static string? AuthorityName(Authority? authority) => authority switch
    {
        Authority.Dedicated => "cluster",
        Authority.Player => "peer",
        _ => null,
    };
    private void ElectLeader(ISessionContext c)
    {
        if (_leader is not null && _members.ContainsKey(_leader) && c.IsConnected(_leader)) return;
        string? previous = _leader;
        _leader = Connected(c).FirstOrDefault();
        _startRequested = false;
        if (_opened && previous != _leader) Trace(c, "owner_changed");
    }
    private RealtimePlayer? PeerHost(ISessionContext c) => _peerStatus?["leaderId"]?.GetValue<string>() is { } id && c.IsConnected(id) ? _members.GetValueOrDefault(id) : null;
    private void Release(ISessionContext c)
    { c.TryReserveResource("simulation", 0); c.TryReserveResource("peer-relay", 0); }
    private void CancelPendingStart(ISessionContext c)
    {
        if (_startRequested)
        {
            _notice = "The roster changed. Start when everyone is ready.";
            CancelStartTrace(c, "roster_changed");
        }
        _startRequested = false;
    }

    private long? FinishStartWait(DateTimeOffset now)
    {
        if (_startWaitSince is not { } since) return null;
        _startWaitSince = null;
        return Math.Max(0, (long)(now - since).TotalMilliseconds);
    }

    private void CancelStartTrace(ISessionContext c, string reason)
    {
        if (FinishStartWait(c.Now) is { } wait) Trace(c, "start_wait_cancelled", reason, wait);
    }

    private int? SlotOf(string? player) => player is not null ? _members.GetValueOrDefault(player)?.Slot : null;

    private void Trace(ISessionContext c, string name, string? reason = null, long? waitMilliseconds = null, int? affectedSlot = null)
    {
        _trace?.Write(new(name, c.LobbyId, IsPublic ? "quick_play" : "private", _policy, AuthorityName(_active),
            _matchSerial, _members.Keys.Count(c.IsConnected), SlotOf(_leader), _peerAuthoritySlot, affectedSlot, reason, waitMilliseconds));
    }
    private Context Wrap(ISessionContext c, bool peer) => new(this, c, peer);

    private void Publish(ISessionContext c)
    {
        if (_selecting || _serverStatus is null) return;
        var source = _active == Authority.Player ? _peerStatus : _serverStatus;
        if (source is null) return;
        var data = (JsonObject)source.DeepClone();
        data["leaderId"] = _leader;
        data["hostId"] = _active == Authority.Player ? _peerStatus?["leaderId"]?.DeepClone() : null;
        data["hosting"] = AuthorityName(_active) ?? "auto";
        data["hostingPolicy"] = _policy;
        data["adaptive"] = true;
        data["epoch"] = PeerEpoch;
        data["phase"] = _phase;
        data["match"] = _matchSerial;
        data["chat"] = true;
        data["canStart"] = !_draining && !IsPublic && _active is null && _phase == "lobby" && Enough(c);
        data["teamsReady"] = _server.TeamsReady(c);
        data["minimumHumans"] = IsPublic || _policy == "peer" ? 2 : 1;
        data["publicRoom"] = IsPublic;
        data["startAt"] = _quickPlay?.Deadline?.ToUnixTimeMilliseconds();
        data["notice"] = _notice;
        if (_draining) data["alert"] = RoomAlerts.ServerRestart;
        var appearances = (_peerStatus?["players"] as JsonArray)?.OfType<JsonObject>()
            .ToDictionary(p => p["playerId"]!.GetValue<string>(), p => p["appearance"]!.GetValue<int>()) ?? [];
        data["players"] = JsonSerializer.SerializeToNode(_members.Values.OrderBy(p => p.Slot).Select(p => new
        {
            playerId = p.PlayerId, displayName = PlayerNames.Display(p.DisplayName, p.Slot), slot = p.Slot,
            connected = c.IsConnected(p.PlayerId), appearance = appearances.GetValueOrDefault(p.PlayerId, p.Slot),
            connection = _connections.GetValueOrDefault(p.PlayerId),
        }));
        string serialized = data.ToJsonString();
        if (serialized == _publishedStatus) return;
        _publishedStatus = serialized;
        c.Broadcast("party.status", data);
    }
    private void Observe<T>(ISessionContext c, bool peer, string type, T payload)
    {
        if (type != "party.status") return;
        var data = JsonSerializer.SerializeToNode(payload)!.AsObject();
        if (peer) _peerStatus = data; else _serverStatus = data;
        if (_active == (peer ? Authority.Player : Authority.Dedicated))
        {
            string phase = data["phase"]!.GetValue<string>();
            if (phase != _phase)
            {
                if (phase == "playing")
                {
                    _matchSerial++;
                    if (peer && _trace is not null) _peerAuthoritySlot = SlotOf(data["leaderId"]?.GetValue<string>());
                    Trace(c, "match_started", waitMilliseconds: FinishStartWait(c.Now));
                }
                else if (phase == "results") Trace(c, "match_completed");
                else if (phase == "lobby")
                {
                    if (_phase == "playing") Trace(c, "match_interrupted", peer ? _peer.ResetCause ?? "authority_reset" : "authority_reset");
                    else if (_phase == "results") Trace(c, "room_reopened");
                    else if (_phase == "starting")
                    {
                        const string reason = "countdown_cancelled";
                        if (FinishStartWait(c.Now) is { } wait) Trace(c, "start_wait_cancelled", reason, wait);
                        else Trace(c, "start_aborted", reason);
                    }
                }
            }
            _phase = phase;
            if (!_selecting && _phase is "results" or "lobby")
            {
                Release(c);
                if (_phase == "lobby")
                {
                    _active = null;
                    _peerAuthoritySlot = null;
                    _notice = data["notice"]?.GetValue<string>() ?? "Ready for another match.";
                }
            }
        }
        Publish(c);
    }
    private sealed class Context(AdaptiveRoomSession owner, ISessionContext inner, bool peer) : ISessionContext
    {
        public string LobbyId => inner.LobbyId; public string GameId => inner.GameId;
        public LobbyState State => inner.State;
        public IReadOnlyDictionary<string, string> Settings => inner.Settings;
        public IReadOnlyList<RealtimePlayer> Players => inner.Players;
        public bool IsConnected(string id) => inner.IsConnected(id);
        public long? LastSequence(string id) => inner.LastSequence(id);
        public long Tick => inner.Tick; public TimeSpan TickDelta => inner.TickDelta;
        public DateTimeOffset Now => inner.Now; public TimeSpan Elapsed => inner.Elapsed;
        public Random Random => inner.Random;
        public bool TryReserveResource(string name, int units) => inner.TryReserveResource(name, units);
        public void Send<T>(string id, string type, T data)
        {
            if (type == "party.status") { owner.Observe(inner, peer, type, data); return; }
            if (type is "peer.signal" or "party.error" || owner._active == (peer ? Authority.Player : Authority.Dedicated) || !peer && owner._active is null)
                inner.Send(id, type, data);
        }
        public void Broadcast<T>(string type, T data, string? exceptPlayerId = null)
        {
            if (type == "party.status") { owner.Observe(inner, peer, type, data); return; }
            if (owner._active == (peer ? Authority.Player : Authority.Dedicated) || !peer && owner._active is null) inner.Broadcast(type, data, exceptPlayerId);
        }
        public void SendBinary(string id, string type, ReadOnlySpan<byte> data) => inner.SendBinary(id, type, data);
        public void BroadcastBinary(string type, ReadOnlySpan<byte> data, string? exceptPlayerId = null) => inner.BroadcastBinary(type, data, exceptPlayerId);
        public void EndMatch(MatchResult result) => inner.EndMatch(result);
        public void Kick(string id, string reason) => inner.Kick(id, reason);
    }
}
