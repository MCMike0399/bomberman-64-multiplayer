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

        // Create hazard sphere.
        _hazards.Add(new BlastHazard
        {
            Id = NextHazardId(),
            X = bomb.X, Z = bomb.Z, Tier = bomb.Tier, Y = y,
            Radius = r, IsRed = bomb.IsRed,
            OwnerId = bomb.OwnerId, OwnerTeam = bomb.OwnerTeam, CoverAtIgnition = _softBlocks.Copy(),
        });

        // Resolve visibility before destroying cover: the same explosion cannot remove a shield and
        // retroactively hit a player behind it. Chain candidates obey hard terrain/cover too.
        var victims = _players.Values.Where(p => p.InvincibleTimer <= 0 && CanAffect(p, bomb.OwnerId, bomb.OwnerTeam) &&
            BlastGeometry.HitsPlayer(_stage, _softBlocks, bomb.X, y, bomb.Z, r, p.X, p.Y, p.Z, bomb.IsRed)).ToArray();
        var chains = _bombs.Where(other => !other.Exploded && other.State != BombState.Carried &&
            InBlast(bomb.X, bomb.Z, y, r + .5f, other.X, other.Z, BombY(other), bomb.IsRed)).ToArray();
        DestroyBlocksInBlast(context, bomb.X, bomb.Z, r, bomb.IsRed, y);
        foreach (var player in victims) HitPlayer(context, player, "explosion", bomb.OwnerId);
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
            hazard.LifeTimer -= dt;
            if (hazard.LifeTimer <= 0)
            {
                _hazards.RemoveAt(i);
                continue;
            }
            // The visible bloom remains hazardous, including to players who enter after ignition.
            // Keep the original cover instead of allowing destroyed shields to expose their occupants.
            foreach (var player in _players.Values)
                if (CanAffect(player, hazard.OwnerId, hazard.OwnerTeam) && BlastGeometry.HitsPlayer(_stage, hazard.CoverAtIgnition,
                    hazard.X, hazard.Y, hazard.Z, hazard.Radius, player.X, player.Y, player.Z, hazard.IsRed))
                    HitPlayer(context, player, "explosion", hazard.OwnerId);
        }
    }
}
