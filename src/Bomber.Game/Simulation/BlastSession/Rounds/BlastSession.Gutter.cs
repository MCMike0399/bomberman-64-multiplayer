// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
using System.Numerics;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

public sealed partial class BlastSession
{
    private (float X,float Y,float Z)? _gutterIrisLock;

    private bool _gutterIrisFired;

    private bool GutterIrisEligible(BlastPlayer player)=>player.Alive&&!player.Ghost&&!player.PendingRoundStart&&
        player.CarriedById is null&&!player.Airborne&&player.X>=_closedLeft+1&&player.X<_stage.Width-_closedRight-1&&
        player.Z>=1&&player.Z<_stage.Height-1;

    private (float X,float Y,float Z)? GutterIrisTarget()
    {
        int first=(int)(_weatherTime/GutterRules.IrisCycleSeconds)%8;
        (float X,float Y,float Z)? aim=null;
        int bestRank=16;
        foreach(var player in _players.Values)
        {
            if(!GutterIrisEligible(player))continue;
            var cap=GutterRules.SpawnCapAt(player.X,player.Y,player.Z);
            int rank=(player.Slot-first+8)%8+(cap.HasValue?0:8);
            if(rank>=bestRank)continue;
            aim=(player.X,cap.HasValue?GutterRules.CapHeight:player.Y,player.Z);
            bestRank=rank;
        }
        return aim;
    }

    private void UpdateGutterIris()
    {
        float age=_weatherTime%GutterRules.IrisCycleSeconds;
        if(age<GutterRules.IrisChargeAt||age>=GutterRules.IrisImpactAt+GutterRules.IrisSplashSeconds)
        {
            _gutterIrisLock=null;
            _gutterIrisFired=false;
        }
        else if(age<GutterRules.IrisShotAt&&_gutterIrisLock is null)
        {
            _gutterIrisLock=GutterIrisTarget();
            if(_gutterIrisLock is {} cap&&cap.Y==GutterRules.CapHeight)
                Present("gutter-charge",x:cap.X,y:cap.Y,z:cap.Z);
        }
    }

    private void ResolveGutterIris()
    {
        if(_gutterIrisFired||_gutterIrisLock is not {} aim||_weatherTime%GutterRules.IrisCycleSeconds<GutterRules.IrisImpactAt)
            return;
        _gutterIrisFired=true;
        if(aim.Y!=GutterRules.CapHeight)return;

        var impact=new Vector2(aim.X,aim.Z);
        var cap=GutterRules.SpawnCapAt(aim.X,aim.Y,aim.Z);
        if(cap is null)return;

        var inward=Vector2.Normalize(new Vector2(_stage.Width/2f,_stage.Height/2f)-impact);
        foreach(var player in _players.Values)
        {
            if(!GutterIrisEligible(player)||GutterRules.SpawnCapAt(player.X,player.Y,player.Z)!=cap||
                Vector2.DistanceSquared(new(player.X,player.Z),impact)>GutterRules.IrisHitRadius*GutterRules.IrisHitRadius)continue;
            if(player.CarryingPlayerId is {} carriedId&&_players.TryGetValue(carriedId,out var carried))ReleaseHeld(carried,"pressure");
            ClearKick(player);
            ClearThrowAim(player);
            player.Airborne=true;
            // Use ledge-fall recovery so this nudge never becomes a thrown-player stun.
            player.Falling=true;
            player.AirVY=1.9f;
            player.AirVX=inward.X*4.2f;
            player.AirVZ=inward.Y*4.2f;
            Present("gutter-pressure",playerId:player.Id,x:player.X,y:player.Y,z:player.Z);
        }
    }

    private sealed class GutterIrisMessage
    {
        public float x { get; init; }
        public float y { get; init; }
        public float z { get; init; }
        public bool locked { get; init; }
    }

    private object? SnapshotGutterIris()
    {
        var target=_gutterIrisLock??GutterIrisTarget();
        if(target is not {} aim)return null;
        return new GutterIrisMessage { x=aim.X,y=aim.Y,z=aim.Z,locked=_gutterIrisLock.HasValue };
    }

    private float GutterCurrent=>_stage.Id==BlastStages.InTheGutter?GutterRules.Current(_weatherTime,_weatherSeed,_roundNum):0;
    private bool InShallowCurrent(float x,float y,float z)=>_stage.Id==BlastStages.InTheGutter&&
        y<=.05f&&_stage.At((int)MathF.Floor(x),(int)MathF.Floor(z)).Kind==CellKind.Floor;
    private void DriftGutterPlayers(float dt)
    {
        float flow=GutterCurrent*GutterRules.PlayerScale;
        if(flow==0)return;
        foreach(var p in _players.Values)
            if(p.Alive&&!p.Ghost&&p.CarriedById is null&&!p.Airborne&&!p.PendingRoundStart&&InShallowCurrent(p.X,p.Y,p.Z))
                ApplyMoveDelta(p,flow*dt,0,dt);
    }
    private void DriftGutterBomb(BlastBomb bomb,float dt)
    {
        if(InShallowCurrent(bomb.X,BombY(bomb),bomb.Z))DriftGroundBomb(bomb,dt,new Vector2(GutterCurrent,0));
    }
}
