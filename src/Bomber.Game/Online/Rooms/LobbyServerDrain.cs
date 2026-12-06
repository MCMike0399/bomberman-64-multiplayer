namespace Bomber.Game.Online.Rooms;

/// <summary>Reads the admission state of the server that owns a room.</summary>
public sealed class LobbyServerDrain(Func<string, bool> isDraining)
{
    public bool IsDraining(string lobbyId) => isDraining(lobbyId);
}
