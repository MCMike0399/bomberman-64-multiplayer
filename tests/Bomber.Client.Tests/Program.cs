using System.Text.Json;
using Bomber.Client.Controls;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;

if(args.Contains("--mobile-aot"))
{
    if(System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        throw new InvalidOperationException("Publish this probe with NativeAOT first.");
#if GODOT_IOS
    var reportOptions = BlastCircuit.App.AppleJsonContext.ReportOptions;
    var trace = new
    {
        frame = 1, type = "state",
        data = (object)new { screen = "Match", snapshots = 1, state = (JsonElement?)JsonSerializer.SerializeToElement(42) }
    };
    var entry = JsonSerializer.SerializeToElement(trace, reportOptions);
    if (entry.GetProperty("frame").GetInt32() != 1 || entry.GetProperty("data").GetProperty("state").GetInt32() != 42)
        throw new InvalidOperationException("Missing native playtest trace fields.");
    var warmup = JsonSerializer.SerializeToElement(new { timings = new[] { .25 }, pipelines = new[] { 3L } }, reportOptions);
    if (warmup.GetProperty("timings")[0].GetDouble() != .25 || warmup.GetProperty("pipelines")[0].GetInt64() != 3)
        throw new InvalidOperationException("Missing native warmup diagnostics.");
    var diagnostics = JsonSerializer.SerializeToElement(new { failed = new[] { entry } });
    if (diagnostics.GetProperty("failed")[0].GetProperty("type").GetString() != "state")
        throw new InvalidOperationException("Missing native playtest diagnostics.");
#endif
    foreach(var stage in new[]{"sunken-temple","rock-garden","up-and-down","top-rules","blizzard-battle",
        "greedy-trap","field-of-grass","in-the-gutter","sea-sick","lost-at-sea"})
    {
        var match=new LocalMatch(new MatchOptions { Stage=stage, BotPlayers=7 });
        match.SetAppearance(0,2);
        for(int tick=0;tick<180;tick++)
        {
            match.SetInput(0,new(1,0,A:tick==90));
            match.Tick();
        }
        var state=match.StateMessage!.Value;
        if(match.StageMessage!.Value.GetProperty("d").GetProperty("id").GetString()!=stage||
           state.GetProperty("k").GetInt64()<180||state.GetProperty("d").GetProperty("players").GetArrayLength()!=8)
            throw new InvalidOperationException($"Missing native match messages for {stage}");
        Console.WriteLine($"PASS NativeAOT {stage}");
    }
    return;
}
if(args.Contains("--menu-router")){Console.WriteLine($"PASS: {MenuRouterChecks.Run()} menu router checks");return;}
if(args.Contains("--forge")){ForgeLibraryChecks.Run();return;}
if(args.Contains("--movement-preview")){Console.WriteLine($"PASS: {LocalMovementPreviewChecks.Run()} movement preview checks");return;}
if(args.Contains("--input-publication-wire")){await InputPublicationWireChecks.Run(args);return;}
if(args.Contains("--preparation-draw-batch")){await PreparationDrawBatchChecks.Run();return;}
if(args.Contains("--peer-packets")){PeerPacketChecks.Run();return;}
if(args.Contains("--local-performance")){await LocalPerformance.Run(args);return;}
if(args.Contains("--connection-outage")){ConnectionOutageChecks.Run();return;}
if(args.Contains("--connection-privacy")){await ConnectionFailureChecks.Run();return;}
if(args.Contains("--proxy-dispatch")){await ProxyDispatcherChecks.Run();return;}
if(args.Contains("--receive-deadline")){ReceiveDeadlineChecks.Run();return;}
if(args.Contains("--network-journey-cleanup")){await NetworkJourneyScopeChecks.Run();return;}
if(args.Contains("--retained-failure-evidence")){await RetainedFailureObservationChecks.Run();return;}

var checks = await PreparationDrawBatchChecks.Run();
checks += TemperatureChecks.Run();
checks += await UpdateChecks.Run();
checks += await ServerCompatibilityChecks.Run();
checks += PeerFrameChecks.Run();
checks += PeerPacketChecks.Run();
checks += PeerLinkRecoveryChecks.Run();
checks += PeerInputHandoffChecks.Run();
checks += ConnectionHealthChecks.Run();
checks += ConnectionOutageChecks.Run();
checks += await ConnectionFailureChecks.Run();
checks += await ProxyDispatcherChecks.Run();
checks += ReceiveDeadlineChecks.Run();
checks += NetworkDirectionWitnessChecks.Run();
checks += await NetworkJourneyScopeChecks.Run();
checks += await RetainedFailureObservationChecks.Run();
checks += await ConnectionJournalChecks.Run();
checks += InputSendChecks.Run();
checks += LocalMovementPreviewChecks.Run();
checks += FixtureInputPublicationChecks.Run();
checks += FeedbackSteeringChecks.Run();
checks += MenuRouterChecks.Run();
checks += ForgeLibraryChecks.Run();
foreach (var (alert, expected) in new (object?, string?)[]
{
    (null, null), ("server-restart", "server-restart"), ("new-alert-code", null), (7, null),
})
{
    var party = System.Text.Json.JsonSerializer.SerializeToElement(new
    { leaderId = "host", phase = "lobby", match = 0, canStart = false, bots = 0, alert });
    Check(PartyStatus.Parse(party).Alert == expected, "room alert recognizes only supported server codes");
}

foreach (var (kind, duration, accepted) in new[] { ("system", 5000, true), ("player", 5000, false), ("system", -1, false) })
{
    var message = System.Text.Json.JsonSerializer.SerializeToElement(
        new { id = 1, at = 0, kind, code = "server-restart", args = new { remainingMs = duration } });
    Check((RoomMessage.Parse(message) is not null) == accepted, "the countdown requires a bounded server message");
}

void Check(bool condition, string name) { if (!condition) throw new Exception(name); checks++; }
void Throws(Action action, string name) { try { action(); } catch (ArgumentException) { checks++; return; } throw new Exception(name); }
Check(new SessionSettings().Wins==2&&new MatchOptions().Wins==2&&new SessionSettings().RoundSeconds==120,"Defaults give first to two and one minute normal plus one minute sudden death");
Check(PlayerNames.Display("",3)=="P4"&&PlayerNames.Display("Player",2)=="P3"&&PlayerNames.Display(" Alex ",1)=="Alex","Names preserve chosen identity and default to the actual seat");
using(var stop=JsonDocument.Parse(NetworkSession.EncodeInput(new PlayerInput(0,0,Stop:true),1)))
    Check(stop.RootElement.GetProperty("d").GetProperty("stop").GetBoolean()&&!stop.RootElement.GetProperty("d").GetProperty("r").GetBoolean(),"Stop is independent from remote detonation on the wire");
Check(InputPolicy.Resolve(default,new PlayerInput(0,0,Stop:true)).Stop,"Device policy retains stop input");
var settings = new SessionSettings(Stage: "up-and-down", Bots: 2, Wins: 5, RoundSeconds: 90, SuddenDeath: false);
var wire = settings.ToWireSettings();
var teamSettings = settings with { Teams = new TeamRules { Enabled = true, TeamAttack = true }.WithSeat(3, BattleTeam.Yellow) };
Check(teamSettings.ToCreationSettings().Count == 16 && !TeamRules.FromSettings(teamSettings.ToCreationSettings()).Enabled,
    "room creation preserves the kernel's 16-setting limit");
Check(SessionSettings.FromWire(teamSettings.ToWireSettings()) == teamSettings, "team format, friendly fire and optional seat picks survive a room edit");
Check(wire["round-seconds"] == "90" && wire["bots"] == "2" && wire["sudden-death"] == "off" && wire["ghosts"] == "on", "Kernel uses string-valued, hyphenated lobby settings");
Throws(() => new SessionSettings(Bots: 8).ToWireSettings(), "Reject excessive bots");
Throws(() => new SessionSettings(Stage: "invalid").ToWireSettings(), "Reject unknown stage");
Throws(() => new SessionSettings(Stage: "circuit-garden").ToWireSettings(), "Tutorial arena cannot be offered to online or peer rooms");
Throws(() => new LocalSession(new SessionSettings(Stage:"circuit-garden")), "Training arena requires local practice");
await using(var tutorial=new LocalSession(new SessionSettings(Stage:"circuit-garden",Bots:0),practice:true,tutorialLesson:"move"))
{
    var state=tutorial.DrainMessages().Last(m=>m.GetProperty("t").GetString()=="state").GetProperty("d");
    Check(state.GetProperty("tutorial").GetProperty("id").GetString()=="move", "Local adapter carries validated tutorial identity into authority");
}
Throws(() => new SessionSettings(BotDifficulty: "impossible").ToWireSettings(), "Reject unknown CPU difficulty");
Check(new SessionSettings(BotDifficulty: "medium").ToWireSettings()["bot-difficulty"]=="medium", "Medium difficulty is accepted by client contracts");
Check(new SessionSettings(BotDifficulty: "normal").ToWireSettings()["bot-difficulty"]=="normal", "Legacy normal difficulty remains wire compatible");
Check(new SessionSettings(BotDifficulty: "hard").ToWireSettings()["bot-difficulty"]=="hard", "Selected difficulty reaches the kernel lobby settings");
Throws(() => new LocalSession(new SessionSettings(Bots: 0), 1), "Solo session needs a bot");
Throws(() => new LocalSession(new SessionSettings(Bots: 7), 2), "Enforce eight-player cap");
using (var input = JsonDocument.Parse(NetworkSession.EncodeInput(new PlayerInput(float.NaN, 9, true, true, false), 42)))
{
    var root = input.RootElement;
    Check(root.GetProperty("t").GetString() == "input" && root.GetProperty("s").GetInt64() == 42, "Input envelope includes type and sequence");
    var data = root.GetProperty("d");
    Check(data.GetProperty("x").GetSingle() == 0 && data.GetProperty("z").GetSingle() == 1, "Reject non-finite intent and clamp axes");
    Check(data.GetProperty("a").GetBoolean() && data.GetProperty("b").GetBoolean() && !data.GetProperty("r").GetBoolean(), "Input button shape");
}
var localUrl = NetworkSession.ResolveConnectUri(new Uri("http://127.0.0.1:18496"), "/realtime/v1/connect?token=abc%2Bdef");
Check(localUrl.Scheme == "ws" && localUrl.Port == 18496 && localUrl.Query == "?token=abc%2Bdef", "Relative socket reservation preserves port and token");
Check(NetworkSession.ResolveConnectUri(new Uri("https://example.test"), "wss://node.example.test:443/realtime/v1/connect?token=x").Host == "node.example.test", "Fleet socket connects to owning node");
foreach (string node in new[] { "pi", "divemac" })
{
    var fleetUrl = NetworkSession.ResolveConnectUri(new Uri(NetworkSession.DefaultServerUrl), $"{NetworkSession.DefaultServerUrl}/nodes/{node}/realtime/v1/connect?token=abc%2Bdef");
    Check(fleetUrl.Scheme == "wss" && fleetUrl.AbsolutePath == $"/nodes/{node}/realtime/v1/connect" && fleetUrl.Query == "?token=abc%2Bdef", "Public fleet reservation preserves owning node route and token");
}
try { NetworkSession.ResolveConnectUri(new Uri("https://example.test"), "ws://node.example.test/connect"); throw new Exception("downgrade accepted"); } catch (InvalidDataException) { checks++; }
await using (var local = new LocalSession(new SessionSettings(Bots: 0), 8))
{
    var initial = local.DrainMessages();
    Check(initial.Any(m => m.GetProperty("t").GetString() == "stage"), "Stage available before first tick");
    var state = initial.Last(m => m.GetProperty("t").GetString() == "state").GetProperty("d");
    Check(state.GetProperty("players").GetArrayLength() == 8, "Eight human local match");
    for (var i = 0; i < 140; i++) local.Advance(1d / 30);
    local.SendInput(0, new PlayerInput(0, 0, true));
    local.SendInput(0, default); // A tap entirely between simulation ticks must survive.
    for (var i = 0; i < 4; i++) local.Advance(1d / 30);
    var frames = local.DrainMessages();
    var snapshots = frames.Where(m => m.GetProperty("t").GetString() == "state").ToArray();
    Check(snapshots.Length == 1, "Slow consumer receives coalesced latest snapshot");
    Check(snapshots[0].GetProperty("d").GetProperty("bombs").GetArrayLength() == 1, "Local input creates an actual simulation bomb");
    Throws(() => local.SendInput(8, default), "Controller slot bounds");
    local.Advance(double.PositiveInfinity);
    local.Advance(-1);
    Check(local.DrainMessages().Count == 0, "Invalid time deltas do not advance");
    await local.DisposeAsync();
    await local.DisposeAsync();
    Check(local.IsEnded, "Disposal is idempotent and ends session");
}
Check(LocalControllerLayout.Capacity(6)==8 && LocalControllerLayout.Capacity(0)==2, "Two keyboards combine with six pads");
Check(LocalControllerLayout.GamepadIndex(0,8,6)==null && LocalControllerLayout.GamepadIndex(1,8,6)==null, "Eight-player game reserves first two seats for keyboards");
Check(Enumerable.Range(2,6).Select(i=>LocalControllerLayout.GamepadIndex(i,8,6)).SequenceEqual(Enumerable.Range(0,6).Select(i=>(int?)i)), "Six remaining seats each own a distinct pad");
Check(LocalControllerLayout.GamepadIndex(0,1,1)==0 && LocalControllerLayout.GamepadIndex(1,2,1)==null, "Small matches allow alternative pad controls without duplication");
using(var lobby=JsonDocument.Parse("""{"state":"countdown","countdownEndsAt":1792440000000,"players":[{"playerId":"p1","displayName":"Guest","slot":0,"connected":true}]}"""))
{
    var status=LobbyStatus.Parse(lobby.RootElement);
    Check(status.Players.Count==1 && status.Players[0].Name=="Guest" && status.Players[0].Connected, "WebSocket lobby roster uses players rather than HTTP members");
    Check(status.CountdownEndsAt==DateTimeOffset.FromUnixTimeMilliseconds(1792440000000), "WebSocket countdown uses Unix milliseconds");
}
using(var lobby=JsonDocument.Parse("""{"state":"open","joinCode":"ABC123","countdownEndsAt":null,"members":[]}"""))
    Check(LobbyStatus.Parse(lobby.RootElement).JoinCode=="ABC123", "HTTP lobby payload keeps shareable code");
await using(var practice=new LocalSession(new SessionSettings(Bots:0),1,practice:true))
{
    practice.DrainMessages();for(int i=0;i<300;i++)practice.Advance(1d/30);
    var state=practice.DrainMessages().Last(m=>m.GetProperty("t").GetString()=="state").GetProperty("d");
    Check(state.GetProperty("players").GetArrayLength()==1 && !practice.IsEnded, "Practice supports one human without ending the match");
}
var roster=new LocalRoster();
for(int slot=0;slot<8;slot++)roster.Set(slot,RosterRole.Off,slot);
roster.Set(0,RosterRole.Cpu,2);roster.Set(4,RosterRole.Human,7);roster.Set(7,RosterRole.Human,6);
Check(roster.AuthorityAppearances().SequenceEqual(new[]{7,6,2}), "Mixed roster packs humans first and CPU last while keeping each selected suit");
Check(roster.Binding(4,0).StartsWith("WASD")&&roster.Binding(7,0).StartsWith("ARROWS")&&roster.Binding(0,0)=="CPU CONTROLLED", "Gapped UI slots show actual human controller seats rather than their card number");
Check(roster.ValidationError(0)==null, "Two human keyboard seats and a CPU form a valid gapped roster");
roster.Set(6,RosterRole.Human,3);
Check(roster.ValidationError(0)!=null&&roster.ValidationError(1)==null&&roster.Binding(7,1)=="GAMEPAD 1", "Additional gapped humans require distinct connected gamepads");
Throws(()=>roster.Set(8,RosterRole.Human,0), "Roster rejects out-of-range UI slot");
Throws(()=>roster.Set(0,RosterRole.Human,8), "Roster rejects undefined appearance");
Throws(()=>NetworkSession.EncodeAppearance(-1), "Network appearance encoder rejects invalid index");
using(var appearance=JsonDocument.Parse(NetworkSession.EncodeAppearance(6)))
    Check(appearance.RootElement.GetProperty("t").GetString()=="appearance"&&appearance.RootElement.GetProperty("d").GetProperty("index").GetInt32()==6&&appearance.RootElement.GetProperty("d").EnumerateObject().Count()==1, "Cosmetic packet carries only the sender's chosen appearance and no target identity");
await using(var selected=new LocalSession(new SessionSettings(Bots:2),1,playerAppearances:new[]{7,3,1}))
{
    var players=selected.DrainMessages().Last(m=>m.GetProperty("t").GetString()=="state").GetProperty("d").GetProperty("players").EnumerateArray().OrderBy(p=>p.GetProperty("slot").GetInt32()).ToArray();
    Check(players.Select(p=>p.GetProperty("appearance").GetInt32()).SequenceEqual(new[]{7,3,1}), "Local adapter applies the actual human and CPU appearance selections to authoritative state");
}
ControllerChecks.Run(Check,Throws);
ControlBindingChecks.Run(Check,Throws);
await PresentationChecks.Run(Check);
await AimInputChecks.Run(Check);
Console.WriteLine($"PASS: {checks} client contract and session checks");
