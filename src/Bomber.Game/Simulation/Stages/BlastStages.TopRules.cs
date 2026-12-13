// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
namespace Bomber.Game.Simulation.Stages;

public static partial class BlastStages
{
    public const string TopRules = "top-rules";
    public const int TopRulesUpperTier = 3;

    // A two-story castle: three longitudinal bridges and one transverse bridge.
    // Bridge cells have a separate walkable floor below, rather than solid risers.
    // Dimensions/extra four spawns are Blast Circuit tuning; see docs/top-rules-research.md.
    private static StageLayout BuildTopRules(bool expanded = false)
    {
        int width = expanded ? 23 : 19, height = expanded ? 21 : 17;
        int middle = width/2, crossing = height/2, wing = expanded ? 6 : 5;
        int east = width-1-wing, front = height-3;
        var cells = Fill(width, height, CellDef.Floor0);
        var upper = new CellDef { Kind = CellKind.Floor, Tier = TopRulesUpperTier };
        var underpasses = new HashSet<(int X, int Z)>();
        for (var x = 0; x < width; x++)
            cells[x, 0] = cells[x, height - 1] = CellDef.Pillar;
        for (var z = 0; z < height; z++)
            cells[0, z] = cells[width - 1, z] = CellDef.Pillar;
        for (var z = 0; z < height; z++) for (var x = 0; x < width; x++)
            if (cells[x,z].Kind == CellKind.Pillar)
                cells[x,z] = new CellDef { Kind = CellKind.Pillar,
                    ObstacleHeight = z == 0 ? 5.4f : z == height - 1 ? TopRulesUpperTier : 5.1f - .4f * z / (height - 1) };
        // Upper perimeter joins all six bridge ends and the four stair heads.
        for (var x = 1; x < width - 1; x++)
            cells[x, 1] = cells[x, height - 2] = upper;
        for (var z = 1; z < height - 1; z++)
            cells[1, z] = cells[width - 2, z] = upper;
        for (var z = 2; z <= front; z++)
            foreach (var x in new[] { wing, middle, east })
            { cells[x, z] = upper; underpasses.Add((x, z)); }
        for (var x = 2; x <= width-3; x++)
        { cells[x, crossing] = upper; underpasses.Add((x, crossing)); }
        foreach (var x in new[] { 2, width-3 })
        {
            for (int step = 0; step < 4; step++)
            {
                const float rise = TopRulesUpperTier / 4f;
                cells[x, 2 + step] = CellDef.Ramp((3 - step) * rise, (4 - step) * rise, 0, -1);
                cells[x, front - 3 + step] = CellDef.Ramp(step * rise, (step + 1) * rise, 0, 1);
            }
        }
        foreach(var (x,z) in underpasses)cells[x,z]=new CellDef {Kind=CellKind.Floor,Tier=cells[x,z].Tier,Below=CellDef.Floor0};
        return new StageLayout
        {
            Id = TopRules, Name = "Top Rules", Width = width, Height = height, DecksBlockBlasts=false,
            Cells = cells,
            Spawns = [(wing,2),(east,2),(wing,front),(east,front),(middle,2),(middle,front),
                (1,crossing),(width-2,crossing)],
            SoftBlockDensity = 1, MaxSoftBlocks = expanded ? 76 : 48,
            CoverAreas = expanded ? [
                new("northwest-court", .25, 3, 10, 3, 9, 0, 0) { Centers = [(5,4),(9,6)] },
                new("northeast-court", .25, 12, 19, 3, 9, 0, 0) { Centers = [(17,4),(13,6)] },
                new("southwest-court", .25, 3, 10, 11, 17, 0, 0) { Centers = [(5,16),(9,14)] },
                new("southeast-court", .25, 12, 19, 11, 17, 0, 0) { Centers = [(17,16),(13,14)] }] : [
                new("northwest-court", .25, 3, 8, 3, 7, 0, 0) { Centers = [(6,4),(8,4)] },
                new("northeast-court", .25, 10, 15, 3, 7, 0, 0) { Centers = [(11,4),(14,4)] },
                new("southwest-court", .25, 3, 8, 9, 13, 0, 0) { Centers = [(6,12),(8,12)] },
                new("southeast-court", .25, 10, 15, 9, 13, 0, 0) { Centers = [(11,12),(14,12)] }],
            // Keep the entire upper network, stairs and lower through routes clear.
            ClearCells = Enumerable.Range(0, width).SelectMany(x => Enumerable.Range(0, height).Select(z => (X: x, Z: z)))
                .Where(c => cells[c.X, c.Z].Tier > 0 || cells[c.X, c.Z].Kind == CellKind.Ramp ||
                    (expanded ? c.X is 2 or 5 or 12 or 17 or 20 || c.Z is 6 or 10 or 14
                              : c.X is 2 or 4 or 10 or 16 || c.Z is 6 or 8 or 10)).ToHashSet(),
        };
    }
}
