using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation.Rules;

/// <summary>Shared three-dimensional blast volume and sampled solid cover, used by damage and bot planning.</summary>
public static class BlastGeometry
{
    public const float PlayerRadius = .4f;
    public const float PlayerHeight = 1.2f;
    public const float HazardSeconds = .4f;
    private const float BloomRate = 24f;
    public const float ExpansionSeconds = 3 * MathF.PI / (4 * BloomRate);

    public static float BloomProgress(float age)
    {
        // Use only the outward part of the fireball's spring, through its first full-radius crossing.
        if (age <= 0) return 0;
        if (age >= ExpansionSeconds) return 1;
        float t = BloomRate * age;
        return 1 - MathF.Exp(-t) * (MathF.Cos(t) + MathF.Sin(t));
    }

    public static float RadiusAtAge(float radius, float age) => radius * (.35f + .65f * BloomProgress(age));

    /// <summary>Top Rules' raised deck sits above the reach of a ground blast, with clearance for bomb hops.</summary>
    public static float VerticalRadius(StageLayout stage, float horizontalRadius) =>
        stage.Id == BlastStages.TopRules && stage.At(stage.Width / 2, stage.Height - 2).Tier >= BlastStages.TopRulesUpperTier
            ? Math.Min(horizontalRadius, BlastStages.TopRulesUpperTier - .35f)
            : horizontalRadius;

    /// <summary>Test the nearest point on the player's upright collision cylinder.</summary>
    public static bool HitsPlayer(StageLayout stage, SoftBlockGrid soft, float bx, float by, float bz, float radius,
        float x, float y, float z, bool piercing = false)
    {
        float dx = x - bx, dz = z - bz;
        float distanceSquared = dx * dx + dz * dz;
        float reach = radius + PlayerRadius;
        if (distanceSquared > reach * reach) return false;
        float distance = MathF.Sqrt(distanceSquared);
        float fraction = distance > PlayerRadius ? 1 - PlayerRadius / distance : 0;
        float hitX = bx + dx * fraction, hitY = Math.Clamp(by, y, y + PlayerHeight), hitZ = bz + dz * fraction;
        // The body's edge can touch a shielding tile. Exclude only the tile occupied by its center.
        return WithinVolume(stage, bx, by, bz, radius, hitX, hitY, hitZ) &&
            !Occluded(stage, soft, bx, by + .35f, bz, hitX, hitY + .35f, hitZ, piercing,
                (int)MathF.Floor(x), (int)MathF.Floor(z));
    }

    internal static bool IncludesPlayerCenterline(StageLayout stage, SoftBlockGrid soft, float bx, float by, float bz, float radius,
        float x, float y, float z, bool piercing = false) =>
        Contains(stage, soft, bx, by, bz, radius, x, Math.Clamp(by, y, y + PlayerHeight), z, piercing);

    /// <summary>Planning clearance is measured from the centerline and includes the body.
    /// Track exact contacts as well, especially around cover and above or below the blast.</summary>
    internal static bool ThreatensPlayer(StageLayout stage, SoftBlockGrid soft, float bx, float by, float bz, float radius,
        float x, float y, float z, float clearance, bool piercing = false) =>
        IncludesPlayerCenterline(stage, soft, bx, by, bz, radius + clearance, x, y, z, piercing) ||
        HitsPlayer(stage, soft, bx, by, bz, radius, x, y, z, piercing);

    internal static bool HitsCover(StageLayout stage, SoftBlockGrid soft, float bx, float by, float bz, float radius,
        int cellX, int cellZ, bool piercing)
    {
        float floor = stage.SurfaceAt(cellX + .5f, cellZ + .5f);
        float x = Math.Clamp(bx, cellX, cellX + 1);
        float y = Math.Clamp(by, floor, floor + stage.SoftBlockHeight);
        float z = Math.Clamp(bz, cellZ, cellZ + 1);
        // Aim the visibility sample just inside the footprint. A ray grazing a
        // shared grid edge should approach the target from the side it occupies.
        const float inset = .001f;
        float rayX = Math.Clamp(x, cellX + inset, cellX + 1 - inset);
        float rayZ = Math.Clamp(z, cellZ + inset, cellZ + 1 - inset);
        return WithinVolume(stage, bx, by, bz, radius, x, y, z) &&
            !Occluded(stage, soft, bx, by + .35f, bz, rayX, y + .35f, rayZ, piercing, cellX, cellZ);
    }

    public static bool Contains(StageLayout stage, SoftBlockGrid soft, float bx, float by, float bz, float radius,
        float x, float y, float z, bool piercing = false) =>
        WithinVolume(stage, bx, by, bz, radius, x, y, z) &&
        !Occluded(stage, soft, bx, by + .35f, bz, x, y + .35f, z, piercing);

    private static bool WithinVolume(StageLayout stage, float bx, float by, float bz, float radius, float x, float y, float z)
    {
        var dx = x - bx; var dy = y - by; var dz = z - bz;
        float verticalRadius = VerticalRadius(stage, radius);
        if (verticalRadius < radius)
            dy *= radius / verticalRadius;
        return dx * dx + dy * dy + dz * dz <= radius * radius;
    }

    /// <summary>Red blasts pass soft cover; hard stone and terrain always block them.
    /// End cells are excluded so a cover block can itself be hit rather than shielding itself.</summary>
    public static bool Occluded(StageLayout stage, SoftBlockGrid soft, float ax, float ay, float az,
        float bx, float by, float bz, bool piercing = false) =>
        Occluded(stage, soft, ax, ay, az, bx, by, bz, piercing, (int)MathF.Floor(bx), (int)MathF.Floor(bz));

    private static bool Occluded(StageLayout stage, SoftBlockGrid soft, float ax, float ay, float az,
        float bx, float by, float bz, bool piercing, int targetX, int targetZ)
    {
        var dx = bx - ax; var dy = by - ay; var dz = bz - az;
        var length = MathF.Sqrt(dx * dx + dy * dy + dz * dz);
        var steps = Math.Max(2, (int)MathF.Ceiling(length / .10f));
        var acx = (int)MathF.Floor(ax); var acz = (int)MathF.Floor(az);
        for (var i = 1; i < steps; i++)
        {
            var t = (float)i / steps; var x = ax + dx * t; var z = az + dz * t; var y = ay + dy * t;
            var cx = (int)MathF.Floor(x); var cz = (int)MathF.Floor(z);
            var top = stage.At(cx, cz);
            if(stage.DecksBlockBlasts && top.Below is not null && y >= top.Tier - CellDef.DeckThickness && y <= top.Tier) return true;
            var cell = !stage.DecksBlockBlasts&&top.Below is not null&&y<top.Tier ? top.Below : stage.AtHeight(cx, cz,y);
            var surface = stage.SurfaceAt(x, z,!stage.DecksBlockBlasts&&top.Below is not null&&y<top.Tier?float.NegativeInfinity:y);
            if (!cell.IsElimination && surface > y + .02f) return true;
            if (cell.Kind == CellKind.Pillar && surface + (cell.ObstacleHeight ?? 1.75f) > y) return true;
            if ((cx == acx && cz == acz) || (cx == targetX && cz == targetZ)) continue;
            // Retain the original one-cell blast shielding minimum; taller authored cover extends it.
            if (!piercing && soft.IsAlive(cx, cz) && stage.SurfaceAt(x,z) <= y && stage.SurfaceAt(x,z) + Math.Max(1,stage.SoftBlockHeight) > y) return true;
        }
        return false;
    }
}
