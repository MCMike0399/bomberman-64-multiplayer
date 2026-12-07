// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
using System.Numerics;

namespace Bomber.Game.Simulation.Rules;

/// <summary>Public deterministic shallow-water flow. Speeds/intervals are Blast Circuit tuning.</summary>
public static class GutterRules
{
    public const float CycleSeconds=8;
    public const float CurrentSpeed=2.25f;
    public const float PlayerScale=.75f;
    public const float IrisCycleSeconds=9;
    public const float IrisChargeAt=4.5f;
    public const float IrisShotAt=5.75f;
    public const float IrisShotSeconds=.19f;
    public const float IrisHitRadius=.55f;
    public const float IrisSplashSeconds=.28f;
    public const float IrisImpactAt=IrisShotAt+IrisShotSeconds;
    public const float CapHeight=2;
    private static readonly (int X,int Z)[] Caps=[(4,4),(15,4),(4,15),(15,15)];
    public static ReadOnlySpan<(int X,int Z)> SpawnCaps=>Caps;
    public static Vector2? SpawnCapAt(float x,float y,float z)
    {
        if(Math.Abs(y-CapHeight)>.05f)return null;
        foreach(var cap in SpawnCaps)
            if(x>=cap.X&&x<cap.X+2&&z>=cap.Z&&z<cap.Z+2)return new Vector2(cap.X+1,cap.Z+1);
        return null;
    }

    public static float Current(float seconds,int seed,int round)
    {
        int cycle=(int)(Math.Max(0,seconds)/CycleSeconds);
        uint hash=unchecked((uint)(seed*374761393+round*668265263));
        hash=(hash^(hash>>13))*1274126177u;hash^=hash>>16;
        int startDirection=hash%3==1?1:-1;
        int state=cycle%3;
        float age=seconds-cycle*CycleSeconds;
        float envelope=Math.Clamp(age/.5f,0,1)*Math.Clamp((CycleSeconds-age)/.5f,0,1);
        return state==2?0:(state==0?startDirection:-startDirection)*CurrentSpeed*envelope;
    }
}
