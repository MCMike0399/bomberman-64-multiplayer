// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.

using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

/// <summary>Ghost latches that ride and steer a living victim.</summary>
public sealed partial class BlastSession
{
    private const float GhostSteering = .25f;
    private const float GhostLatchSeconds = 2.5f;
    private const float GripRadius = PlayerRadius * 2;
    private const float GripHeight = .45f;
    private const float RegripDistance = GripRadius + .15f;

    private static bool WithinGrip(BlastPlayer ghost, BlastPlayer host, float radius) =>
        Math.Abs(ghost.Y - host.Y) < GripHeight && Dist2(ghost.X, ghost.Z, host.X, host.Z) <= radius * radius;

    private bool CanTargetHost(BlastPlayer ghost, BlastPlayer host)
    {
        if ((ghost.IsBot && IsAlly(ghost, host)) || !CanAffect(host, ghost.Id, TeamOf(ghost)) || !host.Alive || host.Ghost || host.PendingRoundStart || host.Airborne ||
            host.CarriedById is not null || host.Id == ghost.ReleasedHostId) return false;
        foreach (var rider in _players.Values)
            if (rider.Alive && rider.Ghost && rider.LatchedToId == host.Id) return false;
        return true;
    }

    private void TryLatch(BlastPlayer ghost)
    {
        if (ghost.Airborne || ghost.StunTimer > 0) return;
        BlastPlayer? host = null;
        float closest = float.PositiveInfinity;
        foreach (var candidate in _players.Values)
        {
            if (!WithinGrip(ghost, candidate, GripRadius) || !CanTargetHost(ghost, candidate)) continue;
            float distance = Dist2(ghost.X, ghost.Z, candidate.X, candidate.Z);
            if (distance >= closest) continue;
            host = candidate;
            closest = distance;
        }
        if (host is null) return;

        ghost.LatchedToId = host.Id;
        ghost.LatchTimer = GhostLatchSeconds;
        ghost.LatchReverseCount = 0;
        ghost.LatchReverseCooldown = 0;
        ghost.LatchPrevDX = host.FacingX;
        ghost.LatchPrevDZ = host.FacingZ;
        Present("ghost-latch", ghost.Id, host.Id, host.X, host.Y, host.Z);
    }

    private void UpdateGhostContacts()
    {
        foreach (var ghost in _players.Values)
        {
            if (!ghost.Alive || !ghost.Ghost || ghost.PendingRoundStart) continue;
            if (ghost.ReleasedHostId is { } released &&
                (!_players.TryGetValue(released, out var previous) || !WithinGrip(ghost, previous, RegripDistance)))
                ghost.ReleasedHostId = null;
            if (_ghostsEnabled && ghost.LatchedToId is null) TryLatch(ghost);
            if (ghost.LatchedToId is { } id && _players.TryGetValue(id, out var host))
            {
                ghost.X = host.X;
                ghost.Z = host.Z;
                ghost.SurfaceY = host.Y;
                ghost.Tier = host.Tier;
            }
        }
    }

    private void TrackLatch(BlastPlayer ghost, BlastPlayer victim, float dt)
    {
        ghost.LatchTimer -= dt;

        // Track direction reversals for shake-off.
        ghost.LatchReverseCooldown -= dt;
        var vdx = victim.Input.X;
        var vdz = victim.Input.Z;
        if (vdx * vdx + vdz * vdz > 0.2f && ghost.LatchReverseCooldown <= 0)
        {
            if (vdx * ghost.LatchPrevDX + vdz * ghost.LatchPrevDZ < -0.5f)
            {
                ghost.LatchReverseCount++;
                ghost.LatchReverseCooldown = 0.15f;
            }
            ghost.LatchPrevDX = vdx;
            ghost.LatchPrevDZ = vdz;
        }

        if (ghost.LatchReverseCount >= 6) DetachGhost(ghost, "shaken-off");
        // Rounding over 75 ticks must not extend the grip to the following tick.
        else if (ghost.LatchTimer <= .00001f) DetachGhost(ghost);
    }

    private void DetachGhost(BlastPlayer ghost, string reason = "expired")
    {
        var victim=ghost.LatchedToId;
        ghost.ReleasedHostId = victim;
        ghost.LatchedToId = null;
        ghost.LatchTimer = 0;
        ghost.LatchReverseCount = 0;
        if (reason != "released") ghost.StunTimer = .5f;
        Present("ghost-detach",ghost.Id,victim,ghost.X,ghost.Y,ghost.Z,reason:reason);
    }

    private void DetachIfLatched(BlastPlayer p)
    {
        if (p.LatchedToId is not null) DetachGhost(p);
    }
}
