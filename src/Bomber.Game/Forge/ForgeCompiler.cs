using System.Security.Cryptography;
using Bomber.Game.Simulation.Stages;
namespace Bomber.Game.Forge;
public static class ForgeCompiler
{
    public const string StagePrefix = "forge-";
    private static readonly (int X, int Z)[] Directions = [(1, 0), (-1, 0), (0, 1), (0, -1)];
    public static IReadOnlyList<string> Validate(ForgeDocument document)
    {
        var errors = new List<string>();
        try { ForgeCodec.CheckStructure(document); }
        catch (FormatException ex) { errors.Add(ex.Message); return errors; }
        var map = document.Map; var rules = document.Rules;
        if (string.IsNullOrWhiteSpace(map.Name) || string.IsNullOrWhiteSpace(rules.Name)) errors.Add("Map and rules names are required.");
        var spawns = new Dictionary<int, (int X, int Z)>();
        for (int z = 0; z < map.Height; z++) for (int x = 0; x < map.Width; x++)
        {
            var c = map.Cells[z * map.Width + x];
            if ((x == 0 || z == 0 || x == map.Width - 1 || z == map.Height - 1) && (c.Terrain != ForgeTerrain.Wall || c.Tier != 0)) errors.Add($"Perimeter at {x},{z} must be a tier 0 wall.");
            if (c.Terrain == ForgeTerrain.Ramp ? (Math.Abs(c.RampX) + Math.Abs(c.RampZ) != 1 || c.Tier == 2) : (c.RampX != 0 || c.RampZ != 0)) errors.Add($"Invalid ramp direction or tier at {x},{z}.");
            if ((c.Spawn != 0 || c.Prop != ForgeProp.None) && (c.Terrain != ForgeTerrain.Floor || (c.Spawn != 0 && c.Prop != ForgeProp.None))) errors.Add($"Placement at {x},{z} requires unoccupied flat floor.");
            if (c.Spawn != 0 && !spawns.TryAdd(c.Spawn, (x, z))) errors.Add($"Spawn {c.Spawn} is duplicated.");
        }
        if (spawns.Count < rules.Bots + 1 || Enumerable.Range(1, spawns.Count).Any(i => !spawns.ContainsKey(i))) errors.Add("Spawn seats must be consecutive from 1 and cover all players.");
        var stage = Build(document, "");
        for (int z = 1; z < map.Height - 1; z++) for (int x = 1; x < map.Width - 1; x++)
        {
            var c = map.Cells[z * map.Width + x];
            if (c.Terrain == ForgeTerrain.Ramp && Math.Abs(c.RampX) + Math.Abs(c.RampZ) == 1 && c.Tier < 2 && (!stage.CanCross(x, z, x - c.RampX, z - c.RampZ) || !stage.CanCross(x, z, x + c.RampX, z + c.RampZ))) errors.Add($"Ramp at {x},{z} needs connected low and high endpoints.");
        }
        foreach (var (seat, point) in spawns)
            if (!Directions.Any(d => stage.CanCross(point.X, point.Z, point.X + d.X, point.Z + d.Z) && map.Cells[(point.Z + d.Z) * map.Width + point.X + d.X].Prop != ForgeProp.Crate)) errors.Add($"Spawn {seat} needs an open exit.");
        if (spawns.Count > 0)
        {
            var seen = new HashSet<(int X, int Z)>(); var queue = new Queue<(int X, int Z)>();
            var start = spawns.First().Value; seen.Add(start); queue.Enqueue(start);
            while (queue.TryDequeue(out var p)) foreach (var d in Directions)
            {
                var next = (X: p.X + d.X, Z: p.Z + d.Z);
                if (stage.CanCross(p.X, p.Z, next.X, next.Z) && seen.Add(next)) queue.Enqueue(next);
            }
            if (spawns.Values.Any(p => !seen.Contains(p))) errors.Add("All spawns must be connected; crates may be destroyed.");
        }
        return errors;
    }
    public static StageLayout Compile(ForgeDocument document)
    {
        var errors = Validate(document);
        if (errors.Count != 0) throw new ArgumentException(string.Join(" ", errors), nameof(document));
        var hash = Convert.ToHexString(SHA256.HashData(ForgeCodec.Encode(document))).ToLowerInvariant();
        return Build(document, StagePrefix + hash);
    }
    private static StageLayout Build(ForgeDocument document, string id)
    {
        var map = document.Map; var cells = new CellDef[map.Width, map.Height];
        var blocks = new HashSet<(int X, int Z)>(); var items = new List<(int X, int Z, string Type)>(); var spawns = new SortedDictionary<int, (int X, int Z)>();
        for (int z = 0; z < map.Height; z++) for (int x = 0; x < map.Width; x++)
        {
            var c = map.Cells[z * map.Width + x];
            cells[x, z] = c.Terrain switch { ForgeTerrain.Wall => new CellDef { Kind = CellKind.Pillar, Tier = c.Tier }, ForgeTerrain.Pit => new CellDef { Kind = CellKind.Void, Tier = c.Tier }, ForgeTerrain.Water => new CellDef { Kind = CellKind.Water, Tier = c.Tier }, ForgeTerrain.Ramp => CellDef.Ramp(c.Tier, c.Tier + 1, c.RampX, c.RampZ), _ => new CellDef { Kind = CellKind.Floor, Tier = c.Tier } };
            if (c.Prop == ForgeProp.Crate) blocks.Add((x, z));
            else if (c.Prop != ForgeProp.None) items.Add((x, z, c.Prop.ToString().ToLowerInvariant()));
            if (c.Spawn != 0) spawns[c.Spawn] = (x, z);
        }
        return new StageLayout { Id = id, Name = map.Name, Width = map.Width, Height = map.Height, Cells = cells, Spawns = spawns.Values.ToArray(), FixedSoftBlocks = blocks, InitialItems = items, KeepInitialItemsUntilCollected = true, SoftBlockDensity = 0, OpeningCoverPerSpawn = 0 };
    }
}
