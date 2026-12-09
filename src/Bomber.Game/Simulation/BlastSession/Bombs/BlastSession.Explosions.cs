// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
using Burbuja.Realtime.Abstractions;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

/// <summary>Fuses ending in spherical blasts, destructible cover and timed hazards.</summary>
public sealed partial class BlastSession
{
    // ─── explosions ───────────────────────────────────────────────────────────

    private void ExplodeBomb(ISessionContext context, BlastBomb bomb)
    {
        if (bomb.Exploded) return;
        bomb.Exploded = true;
        DecrementOwnerBombs(bomb.OwnerId);

        var r = bomb.BlastRadius;
        var y = BombY(bomb);
        PresentBomb("blast", bomb, bomb.OwnerId, bomb.EffectiveLevel);

        var hazard = new BlastHazard
        {
            Id = NextHazardId(),
            X = bomb.X, Z = bomb.Z, Tier = bomb.Tier, Y = y,
            Radius = r, IsRed = bomb.IsRed, IgnitionTick = _tickCount,
            OwnerId = bomb.OwnerId, OwnerTeam = bomb.OwnerTeam, CoverAtIgnition = _softBlocks.Copy(),
        };
        _hazards.Add(hazard);

        // Cover and chain reactions still resolve at ignition, before chain visibility can change.
        var chains = _bombs.Where(other => !other.Exploded && other.State != BombState.Carried &&
            InBlast(bomb.X, bomb.Z, y, r + .5f, other.X, other.Z, BombY(other), bomb.IsRed)).ToArray();
        DestroyBlocksInBlast(context, bomb.X, bomb.Z, r, bomb.IsRed, y);
        DamagePlayersInBlast(context, hazard);
        foreach (var other in chains) ExplodeBomb(context, other);
        // A carried fuse can end overhead; the carrier no longer holds anything to throw.
        foreach (var carrier in _players.Values)
            if (carrier.CarryingBombId == bomb.Id)
            { carrier.CarryingBombId = null; carrier.CarryFromPrimary = false; carrier.LatchedBombCarry = false; ClearThrowAim(carrier); }
    }

    private void DestroyBlocksInBlast(ISessionContext context, float bx, float bz, float r, bool red, float y)
    {
        var hits = new List<(int X, int Z)>();
        for (var x = Math.Max(0, (int)MathF.Ceiling(bx - r) - 1); x <= Math.Min(_stage.Width - 1, (int)MathF.Floor(bx + r)); x++)
            for (var z = Math.Max(0, (int)MathF.Ceiling(bz - r) - 1); z <= Math.Min(_stage.Height - 1, (int)MathF.Floor(bz + r)); z++)
                if (_softBlocks.IsAlive(x, z) && BlastGeometry.HitsCover(_stage, _softBlocks, bx, y, bz, r, x, z, red))
                    hits.Add((x, z));
        if(red && hits.Count>0 && _tutorialLesson?.Id=="red")_tutorialSignals.Add("red-cover");
        foreach (var (x, z) in hits)
        {
            _softBlocks.Set(x, z, false);
            ScheduleCoverRespawn(x, z);
            DropCoverItem(context, x, z);
        }
    }

    private bool InBlast(float bx, float bz, float by, float radius, float x, float z, float y, bool red) =>
        BlastGeometry.Contains(_stage, _softBlocks, bx, by, bz, radius, x, y, z, red);

    // ─── hazards ──────────────────────────────────────────────────────────────

    private void TickHazards(ISessionContext context, float dt)
    {
        for (var i = _hazards.Count - 1; i >= 0; i--)
        {
            var hazard = _hazards[i];
            // Ignition already tested the starting radius. The whole tick has not elapsed yet.
            if (hazard.IgnitionTick == _tickCount) continue;
            hazard.LifeTimer -= dt;
            // TickDelta is rounded to TimeSpan precision, so twelve 30 Hz ticks can leave a sub-microsecond remainder.
            if (hazard.LifeTimer <= .000001f)
            {
                _hazards.RemoveAt(i);
                continue;
            }
            DamagePlayersInBlast(context, hazard);
        }
    }

    private void DamagePlayersInBlast(ISessionContext context, BlastHazard hazard)
    {
        float radius = BlastGeometry.RadiusAtAge(hazard.Radius, hazard.Age);
        foreach (var player in _players.Values)
            if (BlastCanHit(hazard, radius, player)) HitPlayer(context, player, "explosion", hazard.OwnerId);
    }

    private bool BlastCanHit(BlastHazard hazard, float radius, BlastPlayer player) =>
        player.Alive && !player.Ghost && player.InvincibleTimer <= 0 && CanAffect(player, hazard.OwnerId, hazard.OwnerTeam) &&
        BlastGeometry.HitsPlayer(_stage, hazard.CoverAtIgnition,
            hazard.X, hazard.Y, hazard.Z, radius, player.X, player.Y, player.Z, hazard.IsRed);
}
