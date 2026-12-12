using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

public sealed partial class BlastSession
{
    private sealed class BotMotion
    {
        public float X,Z,Elapsed,IdleX,IdleZ,IdleElapsed,RecoveryX,RecoveryZ;
        public int Waypoint=-1,Avoid=-1,AvoidUntil,Roam=-1,RoamUntil,RoamSequence,RecoveryUntil,RecoveryReversals;
        public int StepFrom=-1,StepTo=-1,StepUntil;
        public int LastCell=-1,PreviousCell=-1,Reversals,BoredA=-1,BoredB=-1,BoredUntil;
        // Lobbed attack in progress (see BotThrows).
        public BotThrowPhase ThrowPhase;
        public string? ThrowTarget;
        public int ThrowPumps,ThrowStarted,ThrowChargedTick=-1;
        public float ThrowLastFuse=-1,NextThrowAt,ThrowErrorX,ThrowErrorZ,ThrowFlightSeconds=.9f;
    }
    private readonly Dictionary<string,BotMotion> _botMotion=new(StringComparer.Ordinal);
    private void BotResetNavigation()=>_botMotion.Clear();
    private BotMotion BotMotionFor(BlastPlayer bot)
    {
        if(!_botMotion.TryGetValue(bot.Id,out var motion))
            _botMotion[bot.Id]=motion=new BotMotion {X=bot.X,Z=bot.Z,IdleX=bot.X,IdleZ=bot.Z};
        return motion;
    }
    private void BotTrackWaypoint(BlastPlayer bot,int waypoint)
    {
        var motion=BotMotionFor(bot);
        if(motion.Waypoint!=waypoint)motion.RecoveryReversals=0;
        motion.Waypoint=waypoint;
    }
    private bool BotAvoidsCell(BlastPlayer bot,int cell)
    {
        var motion=BotMotionFor(bot);
        return motion.Avoid==cell&&_tickCount<motion.AvoidUntil;
    }
    private void BotObserveProgress(BlastPlayer bot,float dt)
    {
        var motion=BotMotionFor(bot);
        // A kick plant, carried state or stun is an intentional movement pause.
        // Start a fresh observation after it instead of banning its valid route.
        if(bot.StunTimer>0||bot.CarriedById is not null||bot.Airborne||bot.KickWindupRemaining>0||bot.KickRecoveryRemaining>0)
        {motion.X=bot.X;motion.Z=bot.Z;motion.Elapsed=0;motion.IdleElapsed=0;motion.IdleX=bot.X;motion.IdleZ=bot.Z;motion.Roam=-1;return;}
        if(Dist2(bot.X,bot.Z,motion.IdleX,motion.IdleZ)>.12f*.12f)
        {motion.IdleElapsed=0;motion.IdleX=bot.X;motion.IdleZ=bot.Z;}
        else motion.IdleElapsed+=dt;
        if(bot.Input.Length<.001f){motion.X=bot.X;motion.Z=bot.Z;motion.Elapsed=0;return;}
        motion.Elapsed+=dt;
        if(motion.Elapsed<.6f)return;
        if(Dist2(bot.X,bot.Z,motion.X,motion.Z)<.12f*.12f&&motion.Waypoint>=0&&motion.Waypoint!=_aiGraph.Cell(bot.X,bot.Z,bot.Y))
        {
            // Forget only the failed next waypoint, for a finite interval. The usual
            // timed-danger search chooses an alternate legal edge or waits safely.
            BotRejectWaypoint(bot,motion);
        }
        motion.X=bot.X;motion.Z=bot.Z;motion.Elapsed=0;
    }
    private void BotRejectWaypoint(BlastPlayer bot,BotMotion motion)
    {
        motion.Avoid=motion.Waypoint;motion.AvoidUntil=_tickCount+45;
        bot.BotThinkTimer=0;bot.BotPlacingBomb=false;
    }
    /// <summary>Finish a started one-cell step while it stays open and safe. Danger
    /// still preempts it through the urgent escape branch, which bypasses this.</summary>
    private int BotFinishStep(BlastPlayer bot,int start,int waypoint)
    {
        var motion=BotMotionFor(bot);
        if(motion.StepFrom==start&&motion.StepTo>=0&&motion.StepTo!=waypoint&&_tickCount<motion.StepUntil&&
            BotOpen(motion.StepTo,start,bot,_aiDanger)&&BotSafe(_aiDanger,motion.StepTo,0,RestHorizon))
            return motion.StepTo;
        if(waypoint>=0&&waypoint!=start&&(motion.StepFrom!=start||motion.StepTo!=waypoint))
        {motion.StepFrom=start;motion.StepTo=waypoint;motion.StepUntil=_tickCount+StepCommitTicks;}
        return waypoint;
    }
    // About two cell traversals at ordinary speed, including the turn alignment.
    private const int StepCommitTicks=15,ReversalLimit=3,BoredTicks=60;
    /// <summary>Count returns to the cell left one move ago. Two CPUs keeping their
    /// distance can mirror each other across one boundary indefinitely; after a few
    /// reversals without a bomb, both cells lose their appeal as goals for a while.</summary>
    private void BotNoteCell(BlastPlayer bot,int cell)
    {
        var motion=BotMotionFor(bot);
        if(cell==motion.LastCell)return;
        motion.Reversals=cell==motion.PreviousCell?motion.Reversals+1:0;
        motion.PreviousCell=motion.LastCell;motion.LastCell=cell;
        if(motion.Reversals<ReversalLimit)return;
        motion.BoredA=cell;motion.BoredB=motion.PreviousCell;motion.BoredUntil=_tickCount+BoredTicks;motion.Reversals=0;
        // Choose afresh, then hold that choice (see BotSearch) for the whole interval.
        _aiCommittedGoals.Remove(bot.Id);
    }
    private bool BotBored(BlastPlayer bot)=>_tickCount<BotMotionFor(bot).BoredUntil;
    /// <summary>A body pressed against an obstacle on a cell boundary flickers between
    /// two cells, and every decision then plans from the other side. Keep the previous
    /// cell until the body is clearly past its edge.</summary>
    private int BotStableCell(BlastPlayer bot,int cell)
    {
        int last=BotMotionFor(bot).LastCell;
        if(last<0||last==cell||Math.Abs(_aiGraph.Height[last]-_aiGraph.Height[cell])>=.5f)return cell;
        // Keep the normal tolerance while following the planned step.
        // A sidestep into a different cell must not re-center through
        // a bomb the owner has already left.
        if(_aiDanger.BombOwners[last]==bot.Id&&BotMotionFor(bot).Waypoint!=cell)
            foreach(var bomb in _bombs)
                if(bomb.OwnerId==bot.Id&&!bomb.OwnerMayLeave&&!bomb.Exploded&&bomb.State==BombState.Resting&&
                    _aiGraph.Cell(bomb.X,bomb.Z,BombY(bomb))==last)return cell;
        float x=_aiGraph.X(last),z=_aiGraph.Z(last);
        return bot.X>x-CellHysteresis&&bot.X<x+1+CellHysteresis&&bot.Z>z-CellHysteresis&&bot.Z<z+1+CellHysteresis?last:cell;
    }
    private const float CellHysteresis=.12f;
    private void BotNoteBomb(BlastPlayer bot)=>BotMotionFor(bot).Reversals=0;
    private bool BotBoredWith(BlastPlayer bot,int cell)
    {
        var motion=BotMotionFor(bot);
        return _tickCount<motion.BoredUntil&&(cell==motion.BoredA||cell==motion.BoredB);
    }
    private int BotIdleWaypoint(BlastPlayer bot,int start,int waypoint)
    {
        var motion=BotMotionFor(bot);
        if(waypoint!=start&&waypoint>=0)return waypoint;
        if(!BotSafe(_aiDanger,start,0,.5f))return waypoint;
        if(motion.Roam>=0&&_tickCount<motion.RoamUntil&&BotOpen(motion.Roam,start,bot,_aiDanger)&&BotSafe(_aiDanger,motion.Roam,0,RestHorizon))return motion.Roam;
        if(motion.IdleElapsed<.9f)return waypoint;
        // Local tactical optima can produce a permanent neutral input even with
        // open terrain. Take a bounded safe step, then reconsider the visible goals.
        for(int d=0;d<4;d++)
        {
            int next=_aiGraph.Edges[start*4+((d+bot.Slot+motion.RoamSequence)%4)];
            if(next<0||!BotOpen(next,start,bot,_aiDanger)||!BotSafe(_aiDanger,next,0,RestHorizon))continue;
            motion.Roam=next;motion.RoamUntil=_tickCount+18;motion.RoamSequence++;
            motion.IdleElapsed=0;
            return next;
        }
        return waypoint;
    }

    private bool BotDirectionMoves(BlastPlayer bot,int start,float dx,float dz)
    {
        // Probe the same axis-separated collision checks as ordinary authority
        // movement. A graph edge can be open while an off-center body cannot turn.
        // This input persists until the next steering reaction. A one-tick
        // probe let recovery sidesteps walk off narrow stairs before replanning.
        float step=(PlayerSpeed*bot.StatusSpeed)*_aiSteeringInterval,x=bot.X,z=bot.Z;
        if(!CollidesWithSolid(x+dx*step,z,bot))x+=dx*step;
        if(!CollidesWithSolid(x,z+dz*step,bot))z+=dz*step;
        float minimumProgress=step*MathF.Sqrt(dx*dx+dz*dz)*.1f;
        if(Dist2(x,z,bot.X,bot.Z)<minimumProgress*minimumProgress)return false;
        if(BotSteersIntoBlast(bot,x,z))return false;
        foreach(var other in _players.Values)
        {
            if(other.Id==bot.Id||!HasBody(other)||Math.Abs(other.Y-bot.Y)>=HeadHeight-.05f)continue;
            float before=Dist2(bot.X,bot.Z,other.X,other.Z),after=Dist2(x,z,other.X,other.Z);
            if(after<(PlayerRadius*2+.01f)*(PlayerRadius*2+.01f)&&after<before-.00001f)return false;
        }
        int next=_aiGraph.Cell(x,z,bot.Y);
        if(next<0)return false;
        // An escape crosses threatened cells before the fuse; requiring a safe
        // destination for the entire horizon here contradicts the timed route.
        // The planned waypoint already passed the planner's timed transit check;
        // demanding the whole horizon again rejected it and the bot sidestepped,
        // re-centered and sidestepped again beside every lingering threat.
        float horizon=BotSafe(_aiDanger,start,0,RestHorizon)?RestHorizon:.4f;
        bool planned=next==BotMotionFor(bot).Waypoint;
        if(planned)horizon=Math.Min(horizon,BotStepSeconds(bot)+TightTransitMargin);
        if(next==start)return true;
        if(!BotOpen(next,start,bot,_aiDanger))return false;
        // Never refuse a planned step to a cell that burns no sooner than this one:
        // a doomed bot otherwise jittered in place instead of taking its best chance.
        return BotSafe(_aiDanger,next,0,horizon)||planned&&_aiDanger.Begin(next,bot.Id)>=_aiDanger.Begin(start,bot.Id);
    }

    private bool BotSteersIntoBlast(BlastPlayer bot,float x,float z)
    {
        // A step can reach the blast rim before the next reaction without leaving its graph cell.
        const float tickSeconds = BombThrowRules.SimulationStep;
        int ticks = (int)MathF.Round(_aiSteeringInterval / tickSeconds);
        bool Enters(float bx,float by,float bz,float radius,SoftBlockGrid cover,bool red,float begin,float end)
        {
            if(BlastGeometry.HitsPlayer(_stage,cover,bx,by,bz,radius,bot.X,bot.Y,bot.Z,red))
                return end>tickSeconds&&Dist2(x,z,bx,bz)<Dist2(bot.X,bot.Z,bx,bz)&&
                    BlastGeometry.HitsPlayer(_stage,cover,bx,by,bz,radius,x,bot.Y,z,red);

            for(int tick=1;tick<=ticks;tick++)
            {
                float time=tick*tickSeconds;
                if(time>=end)break;
                if(time<begin)continue;
                float fraction=(float)tick/ticks;
                float px=bot.X+(x-bot.X)*fraction,pz=bot.Z+(z-bot.Z)*fraction;
                if(BlastGeometry.HitsPlayer(_stage,cover,bx,by,bz,radius,px,bot.Y,pz,red))return true;
            }
            return false;
        }

        foreach(var hazard in _hazards)
            if(Enters(hazard.X,hazard.Y,hazard.Z,hazard.Radius,hazard.CoverAtIgnition,hazard.IsRed,0,hazard.LifeTimer))return true;
        // Once inside a fuse's reach, leave time to react again and get back out.
        float escapeWindow=2*_aiSteeringInterval;
        foreach(var bomb in _bombs)
            if(!bomb.Exploded&&bomb.State==BombState.Resting&&!bomb.IsRemote&&bomb.FuseTimer<=escapeWindow&&
                Enters(bomb.X,BombY(bomb),bomb.Z,bomb.BlastRadius,_softBlocks,bomb.IsRed,bomb.FuseTimer,float.PositiveInfinity))return true;
        return false;
    }

    private InputState BotUnblockedInput(BlastPlayer bot,int start,InputState desired)
    {
        var motion=BotMotionFor(bot);
        // A held sidestep must not override a reversed plan: a stale recovery
        // walked an escaping bot back into a kicked bomb's lane.
        if(_tickCount<motion.RecoveryUntil&&motion.RecoveryX*desired.X+motion.RecoveryZ*desired.Z>=0&&
            BotDirectionMoves(bot,start,motion.RecoveryX,motion.RecoveryZ))
            return new InputState(motion.RecoveryX,motion.RecoveryZ,false,false,false);
        if(desired.Length<.001f||BotDirectionMoves(bot,start,desired.X,desired.Z))
        {motion.RecoveryReversals=0;return desired;}
        float best=float.NegativeInfinity,bx=0,bz=0;
        for(int d=0;d<8;d++)
        {
            float angle=(d+bot.Slot)*MathF.PI/4,x=MathF.Cos(angle),z=MathF.Sin(angle);
            if(!BotDirectionMoves(bot,start,x,z))continue;
            float score=x*desired.X+z*desired.Z;
            if(score>best){best=score;bx=x;bz=z;}
        }
        if(!float.IsFinite(best))return default;
        // A blocked turn can alternate between movable diagonals inside one cell.
        // Periodic displacement samples alone do not recognize that loop.
        if(_tickCount>=motion.RecoveryUntil)motion.RecoveryReversals=0;
        else if(motion.RecoveryX*bx+motion.RecoveryZ*bz<-.5f&&++motion.RecoveryReversals>=ReversalLimit&&
            motion.Waypoint>=0&&motion.Waypoint!=start&&BotSafe(_aiDanger,start,0,RestHorizon))
        {
            BotRejectWaypoint(bot,motion);
            motion.RecoveryUntil=motion.RecoveryReversals=0;
            return default;
        }
        motion.RecoveryX=bx;motion.RecoveryZ=bz;motion.RecoveryUntil=_tickCount+12;
        return new InputState(bx,bz,false,false,false);
    }

}
