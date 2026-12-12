using Bomber.Game.Matches;
using Burbuja.Realtime.Abstractions;

namespace Bomber.Game.Online;

/// <summary>Public queue and code-only rooms share resource-managed lobby rules.</summary>
public static class LobbyGames
{
    public const string PrivateRoom = "blast-room";
    public const string QuickPlay = "blast-online";

    internal static GameRules Rules { get; } = new()
    {
        MinPlayers = 2, MaxPlayers = 8, TickRate = LocalMatch.TickRate, MinimumStepRate = 100,
        StartCountdown = TimeSpan.FromSeconds(3), MaxMatchDuration = TimeSpan.FromHours(6),
        AllowJoinInProgress = true, ReconnectGrace = TimeSpan.FromSeconds(15),
        ResultsLinger = TimeSpan.FromSeconds(8), MaxInboundMessagesPerSecond = 240, MaxMessageBytes = 131072,
    };

    internal static IReadOnlyList<string> ReplaceableMessages { get; } = Array.AsReadOnly(new[] { "state", "peer.state" });
}
