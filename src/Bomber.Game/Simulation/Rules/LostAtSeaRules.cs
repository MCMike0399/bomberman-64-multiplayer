namespace Bomber.Game.Simulation.Rules;

/// <summary>Planar deck markings, traction and the footprint announced by each salvage beacon.</summary>
public static class LostAtSeaRules
{
    public const float WarningSeconds=3.2f,WashSeconds=.62f;
    public const int BeaconCount=4;

    public readonly record struct DeckArea(float Left,float Back,float Right,float Front)
    {
        public bool Contains(float x,float z)=>x>=Left&&x<Right&&z>=Back&&z<Front;
    }

    public readonly record struct Beacon(int X,int Z,DeckArea Tread,DeckArea Zone);

    private static readonly Beacon[] DeckBeacons=
    [
        new(6,6,new(3,4,8,6),new(1,1,12,12)),
        new(14,6,new(15,3,17,8),new(9,1,20,12)),
        new(14,14,new(13,15,18,17),new(9,9,20,20)),
        new(6,14,new(4,13,6,18),new(1,9,12,20)),
    ];

    public static ReadOnlySpan<Beacon> Beacons=>DeckBeacons;

    public static bool OnTread(float x,float z)
    {
        foreach(var beacon in DeckBeacons)
            if(beacon.Tread.Contains(x,z))return true;
        return false;
    }
}
