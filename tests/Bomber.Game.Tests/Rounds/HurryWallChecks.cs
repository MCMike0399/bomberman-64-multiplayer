using System.Text.Json;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

internal static class HurryWallChecks
{
    public static void Run(Action<string, Action> test)
    {
        test("wall stages distribute their closure across the full Hurry countdown", () =>
        {
            List<string> failures = [];
            foreach (var (stage, seconds, mode) in new[]
            {
                (BlastStages.TopRules, 120, "columns"),
                (BlastStages.GreedyTrap, 60, "columns"),
                (BlastStages.InTheGutter, 90, "columns"),
                (BlastStages.BlizzardBattle, 300, "avalanche")
            })
            {
                var match = Start(stage, seconds);
                if (seconds > 60)
                {
                    var normal = Until(match, 61);
                    Require(normal.GetProperty("phase").GetInt32() == (int)RoundPhase.Fight &&
                        normal.GetProperty("closedLeft").GetInt32() == 0, $"{stage}: a wall closed before Hurry.");
                }
                Sample(55, 0);
                Sample(46, 2);

                void Sample(int remaining, int expected)
                {
                    var state = Until(match, remaining);
                    int left = state.GetProperty("closedLeft").GetInt32(), right = state.GetProperty("closedRight").GetInt32();
                    if (state.GetProperty("phase").GetInt32() != (int)RoundPhase.Hurry ||
                        state.GetProperty("hurryMode").GetString() != mode || left != expected || right != expected)
                        failures.Add($"{stage}, {seconds}s round, {remaining}s left: expected {expected} closed per side while in Hurry, got {left}/{right} at {state.GetProperty("timeLeft").GetSingle()}s in {(RoundPhase)state.GetProperty("phase").GetInt32()}.");
                }
            }
            Require(failures.Count == 0, string.Join(Environment.NewLine, failures));
        });

        test("castle walls reach the last pair at timeout, not before, and reset next round", () =>
        {
            var match = Start(BlastStages.TopRules, 120);
            var nearEnd = Until(match, 1);
            Require(nearEnd.GetProperty("phase").GetInt32() == (int)RoundPhase.Hurry &&
                nearEnd.GetProperty("closedLeft").GetInt32() == 10 && nearEnd.GetProperty("closedRight").GetInt32() == 10,
                $"Castle must still have the last pair to close at 1s left. Got {nearEnd.GetProperty("closedLeft").GetInt32()}.");
            var ended = Until(match, 0, RoundPhase.Over);
            Require(ended.GetProperty("closedLeft").GetInt32() == 11 && ended.GetProperty("closedRight").GetInt32() == 11 &&
                ended.GetProperty("players").EnumerateArray().Count(p => p.GetProperty("alive").GetBoolean()) == 2,
                "Timeout must finish the sweep and leave the center lane intact.");
            for (int i = 0; i < 240 && State(match).GetProperty("round").GetInt32() == 1; i++) match.Tick();
            var next = State(match);
            Require(next.GetProperty("round").GetInt32() == 2 && next.GetProperty("closedLeft").GetInt32() == 0 &&
                next.GetProperty("closedRight").GetInt32() == 0, "A new round retained the previous closure.");
        });
    }

    private static LocalMatch Start(string stage, int seconds) => new(new MatchOptions
    {
        Stage = stage, RoundSeconds = seconds, HumanPlayers = 8, BotPlayers = 0, Ghosts = false,
        Advanced = new AdvancedRules { BlockPercent = 0 }
    });

    private static JsonElement State(LocalMatch match) => match.StateMessage!.Value.GetProperty("d");

    private static JsonElement Until(LocalMatch match, int remaining, RoundPhase? phase = null)
    {
        for (int i = 0; i <= 305 * LocalMatch.TickRate; i++)
        {
            var state = State(match);
            var current = (RoundPhase)state.GetProperty("phase").GetInt32();
            if (phase is null && current == RoundPhase.Over ||
                current != RoundPhase.Ready && (phase is null || current == phase) &&
                state.GetProperty("timeLeft").GetSingle() <= remaining) return state;
            if (state.GetProperty("round").GetInt32() != 1) break;
            match.Tick();
        }
        throw new InvalidOperationException($"Countdown did not reach {remaining}s in {phase?.ToString() ?? "play"}.");
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
