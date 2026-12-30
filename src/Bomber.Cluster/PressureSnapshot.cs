using System.Text.Json;
using Burbuja.Cluster.Abstractions;
using Microsoft.Extensions.Configuration;

namespace Bomber.Cluster;

/// <summary>
/// An optional advisory filter, independent of operator drain state. On missing/stale telemetry
/// the measured, resource-capped baseline policy remains available; it never needs the monitor to boot.
/// </summary>
public sealed class PressureSnapshot(string? path, Func<DateTimeOffset>? clock = null)
{
    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);
    private readonly INodePressure? _kernel;
    private readonly string[] _localServers = [];

    internal PressureSnapshot(IConfiguration config, INodePressure? kernel)
        : this(kernel is null ? config["BlastCluster:AdmissionFile"] : null)
    {
        _kernel = kernel;
        _localServers = config.GetSection("Realtime:Servers").GetChildren().Select(c => c["Id"] ?? "").ToArray();
        if (_localServers.Length == 0)
        {
            var node = config["Kernel:NodeId"];
            if (kernel is not null && string.IsNullOrWhiteSpace(node))
                throw new InvalidOperationException("Kernel pressure requires explicit Realtime:Servers IDs or Kernel:NodeId.");
            _localServers = [node ?? "local"];
        }
    }

    internal bool AllowsLocalClaims()
    {
        var excluded = ExcludedServers();
        return !_localServers.Any(excluded.Contains);
    }

    public IReadOnlySet<string> ExcludedServers()
    {
        if (_kernel is not null)
        {
            var pressed = _kernel.PressuredNodes;
            if (_kernel.Local is not { Known: true, Pressured: true }) return pressed;

            // A worker can own several realtime pools whose IDs differ from its node ID.
            var excluded = new HashSet<string>(pressed, StringComparer.Ordinal);
            excluded.UnionWith(_localServers);
            return excluded;
        }

        if (string.IsNullOrWhiteSpace(path)) return new HashSet<string>();
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length > 16384) return new HashSet<string>();
            using var json = JsonDocument.Parse(File.ReadAllText(path));
            var root = json.RootElement;
            var observed = root.GetProperty("at").GetDouble();
            var now = _clock().ToUnixTimeMilliseconds() / 1000.0;
            if (!double.IsFinite(observed) || now-observed is < -5 or > 90) return new HashSet<string>();
            return root.GetProperty("excludedServers").EnumerateArray()
                .Select(e => e.GetString() ?? throw new JsonException()).ToHashSet(StringComparer.Ordinal);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or
                                     KeyNotFoundException or InvalidOperationException or FormatException)
        { return new HashSet<string>(); }
    }
}
