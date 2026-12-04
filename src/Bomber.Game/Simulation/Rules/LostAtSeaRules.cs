using System.Numerics;

namespace Bomber.Game.Simulation.Rules;

/// <summary>Planar deck markings, traction and the footprint announced by each salvage beacon.</summary>
public static class LostAtSeaRules
{
    public const float WarningSeconds=3.2f,WashSeconds=.62f;
    public const int BeaconCount=4;
    /// <summary>The opening lap announces one sector at a time. Afterwards every
    /// other surge is a swell set that also floods the diagonally opposite sector.</summary>
    public const int SingleSurgesBeforeSwellSets=4;
    /// <summary>Launch speed of a free glass bomb caught by the wash, in cells per
    /// second. Glass braking carries it about ten cells unless it reaches the rim.</summary>
    public const float WashBombSpeed=6f;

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

    /// <summary>Whether the zero-based surge number within a round floods two sectors.</summary>
    public static bool IsSwellSet(int surgeNumber)=>surgeNumber>=SingleSurgesBeforeSwellSets&&surgeNumber%2==0;

    /// <summary>The diagonally opposite sector that joins a swell set.</summary>
    public static int Partner(int beacon)=>(beacon+2)%BeaconCount;

    /// <summary>Unit direction from a beacon's corner toward the middle of the court.</summary>
    public static Vector2 Inward(int beacon)
    {
        var source=DeckBeacons[beacon];
        return Vector2.Normalize(new(source.X<10?1:-1,source.Z<10?1:-1));
    }

    /// <summary>The flooding sector that reaches a deck point, or null where the wash
    /// misses it. Ordinary surges spare anything on a rubber tread; Hurry's surges
    /// do not. Where a swell set's two footprints overlap, the nearer beacon owns
    /// the point.</summary>
    public static int? StrikingBeacon(int beacon,bool swellSet,bool treadsBrace,float x,float z)
    {
        if(treadsBrace&&OnTread(x,z))return null;
        bool primary=DeckBeacons[beacon].Zone.Contains(x,z);
        if(!swellSet)return primary?beacon:null;
        int partner=Partner(beacon);
        bool secondary=DeckBeacons[partner].Zone.Contains(x,z);
        if(primary&&secondary)return Distance2(beacon,x,z)<=Distance2(partner,x,z)?beacon:partner;
        return primary?beacon:secondary?partner:null;
    }

    private static float Distance2(int beacon,float x,float z)
    {
        float dx=DeckBeacons[beacon].X+.5f-x,dz=DeckBeacons[beacon].Z+.5f-z;
        return dx*dx+dz*dz;
    }
}
