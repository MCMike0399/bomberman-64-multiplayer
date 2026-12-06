using System.Diagnostics;
using System.Text.Json;
using Bomber.Game.Online;

namespace Bomber.Client.Sessions;

/// <summary>A recognized room message received over the authoritative server connection.</summary>
public sealed record RoomMessage(long Id, string Code, long ReceivedAt, long? RemainingMilliseconds)
{
    public double AgeSeconds => Stopwatch.GetElapsedTime(ReceivedAt).TotalSeconds;
    public int SecondsRemaining => (int)Math.Max(0, Math.Ceiling((RemainingMilliseconds ?? 0) / 1000d - AgeSeconds));

    internal static RoomMessage? Parse(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object ||
            !data.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.Number ||
            !id.TryGetInt64(out long sequence) || sequence <= 0 ||
            !data.TryGetProperty("kind", out var kind) || kind.ValueKind != JsonValueKind.String || !kind.ValueEquals("system") ||
            !data.TryGetProperty("code", out var code) || code.ValueKind != JsonValueKind.String)
            return null;

        long? milliseconds = null;
        string? reason = code.GetString();
        if (reason == RoomAlerts.ServerRestart)
        {
            if (!data.TryGetProperty("args", out var args) || args.ValueKind != JsonValueKind.Object ||
                !args.TryGetProperty("remainingMs", out var remaining) || remaining.ValueKind != JsonValueKind.Number ||
                !remaining.TryGetInt64(out long value) || value is < 0 or > 120_000)
                return null;
            milliseconds = value;
        }
        else if (reason is not (RoomAlerts.RestartCancelled or RoomAlerts.Restarting)) return null;

        return new(sequence, reason, Stopwatch.GetTimestamp(), milliseconds);
    }
}
