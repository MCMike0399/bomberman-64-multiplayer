// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
using Bomber.Game.Simulation.Rules;

namespace Bomber.Game.Simulation.Stages;

public static partial class BlastStages
{
    public const string LostAtSea="lost-at-sea";

    private static StageLayout BuildLostAtSea()
    {
        const int size=21;
        var cells=Fill(size,size,CellDef.Floor0);
        for(int n=0;n<size;n++)
            cells[n,0]=cells[n,size-1]=cells[0,n]=cells[size-1,n]=new(){Kind=CellKind.Pillar,ObstacleHeight=.55f};
        foreach(var beacon in LostAtSeaRules.Beacons)
            cells[beacon.X,beacon.Z]=new(){Kind=CellKind.Pillar,ObstacleHeight=2.1f};
        var clear=Enumerable.Range(1,19).SelectMany(n=>new[]{(3,n),(17,n),(n,3),(n,17),(10,n),(n,10)}).ToHashSet();
        for(int x=3;x<size-3;x++)for(int z=3;z<size-3;z++)
            if(LostAtSeaRules.OnTread(x+.5f,z+.5f))clear.Add((x,z));
        return new StageLayout
        {
            Id=LostAtSea,Name="Lost at Sea",Width=size,Height=size,Cells=cells,
            Spawns=[(2,2),(18,2),(2,18),(18,18),(10,2),(2,10),(18,10),(10,18)],
            SoftBlockDensity=1,MaxSoftBlocks=32,OpeningCoverPerSpawn=0,
            CoverAreas=[new("northwest-cargo",.25,5,9,5,9),new("northeast-cargo",.25,11,15,5,9),
                new("southwest-cargo",.25,5,9,11,15),new("southeast-cargo",.25,11,15,11,15)],
            ClearCells=clear
        };
    }
}
