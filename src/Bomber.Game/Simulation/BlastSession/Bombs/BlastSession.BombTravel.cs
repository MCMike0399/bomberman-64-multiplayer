// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
using Burbuja.Realtime.Abstractions;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

public sealed partial class BlastSession
{
    private bool CanReceiveBombImpactFrom(BlastPlayer victim, BlastBomb bomb) =>
        bomb.LastTouchedById is { } toucher ? CanAffect(victim, toucher, bomb.LastTouchedTeam) :
        CanAffect(victim, bomb.OwnerId, bomb.OwnerTeam);

    // Placement keeps strict connected surfaces. Only an already moving kick may
    // leave a higher edge, including diagonal routes whose two edges both descend.
    private bool BombCellsDescend(int ax,int az,int bx,int bz,float y=float.PositiveInfinity)
    {
        if(ax==bx||az==bz)return _stage.CanWalk(ax,az,bx,bz,y);
        return (_stage.CanWalk(ax,az,bx,az,y)&&_stage.CanWalk(bx,az,bx,bz,y))||
            (_stage.CanWalk(ax,az,ax,bz,y)&&_stage.CanWalk(ax,bz,bx,bz,y));
    }

    // A shallow diagonal ramp entry may already lower the center before its
    // trailing circle clears the upper floor. Permit only an overlap that existed
    // at the previous position and is shrinking; new uphill contact still blocks.
    private static bool BombEscapesCell(BlastBomb bomb,float x,float z,int cx,int cz)
    {
        static float Distance(float px,float pz,int ix,int iz)
        {float dx=px-Math.Clamp(px,ix,ix+1f),dz=pz-Math.Clamp(pz,iz,iz+1f);return dx*dx+dz*dz;}
        float previous=Distance(bomb.X,bomb.Z,cx,cz);
        return previous<BlastBomb.Radius*BlastBomb.Radius&&Distance(x,z,cx,cz)>previous+.000001f;
    }

    private float BombLandingHeight(float x,float z,float y=float.PositiveInfinity) =>
        _stage.AtHeight((int)MathF.Floor(x),(int)MathF.Floor(z),y).Kind switch
        {
            CellKind.Water => _waterLevel,
            CellKind.Void => -1,
            _ => _stage.SurfaceAt(x,z,y),
        };

    private void TickFallingKickedBomb(ISessionContext context,BlastBomb b,float dt)
    {
        var speed=MathF.Sqrt(b.FlyVX*b.FlyVX+b.FlyVZ*b.FlyVZ);
        int steps=Math.Max(1,(int)MathF.Ceiling(speed*dt/.1f));
        float stepTime=dt/steps;
        for(int step=0;step<steps&&!b.Exploded;step++)
        {
            // Landing can occur partway through a tick; spend the remaining
            // substeps rolling rather than losing a tick of horizontal momentum.
            if(b.State==BombState.Rolling){StepRollingBomb(context,b,stepTime);continue;}
            if(b.State!=BombState.Flying)return;
            var wind=BlizzardWind;
            float nx=b.X+(b.FlyVX+wind.X)*stepTime,nz=b.Z+(b.FlyVZ+wind.Y)*stepTime;
            if(!FallingKickTerrainClear(b,nx,nz))
            {
                // A wall stops horizontal travel, but an unsupported bomb still
                // falls to the surface below instead of hanging on the wall.
                if(b.IsBouncy)
                {
                    bool hitX=!FallingKickTerrainClear(b,nx,b.Z),hitZ=!FallingKickTerrainClear(b,b.X,nz);
                    if(!hitX&&!hitZ)hitX=hitZ=true;
                    if(hitX)b.FlyVX=-b.FlyVX;if(hitZ)b.FlyVZ=-b.FlyVZ;
                    b.Bounces++;PresentBomb("bounce",b,b.LastTouchedById);
                }
                else b.FlyVX=b.FlyVZ=0;
                nx=b.X;nz=b.Z;
            }
            foreach(var p in _players.Values)
            {
                if(!CanReceiveBombImpact(p) || !CanReceiveBombImpactFrom(p,b) ||
                    p.Airborne||Math.Abs(p.Y-b.FlyY)>.6f)continue;
                if((p.X-b.X)*b.FlyVX+(p.Z-b.Z)*b.FlyVZ<=0)continue;
                if(Dist2(nx,nz,p.X,p.Z)>=(PlayerRadius+BlastBomb.Radius)*(PlayerRadius+BlastBomb.Radius))continue;
                KnockDown(p,1.5f,"rolling-bomb",b.Id,b.LastTouchedById??b.OwnerId);
                var impactSpeed=MathF.Sqrt(b.FlyVX*b.FlyVX+b.FlyVZ*b.FlyVZ);
                ApplyPlayerImpulse(p,b.FlyVX/impactSpeed*BlastBomb.ImpactHorizontalSpeed,
                    b.FlyVZ/impactSpeed*BlastBomb.ImpactHorizontalSpeed,BlastBomb.ImpactUpSpeed);
                b.FlyVX=b.FlyVZ=0;break;
            }
            foreach(var other in _bombs)
            {
                if(other==b||other.Exploded||other.State!=BombState.Resting||Math.Abs(BombY(other)-b.FlyY)>.6f)continue;
                if(Dist2(nx,nz,other.X,other.Z)>=(BlastBomb.Radius*2+.05f)*(BlastBomb.Radius*2+.05f))continue;
                if(b.FlyVX*b.FlyVX+b.FlyVZ*b.FlyVZ>0)LaunchKickedBomb(other,b.FlyVX,b.FlyVZ,b.LastTouchedById,b.LastTouchedTeam);
                nx=b.X;nz=b.Z;b.FlyVX=b.FlyVZ=0;break;
            }
            b.X=nx;b.Z=nz;b.CellX=(int)MathF.Floor(nx);b.CellZ=(int)MathF.Floor(nz);
            float previousY=b.FlyY;
            // Horizontal speed sets the sweep count. Integrate constant gravity exactly so Stop
            // and wall contacts cannot change the fall just by reducing the number of steps.
            float gravityStep=BlastBomb.Gravity*b.GravityScale*stepTime;
            b.FlyY+=(b.FlyVY-.5f*gravityStep)*stepTime;
            b.FlyVY-=gravityStep;
            var landingY=BombLandingHeight(nx,nz,previousY);
            if(b.FlyY>landingY)continue;
            b.FlyY=landingY;
            if(_stage.AtHeight(b.CellX,b.CellZ,previousY).IsElimination)
            {
                b.Exploded=true;DecrementOwnerBombs(b.OwnerId);return;
            }
            b.VX=b.FlyVX;b.VZ=b.FlyVZ;b.Tier=(int)MathF.Round(landingY);
            b.FlyVX=b.FlyVZ=b.FlyVY=0;
            b.ResumeRollingAfterFall=false;
            b.State=b.VX*b.VX+b.VZ*b.VZ>0?BombState.Rolling:BombState.Resting;
        }
    }

    private bool FallingKickTerrainClear(BlastBomb b,float x,float z)
    {
        if(x<BlastBomb.Radius||z<BlastBomb.Radius||x>_stage.Width-BlastBomb.Radius||z>_stage.Height-BlastBomb.Radius)return false;
        static float Distance(float x,float z,int cx,int cz)
        {float dx=x-Math.Clamp(x,cx,cx+1f),dz=z-Math.Clamp(z,cz,cz+1f);return dx*dx+dz*dz;}
        for(int cx=(int)MathF.Floor(x-BlastBomb.Radius);cx<=(int)MathF.Floor(x+BlastBomb.Radius);cx++)
            for(int cz=(int)MathF.Floor(z-BlastBomb.Radius);cz<=(int)MathF.Floor(z+BlastBomb.Radius);cz++)
            {
                float distance=Distance(x,z,cx,cz);
                if(distance>=BlastBomb.Radius*BlastBomb.Radius)continue;
                if(_stage.DeckOverlaps(cx,cz,b.FlyY,BombThrowRules.CoverHeight))return false;
                var cell=_stage.AtHeight(cx,cz,b.FlyY);
                if(cell.Kind==CellKind.Pillar||_softBlocks.IsAlive(cx,cz))return false;
                if(!cell.IsPassable||_stage.SurfaceAt(Math.Clamp(x,cx+.001f,cx+.999f),Math.Clamp(z,cz+.001f,cz+.999f),b.FlyY)<=b.FlyY+.01f)continue;
                // The trailing circle can still overlap the ledge it just left.
                // Permit that existing overlap only while moving out of it.
                float previous=Distance(b.X,b.Z,cx,cz);
                if(previous>=BlastBomb.Radius*BlastBomb.Radius||distance<previous-.000001f)return false;
            }
        return true;
    }

    // ─── bomb simulation ──────────────────────────────────────────────────────

    private void TickBombs(ISessionContext context, float dt)
    {
        for (var i = _bombs.Count - 1; i >= 0; i--)
        {
            var b = _bombs[i];
            if (b.Exploded) { _bombs.RemoveAt(i); continue; }
            if(b.State!=BombState.Carried){b.RequestedPumps=0;b.ChargeRemaining=0;}
            if(b.HoldFuseUntilLanding&&b.State!=BombState.Flying)b.HoldFuseUntilLanding=false;
            if(b.State!=BombState.Flying)b.HeadImpactPlayerId=null;

            if(b.OwnerMayLeave&&(b.State!=BombState.Resting||b.OwnerId is null||
                !_players.TryGetValue(b.OwnerId,out var placingOwner)||!placingOwner.Alive||placingOwner.Ghost||
                Math.Abs(placingOwner.Y-BombY(b))>.6f||Dist2(b.X,b.Z,placingOwner.X,placingOwner.Z)>.8f*.8f))
                b.OwnerMayLeave=false;

            // A remote cannot wait for a command its owner can no longer send. Keep
            // active owners' deliberate remote semantics, but resume a real fuse for
            // abandoned bombs rather than leaving an immortal obstacle in a corner.
            if(b.IsRemote && (b.OwnerId is null || !_players.TryGetValue(b.OwnerId,out var remoteOwner) ||
                !remoteOwner.Alive || remoteOwner.Ghost || !remoteOwner.HasRemote || !context.IsConnected(remoteOwner.Id)))
            {
                b.IsRemote=false;
                PresentBomb("remote-fuse",b,b.OwnerId,b.FuseTimer);
            }

            // Fuse countdown. Carried timed bombs keep burning; an incomplete charge level
            // holds the fuse until it completes and restarts it. Commandable remotes wait.
            if (!b.IsRemote && !(b.State == BombState.Carried && b.RequestedPumps > 0))
            {
                b.FuseTimer -= dt;
                // Keep a reaction window after the throw settles, not after the first rebound.
                if (b.HoldFuseUntilLanding) b.FuseTimer = Math.Max(b.FuseTimer, BlastBomb.ThrownLandingFuseSeconds);
                if (b.FuseTimer <= 0)
                {
                    ExplodeBomb(context, b);
                    continue;
                }
            }

            DriftBlizzardBomb(b,dt);
            DriftGutterBomb(b,dt);
            if(b.State==BombState.Rolling||b.ResumeRollingAfterFall)
                b.KickHopRemaining=Math.Max(0,b.KickHopRemaining-dt);
            switch (b.State)
            {
                case BombState.Resting:
                    if(b.LandingY is { } support&&support>StaticBombLandingHeight(b.X,b.Z,support)+.001f)
                    {
                        b.State=BombState.Flying;b.FlyY=support;b.FlyVX=0;b.FlyVZ=0;b.FlyVY=0;b.LandingY=null;
                        TickFlyingBomb(context,b,dt);
                    }
                    break;
                case BombState.Rolling: BrakeGlassBomb(b,dt);if(b.State==BombState.Rolling)TickRollingBomb(context, b, dt);break;
                case BombState.Flying: TickFlyingBomb(context, b, dt); break;
                case BombState.Carried:
                    UpdateCarriedBombPosition(b);
                    if(b.RequestedPumps>0)
                    {
                        b.ChargeRemaining-=dt;
                        if(b.ChargeRemaining<=.00001f)
                        {
                            b.Pumps++;b.RequestedPumps--;RestartCarriedFuse(b);
                            var carrier=_players.Values.FirstOrDefault(p=>p.CarryingBombId==b.Id);
                            if(carrier!=null){carrier.PumpSerial++;PresentBomb("pump",b,carrier.Id,b.Pumps);}
                            b.ChargeRemaining=b.RequestedPumps>0 ? b.ChargeDuration=carrier?.HasFocus==true?PowerUpRules.FocusPumpSeconds:PowerUpRules.NormalPumpSeconds : 0;
                        }
                    }
                    break;
            }
        }
    }

    private float BombY(BlastBomb bomb)
    {
        if(bomb.State==BombState.Carried)
            return (_players.Values.FirstOrDefault(p=>p.CarryingBombId==bomb.Id)?.Y??bomb.Tier)+BombThrowRules.LaunchHeight;
        if(bomb.State==BombState.Resting)
            return bomb.LandingY??_stage.SurfaceAt(bomb.X,bomb.Z,bomb.Tier);
        // Continue the launch hop across a lip without lifting the terrain sweep over a wall.
        float height=bomb.State==BombState.Flying?bomb.FlyY:_stage.SurfaceAt(bomb.X,bomb.Z,bomb.Tier);
        if((bomb.State==BombState.Rolling||bomb.ResumeRollingAfterFall)&&bomb.KickHopRemaining>0)
            height+=BlastBomb.KickHopHeight*MathF.Sin(MathF.PI*bomb.KickHopRemaining/BlastBomb.KickHopSeconds);
        return height;
    }

    private void TickRollingBomb(ISessionContext context, BlastBomb b, float dt)
    {
        // Sweep the whole circle in short steps so faster kicks cannot tunnel through
        // terrain, players, or other bombs between authoritative ticks.
        var steps = Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(b.VX*b.VX+b.VZ*b.VZ)*dt/.1f));
        for (var step=0;step<steps && !b.Exploded;step++)
        {
            if(b.State==BombState.Rolling)StepRollingBomb(context,b,dt/steps);
            else if(b.State==BombState.Flying&&b.ResumeRollingAfterFall)TickFallingKickedBomb(context,b,dt/steps);
            else break;
        }
    }

    private void StepRollingBomb(ISessionContext context, BlastBomb b, float dt)
    {
        var nx = b.X + b.VX * dt;
        var nz = b.Z + b.VZ * dt;
        var cx = (int)nx;
        var cz = (int)nz;

        var cell = _stage.AtHeight(cx, cz,BombY(b));
        if (!BombTerrainClear(nx, nz, (int)MathF.Floor(b.X), (int)MathF.Floor(b.Z),allowDescent:true,movingBomb:b))
        {
            if(b.IsBouncy)
            {
                bool xClear=BombTerrainClear(nx,b.Z,(int)MathF.Floor(b.X),(int)MathF.Floor(b.Z),true,b);
                bool zClear=BombTerrainClear(b.X,nz,(int)MathF.Floor(b.X),(int)MathF.Floor(b.Z),true,b);
                if(!xClear)b.VX=-b.VX;
                if(!zClear)b.VZ=-b.VZ;
                if(xClear&&zClear){b.VX=-b.VX;b.VZ=-b.VZ;}
                b.Bounces++;PresentBomb("bounce",b,b.LastTouchedById);
            }
            else {b.State=BombState.Resting;b.VX=b.VZ=0;}
            return;
        }

        var previousY=_stage.SurfaceAt(b.X,b.Z,b.Tier);
        if(BombLandingHeight(nx,nz,previousY)<previousY-.05f &&
            !CellsConnected((int)MathF.Floor(b.X),(int)MathF.Floor(b.Z),cx,cz,previousY))
        {
            b.FlyY=previousY;
            b.State=BombState.Flying;b.ResumeRollingAfterFall=true;
            b.FlyVX=b.VX;b.FlyVZ=b.VZ;b.FlyVY=0;
            TickFallingKickedBomb(context,b,dt);
            return;
        }

        // Check collision with a player (stun) or another resting bomb (billiard).
        foreach (var p in _players.Values)
        {
            if (!CanReceiveBombImpact(p) || !CanReceiveBombImpactFrom(p,b) || p.Airborne || Math.Abs(p.Y - _stage.SurfaceAt(nx, nz,previousY)) > .6f) continue;
            // A player following an outgoing kick must not collide with its trailing edge.
            if((p.X-b.X)*b.VX+(p.Z-b.Z)*b.VZ<=0)continue;
            if (Dist2(nx, nz, p.X, p.Z) < (PlayerRadius + BlastBomb.Radius) * (PlayerRadius + BlastBomb.Radius))
            {
                KnockDown(p,1.5f,"rolling-bomb",b.Id,b.LastTouchedById??b.OwnerId);
                var speed=MathF.Sqrt(b.VX*b.VX+b.VZ*b.VZ);
                ApplyPlayerImpulse(p,b.VX/speed*BlastBomb.ImpactHorizontalSpeed,
                    b.VZ/speed*BlastBomb.ImpactHorizontalSpeed,BlastBomb.ImpactUpSpeed);
                b.X=nx;b.Z=nz;b.CellX=cx;b.CellZ=cz;
                b.State = BombState.Resting;
                b.VX = 0; b.VZ = 0;
                return;
            }
        }

        foreach (var other in _bombs)
        {
            if (other == b || other.State != BombState.Resting || Math.Abs(BombY(other) - _stage.SurfaceAt(nx, nz,previousY)) > .6f) continue;
            if (Dist2(nx, nz, other.X, other.Z) < (BlastBomb.Radius * 2 + 0.05f) * (BlastBomb.Radius * 2 + 0.05f))
            {
                // Transfer the shot, including its brief launch hop, without resetting either fuse.
                LaunchKickedBomb(other,b.VX,b.VZ,b.LastTouchedById,b.LastTouchedTeam);
                b.State = BombState.Resting;
                b.VX = 0; b.VZ = 0;
                return;
            }
        }

        b.X = nx;
        b.Z = nz;
        b.CellX = cx;
        b.CellZ = cz;
        b.Tier = (int)MathF.Round(_stage.SurfaceAt(b.X, b.Z,previousY));

        // Elimination: rolled off the stage.
        if (cell.IsElimination)
        {
            b.Exploded = true;
            DecrementOwnerBombs(b.OwnerId);
        }
    }

    private void TickFlyingBomb(ISessionContext context, BlastBomb b, float dt)
    {
        if(b.ResumeRollingAfterFall){TickFallingKickedBomb(context,b,dt);return;}
        float previousY=b.FlyY;
        var flight=BlizzardRules.AdvanceFlight(new(b.X,b.FlyY,b.Z),new(b.FlyVX,b.FlyVY,b.FlyVZ),dt,BlizzardWind,
            (x,z)=>BombLandingHeight(x,z,previousY),(x,z)=>_stage.AtHeight(x,z,previousY).Kind,(x,z)=>_softBlocks.IsAlive(x,z),b.IsBouncy,b.GravityScale,_stage);
        b.X=flight.Position.X;b.Z=flight.Position.Z;b.FlyY=flight.Position.Y;b.FlyVY=flight.Velocity.Y;b.FlyVX=flight.Velocity.X;b.FlyVZ=flight.Velocity.Z;

        var landingY = StaticBombLandingHeight(b.X, b.Z,previousY);

        // A head hit is a bomb coming down onto a player's head; on the way up it clears the thrower.
        foreach (var p in _players.Values)
        {
            if (!CanReceiveBombImpact(p) || !CanReceiveBombImpactFrom(p,b) || b.HeadImpactPlayerId == p.Id) continue;
            if (b.FlyVY > 0 || b.FlyY > p.Y + HeadHeight || b.FlyY < p.Y) continue;
            if (Dist2(b.X, b.Z, p.X, p.Z) < (PlayerRadius + BlastBomb.Radius) * (PlayerRadius + BlastBomb.Radius))
            {
                // Head hit: stun the player, bomb bounces (continues).
                KnockDown(p,2.0f,"falling-bomb",b.Id,b.LastTouchedById??b.OwnerId);
                b.HeadImpactPlayerId=p.Id;
                // A head impact dissipates energy instead of relaunching a large bomb.
                b.FlyVY=Math.Min(MathF.Abs(b.FlyVY)*.3f,b.IsBouncy?3.2f:2.0f)/b.GravityScale;
                float retention=b.IsBouncy?.7f:.5f/b.GravityScale;
                b.FlyVX*=retention;b.FlyVZ*=retention;
                // It glances off and falls beside the victim. Kept over the head, it hit the
                // same head again whenever impact protection lapsed: a juggle that reset the
                // knockdown, never touched down and (with no sideways speed) burst in mid-air.
                DeflectOffHead(b,p);
            }
        }

        // Landed.
        if (b.FlyY <= landingY)
        {
            b.FlyY = landingY;
            var cell = _stage.AtHeight((int)b.X, (int)b.Z,previousY);
            if (cell.IsElimination || b.X < 0 || b.X >= _stage.Width || b.Z < 0 || b.Z >= _stage.Height)
            {
                b.Exploded = true;
                DecrementOwnerBombs(b.OwnerId);
            }
            else if(b.IsBouncy && b.Pumps>0 && BombThrowRules.CanBounce(b.Bounces,b.FlyVY))
            {
                var rebound=BombThrowRules.GroundRebound(new(b.FlyVX,b.FlyVY,b.FlyVZ),b.Pumps);
                b.Bounces++;b.FlyVX=rebound.X;b.FlyVY=rebound.Y;b.FlyVZ=rebound.Z;
                PresentBomb("bounce",b,b.LastTouchedById);
            }
            else
            {
                b.State = BombState.Resting;
                b.LandingY=landingY;
                b.CellX = (int)b.X;
                b.CellZ = (int)b.Z;
                b.Tier = (int)MathF.Round(landingY); // update tier to where it landed
                b.FlyVX = 0; b.FlyVZ = 0; b.FlyVY = 0;
            }
        }
    }

    /// <summary>Sends a bomb that struck a head far enough sideways that it touches down
    /// clear of that body, using the hop's own flight time and the bomb's weight.</summary>
    private void DeflectOffHead(BlastBomb b,BlastPlayer p)
    {
        // Keep any sideways motion; otherwise roll off the side the bomb struck, or
        // behind the victim when it came straight down on the crown.
        float speed=MathF.Sqrt(b.FlyVX*b.FlyVX+b.FlyVZ*b.FlyVZ),dx=b.FlyVX,dz=b.FlyVZ;
        if(speed<.05f){dx=b.X-p.X;dz=b.Z-p.Z;}
        float length=MathF.Sqrt(dx*dx+dz*dz);
        if(length<.01f){dx=-p.FacingX;dz=-p.FacingZ;length=MathF.Sqrt(dx*dx+dz*dz);}
        if(length<.01f){dx=0;dz=-1;length=1;}
        dx/=length;dz/=length;
        float gravity=BlastBomb.Gravity*b.GravityScale,height=Math.Max(0,b.FlyY-p.Y);
        float hop=Math.Max((b.FlyVY+MathF.Sqrt(b.FlyVY*b.FlyVY+2*gravity*height))/gravity,BombThrowRules.SimulationStep);
        float clear=PlayerRadius+BlastBomb.Radius+HeadClearanceMargin;
        // Against a wall or ledge lip the bomb would stop and drop onto the victim:
        // glance to the opposite side, then either flank, wherever it can come down.
        for(int turn=0;turn<4;turn++)
        {
            float ux=turn switch{0=>dx,1=>-dx,2=>-dz,_=>dz},uz=turn switch{0=>dz,1=>-dz,2=>dx,_=>-dx};
            float tx=p.X+ux*clear,tz=p.Z+uz*clear;
            if(turn<3&&!BombTerrainClear(tx,tz,(int)MathF.Floor(p.X),(int)MathF.Floor(p.Z),allowDescent:true,referenceY:p.Y))continue;
            float along=(b.X-p.X)*ux+(b.Z-p.Z)*uz,needed=(clear-along)/hop,current=b.FlyVX*ux+b.FlyVZ*uz;
            if(turn==0&&current>=needed)return;
            float side=b.FlyVX*-uz+b.FlyVZ*ux; // keep motion across the chosen direction
            needed=Math.Max(needed,current);
            b.FlyVX=ux*needed-uz*side*(turn==0?1:0);b.FlyVZ=uz*needed+ux*side*(turn==0?1:0);
            return;
        }
    }
    private const float HeadClearanceMargin=.1f;

    private void UpdateCarriedBombPosition(BlastBomb b)
    {
        b.LandingY=null;
        // Whoever holds it, which need not be the player who placed it.
        var carrier = _players.Values.FirstOrDefault(p => p.CarryingBombId == b.Id);
        if (carrier is null) return;
        b.X = carrier.X + carrier.FacingX * (PlayerRadius + BlastBomb.Radius + 0.05f);
        b.Z = carrier.Z + carrier.FacingZ * (PlayerRadius + BlastBomb.Radius + 0.05f);
        b.Tier = carrier.Tier;
        b.CellX = (int)b.X;
        b.CellZ = (int)b.Z;
    }
}
