if(args.Contains("--stage-sizes")){StageSizeChecks.Run((name,check)=>{check();Console.WriteLine("PASS "+name);});return;}
if(args.Contains("--carried-fuse")){Console.WriteLine($"Passed {CarriedFuseChecks.Run()} carried fuse integration checks.");return;}
if(args.Contains("--head-impact-measure")){HeadImpactChecks.Measure();return;}
if(args.Contains("--head-impact")){Console.WriteLine($"Passed {HeadImpactChecks.Run()} head impact checks.");return;}
if(args.Contains("--field-of-grass")){int count=0;FieldOfGrassChecks.Run((name,check)=>{check();count++;Console.WriteLine("PASS "+name);});Console.WriteLine($"Passed {count} Field of Grass integration checks.");return;}
if(args.Contains("--in-the-gutter")){InTheGutterChecks.Run();return;}
if(args.Contains("--sea-sick")){int count=0;SeaSickChecks.Run((name,check)=>{check();count++;Console.WriteLine("PASS "+name);});Console.WriteLine($"Passed {count} Sea Sick integration checks.");return;}
if(args.Contains("--lost-at-sea")){int count=0;LostAtSeaChecks.Run((name,check)=>{check();count++;Console.WriteLine("PASS "+name);});Console.WriteLine($"Passed {count} Lost at Sea integration checks.");return;}
if(args.Contains("--stale-input")){StaleInputChecks.Run();return;}
if(args.Contains("--team-battle")){TeamBattleChecks.Run((name,check)=>{check();Console.WriteLine("PASS "+name);});return;}
if(args.Contains("--hurry-walls")){HurryWallChecks.Run((name,check)=>{check();Console.WriteLine("PASS "+name);});return;}
if(args.Contains("--hurry-hazards"))
{
    List<string> failures=[];
    HurryHazardChecks.Run((name,check)=>
    {
        try { check(); Console.WriteLine("PASS "+name); }
        catch(InvalidOperationException e) { failures.Add("FAIL "+name+": "+e.Message); }
    });
    if(failures.Count>0)throw new InvalidOperationException(string.Join(Environment.NewLine,failures));
    return;
}
if(args.Contains("--round-ending")){Console.WriteLine($"Passed {RoundEndingChecks.Run()} round ending integration checks.");return;}
if(args.Contains("--blast-hitbox")){Console.WriteLine($"Passed {BlastHitboxChecks.Run()} blast hitbox integration checks.");return;}
if(args.Contains("--blizzard-battle")){BlizzardBattleChecks.Run();return;}
if(args.Contains("--greedy-trap")){int count=0;GreedyTrapChecks.Run((name,check)=>{check();count++;Console.WriteLine("PASS "+name);});Console.WriteLine($"Passed {count} Greedy Trap integration checks.");return;}
if(args.Contains("--loot-density-sweep")){ItemDensityChecks.Sweep();return;}
if(args.Contains("--loot-density")){ItemDensityChecks.Run();return;}
if(args.Contains("--ledge-drops")){LedgeDropChecks.Run();return;}
if(args.Contains("--falling")){FallingChecks.Run();return;}
if(args.Contains("--traversal")){Console.WriteLine($"Passed {TraversalAndGhostChecks.Run()} traversal and ghost checks.");return;}
if(args.Contains("--measure-falls")){FallingChecks.Measure();return;}
if(args.Contains("--public-matchmaking")){PublicMatchmakingChecks.Run();return;}
if(args.Contains("--adaptive-rooms")){AdaptiveRoomChecks.Run();return;}
if(args.Contains("--stage-integration")){StageIntegrationChecks.Run();return;}
if(args.Contains("--tutorial-review")){TutorialChecks.ReviewRegressions();return;}
if(args.Contains("--tutorial")){TutorialChecks.Run();return;}
if(args.Contains("--top-rules")){TopRulesChecks.Run();return;}
if(args.Contains("--up-and-down"))
{
    int count=0;
    UpAndDownChecks.Run((name,check)=>{check();count++;Console.WriteLine("PASS "+name);});
    Console.WriteLine($"Passed {count} Up & Down integration checks.");return;
}
if(args.Contains("--rock-garden"))
{
    int count=0;
    RockGardenChecks.Run((name,check)=>{check();count++;Console.WriteLine("PASS "+name);});
    Console.WriteLine($"Passed {count} Rock Garden integration checks.");return;
}

if(args.Contains("--forge"))
{
    int checks=0;
    ForgeChecks.Run((name,check)=>{check();checks++;Console.WriteLine("PASS "+name);});
    Console.WriteLine($"Passed {checks} Forge game integration checks.");return;
}
if(args.Contains("--snapshot-performance")){SnapshotPerformance.Run(args);return;}
if(args.Contains("--snapshot-checks")){SnapshotChecks.Run((name,check)=>{check();Console.WriteLine("PASS "+name);});return;}
if(args.Contains("--online-rooms")){OnlineRoomChecks.Run();return;}

if(args.Contains("--pyramid-ledges")){PyramidLedgeChecks.Run();return;}

if(args.Contains("--party-polish")){PartyPolishChecks.Run();return;}

if(args.Contains("--advanced")){AdvancedRulesChecks.Run();return;}
if(args.Contains("--cover-respawn")){CoverRespawnChecks.Run((name,check)=>{check();Console.WriteLine("PASS "+name);});return;}

if(args.Contains("--item-expiration")){ItemExpirationChecks.Run();return;}

if(args.Contains("--sandbox")){SandboxEquipmentChecks.Run();return;}

if(args.Contains("--cover-layout")){RegionalCoverChecks.Run();return;}

var passed = InTheGutterChecks.Run() + LedgeDropChecks.Run() + BlizzardBattleChecks.Run() + StageIntegrationChecks.Run() + TutorialChecks.Run() + TutorialChecks.ReviewRegressions() + TopRulesChecks.Run() + AdvancedRulesChecks.Run() + ItemExpirationChecks.Run() + RegionalCoverChecks.Run() + SandboxEquipmentChecks.Run() + PyramidLedgeChecks.Run() + PartyPolishChecks.Run() + PartySessionChecks.Run() + LootAvailabilityChecks.Run() + AimedThrowChecks.Run() + CarryChargeChecks.Run() + HeadImpactChecks.Run() + CarriedFuseChecks.Run() + BombPlacementChecks.Run() + PowerUpModeChecks.Run() + BombTravelChecks.Run() + KickTimingChecks.Run() + BodyContactChecks.Run() + BombImpactChecks.Run() + TraversalAndGhostChecks.Run() + BombActionsChecks.Run() + GrappleChecks.Run();
passed+=StaleInputChecks.Run();
passed+=ItemDensityChecks.Run();
passed+=BlastHitboxChecks.Run();
ForgeChecks.Run(Run);
SnapshotChecks.Run(Run);
passed += FallingChecks.Run();
passed += OnlineRoomChecks.Run();
passed += AdaptiveRoomChecks.Run();
passed += PublicMatchmakingChecks.Run();
passed += RoundEndingChecks.Run();
MatchRulesChecks.Run(Run);
HurryWallChecks.Run(Run);
HurryHazardChecks.Run(Run);
TeamBattleChecks.Run(Run);
TerrainChecks.Run(Run);
StageSizeChecks.Run(Run);
CoverRespawnChecks.Run(Run);
GreedyTrapChecks.Run(Run);
SeaSickChecks.Run(Run);
UpAndDownChecks.Run(Run);
RockGardenChecks.Run(Run);
FieldOfGrassChecks.Run(Run);
LostAtSeaChecks.Run(Run);
BotChecks.Run(Run);
PracticeAndOutcomeChecks.Run(Run);
ItemsAndHazardsChecks.Run(Run);
AppearanceChecks.Run(Run);
PresentationEventChecks.Run(Run);
Console.WriteLine($"Passed {passed} game integration checks.");

void Run(string name, Action check) { check(); passed++; Console.WriteLine($"PASS {name}"); }
