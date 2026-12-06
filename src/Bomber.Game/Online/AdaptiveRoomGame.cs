using Burbuja.Realtime.Abstractions;
using Bomber.Game.Online.Rooms;

namespace Bomber.Game.Online;

/// <summary>A persistent private room; authority is selected for each match.</summary>
public sealed class AdaptiveRoomGame(PeerHostLease? lease = null, PeerRoomTrace? trace = null, LobbyTrace? lobbyTrace = null, LobbyServerDrain? drain = null) : IRealtimeGame
{
    public string Id => LobbyGames.PrivateRoom;
    public string DisplayName => "Blast private room";
    public GameRules Rules => LobbyGames.Rules;
    public bool ReliableControlFrames => true;
    public bool UsesResourceReservations => true;
    public IReadOnlyList<string> ReplaceableMessageTypes => LobbyGames.ReplaceableMessages;
    public IGameSession CreateSession(GameSessionOptions options) => new AdaptiveRoomSession(options, lease: lease, trace: trace, lobbyTrace: lobbyTrace, drain: drain);
}
