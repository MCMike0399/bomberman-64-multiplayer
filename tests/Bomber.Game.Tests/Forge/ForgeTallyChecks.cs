using System.Text.Json;
using Bomber.Game.Forge;
using Bomber.Game.Matches;
using static GameFixtures;

internal static class ForgeTallyChecks
{
    public static void Run(Action<string, Action> check)
    {
        check("Forge Tally credits a real rival bomb and ends the match at the target", () =>
        {
            var match = Duel(target: 1);
            ScoreWithBomb(match);
            Assert(!match.IsEnded, "The final score skipped the match announcement.");
            CheckResult(match, "won", "score_limit", expectedPoints: 1);
        });
        check("Forge Tally resolves a unique score leader at time after a protected respawn", () =>
        {
            var match = Duel(target: 3);
            ScoreWithBomb(match);
            Assert(!Player(match, 1).GetProperty("alive").GetBoolean() && !Player(match, 1).GetProperty("ghost").GetBoolean(),
                "Credited death did not leave the victim waiting to respawn.");
            Assert(Score(match, 1).GetProperty("respawnSeconds").GetSingle() > 1.8f, "Respawn countdown is too short.");
            Step(match, 30);
            Assert(!Player(match, 1).GetProperty("alive").GetBoolean(), "Respawned before the configured delay.");
            Step(match, 32);
            var returned = Player(match, 1);
            Assert(returned.GetProperty("alive").GetBoolean() && returned.GetProperty("x").GetSingle() == 4.5f
                && returned.GetProperty("z").GetSingle() == 4.5f, "Respawn did not restore the second authored spawn.");
            CheckResult(match, "won", "score_time", expectedPoints: 1);
        });
        check("Forge Tally self-elimination can't score and an even clock ends in a draw", () =>
        {
            var match = Duel(target: 3, closeRival: false);
            TapBomb(match);
            for (int i = 0; i < 150 && Player(match).GetProperty("alive").GetBoolean(); i++) match.Tick();
            Assert(!Player(match).GetProperty("alive").GetBoolean() && Points(match, 0) == 0 && Points(match, 1) == 0,
                "Self-elimination did not occur or awarded a point.");
            CheckResult(match, "draw", "score_draw", expectedPoints: 0);
        });
    }

    private static LocalMatch Duel(int target, bool closeRival = true)
    {
        var document = ForgeDocument.Create(9, 9);
        document = ForgeChecks.Set(document, 1, 1, new());
        document = ForgeChecks.Set(document, 3, 4, new(Spawn: 1));
        if (closeRival)
        {
            document = ForgeChecks.Set(document, 7, 7, new());
            document = ForgeChecks.Set(document, 4, 4, new(Spawn: 2));
        }
        var rules = document.Rules with
        { Mode = ForgeMode.Tally, ScoreTarget = target, RoundSeconds = 60, RespawnSeconds = 2, Ghosts = true, SuddenDeath = true };
        var match = LocalMatch.StartForge(document with { Rules = rules }, seed: 64, humans: 2, bots: 0);
        Fight(match);
        return match;
    }

    private static void ScoreWithBomb(LocalMatch match)
    {
        TapBomb(match);
        Walk(match, 3.5f, 1.5f);
        for (int i = 0; i < 150 && Points(match, 0) == 0; i++) match.Tick();
        Assert(Points(match, 0) == 1 && Points(match, 1) == 0, "The real blast did not credit its owner exactly once.");
        Assert(Events(match).Any(e => Kind(e) == "death" && e.GetProperty("playerId").GetString() == "local-1"
            && e.GetProperty("causedBy").GetString() == "local-0"), "The reported score did not come from the credited rival death.");
    }

    private static void TapBomb(LocalMatch match)
    {
        match.SetInput(0, new PlayerInput(0, 0, A: true)); Step(match, 2);
        match.SetInput(0, default); Step(match, 2);
        Assert(State(match).GetProperty("bombs").GetArrayLength() == 1, "Ordinary bomb input did not plant a bomb.");
    }

    private static JsonElement Score(LocalMatch match, int slot) => State(match).GetProperty("tally").GetProperty("scores")[slot];
    private static int Points(LocalMatch match, int slot) => Score(match, slot).GetProperty("points").GetInt32();

    private static void CheckResult(LocalMatch match, string outcome, string reason, int expectedPoints)
    {
        int ends = 0;
        match.StructuredMessage += m => { if (m.GetProperty("t").GetString() == "sys.ended") ends++; };
        for (int i = 0; !match.IsEnded && i < 2000; i++)
        {
            match.Tick();
            if (i % 30 == 0)
                Assert(State(match).GetProperty("hurryMode").GetString() == "none", "Tally inherited Survival Hurry.");
        }
        Assert(match.IsEnded && ends == 1 && match.Result?.Reason == outcome, "Tally did not finish once with the expected match outcome.");
        var details = JsonSerializer.SerializeToElement(match.Result!.Details);
        Assert(details.GetProperty("reason").GetString() == reason && details.GetProperty("scoreboard")[0].GetProperty("points").GetInt32() == expectedPoints,
            "The result lost the win rule or elimination score.");
        Step(match, 120);
        Assert(ends == 1 && State(match).GetProperty("round").GetInt32() == 1, "A finished Tally match restarted.");
    }
}
