using Burbuja.Realtime.Abstractions;
using Bomber.Game.Matches;
using Bomber.Game.Online.Rooms;

namespace Bomber.Game.Online;

public sealed class PublicAdaptiveRoomGame(LobbyTrace? lobbyTrace = null, LobbyServerDrain? drain = null) : IRealtimeGame
{
    public string Id => LobbyGames.QuickPlay;
    public string DisplayName => "Blast online battle";
    public GameRules Rules => LobbyGames.Rules;
    public bool ReliableControlFrames => true;
    public bool UsesResourceReservations => true;
    public IReadOnlyList<string> ReplaceableMessageTypes => LobbyGames.ReplaceableMessages;
    public IMatchmakingStrategy Matchmaking { get; } = new WaitingRoomMatchmaker();
    public IGameSession CreateSession(GameSessionOptions options) => new AdaptiveRoomSession(options with
    { Settings = new MatchOptions { HumanPlayers = 2, BotPlayers = 0 }.ToSettings() }, publicRoom: true, lobbyTrace: lobbyTrace, drain: drain);
}
