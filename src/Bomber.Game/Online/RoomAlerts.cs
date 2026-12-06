namespace Bomber.Game.Online;

/// <summary>Server-owned room status codes. Clients choose how to display known alerts.</summary>
public static class RoomAlerts
{
    public const string ServerRestart = "server-restart";
    public const string RestartCancelled = "server-restart-cancelled";
    public const string Restarting = "server-restarting";
    public const string RestartResult = "server_restart";
}
