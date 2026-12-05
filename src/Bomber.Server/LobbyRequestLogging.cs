using System.Diagnostics;

namespace Bomber.Server;

/// <summary>Logs admission outcomes without retaining request paths, payloads, headers or response bodies.</summary>
public sealed class LobbyRequestLogging(RequestDelegate next, ILogger<LobbyRequestLogging> log)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!log.IsEnabled(LogLevel.Information) || Operation(context.Request) is not { } operation)
        {
            await next(context);
            return;
        }

        long begin = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
            Write(context.RequestAborted.IsCancellationRequested && !context.Response.HasStarted ? "cancelled" : "responded",
                context.Response.StatusCode);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            Write("cancelled", null);
            throw;
        }
        catch
        {
            Write("faulted", null);
            throw;
        }

        void Write(string outcome, int? status) =>
            log.LogInformation("lobby_request operation={Operation} outcome={Outcome} status={Status} duration_ms={DurationMs:F2}",
                operation, outcome, status, Stopwatch.GetElapsedTime(begin).TotalMilliseconds);
    }

    private static string? Operation(HttpRequest request)
    {
        if (!request.Path.StartsWithSegments("/realtime/v1", StringComparison.OrdinalIgnoreCase, out var route)) return null;
        var parts = route.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts is null) return null;
        if (HttpMethods.IsPost(request.Method))
        {
            if (parts is [{ } root])
            {
                if (root.Equals("lobbies", StringComparison.OrdinalIgnoreCase)) return "create";
                if (root.Equals("queue", StringComparison.OrdinalIgnoreCase)) return "queue";
            }
            if (parts.Length is 2 or 3 && parts[0].Equals("lobbies", StringComparison.OrdinalIgnoreCase))
            {
                if (parts[^1].Equals("join", StringComparison.OrdinalIgnoreCase)) return parts.Length == 2 ? "join_code" : "reserve_seat";
                if (parts.Length == 3 && parts[2].Equals("leave", StringComparison.OrdinalIgnoreCase)) return "leave";
            }
        }
        if (HttpMethods.IsDelete(request.Method) && parts.Length == 2 && parts[0].Equals("queue", StringComparison.OrdinalIgnoreCase))
            return "cancel_queue";
        return null;
    }
}
