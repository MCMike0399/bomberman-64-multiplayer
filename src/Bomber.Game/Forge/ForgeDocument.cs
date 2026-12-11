using System.Collections.Immutable;

namespace Bomber.Game.Forge;

public sealed record ForgeDocument(int Version, Guid Id, ForgeMap Map, ForgeRules Rules)
{
    public static ForgeDocument Create(int width = 13, int height = 11) => Create(width, height, ForgeLayout.Empty);

    public static ForgeDocument Create(int width, int height, ForgeLayout layout)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 9);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(width, 21);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 9);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(height, 21);
        var cells = new ForgeCell[width * height];
        for (int z = 0; z < height; z++)
        for (int x = 0; x < width; x++)
        {
            int edgeX = Math.Min(x, width - 1 - x);
            int edgeZ = Math.Min(z, height - 1 - z);
            cells[z * width + x] = edgeX == 0 || edgeZ == 0 ? new(ForgeTerrain.Wall) : layout switch
            {
                ForgeLayout.Empty => new(),
                ForgeLayout.Crossroads => CrossroadsCell(edgeX, edgeZ),
                ForgeLayout.Courtyard => CourtyardCell(x, z, width, height, edgeX, edgeZ),
                _ => throw new ArgumentOutOfRangeException(nameof(layout))
            };
        }
        cells[width + 1] = new(Spawn: 1);
        cells[(height - 2) * width + width - 2] = new(Spawn: 2);
        if (layout != ForgeLayout.Empty)
        {
            cells[width + width - 2] = new(Spawn: 3);
            cells[(height - 2) * width + 1] = new(Spawn: 4);
        }
        string name = layout == ForgeLayout.Empty ? "New Arena" : layout.ToString();
        var map = new ForgeMap(name, width, height, ImmutableArray.CreateRange(cells));
        return new ForgeDocument(1, Guid.NewGuid(), map, new ForgeRules());
    }

    private static ForgeCell CrossroadsCell(int edgeX, int edgeZ)
    {
        if (edgeX % 3 == 2 && edgeZ % 3 == 2) return new(ForgeTerrain.Wall);
        if (edgeX % 3 == 0 && edgeZ % 3 == 0) return new(Prop: ForgeProp.Crate);
        return new();
    }

    private static ForgeCell CourtyardCell(int x, int z, int width, int height, int edgeX, int edgeZ)
    {
        if (edgeX >= 3 && edgeZ >= 3)
            return new(Tier: 1, Prop: x == width / 2 && z == height / 2 ? ForgeProp.Heart : ForgeProp.None);
        if (edgeX == 2 && z == height / 2) return new(ForgeTerrain.Ramp, RampX: x == 2 ? 1 : -1);
        if (edgeZ == 2 && x == width / 2) return new(ForgeTerrain.Ramp, RampZ: z == 2 ? 1 : -1);
        return new();
    }
}
