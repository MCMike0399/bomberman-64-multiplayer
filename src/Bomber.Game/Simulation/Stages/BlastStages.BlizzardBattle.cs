// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
namespace Bomber.Game.Simulation.Stages;

public static partial class BlastStages
{
    public const string BlizzardBattle="blizzard-battle";

    private static StageLayout BuildBlizzardBattle(bool expanded = false)
    {
        int size=expanded ? 23 : 19;
        int mid=size/2, edge=size-2;
        var cells=Fill(size,size,CellDef.Floor0);
        for(int n=0;n<size;n++)
        {
            cells[0,n]=cells[size-1,n]=new CellDef{Kind=CellKind.Pillar,ObstacleHeight=2.2f};
            cells[n,0]=new CellDef{Kind=CellKind.Pillar,ObstacleHeight=1.05f};
            // Low near rim keeps the whole court readable from the battle camera.
            cells[n,size-1]=new CellDef{Kind=CellKind.Pillar,ObstacleHeight=.35f};
        }
        // Sample each quadrant independently. Only the perimeter loop and
        // central cross are reserved; individual spires are never mirrored.
        return new StageLayout
        {
            Id=BlizzardBattle,Name="Blizzard Battle",Width=size,Height=size,Cells=cells,
            Spawns=[(2,2),(edge-1,2),(2,edge-1),(edge-1,edge-1),
                (mid,1),(mid,edge),(1,mid-1),(edge,mid+1)],
            SoftBlockDensity=1,MaxSoftBlocks=expanded ? 96 : 64,OpeningCoverPerSpawn=0,SoftBlockHeight=1.3f,
            CoverAreas=[new("northwest-bank",.25,1,mid-1,1,mid-1),new("northeast-bank",.25,mid+1,edge,1,mid-1),
                new("southwest-bank",.25,1,mid-1,mid+1,edge),new("southeast-bank",.25,mid+1,edge,mid+1,edge)],
            ClearCells=Enumerable.Range(1,edge).SelectMany(x=>Enumerable.Range(1,edge).Select(z=>(X:x,Z:z)))
                .Where(c=>c.X==1 || c.X==mid || c.X==edge || c.Z==1 || c.Z==mid || c.Z==edge).ToHashSet(),
        };
    }
}
