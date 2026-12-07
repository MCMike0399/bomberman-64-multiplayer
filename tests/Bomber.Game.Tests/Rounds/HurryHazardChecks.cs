using System.Reflection;
using System.Text.Json;
using Bomber.Game.Matches;
using Bomber.Game.Simulation;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;
using static GameFixtures;

internal static class HurryHazardChecks
{
    public static void Run(Action<string, Action> test)
    {
        foreach (var (id, refuge, finalLevel) in new[]
        {
            (BlastStages.SunkenTemple, new[] { (10, 1), (14, 2) }, 4.25f),
            (BlastStages.UpAndDown, new[] { (2, 5), (21, 21) }, 3.75f)
        })
        {
            test(id + " floods to a dry refuge over the full Hurry countdown", () =>
            {
                foreach (int seconds in new[] { 60, 150 })
                {
                    var real = BlastStages.Get(id);
                    var match = new LocalMatch(Options(id, seconds), new StageLayout
                    {
                        Id = id, Width = real.Width, Height = real.Height, Cells = real.Cells,
                        Spawns = refuge, RisingWater = true
                    });
                    if (seconds > 60)
                    {
                        var normal = AtRemaining(match, 61);
                        Assert(Phase(normal) == RoundPhase.Fight && Level(normal) == -1 && Rate(normal) == 0,
                            id + " advanced outside the Hurry window.");
                    }
                    var halfway = AtRemaining(match, 30);
                    Assert(Phase(halfway) == RoundPhase.Hurry && Math.Abs(Level(halfway) - (-.75f + finalLevel) / 2) < .01f,
                        $"{id}, {seconds}s round: wrong halfway flood height {Level(halfway):F3}.");
                    Assert(Math.Abs(Rate(halfway) - (finalLevel + .75f) / 60) < .0001f,
                        id + " advertised a different speed from the countdown.");
                    var late = AtRemaining(match, 1);
                    Assert(Phase(late) == RoundPhase.Hurry && Level(late) < finalLevel &&
                        late.GetProperty("players").EnumerateArray().All(p => p.GetProperty("alive").GetBoolean()),
                        id + " completed the flood or lost its refuge before timeout.");
                    var timeout = AtRemaining(match, 0, terminal: true);
                    Assert(Phase(timeout) == RoundPhase.Over && Math.Abs(Level(timeout) - finalLevel) < .0001f && Rate(timeout) == 0 &&
                        timeout.GetProperty("players").EnumerateArray().All(p => p.GetProperty("alive").GetBoolean()),
                        $"{id}: expected timeout with a stopped flood at {finalLevel}, got {Level(timeout):F3} at rate {Rate(timeout):F3}.");
                }
            });
        }

        test("a one-minute flood advertises no rise through Ready", () =>
        {
            var match = new LocalMatch(Options(BlastStages.SunkenTemple, 60));
            var ready = Snapshot(match);
            Assert(Phase(ready) == RoundPhase.Ready && Level(ready) == -1 && Rate(ready) == 0,
                "The water was advertised as rising before the one-minute fight began.");
        });

        foreach (string id in new[] { BlastStages.RockGarden, BlastStages.FieldOfGrass, BlastStages.SeaSick, BlastStages.LostAtSea })
        {
            test(id + " does not announce a warning the countdown will cut short", () =>
            {
                bool sea = id == BlastStages.LostAtSea;
                foreach (bool enoughTime in new[] { false, true })
                {
                    int roundSeconds = sea ? 60 : 90;
                    var match = new LocalMatch(Options(id, roundSeconds) with { HumanPlayers = 4 });
                    Step(match, 62);
                    // Begin at a late clock checkpoint before the first hazard announcement.
                    float remaining = sea ? (enoughTime ? 4.5f : 2.7f) : (enoughTime ? 1.05f : .65f);
                    SetFightTime(match, roundSeconds - remaining);
                    bool warned = false, impacted = false;
                    for (int i = 0; i < 160 && Phase(Snapshot(match)) != RoundPhase.Over; i++)
                    {
                        match.Tick();
                        var state = Snapshot(match);
                        warned |= sea ? state.GetProperty("seaSurge").ValueKind == JsonValueKind.Object :
                            state.GetProperty("meteors").GetArrayLength() > 0;
                        impacted |= state.GetProperty("events").EnumerateArray().Any(e => Kind(e) == (sea ? "sea-surge-blast" : "blast"));
                    }
                    Assert(Phase(Snapshot(match)) == RoundPhase.Over && warned == enoughTime && impacted == enoughTime,
                        $"{id}, {remaining}s left: expected warning and impact={enoughTime}, got {warned}/{impacted}.");
                }
            });
        }

        test("all meteor arenas shorten the fall and the gap as Hurry runs down", () =>
        {
            foreach (var (id, seconds) in new[]
            {
                (BlastStages.RockGarden, 90), (BlastStages.FieldOfGrass, 150), (BlastStages.SeaSick, 300)
            })
            {
                var opening = Sample(id, seconds, remaining: 59);
                var closing = Sample(id, seconds, remaining: 2);
                Assert(opening.Fall is >= 1.18f and <= 1.2f && opening.Gap is >= .85f and <= .96f,
                    $"{id}: unexpected opening meteor timing {opening}.");
                Assert(closing.Fall is >= .85f and <= .9f && closing.Gap is >= .24f and <= .34f,
                    $"{id}: expected faster descent and more frequent warnings near timeout, got {closing}.");
            }

            static (float Fall, float Gap) Sample(string id, int seconds, int remaining)
            {
                var match = new LocalMatch(Options(id, seconds) with { HumanPlayers = 4 });
                Step(match, 62);
                SetFightTime(match, seconds - remaining);
                string? firstId = null;
                float fall = 0;
                long firstTick = 0;
                for (int i = 0; i < 45; i++)
                {
                    match.Tick();
                    foreach (var warning in Snapshot(match).GetProperty("meteors").EnumerateArray())
                    {
                        string? warningId = warning.GetProperty("id").GetString();
                        float duration = warning.GetProperty("duration").GetSingle();
                        if (firstId == null)
                        {
                            firstId = warningId;
                            firstTick = match.TickNumber;
                            fall = duration;
                        }
                        else if (warningId != firstId)
                            return (fall, (match.TickNumber - firstTick) / (float)LocalMatch.TickRate);
                        else
                            Assert(duration == fall, id + " retimed a meteor after its first warning.");
                    }
                }
                throw new InvalidOperationException(id + " did not announce two meteors before the sample ended.");
            }
        });

        test("Lost at Sea preserves its countdown-based warning gaps", () =>
        {
            float early = WarningGap(fightTime: 9);
            float late = WarningGap(fightTime: 47);
            Assert(early is >= 8.9f and <= 9.12f && late is >= 7.4f and <= 7.6f,
                $"Expected retained early/late warning spacing, got {early:F2}s then {late:F2}s.");

            static float WarningGap(float fightTime)
            {
                var match = new LocalMatch(Options(BlastStages.LostAtSea, 60) with { HumanPlayers = 4 });
                Step(match, 62);
                SetFightTime(match, fightTime);
                var ticks = new SortedSet<long>();
                for (int i = 0; i < 330 && ticks.Count < 2; i++)
                {
                    match.Tick();
                    foreach (var e in Snapshot(match).GetProperty("events").EnumerateArray())
                        if (Kind(e) == "sea-surge-warning") ticks.Add(e.GetProperty("tick").GetInt64());
                }
                Assert(ticks.Count == 2, "The warning sample did not retain two distinct arrivals.");
                return (ticks.Max - ticks.Min) / (float)LocalMatch.TickRate;
            }
        });
    }

    private static void SetFightTime(LocalMatch match, float seconds) =>
        ((BlastSession)typeof(LocalMatch).GetField("_session", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(match)!).AiTestFightTime(seconds);

    private static MatchOptions Options(string id, int seconds) => new()
    {
        Stage = id, HumanPlayers = 2, BotPlayers = 0, Ghosts = false,
        RoundSeconds = seconds, Advanced = new AdvancedRules { BlockPercent = 0 }
    };

    private static JsonElement Snapshot(LocalMatch match) => match.StateMessage!.Value.GetProperty("d");
    private static RoundPhase Phase(JsonElement state) => (RoundPhase)state.GetProperty("phase").GetInt32();
    private static float Level(JsonElement state) => state.GetProperty("waterLevel").GetSingle();
    private static float Rate(JsonElement state) => state.GetProperty("waterRiseRate").GetSingle();

    private static JsonElement AtRemaining(LocalMatch match, int remaining, bool terminal = false)
    {
        for (int i = 0; i <= 155 * LocalMatch.TickRate; i++)
        {
            var state = Snapshot(match);
            if (Phase(state) == RoundPhase.Over ||
                (!terminal && Phase(state) != RoundPhase.Ready && state.GetProperty("timeLeft").GetSingle() <= remaining))
                return state;
            match.Tick();
        }
        throw new InvalidOperationException($"Countdown did not reach {remaining}s.");
    }
}
