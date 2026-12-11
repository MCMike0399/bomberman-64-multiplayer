namespace Bomber.Game.Forge;

public enum ForgeSymmetry { Single, LeftRight, TopBottom }

public static class ForgeBrush
{
    public static (int X, int Z) ReflectedCell(ForgeMap map, int x, int z, ForgeSymmetry symmetry) =>
        symmetry switch
        {
            ForgeSymmetry.Single => (x, z),
            ForgeSymmetry.LeftRight => (map.Width - 1 - x, z),
            ForgeSymmetry.TopBottom => (x, map.Height - 1 - z),
            _ => throw new ArgumentOutOfRangeException(nameof(symmetry))
        };

    public static bool TryPaint(ForgeMap map, int x, int z, ForgeCell cell, ForgeSymmetry symmetry,
        bool overlayOnly, out ForgeMap updated)
    {
        updated = map;
        if (x <= 0 || z <= 0 || x >= map.Width - 1 || z >= map.Height - 1 || cell.Spawn != 0) return false;
        var (otherX, otherZ) = ReflectedCell(map, x, z, symmetry);
        int first = z * map.Width + x;
        int second = otherZ * map.Width + otherX;
        var source = map.Cells[first];
        var target = map.Cells[second];
        if (overlayOnly && cell.Prop != ForgeProp.None &&
            (source.Terrain != ForgeTerrain.Floor || target.Terrain != ForgeTerrain.Floor)) return false;

        var painted = overlayOnly ? source with { Prop = cell.Prop, Spawn = 0 } : cell;
        var cells = map.Cells.SetItem(first, painted);
        if (first != second)
        {
            var reflected = overlayOnly ? target with { Prop = cell.Prop, Spawn = 0 } : cell with
            {
                RampX = symmetry == ForgeSymmetry.LeftRight ? -cell.RampX : cell.RampX,
                RampZ = symmetry == ForgeSymmetry.TopBottom ? -cell.RampZ : cell.RampZ
            };
            cells = cells.SetItem(second, reflected);
        }
        updated = map with { Cells = cells };
        return true;
    }
}
