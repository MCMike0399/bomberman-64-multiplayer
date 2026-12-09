using System.Collections.Immutable;
namespace Bomber.Game.Forge;
public sealed record ForgeDocument(int Version, Guid Id, ForgeMap Map, ForgeRules Rules)
{
    public static ForgeDocument Create(int width = 13, int height = 11)
    {
        if (width is < 9 or > 21 || height is < 9 or > 21) throw new ArgumentOutOfRangeException(nameof(width), "Dimensions must be between 9 and 21.");
        var cells = new ForgeCell[width * height];
        for (int z = 0; z < height; z++) for (int x = 0; x < width; x++)
            if (x == 0 || z == 0 || x == width - 1 || z == height - 1) cells[z * width + x] = new ForgeCell(ForgeTerrain.Wall);
        cells[width + 1] = new ForgeCell(Spawn: 1);
        cells[(height - 2) * width + width - 2] = new ForgeCell(Spawn: 2);
        return new ForgeDocument(1, Guid.NewGuid(), new ForgeMap("New Arena", width, height, ImmutableArray.CreateRange(cells)), new ForgeRules());
    }
}
