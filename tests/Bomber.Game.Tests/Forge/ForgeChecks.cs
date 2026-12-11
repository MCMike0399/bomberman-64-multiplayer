using System.Text.Json;
using System.Text.Json.Nodes;
using Bomber.Game.Forge;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using static GameFixtures;

internal static class ForgeChecks
{
    internal static ForgeDocument Set(ForgeDocument document, int x, int z, ForgeCell cell) =>
        document with { Map = document.Map with { Cells = document.Map.Cells.SetItem(z * document.Map.Width + x, cell) } };

    public static void Run(Action<string, Action> check)
    {
        check("Forge round-trips a versioned map and rules without changing its layout", () =>
        {
            var document = Set(ForgeDocument.Create(), 4, 4, new(ForgeTerrain.Ramp, RampX: 1));
            document = Set(document, 5, 4, new(Tier: 1));
            document = Set(document, 2, 1, new(Prop: ForgeProp.Fire));
            document = Set(document, 6, 4, new(Prop: ForgeProp.Crate));
            document = document with { Rules = document.Rules with { Name = "Quick tally", Mode = ForgeMode.Tally, ScoreTarget = 9 } };
            byte[] bytes = ForgeCodec.Encode(document);
            var reopened = ForgeCodec.Decode(bytes);
            var stage = ForgeCompiler.Compile(reopened);
            Assert(reopened.Id == document.Id && reopened.Rules == document.Rules && reopened.Map.Cells.SequenceEqual(document.Map.Cells), "Creation changed on reopen.");
            Assert(stage.Id == ForgeCompiler.Compile(document).Id && stage.Id.StartsWith(ForgeCompiler.StagePrefix, StringComparison.Ordinal), "Stage identity is not repeatable.");
            Assert(stage.CanCross(3, 4, 4, 4) && stage.CanCross(4, 4, 5, 4) && !stage.CanCross(4, 3, 4, 4), "Ramp endpoints do not match authority movement.");
            Assert(ForgeCompiler.Compile(Set(document, 6, 5, new(ForgeTerrain.Wall))).Id != stage.Id, "Editing terrain reused the prior arena identity.");
        });
        check("Forge can reopen an unfinished draft but cannot start it", () =>
        {
            var document = Set(ForgeDocument.Create(), 1, 1, new(ForgeTerrain.Wall));
            var reopened = ForgeCodec.Decode(ForgeCodec.Encode(document));
            Assert(ForgeCompiler.Validate(reopened).Any(message => message.Contains("Spawn", StringComparison.Ordinal)), "Missing spawn was accepted.");
            Reject<ArgumentException>(() => LocalMatch.StartForge(reopened));
            var sealedSpawn = Set(Set(ForgeDocument.Create(), 2, 1, new(ForgeTerrain.Wall)), 1, 2, new(Prop: ForgeProp.Crate));
            Assert(ForgeCompiler.Validate(sealedSpawn).Any(message => message.Contains("open exit", StringComparison.Ordinal)), "A blocked spawn was accepted.");
            var badRamp = Set(ForgeDocument.Create(), 4, 4, new(ForgeTerrain.Ramp, RampX: 1));
            Assert(ForgeCompiler.Validate(badRamp).Any(message => message.Contains("endpoints", StringComparison.Ordinal)), "An unconnected ramp was accepted.");
            var divided = ForgeDocument.Create();
            for (int z = 1; z < divided.Map.Height - 1; z++) divided = Set(divided, 4, z, new(ForgeTerrain.Wall));
            Assert(ForgeCompiler.Validate(divided).Any(message => message.Contains("connected", StringComparison.Ordinal)), "Disconnected spawns were accepted.");
        });
        check("Forge rejects malformed, unsupported and oversized files", () =>
        {
            var bytes = ForgeCodec.Encode(ForgeDocument.Create());
            JsonObject Edit() => JsonNode.Parse(bytes)!.AsObject();
            var later = Edit(); later["Version"] = 42;
            var missing = Edit(); missing.Remove("Rules");
            var unknown = Edit(); unknown["Unexpected"] = true;
            var dimensions = Edit(); dimensions["Map"]!["Width"] = int.MaxValue;
            var cells = Edit(); cells["Map"]!["Cells"]![0]!["Terrain"] = 999;
            foreach (var edit in new[] { later, missing, unknown, dimensions, cells })
                Reject<FormatException>(() => ForgeCodec.Decode(JsonSerializer.SerializeToUtf8Bytes(edit)));
            Reject<FormatException>(() => ForgeCodec.Decode(new byte[ForgeCodec.MaxBytes + 1]));
            Reject<FormatException>(() => ForgeCodec.Decode("{"u8));
        });
        check("Forge terrain, seats, authored cover and item use the normal local match", () =>
        {
            var document = Set(ForgeDocument.Create(), 2, 1, new(Prop: ForgeProp.Fire));
            document = Set(document, 6, 5, new(Prop: ForgeProp.Crate));
            document = Set(document, 4, 1, new(ForgeTerrain.Wall));
            var match = LocalMatch.StartForge(document);
            var stage = Data(match.StageJson!);
            Assert(stage.GetProperty("id").GetString()!.StartsWith(ForgeCompiler.StagePrefix, StringComparison.Ordinal), "Started a stock arena.");
            Assert(stage.GetProperty("cells")[document.Map.Width + 4].GetProperty("k").GetInt32() == (int)CellKind.Pillar, "Authored wall did not reach authority.");
            Assert(stage.GetProperty("spawns")[0][0].GetInt32() == 1 && stage.GetProperty("spawns")[1][0].GetInt32() == document.Map.Width - 2, "Spawn order changed.");
            var opening = State(match);
            Assert(!opening.TryGetProperty("tally", out _) && opening.GetProperty("players")[1].GetProperty("bot").GetBoolean(), "Survival did not start against a CPU.");
            var mask = Convert.FromBase64String(opening.GetProperty("softBlocks").GetString()!);
            int index = 5 * document.Map.Width + 6;
            Assert((mask[index >> 3] & (1 << (index & 7))) != 0 && mask.Sum(b => System.Numerics.BitOperations.PopCount((uint)b)) == 1, "Opening cover was not exact.");
            Fight(match);
            match.SetInput(0, new PlayerInput(1, 0)); Step(match, 45);
            var player = Player(match);
            Assert(player.GetProperty("fire").GetInt32() == 2 && player.GetProperty("lastPickup").GetString() == "fire", "Walking over the authored power-up did not change inventory.");
            Assert(player.GetProperty("x").GetSingle() is > 3 and < 4, "The authored wall did not stop ordinary movement.");
        });
        check("A painted power-up stays available until a bomber collects it", () =>
        {
            var document = Set(ForgeDocument.Create(), 2, 1, new(Prop: ForgeProp.Fire));
            var match = LocalMatch.StartForge(document, seed: 64, humans: 2, bots: 0);
            Fight(match);
            Step(match, 31 * LocalMatch.TickRate);
            Assert(State(match).GetProperty("items").EnumerateArray().Any(item => item.GetProperty("type").GetString() == "fire"),
                "The painted pickup disappeared before anyone reached it.");
            Walk(match, 2.5f, 1.5f);
            Assert(Player(match).GetProperty("fire").GetInt32() == 2, "The retained pickup did not grant its upgrade.");
            Assert(State(match).GetProperty("items").GetArrayLength() == 0, "The retained pickup was not consumed.");
        });
        check("Forge Tally pit death gives no points and returns the player at the authored spawn", () =>
        {
            var document = Set(ForgeDocument.Create(), 2, 1, new(ForgeTerrain.Pit));
            document = document with { Rules = document.Rules with { Mode = ForgeMode.Tally, RespawnSeconds = 2 } };
            var match = LocalMatch.StartForge(document);
            Fight(match);
            match.SetInput(0, new PlayerInput(1, 0));
            for (int i = 0; i < 90 && Player(match).GetProperty("alive").GetBoolean(); i++) match.Tick();
            match.SetInput(0, default);
            var down = Player(match);
            Assert(!down.GetProperty("alive").GetBoolean() && !down.GetProperty("ghost").GetBoolean(), "The pit did not eliminate without a ghost.");
            var tally = State(match).GetProperty("tally");
            Assert(tally.GetProperty("scores").EnumerateArray().All(row => row.GetProperty("points").GetInt32() == 0), "A pit awarded elimination credit.");
            Assert(tally.GetProperty("scores")[0].GetProperty("respawnSeconds").GetSingle() > 1.8f, "The respawn delay did not start.");
            Step(match, 30);
            Assert(!Player(match).GetProperty("alive").GetBoolean(), "Player respawned early.");
            Step(match, 32);
            Assert(Player(match).GetProperty("alive").GetBoolean() && Player(match).GetProperty("x").GetSingle() == 1.5f, "Player did not return to the authored spawn.");
            Assert(!match.IsEnded, "An elimination without score incorrectly ended Tally.");
        });
        check("Every starter layout has connected spawns at every supported canvas size", () =>
        {
            foreach (var layout in Enum.GetValues<ForgeLayout>())
            for (int height = 9; height <= 21; height++)
            for (int width = 9; width <= 21; width++)
            {
                var draft = ForgeDocument.Create(width, height, layout);
                if (layout != ForgeLayout.Empty) draft = draft with { Rules = draft.Rules with { Bots = 3 } };
                Assert(ForgeCompiler.Validate(draft).Count == 0, $"Unplayable {width}×{height} {layout}.");
            }
            var crossroads = ForgeDocument.Create(13, 11, ForgeLayout.Crossroads);
            var court = ForgeDocument.Create(13, 11, ForgeLayout.Courtyard);
            Assert(crossroads.Map.Cells.Any(c => c.Prop == ForgeProp.Crate), "Crossroads has no destructible cover.");
            Assert(court.Map.Cells.Count(c => c.Terrain == ForgeTerrain.Ramp) == 4 &&
                court.Map.Cells.Any(c => c is { Tier: 1, Prop: ForgeProp.Heart }), "Courtyard has no accessible prize platform.");
            Assert(ForgeCodec.Decode(ForgeCodec.Encode(court)) == court, "Reloading changed the creation.");
        });
        check("Mirror brushes reflect ramps and preserve each floor under painted items", () =>
        {
            var map = ForgeDocument.Create(12, 9).Map;
            Assert(!ForgeBrush.TryPaint(map, 1, 7, new(Prop: ForgeProp.Crate), ForgeSymmetry.LeftRight,
                true, out var protectedMap, out _) && protectedMap == map, "Mirroring onto seat 2 removed the spawn.");
            Assert(ForgeBrush.TryPaint(map, 2, 3, new(ForgeTerrain.Ramp, RampX: 1), ForgeSymmetry.LeftRight,
                false, out var ramps, out _) && ramps.Cells[3 * 12 + 9].RampX == -1, "Opposite ramp faces the wrong way.");
            Assert(!ForgeBrush.TryPaint(ramps, 2, 5, new(Prop: ForgeProp.Bomb), ForgeSymmetry.TopBottom,
                true, out var rejected, out _) && rejected == ramps, "Rejected mirrored pickup partially painted.");
            Assert(ForgeBrush.TryPaint(map, 2, 5, new(Tier: 2), ForgeSymmetry.Single, false, out var raised, out _)
                && ForgeBrush.TryPaint(raised, 2, 3, new(Prop: ForgeProp.Fire), ForgeSymmetry.TopBottom, true, out var props, out _)
                && props.Cells[3 * 12 + 2] is { Tier: 0, Prop: ForgeProp.Fire }
                && props.Cells[5 * 12 + 2] is { Tier: 2, Prop: ForgeProp.Fire }, "Mirrored pickup changed floor elevation.");
            Assert(ForgeBrush.TryPaint(map, 2, 4, new(ForgeTerrain.Ramp, RampZ: 1), ForgeSymmetry.TopBottom,
                false, out var middle, out _) && middle.Cells[4 * 12 + 2].RampZ == 1, "Centerline ramp lost its authored direction.");
        });
        ForgeTallyChecks.Run(check);
    }

    private static void Reject<T>(Action run) where T : Exception
    {
        try { run(); }
        catch (T) { return; }
        throw new InvalidOperationException("Expected " + typeof(T).Name);
    }
}
