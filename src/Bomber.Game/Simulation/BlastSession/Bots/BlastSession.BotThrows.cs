using System.Numerics;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

/// <summary>Lobbed attacks: create a bomb overhead, charge it, then throw it at a rival
/// through the same pointer-target input a mouse player uses. A throw reaches rivals
/// across walls, ledges and long detours, and a bomb landing on a head knocks its
/// victim down. Only visible state is used: positions, observed walking and the fuse.</summary>
public sealed partial class BlastSession
{
    internal enum BotThrowPhase:byte {None,Create,Charge,Cook}
    private const float ThrowMinDistance=2.5f,ThrowMaxDistance=8.5f,ThrowLandingTolerance=.8f;
    // Static-scenery flight forecast. Delegates are cached; the flight height is a field.
    private float _aiFlightY;
    private Func<float,float,float>? _aiFlightSurface;
    private Func<int,int,CellKind>? _aiFlightKind;
    private Func<int,int,bool>? _aiFlightCover;

    /// <summary>Drives a throw already in progress, one authority tick at a time, because
    /// button edges need tick precision. Returns false when no throw is under way.</summary>
    private bool BotContinueThrow(BlastPlayer bot)
    {
        var m=BotMotionFor(bot);
        if(!bot.Alive||bot.Ghost||bot.StunTimer>0||bot.CarriedById is not null){m.ThrowPhase=BotThrowPhase.None;return false;}
        if(m.ThrowPhase==BotThrowPhase.None)
        {
            if(bot.CarryingPlayerId is not null){bot.Input=default;return true;} // release: throw the held body
            if(bot.CarryingBombId is null)return false;
            // Something put a bomb in our hands (a pickup during creation); throw it sensibly.
            m.ThrowPhase=BotThrowPhase.Cook;m.ThrowTarget=null;m.ThrowFlightSeconds=.9f;m.ThrowPumps=0;m.ThrowChargedTick=-1;m.ThrowLastFuse=-1;
        }
        var bomb=BotCarriedBomb(bot);
        if(m.ThrowPhase==BotThrowPhase.Create)
        {
            // The cooldown starts once the bomb exists: a create swallowed by a kick
            // recovery must not cost a whole throw window.
            if(bomb is not null){m.ThrowPhase=BotThrowPhase.Charge;m.NextThrowAt=_roundTimer+_aiProfile.ThrowCooldown;}
            else if(_tickCount-m.ThrowStarted>3||bot.CarryingPlayerId is not null)
            {m.ThrowPhase=BotThrowPhase.None;m.NextThrowAt=_roundTimer+ThrowRetrySeconds;bot.Input=default;return bot.CarryingPlayerId is not null;}
            else {bot.Input=new InputState(0,0,true,true,false);return true;}
        }
        if(bomb is null){m.ThrowPhase=BotThrowPhase.None;bot.Input=default;bot.BotThinkTimer=0;return false;}
        int cell=_aiGraph.Cell(bot.X,bot.Z,bot.Y);
        BotRefreshField();
        // The setup starts only where nothing is due for its whole length; a threat that
        // appears later ends it while there is still time to walk clear of a large blast.
        bool threatened=cell>=0&&!BotSafe(_aiDanger,cell,0,ThrowAbortSeconds);
        var aim=BotThrowAim(bot,m,bomb,out bool hasTarget);
        if(m.ThrowPhase==BotThrowPhase.Charge)
        {
            if(!threatened&&hasTarget&&bomb.Pumps+bomb.RequestedPumps<m.ThrowPumps)
            {bot.Input=new InputState(0,0,!bot.PrevA,true,false,AimTarget:aim);return true;}
            m.ThrowPhase=BotThrowPhase.Cook;m.ThrowChargedTick=-1;m.ThrowLastFuse=-1;
        }
        bool charged=bomb.RequestedPumps==0&&bomb.ChargeRemaining<=0;
        // Whether a held fuse burns is a rule of the current release; observe it rather than assume.
        bool burning=m.ThrowLastFuse>=0&&bomb.FuseTimer<m.ThrowLastFuse-.0001f;
        m.ThrowLastFuse=bomb.FuseTimer;
        if(charged&&m.ThrowChargedTick<0)m.ThrowChargedTick=_tickCount;
        int held=m.ThrowChargedTick<0?0:_tickCount-m.ThrowChargedTick;
        // A burning fuse is cooked so the bomb goes off soon after it lands; a paused
        // one is thrown once charged. Never hold long enough for an airburst or a blast in hand.
        bool cooked=!bomb.IsRemote&&burning&&bomb.FuseTimer<=m.ThrowFlightSeconds+_aiProfile.ThrowCookSeconds;
        bool critical=!bomb.IsRemote&&burning&&bomb.FuseTimer<=m.ThrowFlightSeconds+.3f;
        bool release=threatened||!hasTarget||cooked||charged&&held>=2&&!burning||held>45||critical;
        // A blast about to cross the launch path would ignite the bomb beside us in flight.
        if(release&&!threatened&&!critical&&held<=45&&!BotLaunchClear(bot,aim,LaunchClearSeconds))release=false;
        if(!release){bot.Input=new InputState(0,0,false,true,false,AimTarget:aim);return true;}
        // The target may have closed in while we charged; never land the blast on ourselves.
        // A burning fuse bursts soon after touchdown, so the landing must leave walking room.
        aim=BotClearThrowAim(bot,bomb,aim,burning?BurningLandingClearance:LandingClearance);
        bot.Input=new InputState(0,0,false,false,false,AimTarget:aim);
        m.ThrowPhase=BotThrowPhase.None;bot.BotThinkTimer=0;
        _aiLastBomb[bot.Id]=_roundTimer;BotNoteBomb(bot);
        if(hasTarget&&BotThrowLanding(bot,bomb.Pumps,aim.X,aim.Y,out float lx,out float ly,out float lz,out _)&&
            BotEnemyInRange(lx,ly,lz,bomb.BlastRadius,bot.Id,bomb.IsRed))_aiLastThreat[bot.Id]=_roundTimer;
        return true;
    }

    private const float ThrowRetrySeconds=2,ThrowAbortSeconds=1.5f;
    /// <summary>A thrown bomb is already flying toward this player (visible arc).</summary>
    private bool BotLobInbound(BlastPlayer target)
    {
        foreach(var b in _bombs)if(!b.Exploded&&b.State==BombState.Flying&&Dist2(b.X,b.Z,target.X,target.Z)<ThrowMaxDistance*ThrowMaxDistance)
        {
            // Heading toward the target within a few cells of its path.
            float dx=target.X-b.X,dz=target.Z-b.Z,along=dx*b.FlyVX+dz*b.FlyVZ,speed=MathF.Sqrt(b.FlyVX*b.FlyVX+b.FlyVZ*b.FlyVZ);
            if(speed<.05f?dx*dx+dz*dz<2.5f*2.5f:along>0&&MathF.Abs(dx*b.FlyVZ-dz*b.FlyVX)/speed<2.5f)return true;
        }
        return false;
    }

    // A loop, not LINQ: a captured lambda allocates on every decision, even unused.
    private BlastBomb? BotCarriedBomb(BlastPlayer bot)
    {
        if(bot.CarryingBombId is null)return null;
        foreach(var b in _bombs)if(b.Id==bot.CarryingBombId)return b;
        return null;
    }

    /// <summary>Starts a lobbed attack when a rival stands in reach of a throw but is awkward
    /// to reach on foot, or is down. Charging plants the thrower, so the spot must stay safe.</summary>
    private bool BotConsiderThrow(BlastPlayer bot,int start)
    {
        var m=BotMotionFor(bot);
        if(_aiProfile.ThrowCooldown<=0||_roundTimer<m.NextThrowAt)return false;
        if(bot.ActiveBombs>=bot.BombCapacity||bot.PrevA||bot.PrevB||bot.CarryingBombId is not null||bot.CarryingPlayerId is not null)return false;
        // Kick recovery swallows the create edges; Bouncing throws ricochet beyond this forecast.
        if(bot.KickBombId is not null||bot.KickRecoveryRemaining>0||bot.BombType=="bounce")return false;
        if(_aiLastBomb.TryGetValue(bot.Id,out var last)&&_roundTimer-last<=_aiProfile.BombCooldown)return false;
        int pumps=Math.Min(_aiProfile.ThrowPumps,3);
        float setup=pumps*(bot.HasFocus?PowerUpRules.FocusPumpSeconds:PowerUpRules.NormalPumpSeconds)+.2f;
        if(!BotSafe(_aiDanger,start,0,setup+RestHorizon))return false;
        bool due=BotAttackDue(bot);
        // Charging and cooking plant the thrower with a bomb in hand; nothing may be due
        // to burst nearby for that whole setup, or it chains the held bomb.
        if(!BotLaunchClear(bot,null,setup+ThrowHoldSeconds))return false;
        BlastPlayer? target=null;float best=0,flightSeconds=0;
        foreach(var r in _players.Values)
        {
            if(!IsRival(bot.Id,r)||!r.Alive||r.Ghost||r.CarriedById is not null)continue;
            float dx=r.X-bot.X,dz=r.Z-bot.Z,distance=MathF.Sqrt(dx*dx+dz*dz);
            if(distance<ThrowMinDistance||distance>ThrowMaxDistance||Math.Abs(r.Y-bot.Y)>3)continue;
            // One lob at a time per target: several CPUs piling throws onto one downed player
            // would chain knockdowns until it dies.
            if(BotLobInbound(r))continue;
            // Walking up and placing is simpler when the rival is in the open on our level.
            // An overdue attack throws only when the walk is long or sealed: lobbing a
            // cooked bomb at a nearby walker in the open mostly missed.
            bool down=r.StunTimer>.4f;
            bool awkward=Math.Abs(r.Y-bot.Y)>=.9f||BlastGeometry.Occluded(_stage,_softBlocks,bot.X,bot.Y+.8f,bot.Z,r.X,r.Y+.8f,r.Z);
            bool detour=due&&(_aiNeedsBreach||_aiPursuitStart>distance*1.5f+2);
            if(!down&&!awkward&&!detour)continue;
            float ahead=(setup+.75f+distance*.03f)*_aiProfile.ThrowLead;
            var point=new Vector2(r.X,r.Z);
            if(r.StunTimer<=0&&_aiSightings.TryGetValue(r.Id,out var seen))
                point+=new Vector2(seen.VX,seen.VZ)*ahead;
            if(!BotThrowLanding(bot,pumps,point.X,point.Y,out float lx,out float ly,out float lz,out float seconds))continue;
            if(Dist2(lx,lz,point.X,point.Y)>ThrowLandingTolerance*ThrowLandingTolerance)continue;
            float radius=BotThrowRadius(bot,pumps);
            if(BlastGeometry.ThreatensPlayer(_stage,_softBlocks,lx,ly,lz,radius,bot.X,bot.Y,bot.Z,.6f,bot.HasRed))continue;
            if(!BlastGeometry.IncludesPlayerCenterline(_stage,_softBlocks,lx,ly,lz,radius,r.X,r.Y,r.Z,bot.HasRed))continue;
            float value=1+(down?1.5f:0)+(awkward?1:0)+(detour?1:0)-distance*.05f;
            if(value>best){best=value;target=r;flightSeconds=seconds;}
        }
        if(target is null)return false;
        // One deterministic draw per opportunity (from visible state, so replays match); a
        // declined chance waits before the next look instead of retrying every decision.
        if(BotHash(bot,7)%100>=(int)(Math.Min(1,best*_aiProfile.ThrowChance)*100)){m.NextThrowAt=_roundTimer+ThrowRetrySeconds;return false;}
        m.ThrowPhase=BotThrowPhase.Create;m.ThrowTarget=target.Id;m.ThrowFlightSeconds=flightSeconds;m.ThrowPumps=pumps;m.ThrowStarted=_tickCount;
        m.ThrowChargedTick=-1;m.ThrowLastFuse=-1;
        // Per-throw aim error: a fixed offset, so the bot does not chase its own noise.
        float angle=BotHash(bot,11)%360*MathF.PI/180,size=BotHash(bot,13)%1000/1000f*_aiProfile.ThrowAimError;
        m.ThrowErrorX=MathF.Cos(angle)*size;m.ThrowErrorZ=MathF.Sin(angle)*size;
        bot.BotPlacingBomb=false;bot.Input=new InputState(0,0,true,true,false);
        return true;
    }

    private Vector2 BotThrowAim(BlastPlayer bot,BotMotion m,BlastBomb bomb,out bool hasTarget)
    {
        BlastPlayer? target=null;
        if(m.ThrowTarget is not null&&_players.TryGetValue(m.ThrowTarget,out var held)&&held.Alive&&!held.Ghost)target=held;
        else
        {
            float nearest=float.PositiveInfinity;
            foreach(var r in _players.Values)if(IsRival(bot.Id,r)&&r.Alive&&!r.Ghost)
            {float d=Dist2(r.X,r.Z,bot.X,bot.Z);if(d<nearest&&d>ThrowMinDistance*ThrowMinDistance){nearest=d;target=r;}}
            m.ThrowTarget=target?.Id;
        }
        hasTarget=target is not null;
        if(target is null)return new(bot.X+bot.FacingX*6,bot.Z+bot.FacingZ*6);
        var point=BotThrowPoint(target,m.ThrowFlightSeconds)+new Vector2(m.ThrowErrorX,m.ThrowErrorZ);
        if(BotThrowLanding(bot,bomb.Pumps,point.X,point.Y,out _,out _,out _,out float seconds))m.ThrowFlightSeconds=seconds;
        return point;
    }

    /// <summary>No visible blast reaches the first stretch of the flight (toward
    /// <paramref name="aim"/>, or anywhere near the thrower) within <paramref name="soon"/> seconds.</summary>
    private const float LaunchClearSeconds=1.2f,ThrowHoldSeconds=1.6f;
    private bool BotLaunchClear(BlastPlayer bot,Vector2? aim,float soon)
    {
        const float Reach=2.5f;
        int r=(int)MathF.Ceiling(Reach);
        float dx=0,dz=0;
        if(aim is {} a){dx=a.X-bot.X;dz=a.Y-bot.Z;float l=MathF.Sqrt(dx*dx+dz*dz);if(l>.01f){dx/=l;dz/=l;}}
        for(int cx=(int)bot.X-r;cx<=(int)bot.X+r;cx++)for(int cz=(int)bot.Z-r;cz<=(int)bot.Z+r;cz++)
        {
            float ox=cx+.5f-bot.X,oz=cz+.5f-bot.Z;
            if(ox*ox+oz*oz>Reach*Reach)continue;
            // With a known direction, only cells beside the outbound path matter.
            if(aim is not null&&(ox*dx+oz*dz< -.5f||MathF.Abs(ox*dz-oz*dx)>1.2f))continue;
            int cell=_aiGraph.Cell(cx+.5f,cz+.5f,bot.Y);
            if(cell>=0&&_aiDanger.Begin(cell,bot.Id)<soon)return false;
        }
        return true;
    }

    private const float LandingClearance=.6f,BurningLandingClearance=1.5f;
    private Vector2 BotClearThrowAim(BlastPlayer bot,BlastBomb bomb,Vector2 aim,float clearance)
    {
        float radius=bomb.BlastRadius+clearance;
        bool Clear(Vector2 point)=>BotThrowLanding(bot,bomb.Pumps,point.X,point.Y,out float x,out float y,out float z,out _)&&
            !BlastGeometry.ThreatensPlayer(_stage,_softBlocks,x,y,z,bomb.BlastRadius,bot.X,bot.Y,bot.Z,clearance,bomb.IsRed);
        if(Clear(aim))return aim;
        float dx=aim.X-bot.X,dz=aim.Y-bot.Z,length=MathF.Sqrt(dx*dx+dz*dz);
        if(length<.01f){dx=bot.FacingX;dz=bot.FacingZ;length=1;}
        dx/=length;dz/=length;
        // Over the rival along the same line first, then any other open direction.
        for(int turn=0;turn<8;turn++)
        {
            float angle=(turn%2==0?1:-1)*((turn+1)/2)*MathF.PI/4,c=MathF.Cos(angle),s=MathF.Sin(angle);
            float ux=dx*c-dz*s,uz=dx*s+dz*c;
            for(float distance=radius+1;distance<=BombThrowRules.MaxAimRange;distance+=1)
            {var point=new Vector2(bot.X+ux*distance,bot.Z+uz*distance);if(Clear(point))return point;}
        }
        return new(bot.X+dx*BombThrowRules.MaxAimRange,bot.Z+dz*BombThrowRules.MaxAimRange);
    }

    // During the windup, refine the lead with the last projected flight time.
    // A steady course deserves a longer lead than a sudden sidestep.
    private Vector2 BotThrowPoint(BlastPlayer rival,float seconds)
    {
        var point=new Vector2(rival.X,rival.Z);
        if(rival.StunTimer>0||!_aiSightings.TryGetValue(rival.Id,out var seen))return point;
        var lead=point+new Vector2(seen.HeadingX,seen.HeadingZ)*(seconds*_aiProfile.ThrowLead);
        if(lead.X<0||lead.Y<0||lead.X>=_stage.Width||lead.Y>=_stage.Height||_softBlocks.IsAlive((int)lead.X,(int)lead.Y)||
            !_stage.AtHeight((int)lead.X,(int)lead.Y,rival.Y).IsPassable||
            BlastGeometry.Occluded(_stage,_softBlocks,rival.X,rival.Y+.35f,rival.Z,lead.X,rival.Y+.35f,lead.Y))return point;
        return lead;
    }

    private float BotThrowRadius(BlastPlayer bot,int pumps) =>
        (Math.Clamp(bot.FireLevel+pumps,1,pumps>0?PowerUpRules.MaximumMegaFire:PowerUpRules.MaximumNormalFire)*.9f+.4f)*(bot.HasRed?1.25f:1);

    /// <summary>Forecast of a pointer-aimed throw over static scenery, using the authority's
    /// flight step and visible wind. Players and moving bombs can still interrupt it.</summary>
    private bool BotThrowLanding(BlastPlayer bot,int pumps,float tx,float tz,out float x,out float y,out float z,out float seconds)
    {
        _aiFlightSurface??=(fx,fz)=>BombLandingHeight(fx,fz,_aiFlightY);
        _aiFlightKind??=(cx,cz)=>_stage.AtHeight(cx,cz,_aiFlightY).Kind;
        _aiFlightCover??=(cx,cz)=>_softBlocks.IsAlive(cx,cz);
        float dx=tx-bot.X,dz=tz-bot.Z,distance=MathF.Sqrt(dx*dx+dz*dz);
        float apex=bot.Y+BombThrowRules.LaunchHeight+BombThrowRules.AimLiftSpeed*BombThrowRules.AimLiftSpeed/(2*BlastBomb.Gravity);
        float rise=tx>=0&&tz>=0&&tx<_stage.Width&&tz<_stage.Height?StaticBombLandingHeight(tx,tz,apex)-bot.Y:0;
        var velocity=BombThrowRules.AimedVelocity(distance>.001f?dx/distance:bot.FacingX,distance>.001f?dz/distance:bot.FacingZ,
            BombThrowRules.RangeToTarget(distance,rise,pumps),pumps);
        var position=new Vector3(bot.X,bot.Y+BombThrowRules.LaunchHeight,bot.Z);
        float gravity=BombThrowRules.Weight(pumps);
        x=bot.X;y=bot.Y;z=bot.Z;seconds=0;
        for(int tick=1;tick<150;tick++)
        {
            _aiFlightY=position.Y;
            var wind=_stage.Id==BlastStages.BlizzardBattle?BlizzardRules.Wind(_weatherTime+tick*BombThrowRules.SimulationStep,_weatherSeed,_roundNum):Vector2.Zero;
            var flight=BlizzardRules.AdvanceFlight(position,velocity,BombThrowRules.SimulationStep,wind,_aiFlightSurface,_aiFlightKind,_aiFlightCover,false,gravity,_stage);
            float landing=StaticBombLandingHeight(flight.Position.X,flight.Position.Z,position.Y);
            position=flight.Position;velocity=flight.Velocity;
            if(position.Y<=landing)
            {
                x=position.X;y=landing;z=position.Z;seconds=tick*BombThrowRules.SimulationStep;
                if(x<0||z<0||x>=_stage.Width||z>=_stage.Height)return false;
                return !_stage.AtHeight((int)x,(int)z,_aiFlightY).IsElimination;
            }
        }
        return false;
    }

    private int BotHash(BlastPlayer bot,int salt)
    {
        unchecked
        {
            uint h=(uint)(_tickCount*73856093)^(uint)(bot.Slot*19349663)^(uint)(_roundNum*83492791)^(uint)(salt*2654435761u);
            h^=h>>13;h*=0x5bd1e995;h^=h>>15;
            return (int)(h&0x7fffffff);
        }
    }
}
