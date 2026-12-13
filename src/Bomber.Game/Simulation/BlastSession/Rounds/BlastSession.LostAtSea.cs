using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

public sealed partial class BlastSession
{
    private const float SeaFirstSurgeDelay=14f,SeaHurrySurgeDelay=.6f,SeaWaveHeight=1.2f;
    private int _seaNextBeacon,_seaSurgeNumber;
    private int? _seaActiveBeacon;
    private bool _seaSwellSet,_seaBlastAtImpact;
    private float _seaSurgeAge,_seaSurgeDelay;

    private void ResetSeaSurge()
    {
        _seaActiveBeacon=null;
        _seaSwellSet=false;
        _seaSurgeNumber=0;
        _seaSurgeAge=0;
        _seaSurgeDelay=SeaFirstSurgeDelay;
        _seaNextBeacon=(int)(unchecked((uint)(_weatherSeed+_roundNum-1))%LostAtSeaRules.BeaconCount);
    }

    private void TickSeaSurge(float dt,float timeLeft)
    {
        if(_seaActiveBeacon is not int beaconIndex)
        {
            _seaSurgeDelay-=dt;
            if (_seaSurgeDelay > 0 ||
                (_phase == RoundPhase.Hurry && timeLeft <= LostAtSeaRules.WarningSeconds + dt)) return;
            _seaActiveBeacon=_seaNextBeacon;
            _seaSwellSet=LostAtSeaRules.IsSwellSet(_seaSurgeNumber++);
            _seaNextBeacon=(_seaNextBeacon+1)%LostAtSeaRules.BeaconCount;
            _seaSurgeAge=0;
            foreach(int index in SeaStruckBeacons(_seaActiveBeacon.Value,_seaSwellSet))
            {
                var beacon=LostAtSeaRules.Beacons[index];
                Present("sea-surge-warning",x:beacon.X+.5f,z:beacon.Z+.5f,reason:_seaSwellSet?"swell-set":null);
            }
            return;
        }

        float previousAge=_seaSurgeAge;
        _seaSurgeAge+=dt;
        if(_seaSurgeAge>=LostAtSeaRules.WarningSeconds+LostAtSeaRules.WashSeconds)
        {
            _seaActiveBeacon=null;
            _seaSwellSet=false;
            _seaSurgeDelay = _phase == RoundPhase.Hurry
                ? Math.Clamp(timeLeft * .11f, 3.6f, 6.5f)
                : SeaFirstSurgeDelay;
            return;
        }
        if(previousAge>=LostAtSeaRules.WarningSeconds||_seaSurgeAge<LostAtSeaRules.WarningSeconds)return;

        _seaBlastAtImpact=_phase==RoundPhase.Hurry;
        foreach(int index in SeaStruckBeacons(beaconIndex,_seaSwellSet))
        {
            var source=LostAtSeaRules.Beacons[index];
            if(_seaBlastAtImpact)
            {
                var zone=source.Zone;
                Present("sea-surge-blast",x:(zone.Left+zone.Right)/2,z:(zone.Back+zone.Front)/2);
            }
            else Present("sea-surge-impact",x:source.X+.5f,z:source.Z+.5f);
        }
        bool treadsBrace=!_seaBlastAtImpact;
        foreach(var player in _players.Values)
        {
            if(!player.Alive||player.Ghost||player.PendingRoundStart)continue;
            if(treadsBrace&&(player.CarriedById is not null||player.Y>SeaWaveHeight))continue;
            if(LostAtSeaRules.StrikingBeacon(beaconIndex,swellSet:_seaSwellSet,treadsBrace:treadsBrace,player.X,player.Z) is null)
            {
                // Rubber treads inside a flooded sector brace the players standing on them.
                if(treadsBrace&&LostAtSeaRules.StrikingBeacon(beaconIndex,swellSet:_seaSwellSet,treadsBrace:false,player.X,player.Z) is not null)
                    Present("sea-surge-brace",playerId:player.Id,x:player.X,y:player.Y,z:player.Z);
                continue;
            }
            if(treadsBrace)KnockDown(player,.8f,"sea-surge",null,null);
            else
            {
                // A sector blast owns the marked footprint, including a carrier and rider.
                if(player.CarriedById is not null)ReleaseHeld(player,"sea-surge-blast");
                Eliminate(null,player,"sea-surge-blast");
            }
        }
        // The wash carries free bombs on the glass toward the middle of the court.
        // They then use the ordinary rolling path, so braking, collisions and fuses
        // still apply. Rim and tread bombs stay where their owners planned around them.
        foreach(var bomb in _bombs)
        {
            if(bomb.Exploded||bomb.State!=BombState.Resting||!SlipperyGlassRules.OnGlass(_stage,bomb.X,bomb.Z,BombY(bomb))||
                LostAtSeaRules.StrikingBeacon(beaconIndex,swellSet:_seaSwellSet,treadsBrace:treadsBrace,bomb.X,bomb.Z) is not int source)continue;
            var inward=LostAtSeaRules.Inward(source);
            LaunchKickedBomb(bomb,inward.X*LostAtSeaRules.WashBombSpeed,inward.Y*LostAtSeaRules.WashBombSpeed,null);
            PresentBomb("sea-surge-bomb",bomb,null,LostAtSeaRules.WashBombSpeed);
        }
    }

    private static IEnumerable<int> SeaStruckBeacons(int beacon,bool swellSet)
    {
        yield return beacon;
        if(swellSet)yield return LostAtSeaRules.Partner(beacon);
    }

    // A live warning upgrades when Hurry starts. An impact already resolved as a
    // wave stays a wave for the rest of its animation.
    private bool SeaSurgeBlasts=>_seaSurgeAge<LostAtSeaRules.WarningSeconds?_phase==RoundPhase.Hurry:_seaBlastAtImpact;

    private sealed class SeaSurgeMessage
    {
        public int beacon { get; init; }
        public float age { get; init; }
        public bool twin { get; init; }
        public bool brace { get; init; }
    }

    private object? SnapshotSeaSurge()=>_seaActiveBeacon is int beacon&&_phase is RoundPhase.Fight or RoundPhase.Hurry
        ?new SeaSurgeMessage { beacon=beacon,age=_seaSurgeAge,twin=_seaSwellSet,brace=!SeaSurgeBlasts }:null;

    // CPUs evacuate the whole marked footprint, tread included. Routing onto a
    // brace point led them into crowded dead ends and inverted the Hard/Medium
    // tournament order; a CPU caught on a tread still braces against ordinary waves.
    private bool SeaSurgeThreatAt(float x,float z,float y,float enter,float leave)
    {
        if(_seaActiveBeacon is not int beacon||!SeaSurgeBlasts&&y>SeaWaveHeight)return false;
        float impact=LostAtSeaRules.WarningSeconds-_seaSurgeAge;
        return enter<=impact+.14f&&leave>=impact-.14f&&LostAtSeaRules.StrikingBeacon(beacon,swellSet:_seaSwellSet,treadsBrace:false,x,z) is not null;
    }
}
