namespace Bomber.Game.Online.Rooms;

/// <summary>Reads the admission state of the server that owns a room.</summary>
public sealed class LobbyServerDrain(Func<string, bool> isDraining, int noticeSeconds = 120)
{
    public TimeSpan Notice { get; } = noticeSeconds is >= 5 and <= 120
        ? TimeSpan.FromSeconds(noticeSeconds)
        : throw new ArgumentOutOfRangeException(nameof(noticeSeconds), "Maintenance notice must be 5–120 seconds.");

    public bool IsDraining(string lobbyId) => isDraining(lobbyId);
}
