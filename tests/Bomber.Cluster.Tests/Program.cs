using Bomber.Cluster;
using Burbuja.Cluster.Abstractions;
using Burbuja.Realtime.Abstractions;
using Burbuja.Realtime.Fleet;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

if(args.FirstOrDefault()=="--fleet"){await AdaptiveFleetChecks.Run(args.Skip(1).ToArray());return;}

var strategy = new PreferredServerPlacement(["primary", "fallback"]);
var balancer = new LobbyBalancer([], strategy, allowCrossRegion: true);
var request = new PlacementRequest("blast", null, 8);
LobbyServerStatus Node(string id, int rooms = 0, LobbyServerState state = LobbyServerState.Active) =>
    new(id, id, state, rooms, 2, rooms * 8, "https://example.invalid/nodes/" + id);
int checks = 0;
void Check(bool value, string label) { if (!value) throw new Exception(label); checks++; Console.WriteLine("PASS " + label); }
Check(balancer.Choose([Node("fallback"), Node("primary", 1)], request) == "primary", "primary remains preferred while busier");
Check(balancer.Choose([Node("primary", 2), Node("fallback")], request) == "fallback", "full primary spills to fallback");
Check(balancer.Choose([Node("primary", 0, LobbyServerState.Draining), Node("fallback")], request) == "fallback", "draining primary receives no new rooms");
Check(balancer.Choose([Node("fallback")], request) == "fallback", "absent primary uses fallback");
Check(balancer.Choose([Node("fallback", 1), Node("primary")], request) == "primary", "recovered primary wins even while fallback has rooms");
Check(balancer.Choose([Node("primary", 2), Node("fallback", 2)], request) == null, "capacity is never exceeded");
Check(balancer.Choose([Node("unknown")], request) == null, "unconfigured nodes cannot receive rooms");
Check(balancer.Choose([Node("primary"), Node("fallback")], request with { Region = "fallback" }) == "fallback", "explicit capacity-test region is respected");
var adaptive = new PlacementRequest("blast-room", null, 8);
Check(balancer.Choose([
    Node("primary") with { AvailableResources = new Dictionary<string,int> { ["simulation"] = 0, ["peer-relay"] = 1 } },
    Node("fallback") with { AvailableResources = new Dictionary<string,int> { ["simulation"] = 1, ["peer-relay"] = 1 } }
], adaptive) == "fallback", "free fallback simulation beats an empty primary waiting-room slot");
Check(balancer.Choose([
    Node("primary") with { ResourceLimits = new Dictionary<string,int>{{"simulation",2},{"peer-relay",1}}, AvailableResources = new Dictionary<string,int>{{"simulation",0},{"peer-relay",1}} },
    Node("fallback") with { ResourceLimits = new Dictionary<string,int>{{"simulation",1},{"peer-relay",0}}, AvailableResources = new Dictionary<string,int>{{"simulation",1},{"peer-relay",0}} }
], adaptive with { Settings = new Dictionary<string,string>{{"hosting","peer"}} }) == "primary", "player-hosted preference cannot be stranded on a worker with no relay budget");
var peerRequest = adaptive with { Settings = new Dictionary<string,string>{{"hosting","peer"}} };
Check(balancer.Choose([Node("primary") with { ResourceLimits = new Dictionary<string,int>{{"peer-relay",0}} }],peerRequest)==null,
    "disabled player hosting does not create an unplayable room");
Check(balancer.Choose([Node("primary") with { ResourceLimits = new Dictionary<string,int>{{"peer-relay",1}}, AvailableResources = new Dictionary<string,int>{{"peer-relay",0}} }],peerRequest)=="primary",
    "occupied peer capacity can still accept a bounded waiting room");
var quickPlay = adaptive with { GameId = "blast-online" };
var relayOnly = Node("primary") with
{
    ResourceLimits = new Dictionary<string, int> { ["simulation"] = 0, ["peer-relay"] = 1 },
    AvailableResources = new Dictionary<string, int> { ["simulation"] = 0, ["peer-relay"] = 1 },
};
var fullSimulation = Node("fallback") with
{
    ResourceLimits = new Dictionary<string, int> { ["simulation"] = 1 },
    AvailableResources = new Dictionary<string, int> { ["simulation"] = 0 },
};
Check(balancer.Choose([relayOnly, fullSimulation], quickPlay) == "fallback",
    "Quick Play waits on a simulation worker even when a relay-only worker is free");
Check(balancer.Choose([relayOnly], quickPlay) is null,
    "Quick Play cannot enter a pool without any simulation worker");
Check(balancer.Choose([fullSimulation with { ServerId = "primary" }, relayOnly with
{
    ServerId = "fallback",
    ResourceLimits = new Dictionary<string, int> { ["simulation"] = 1, ["peer-relay"] = 1 },
}], quickPlay) == "primary", "Quick Play uses server order when every simulation worker is busy");
foreach (string[] invalid in new[] { Array.Empty<string>(), new[] { "" }, new[] { "primary", "primary" } })
{
    try { _ = new PreferredServerPlacement(invalid); throw new Exception("Invalid order accepted"); }
    catch (ArgumentException) { Check(true, "invalid deployment order rejected"); }
}
var file = Path.Combine(Path.GetTempPath(), "blast-pressure-" + Guid.NewGuid().ToString("N") + ".json");
var now = DateTimeOffset.UtcNow;
var pressure = new PressureSnapshot(file, () => now);
var aware = new LobbyBalancer([], new PreferredServerPlacement(["primary", "fallback"], pressure), allowCrossRegion: true);
void Snapshot(double at, params string[] excluded) => File.WriteAllText(file, System.Text.Json.JsonSerializer.Serialize(new { at, excludedServers = excluded }));
try
{
    Check(aware.Choose([Node("primary"), Node("fallback")], request) == "primary", "missing monitor preserves bounded baseline");
    Snapshot(now.ToUnixTimeMilliseconds()/1000.0, "primary");
    Check(aware.Choose([Node("primary"), Node("fallback")], request) == "fallback", "pressured primary moves new rooms to fallback");
    Check(aware.Choose([Node("primary"), Node("fallback")], request with { Region = "primary" }) == null, "pressure cannot be bypassed with a region");
    Snapshot(now.ToUnixTimeMilliseconds()/1000.0, "primary", "fallback");
    Check(aware.Choose([Node("primary"), Node("fallback")], request) == null, "both pressured hosts reject new rooms");
    Snapshot(now.AddSeconds(-91).ToUnixTimeMilliseconds()/1000.0, "primary");
    Check(aware.Choose([Node("primary"), Node("fallback")], request) == "primary", "stale monitor is not a new game availability dependency");
    File.WriteAllText(file, "{bad");
    Check(aware.Choose([Node("primary"), Node("fallback")], request) == "primary", "partial or corrupt observation preserves baseline");
    Snapshot(now.ToUnixTimeMilliseconds()/1000.0);
    Check(aware.Choose([Node("primary",0,LobbyServerState.Draining), Node("fallback")], request) == "fallback", "recovery never overrides an operator drain");
    Check(aware.Choose([Node("primary"), Node("fallback",1)], request) == "primary", "recovery restores primary preference without moving existing rooms");
}
finally { File.Delete(file); }

ServiceProvider Plugin(bool? useKernel, INodePressure? monitor, bool explicitIdentity = true)
{
    var services = new ServiceCollection();
    var settings = new Dictionary<string, string?>
    {
        ["BlastCluster:ServerOrder:0"] = "primary",
        ["BlastCluster:ServerOrder:1"] = "fallback",
        ["BlastCluster:AdmissionFile"] = file,
        ["BlastCluster:UseKernelPressure"] = useKernel?.ToString(),
    };
    if (explicitIdentity)
    {
        settings["Kernel:NodeId"] = "host-a";
        settings["Realtime:Servers:0:Id"] = "primary";
    }
    services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
    new ClusterPlugin().ConfigureServices(services);
    if (monitor is not null) services.AddSingleton(monitor);
    return services.BuildServiceProvider();
}

void RejectConfiguration(ServiceProvider plugin, string diagnostic)
{
    using var provider = plugin;
    try
    {
        _ = provider.GetRequiredService<ILobbyPlacementStrategy>();
        throw new Exception("Accepted kernel pressure without " + diagnostic);
    }
    catch (InvalidOperationException error) when (error.Message.Contains(diagnostic))
    {
        Check(true, "kernel pressure requires " + diagnostic);
    }
}

var kernel = new FakePressure();
RejectConfiguration(Plugin(true, null), nameof(INodePressure));
RejectConfiguration(Plugin(true, kernel, explicitIdentity: false), "Kernel:NodeId");
try
{
    Snapshot(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0, "primary");
    using var enabled = Plugin(true, kernel);
    var placement = enabled.GetRequiredService<ILobbyPlacementStrategy>();
    var admission = enabled.GetRequiredService<PressureAdmission>();
    string? ChooseRoom() => placement.Choose([Node("primary"), Node("fallback")], quickPlay);
    bool AllowsClaims(bool expected)
    {
        admission.Refresh();
        return admission.CanIncrease("simulation") == expected && admission.CanIncrease("peer-relay") == expected;
    }

    Check(ChooseRoom() == "primary" && AllowsClaims(true), "unknown kernel advice ignores a conflicting file");
    kernel.Local = new NodePressure(Pressured: true, Known: true, PressureLevel.Critical, [], now);
    Check(ChooseRoom() == "fallback" && AllowsClaims(false), "local pressure covers the worker's realtime server even with a different node ID");
    kernel.Local = kernel.Local with { Level = PressureLevel.Unknown };
    Check(ChooseRoom() == "fallback" && AllowsClaims(false), "a fresh pressured verdict counts even when sensors report no level");
    kernel.PressuredNodes = new HashSet<string> { "fallback" };
    Check(ChooseRoom() is null, "local and controller exclusions apply together");
    kernel.Local = NodePressure.Unknown;
    Check(ChooseRoom() == "primary" && AllowsClaims(true), "peer pressure alone permits local rooms and claims");
    Check(placement.Choose([Node("primary", 2), Node("fallback")], adaptive) is null, "a pressured peer receives no overflow");
    kernel.PressuredNodes = new HashSet<string> { "primary" };
    Check(ChooseRoom() == "fallback" && AllowsClaims(false), "a controller exclusion also defers local claims");
    kernel.PressuredNodes = new HashSet<string>();
    Check(ChooseRoom() == "primary" && AllowsClaims(true), "cleared advice restores placement and both claim types");
    Check(placement.Choose([Node("primary", 0, LobbyServerState.Draining), Node("fallback")], adaptive) == "fallback",
        "expired kernel advice cannot override a drain");

    using var disabled = Plugin(null, kernel);
    var fileAdmission = disabled.GetRequiredService<PressureAdmission>();
    fileAdmission.Refresh();
    Check(disabled.GetRequiredService<ILobbyPlacementStrategy>().Choose([Node("primary"), Node("fallback")], adaptive) == "fallback"
        && !fileAdmission.CanIncrease("simulation"), "the file remains authoritative until explicitly switched");
}
finally { File.Delete(file); }
Console.WriteLine($"ALL CLUSTER PLACEMENT CHECKS PASSED ({checks})");

sealed class FakePressure : INodePressure
{
    public NodePressure Local { get; set; } = NodePressure.Unknown;
    public IReadOnlySet<string> PressuredNodes { get; set; } = new HashSet<string>();
}
