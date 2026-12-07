// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
namespace Bomber.Game.Simulation.Stages;

public static partial class BlastStages
{
    public const string UpAndDown = "up-and-down";

    // A suspended ring and crown, two middle piers, and the low reward
    // deck. North/south pairs of purple flights connect each adjacent elevation.
    // Below preserves the real routes underneath the ring and south bridge.
    private static StageLayout BuildUpAndDown()
    {
        const int width = 24, height = 26;
        const int rearRail = 5, frontRail = 21;
        const int crownWest = 10, crownEast = 13, crownNorth = 11, crownSouth = crownNorth + 3;
        const int southLinkWest = crownEast - 1, rearFlightStart = crownNorth - 2;
        var cells = Fill(width, height, CellDef.Water);
        void Floor(int x0, int x1, int z0, int z1, int tier)
        {
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
                cells[x, z] = new CellDef { Kind = CellKind.Floor, Tier = tier };
        }
        void Bridge(int x, int z) => cells[x, z] = new CellDef
        {
            Kind = CellKind.Floor, Tier = 4, Below = cells[x, z]
        };
        // The piers meet the inward edges of the end rails as well as the side rails.
        Floor(3, 6, rearRail, 23, 2);
        Floor(17, 20, rearRail, 23, 2);
        Floor(crownWest, crownEast, rearFlightStart, 23, 0);
        for (int z = crownNorth; z <= crownSouth; z++)
            for (int x = crownWest; x <= crownEast; x++)
                Bridge(x, z);
        // Two flat pier rows separate the entrances. The flights cross in view,
        // but the rear pair lands on the low deck that passes beneath the crown.
        FlightPair(rearFlightStart, upper: false);
        FlightPair(crownSouth - 1, upper: true);
        FlightPair(frontRail - 1, upper: false);
        void FlightPair(int start, bool upper)
        {
            for (int z = start; z <= start + 1; z++) for (int step = 0; step < 3; step++)
            {
                float from = (upper ? 2 : 0) + step * 2f / 3;
                float to = (upper ? 2 : 0) + (step + 1) * 2f / 3;
                cells[upper ? 7 + step : 9 - step, z] = CellDef.Ramp(from, to, upper ? 1 : -1, 0);
                cells[upper ? 16 - step : 14 + step, z] = CellDef.Ramp(from, to, upper ? -1 : 1, 0);
            }
        }
        // Widen outward so the inward drop lines and original spawn lanes stay put.
        for (int x = 1; x <= 22; x++)
            for (int z = rearRail - 1; z <= frontRail + 1; z++)
                if (x is 1 or 2 or 21 or 22 || z <= rearRail || z >= frontRail)
                    Bridge(x, z);

        for (int z = rearRail + 1; z < crownNorth; z++)
        {
            Bridge(crownWest, z);
            Bridge(crownWest + 1, z);
        }
        // The two lanes meet the east half of the crown without overhanging it.
        for (int z = crownSouth + 1; z < frontRail; z++)
            for (int x = southLinkWest; x <= crownEast; x++)
                Bridge(x, z);
        // Random caches can occupy any safe lower/middle floor outside these
        // through-routes, rather than filling a fixed list of paired shelves.
        // The mid-pier cross routes let an inward drop reach the center lanes
        // without getting boxed into a pocket between rows of cover. The low-deck
        // aisle runs beneath the link and stays clear beyond the end rail.
        var clear = new HashSet<(int X, int Z)>();
        for (int x = 0; x < width; x++) for (int z = 0; z < height; z++)
            if (cells[x,z].Tier>=4 || cells[x,z].Below is not null ||
                x is 5 or 18 || x == southLinkWest || z is 7 or 14 or 21 or 22 ||
                ((z == 8 || z >= rearFlightStart && z <= crownSouth) && x is 6 or 10 or 11 or 12 or 13 or 17) ||
                (z == 20 && x is 6 or 10 or 13 or 17) || (z == 15 && x is 6 or 17) ||
                (z == 11 && x is >= 3 and <= 5 or >= 18 and <= 20))
                clear.Add((x,z));
        return new StageLayout
        {
            Id = UpAndDown, Name = "Up & Down", Width = width, Height = height,
            Cells = cells, RisingWater = true,
            Spawns = [(2,rearRail),(21,frontRail),(21,rearRail),(2,frontRail),
                (7,rearRail),(16,rearRail),(7,frontRail),(16,frontRail)],
            // Three equal caches reward the descent without obstructing a return.
            OpeningCoverPerSpawn = 0, SoftBlockDensity = 1, MaxSoftBlocks = 36,
            CoverAreas = [
                new("lower-deck", 1d/3, 10, 13, crownSouth + 1, 23, 0, 0),
                new("west-pier", 1d/3, 3, 6, 7, 23, 2, 2),
                new("east-pier", 1d/3, 17, 20, 7, 23, 2, 2)],
            ClearCells = clear,
        };
    }
}
