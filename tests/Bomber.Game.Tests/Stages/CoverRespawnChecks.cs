using System.Reflection;
using System.Text.Json;
using Bomber.Game.Matches;
using Bomber.Game.Simulation;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

internal static class CoverRespawnChecks
{
    private const int Width = 15, Height = 10, CoverX = 5, CoverZ = 3;

    public static void Run(Action<string, Action> test)
    {
        test("destroyed cover warns, returns on time, crushes through a heart and blocks movement", () =>
        {
            var match = Match(seconds: 5);
            long brokenAt = BreakBlock(match);
            int warningTick = 0;
            while (match.TickNumber < brokenAt + 112)
            {
                Step(match, 2);
                var warnings = State(match).GetProperty("coverWarnings");
                if (warnings.GetArrayLength() == 0) continue;
                var warning = warnings[0];
                Require(warning.GetProperty("x").GetInt32() == CoverX && warning.GetProperty("z").GetInt32() == CoverZ &&
                    warning.GetProperty("remaining").GetSingle() is > 0 and <= 3 && !Standing(match), "Warning is missing, misplaced or already solid.");
                if (warningTick == 0) warningTick = (int)match.TickNumber;
            }
            Require(warningTick - brokenAt is >= 58 and <= 62, "The final three seconds should be visible as a warning.");

            Walk(match, 1, 5.5f);
            Require(Player(match, 1).GetProperty("heart").GetBoolean(), "Crush fixture lost its heart.");
            TapBomb(match, 1);
            Require(Player(match, 1).GetProperty("activeBombs").GetInt32() == 1, "Placed bomb should occupy the returning cell.");
            while (!Standing(match) && match.TickNumber <= brokenAt + 152) Step(match, 2);
            Require(Standing(match) && match.TickNumber - brokenAt == 150, "Cover did not return after the configured cooldown.");
            Require(State(match).GetProperty("coverWarnings").GetArrayLength() == 0, "Warning survived restoration.");
            var victim = Player(match, 1);
            Require(!victim.GetProperty("alive").GetBoolean() && victim.GetProperty("heart").GetBoolean(),
                "Cover should eliminate its occupant through a heart.");
            Require(victim.GetProperty("activeBombs").GetInt32() == 0 && State(match).GetProperty("bombs").GetArrayLength() == 0,
                "Cover should clear the embedded bomb and release its capacity.");
            Require(State(match).GetProperty("events").EnumerateArray().Count(e =>
                e.GetProperty("kind").GetString() == "death" && e.GetProperty("reason").GetString() == "block-respawn") == 1,
                "Restoration should publish exactly one crush death.");
            match.SetInput(0, new PlayerInput(1, 0));
            Step(match, 28);
            match.SetInput(0, default);
            Require(Player(match, 0).GetProperty("x").GetSingle() < CoverX, "Restored cover should block movement.");
            Require(Player(match, 2).GetProperty("alive").GetBoolean(), "Crush hit a distant player.");
        });

        test("block respawn Off and practice leave destroyed cover absent", () =>
        {
            foreach (var match in new[] { Match(seconds: 0), Match(seconds: 5, practice: true) })
            {
                BreakBlock(match);
                Step(match, 180);
                Require(!Standing(match) && State(match).GetProperty("coverWarnings").GetArrayLength() == 0,
                    "Destroyed cover returned while respawning was disabled.");
            }
        });

        test("a held player above returning cover survives regardless of seat order", () =>
        {
            foreach (int carrierSeat in new[] { 1, 2 })
            {
                var match = Match(seconds: 5);
                long brokenAt = BreakBlock(match);
                Step(match, (int)(brokenAt + 144 - match.TickNumber));
                int heldSeat = 3 - carrierSeat;
                var carrier = RuntimePlayer(match, carrierSeat);
                var held = RuntimePlayer(match, heldSeat);
                carrier.X = CoverX + .5f;
                carrier.Z = CoverZ + .5f;
                carrier.CarryingPlayerId = held.Id;
                held.CarriedById = carrier.Id;
                held.HoldRemaining = 2;
                match.SetInput(carrierSeat, new PlayerInput(0, 0, B: true));
                Step(match, 2);
                Require(Player(match, heldSeat).GetProperty("y").GetSingle() > 1, "Fixture failed to lift the held player over cover.");
                Step(match, 4);
                var survivor = Player(match, heldSeat);
                Require(Standing(match) && !Player(match, carrierSeat).GetProperty("alive").GetBoolean() &&
                    survivor.GetProperty("alive").GetBoolean() && survivor.GetProperty("carriedBy").ValueKind == JsonValueKind.Null &&
                    Math.Abs(survivor.GetProperty("y").GetSingle() - .61f) < .001f,
                    $"The held player in seat {heldSeat} should survive and be released onto the top of the block.");
            }
        });

        test("a bomb igniting on the restoration tick releases capacity once", () =>
        {
            var match = Match(seconds: 5);
            long brokenAt = BreakBlock(match);
            Step(match, (int)(brokenAt + 148 - match.TickNumber));
            var owner = RuntimePlayer(match, 1);
            owner.ActiveBombs = 2;
            var bombs = SessionField<List<BlastBomb>>(match, "_bombs");
            bombs.Add(new BlastBomb { Id = "waiting", OwnerId = owner.Id, X = 11.5f, Z = 3.5f, CellX = 11, CellZ = 3, Mode = "remote" });
            bombs.Add(new BlastBomb { Id = "due", OwnerId = owner.Id, X = CoverX + .5f, Z = CoverZ + .5f, CellX = CoverX, CellZ = CoverZ, FuseTimer = .05f });

            Step(match, 2);
            var snapshot = State(match);
            Require(Standing(match) && snapshot.GetProperty("hazards").GetArrayLength() == 1,
                "An already ignited blast should leave the returning block solid.");
            Require(snapshot.GetProperty("bombs").EnumerateArray().Single().GetProperty("id").GetString() == "waiting" &&
                Player(match, 1).GetProperty("activeBombs").GetInt32() == 1,
                "The original explosion and cover restoration both released an occupied bomb slot.");
        });

        test("ghost comeback moves a crushed player out of the restored block", () =>
        {
            var match = Match(seconds: 5, ghosts: true);
            long brokenAt = BreakBlock(match);
            Walk(match, 1, 5.5f);
            Step(match, (int)(brokenAt + 150 - match.TickNumber));
            var ghost = Player(match, 1);
            Require(Standing(match) && ghost.GetProperty("alive").GetBoolean() && ghost.GetProperty("ghost").GetBoolean(),
                "Crush should use ordinary ghost comeback when enabled.");
            Require((int)ghost.GetProperty("x").GetSingle() != CoverX || (int)ghost.GetProperty("z").GetSingle() != CoverZ,
                "The ghost was left inside solid cover.");
        });

        test("already active ghosts can stay inside returning cover and walk out", () =>
        {
            var match = Match(seconds: 5, ghosts: true);
            long brokenAt = BreakBlock(match);
            TapBomb(match, 0);
            Step(match, 90);
            Require(Player(match, 0).GetProperty("ghost").GetBoolean() && !Standing(match),
                "The opener must become a ghost before the block returns.");
            Walk(match, 0, 5.5f);
            var before = Player(match, 0);
            Step(match, (int)(brokenAt + 150 - match.TickNumber));
            var after = Player(match, 0);
            Require(Standing(match) && after.GetProperty("alive").GetBoolean() && after.GetProperty("ghost").GetBoolean() &&
                after.GetProperty("x").GetSingle() == before.GetProperty("x").GetSingle() &&
                after.GetProperty("y").GetSingle() == before.GetProperty("y").GetSingle(),
                "Returning cover should not relocate a ghost already inside its footprint.");
            Walk(match, 0, 6.5f);
            Require(Standing(match), "Walking out of the restored block destroyed it.");
        });

        test("Hurry cancels a warning when the wall closes its cell", () =>
        {
            var match = Match(seconds: 55, hurry: true);
            long brokenAt = BreakBlock(match);
            for (int seat = 0; seat < 3; seat++)
            {
                var player = RuntimePlayer(match, seat);
                player.X = 7.5f;
                player.Z = 3.5f + seat;
            }
            bool warned = false;
            while (match.TickNumber < brokenAt + 1660)
            {
                Step(match, 2);
                warned |= State(match).GetProperty("coverWarnings").GetArrayLength() > 0;
            }
            Require(warned && State(match).GetProperty("closedLeft").GetInt32() > CoverX &&
                State(match).GetProperty("coverWarnings").GetArrayLength() == 0 && !Standing(match),
                "Cover behind the closing wall should cancel its existing warning and stay absent.");
        });

        test("rising water cancels a cover warning before the block returns", () =>
        {
            var match = Match(seconds: 15, risingWater: true);
            long brokenAt = BreakBlock(match);
            bool warnedAboveWater = false;
            while (match.TickNumber < brokenAt + 460)
            {
                Step(match, 2);
                var state = State(match);
                warnedAboveWater |= state.GetProperty("waterLevel").GetSingle() < 0 &&
                    state.GetProperty("coverWarnings").GetArrayLength() == 1;
            }
            var flooded = State(match);
            Require(warnedAboveWater && flooded.GetProperty("waterLevel").GetSingle() >= 0 &&
                flooded.GetProperty("phase").GetInt32() == (int)RoundPhase.Hurry &&
                flooded.GetProperty("coverWarnings").GetArrayLength() == 0 && !Standing(match),
                "Rising water should retire the pending return while the match continues on high ground.");
        });
    }

    private static BlastPlayer RuntimePlayer(LocalMatch match, int seat) =>
        SessionField<Dictionary<string, BlastPlayer>>(match, "_players").Values.Single(player => player.Slot == seat);

    private static T SessionField<T>(LocalMatch match, string name)
    {
        const BindingFlags privateField = BindingFlags.Instance | BindingFlags.NonPublic;
        var session = typeof(LocalMatch).GetField("_session", privateField)!.GetValue(match);
        return (T)typeof(BlastSession).GetField(name, privateField)!.GetValue(session)!;
    }

    private static LocalMatch Match(int seconds, bool practice = false, bool ghosts = false, bool hurry = false, bool risingWater = false)
    {
        var cells = new CellDef[Width, Height];
        for (int x = 0; x < Width; x++)
            for (int z = 0; z < Height; z++)
                cells[x, z] = CellDef.Floor0;
        if (risingWater) cells[8, 3] = cells[12, 7] = CellDef.Floor2;
        return new LocalMatch(new MatchOptions
        {
            HumanPlayers = 3, BotPlayers = 0, Ghosts = ghosts, SuddenDeath = hurry || risingWater,
            Practice = practice, RoundSeconds = risingWater ? 67 : hurry ? 65 : 120,
            Advanced = new AdvancedRules { BlockRespawnSeconds = seconds, DropPercent = 0 }
        }, new StageLayout
        {
            Id = "respawn-fixture", Width = Width, Height = Height, Cells = cells, RisingWater = risingWater,
            Spawns = [(3, 3), (8, 3), (12, 7)], InitialItems = [(8, 3, "heart")],
            FixedSoftBlocks = new HashSet<(int, int)> { (CoverX, CoverZ) }
        });
    }

    private static long BreakBlock(LocalMatch match)
    {
        Step(match, 64);
        Require(Standing(match), "Fixture starts without destructible cover.");
        Walk(match, 0, 4.5f);
        TapBomb(match, 0);
        Require(Player(match, 0).GetProperty("activeBombs").GetInt32() == 1, "Fixture failed to plant its opening bomb.");
        Walk(match, 0, 2.5f);
        for (int i = 0; i < 45 && Standing(match); i++) Step(match, 2);
        Require(!Standing(match) && Player(match, 0).GetProperty("alive").GetBoolean(),
            "Ordinary bomb failed to break cover or killed the opener.");
        return match.TickNumber;
    }

    private static void TapBomb(LocalMatch match, int seat)
    {
        match.SetInput(seat, new PlayerInput(0, 0, A: true));
        Step(match, 2);
        match.SetInput(seat, default);
        Step(match, 2);
    }

    private static void Walk(LocalMatch match, int seat, float x)
    {
        for (int i = 0; i < 30; i++)
        {
            float difference = x - Player(match, seat).GetProperty("x").GetSingle();
            if (Math.Abs(difference) < .2f) { match.SetInput(seat, default); return; }
            match.SetInput(seat, new PlayerInput(Math.Sign(difference), 0));
            Step(match, 2);
        }
        throw new Exception($"Seat {seat} could not reach X={x}.");
    }

    private static void Step(LocalMatch match, int ticks)
    {
        for (int i = 0; i < ticks; i++) match.Tick();
    }

    private static JsonElement State(LocalMatch match) => match.StateMessage!.Value.GetProperty("d");
    private static JsonElement Player(LocalMatch match, int seat) => State(match).GetProperty("players")[seat];
    private static bool Standing(LocalMatch match)
    {
        byte[] bits = Convert.FromBase64String(State(match).GetProperty("softBlocks").GetString()!);
        int index = CoverZ * Width + CoverX;
        return (bits[index / 8] & (1 << (index % 8))) != 0;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
