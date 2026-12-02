using Burbuja.Realtime.Abstractions;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

public sealed partial class BlastSession
{
    private const float SeaFirstSurgeDelay=14f,SeaHurrySurgeDelay=.6f,SeaWaveHeight=1.2f;
    private int _seaNextBeacon;
    private int? _seaActiveBeacon;
    private float _seaSurgeAge,_seaSurgeDelay;

    private void ResetSeaSurge()
    {
        _seaActiveBeacon=null;
        _seaSurgeAge=0;
        _seaSurgeDelay=SeaFirstSurgeDelay;
        _seaNextBeacon=(int)(unchecked((uint)(_weatherSeed+_roundNum-1))%LostAtSeaRules.BeaconCount);
    }

    private void TickSeaSurge(ISessionContext context,float dt)
    {
        if(_seaActiveBeacon is not int beaconIndex)
        {
            _seaSurgeDelay-=dt;
            if(_seaSurgeDelay>0)return;
            _seaActiveBeacon=_seaNextBeacon;
            _seaNextBeacon=(_seaNextBeacon+1)%LostAtSeaRules.BeaconCount;
            _seaSurgeAge=0;
            var beacon=LostAtSeaRules.Beacons[_seaActiveBeacon.Value];
            Present("sea-surge-warning",x:beacon.X+.5f,z:beacon.Z+.5f);
            return;
        }

        float previousAge=_seaSurgeAge;
        _seaSurgeAge+=dt;
        if(_seaSurgeAge>=LostAtSeaRules.WarningSeconds+LostAtSeaRules.WashSeconds)
        {
            _seaActiveBeacon=null;
            _seaSurgeDelay=_phase==RoundPhase.Hurry?Math.Clamp((_roundSeconds-_roundTimer)*.11f,3.6f,6.5f):SeaFirstSurgeDelay;
            return;
        }
        if(previousAge>=LostAtSeaRules.WarningSeconds||_seaSurgeAge<LostAtSeaRules.WarningSeconds)return;

        var source=LostAtSeaRules.Beacons[beaconIndex];
        Present("sea-surge-impact",x:source.X+.5f,z:source.Z+.5f);
        foreach(var player in _players.Values)
        {
            if(!player.Alive||player.Ghost||player.PendingRoundStart||player.CarriedById is not null||
                player.Y>SeaWaveHeight||!source.Zone.Contains(player.X,player.Z))continue;
            if(_phase==RoundPhase.Hurry)HitPlayer(context,player,"sea-surge");
            else KnockDown(player,.8f,"sea-surge",null,null);
        }
    }

    private object? SnapshotSeaSurge()=>_seaActiveBeacon is int beacon&&_phase is RoundPhase.Fight or RoundPhase.Hurry
        ?new {beacon,age=_seaSurgeAge}:null;

    private bool SeaSurgeThreatAt(float x,float z,float y,float enter,float leave)
    {
        if(_seaActiveBeacon is not int beacon||y>SeaWaveHeight)return false;
        float impact=LostAtSeaRules.WarningSeconds-_seaSurgeAge;
        return enter<=impact+.14f&&leave>=impact-.14f&&LostAtSeaRules.Beacons[beacon].Zone.Contains(x,z);
    }
}
