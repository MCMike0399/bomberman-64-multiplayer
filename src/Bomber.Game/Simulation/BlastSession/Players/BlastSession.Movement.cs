// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.

using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

/// <summary>Continuous player movement, tier support and solid collision.</summary>
public sealed partial class BlastSession
{
    // ─── movement ─────────────────────────────────────────────────────────────

    public const float OrdinaryPlayerSpeed = 4.5f;  // cells/sec
    private const float PlayerSpeed = OrdinaryPlayerSpeed;
    private const float PlayerRadius = BlastGeometry.PlayerRadius;
    private const float MaxCornerCorrection = .08f;
    // Ledge falls have a short, weighty descent and limited correction. These
    // are project tuning; original Bomberman 64 constants are undocumented.
    private const float LedgeFallGravity = 24f;
    private const float LedgeAirSpeedScale = .45f;
    private const float LedgeAirAcceleration = 8f;

    /// <summary>How high above its tier a player stands: a bomb coming down below this lands on their head.</summary>
    private const float HeadHeight = BlastGeometry.PlayerHeight;

    private void MovePlayer(BlastPlayer p, InputState input, float dt, bool allowContactKick=true)
    {
        var startX = p.X;
        var startZ = p.Z;
        var speed=PlayerSpeed*p.StatusSpeed*KickMovementScale(p);
        if(_stage.Id==BlastStages.LostAtSea)MoveGroundPlayer(p,input,speed,dt);
        else ApplyMoveDelta(p, input.X * speed * dt, input.Z * speed * dt, dt, allowCornerGlance: !p.Ghost && !p.Airborne);

        TurnToward(p, input, dt);

        // Check kick: walk into a resting bomb.
        if(!p.Ghost&&allowContactKick)CheckKick(p, input, startX, startZ, dt);
    }

    private void MovePlayerCarrying(BlastPlayer p, InputState input, float dt)
    {
        if(_stage.Id==BlastStages.LostAtSea)MoveGroundPlayer(p,input,PlayerSpeed*p.StatusSpeed,dt);
        else ApplyMoveDelta(p, input.X * PlayerSpeed * p.StatusSpeed * dt, input.Z * PlayerSpeed * p.StatusSpeed * dt, dt, allowCornerGlance: !p.Airborne);
        if (!p.AimSet) TurnToward(p, input, dt);
    }

    // Keys and D-pads rarely release both halves of a diagonal on the same tick.
    // When exactly one axis of a held diagonal drops, keep the diagonal heading for
    // about three ticks: a full release (or throw) inside that window still faces
    // the diagonal, while a held cardinal turns promptly. Movement is unaffected.
    private const float DiagonalReleaseGrace = .09f;

    private static void TurnToward(BlastPlayer p, InputState input, float dt)
    {
        if (input.X * input.X + input.Z * input.Z <= 0.01f) { p.FacingReleaseHold = 0; return; }
        var len = input.Length;
        float x = input.X / len, z = input.Z / len;
        var diagonal = MathF.Abs(p.FacingX) > .3f && MathF.Abs(p.FacingZ) > .3f;
        var axisReleased = diagonal && !p.IsBot &&
            (x == 0 && MathF.Sign(z) == MathF.Sign(p.FacingZ) || z == 0 && MathF.Sign(x) == MathF.Sign(p.FacingX));
        if (axisReleased && p.FacingReleaseHold < DiagonalReleaseGrace) { p.FacingReleaseHold += dt; return; }
        p.FacingReleaseHold = 0;
        p.FacingX = x; p.FacingZ = z;
    }

    private void ApplyMoveDelta(BlastPlayer p, float dx, float dz, float dt, bool allowCornerGlance = false)
    {
        float startX=p.X,startZ=p.Z;
        var originX=(int)MathF.Floor(p.X);var originZ=(int)MathF.Floor(p.Z);
        var previousY=p.Y;
        if (!allowCornerGlance || !TryGlancePastCorner(p, dx, dz))
        {
            // Resolve ordinary movement by axis so diagonal input slides along walls.
            if (dx != 0 && !CollidesWithSolid(p.X + dx, p.Z, p))
                p.X += dx;
            if (dz != 0 && !CollidesWithSolid(p.X, p.Z + dz, p))
                p.Z += dz;
        }

        // Clamp to prevent overshooting entirely past thin walls (rarely matters at 30 Hz).
        p.X = Math.Clamp(p.X, -0.5f, _stage.Width + 0.5f);
        p.Z = Math.Clamp(p.Z, -0.5f, _stage.Height + 0.5f);

        var cell = _stage.AtHeight((int)MathF.Floor(p.X), (int)MathF.Floor(p.Z),previousY);
        var ground=PlayerLandingHeight(p.X,p.Z,previousY);
        if(ground<previousY-.05f&&
            (!CellsConnected(originX,originZ,(int)MathF.Floor(p.X),(int)MathF.Floor(p.Z),previousY,p.Ghost)||
                previousY>_stage.SurfaceAt(startX,startZ,previousY)+.05f))
        {
            p.Airborne=true;p.Falling=true;p.AirVY=0;
            p.AirVX=(p.X-startX)/Math.Max(dt,.0001f)*LedgeAirSpeedScale;
            p.AirVZ=(p.Z-startZ)/Math.Max(dt,.0001f)*LedgeAirSpeedScale;
            Present("player-fall",p.Id,p.Id,p.X,p.Y,p.Z);
            return;
        }
        p.SurfaceY=ground;p.Tier=(int)MathF.Round(ground);

        // Elimination: out-of-bounds or void/water cell.
        if (cell.IsElimination || p.X < 0 || p.X >= _stage.Width || p.Z < 0 || p.Z >= _stage.Height)
            Eliminate(null, p, cell.Kind == CellKind.Water ? "water" : "fall");
    }

    private bool TryGlancePastCorner(BlastPlayer p, float dx, float dz)
    {
        bool alongX = Math.Abs(dx) > Math.Abs(dz);
        float forward = alongX ? dx : dz;
        float cross = alongX ? dz : dx;
        // Treat a small cross-axis stick component like a cardinal approach.
        if (forward == 0 || Math.Abs(cross) > Math.Abs(forward) * .1f)
            return false;

        float probeX = p.X + (alongX ? forward : 0);
        float probeZ = p.Z + (alongX ? 0 : forward);
        CollidesWithSolid(probeX, probeZ, p, identifySingleTerrainBlocker: true, out var blocker);
        if (blocker is not { } cell)
            return false;

        // Only a shallow scrape has a free side within the correction budget.
        float side = alongX ? p.Z : p.X;
        int cellSide = alongX ? cell.Z : cell.X;
        float gap = side - Math.Clamp(side, cellSide, cellSide + 1f);
        float clearance = PlayerRadius - Math.Abs(gap);
        if (clearance <= 0 || clearance > MaxCornerCorrection)
            return false;

        float lateral = MathF.CopySign(Math.Min(clearance, Math.Abs(forward) * .5f), gap);
        float x = p.X + (alongX ? 0 : lateral);
        float z = p.Z + (alongX ? lateral : 0);
        bool Clear(float x, float z)
        {
            int cx = (int)MathF.Floor(x), cz = (int)MathF.Floor(z);
            return cx >= _closedLeft && cx < _stage.Width - _closedRight &&
                _stage.AtHeight(cx, cz, p.Y).IsPassable && !CollidesWithSolid(x, z, p) &&
                Math.Abs(PlayerLandingHeight(x, z, p.Y) - p.Y) <= .05f;
        }
        if (!Clear(x, z))
            return false;

        // A light analog step may need several ticks to clear the corner.
        // Spend the remaining movement budget and commit only with progress.
        float reach = MathF.Sqrt(forward * forward - lateral * lateral);
        float sign = MathF.Sign(forward);
        bool CanAdvance(float distance) =>
            Clear(x + (alongX ? distance * sign : 0), z + (alongX ? 0 : distance * sign));
        if (!CanAdvance(reach))
        {
            float low = 0, high = reach;
            for (int i = 0; i < 8; i++)
            {
                float mid = (low + high) * .5f;
                if (CanAdvance(mid)) low = mid;
                else high = mid;
            }
            reach = low;
        }

        if (reach <= .00001f)
            return false;
        p.X = x + (alongX ? reach * sign : 0);
        p.Z = z + (alongX ? 0 : reach * sign);
        return true;
    }

    private static void SteerFallingPlayer(BlastPlayer p,InputState input,float dt)
    {
        float speed=PlayerSpeed*p.StatusSpeed*LedgeAirSpeedScale;
        float dx=input.X*speed-p.AirVX,dz=input.Z*speed-p.AirVZ;
        float change=MathF.Sqrt(dx*dx+dz*dz);
        float scale=change>0?Math.Min(1,LedgeAirAcceleration*dt/change):0;
        p.AirVX+=dx*scale;p.AirVZ+=dz*scale;
    }

    // Water/void cells have no floor. Their default Tier=0 is serialization
    // metadata, not a surface that can support or drown a falling player.
    // Use the same water plane published to the renderer; void falls below the
    // lowest floor before elimination as well. The player center still defines
    // the ledge, so this does not extend the island by the collision radius.
    private float PlayerLandingHeight(float x,float z,float y=float.PositiveInfinity)
    {
        float ground=_stage.AtHeight((int)MathF.Floor(x),(int)MathF.Floor(z),y).Kind switch
        {
            CellKind.Water => _waterLevel,
            CellKind.Void => -1,
            _ => _stage.SurfaceAt(x,z,y),
        };
        // Lower cover has a finite top: a player can leave a terrace above it,
        // land on it, then walk off without sinking into its solid sides.
        for(int cx=(int)MathF.Floor(x-PlayerRadius);cx<=(int)MathF.Floor(x+PlayerRadius);cx++)
        for(int cz=(int)MathF.Floor(z-PlayerRadius);cz<=(int)MathF.Floor(z+PlayerRadius);cz++)
        {
            if(!_softBlocks.IsAlive(cx,cz)||!CircleOverlapsCell(x,z,cx,cz))continue;
            float top=SoftBlockTop(cx,cz);
            if(top<=y+.001f)ground=Math.Max(ground,top);
        }
        return ground;
    }

    private float SoftBlockTop(int x,int z)=>_stage.SurfaceAt(x+.5f,z+.5f)+_stage.SoftBlockHeight;

    private bool OverlapsCoverHeight(int x, int z, float bottom, float height) =>
        bottom < SoftBlockTop(x,z)-.001f && bottom+height > _stage.SurfaceAt(x+.5f,z+.5f)+.001f;

    private bool PlayerOverlapsSoftBlock(int x,int z,float y)=>
        _softBlocks.IsAlive(x,z) && OverlapsCoverHeight(x,z,y,HeadHeight);

    private bool PlayerObstacleBlocks(int x, int z, CellDef cell, BlastPlayer mover) =>
        cell.Kind == CellKind.Pillar && !_stage.IsMovementSurface(x, z, cell, mover.Ghost) ||
        !mover.Ghost && PlayerOverlapsSoftBlock(x, z, mover.Y);

    private bool CollidesWithSolid(float x, float z, BlastPlayer mover) =>
        CollidesWithSolid(x, z, mover, identifySingleTerrainBlocker: false, out _);

    // Report a cell only when it is the sole obstruction, including bomb checks.
    private bool CollidesWithSolid(float x, float z, BlastPlayer mover, bool identifySingleTerrainBlocker,
        out (int X, int Z)? terrainBlocker)
    {
        terrainBlocker = null;
        // Ghosts stay on land after their comeback, including when the fall input is still held.
        if(mover.Ghost&&_stage.AtHeight((int)MathF.Floor(x),(int)MathF.Floor(z),mover.Y).IsElimination)return true;
        for (var cx = (int)MathF.Floor(x - PlayerRadius); cx <= (int)MathF.Floor(x + PlayerRadius); cx++)
            for (var cz = (int)MathF.Floor(z - PlayerRadius); cz <= (int)MathF.Floor(z + PlayerRadius); cz++)
            {
                if (!CircleOverlapsCell(x, z, cx, cz)) continue;
                var cell = _stage.AtHeight(cx, cz, mover.Y);
                bool blocks = PlayerObstacleBlocks(cx, cz, cell, mover);
                if (!blocks)
                {
                    bool deckBlocks = _stage.DeckOverlaps(cx, cz, mover.Y,
                        HeadHeight + (mover.CarryingPlayerId is null ? 0 : PlayerCarryHeight)) &&
                        !GroundedRampLeadsOntoDeck(mover, cx, cz);
                    bool deckOrUphill = deckBlocks || _stage.IsMovementSurface(cx, cz, cell, mover.Ghost) &&
                        !CellsConnected((int)MathF.Floor(mover.X), (int)MathF.Floor(mover.Z), cx, cz, mover.Y, mover.Ghost) &&
                        _stage.SurfaceAt(Math.Clamp(x, cx + .001f, cx + .999f),
                            Math.Clamp(z, cz + .001f, cz + .999f), mover.Y) > mover.Y + .05f;
                    blocks = deckOrUphill && !EscapingCell(x, z, mover, cx, cz);
                }
                if (!blocks) continue;
                if (!identifySingleTerrainBlocker || terrainBlocker is not null)
                {
                    terrainBlocker = null;
                    return true;
                }
                terrainBlocker = (cx, cz);
            }

        if (mover.Ghost) return terrainBlocker is not null;
        // Resting/stationary bombs on the same tier block movement.
        foreach (var b in _bombs)
        {
            if (b.State != BombState.Resting) continue;
            if (Math.Abs(BombY(b) - _stage.SurfaceAt(x, z,mover.Y)) > .6f) continue;
            if (b.OwnerId == mover.Id && b.OwnerMayLeave) continue; // first departure is geometric, not a time-limited escape
            var distance = Dist2(b.X,b.Z,x,z);
            var previousDistance = Dist2(b.X,b.Z,mover.X,mover.Z);
            var clearance = (PlayerRadius + BlastBomb.Radius) * (PlayerRadius + BlastBomb.Radius);
            if (distance < clearance && !(previousDistance < clearance && distance > previousDistance + .00001f))
            {
                terrainBlocker = null;
                return true;
            }
        }
        return terrainBlocker is not null;
    }

    // A foot supported by a continuous upper ramp can meet the deck's top before
    // the whole body clears its side. Airborne or lower approaches still hit the slab.
    private bool GroundedRampLeadsOntoDeck(BlastPlayer mover, int x, int z)
    {
        int fromX=(int)MathF.Floor(mover.X),fromZ=(int)MathF.Floor(mover.Z);
        return !mover.Airborne && _stage.At(fromX,fromZ).Kind==CellKind.Ramp &&
            Math.Abs(mover.Y-_stage.SurfaceAt(mover.X,mover.Z))<=.05f &&
            CellsConnected(fromX,fromZ,x,z);
    }

    private bool CellsConnected(int ax, int az, int bx, int bz,float y=float.PositiveInfinity,bool ghost=false)
    {
        if (ax == bx && az == bz) return true;
        if (ax == bx || az == bz) return _stage.CanCross(ax, az, bx, bz,y,ghost);
        return (_stage.CanCross(ax, az, bx, az,y,ghost) && _stage.CanCross(bx, az, bx, bz,y,ghost)) ||
            (_stage.CanCross(ax, az, ax, bz,y,ghost) && _stage.CanCross(ax, bz, bx, bz,y,ghost));
    }

    private static bool CircleOverlapsCell(float x, float z, int cx, int cz, float radius = PlayerRadius)
    {
        var nx = Math.Clamp(x, cx, cx + 1f);
        var nz = Math.Clamp(z, cz, cz + 1f);
        var ddx = x - nx;
        var ddz = z - nz;
        return ddx * ddx + ddz * ddz < radius * radius - .00001f;
    }

    private static bool EscapingCell(float x,float z,BlastPlayer p,int cx,int cz)
    {
        static float Distance(float x,float z,int cx,int cz)
        {var dx=x-Math.Clamp(x,cx,cx+1f);var dz=z-Math.Clamp(z,cz,cz+1f);return dx*dx+dz*dz;}
        var old=Distance(p.X,p.Z,cx,cz);
        return old<=PlayerRadius*PlayerRadius+.000001f&&Distance(x,z,cx,cz)>=old-.000001f;
    }
}
