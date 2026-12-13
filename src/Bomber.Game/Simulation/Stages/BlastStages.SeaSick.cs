// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
namespace Bomber.Game.Simulation.Stages;

public static partial class BlastStages
{
    public const string SeaSick="sea-sick";

    // A pirate deck with one central mast and two shorter forward posts.
    // Side galleries and eight starts are original expansion tuning. Rocking is
    // presentation only: there is no current, ice, drift or altered gravity.
    private static StageLayout BuildSeaSick(bool compact = false)
    {
        const int width=19;
        int depth=compact ? 15 : 19, mid=depth/2, stair=compact ? 3 : 4;
        int aft=depth-1-stair;
        var cells=Fill(width,depth,CellDef.Floor0);
        for(int x=0;x<width;x++)for(int z=0;z<depth;z++)
        {
            bool gallery=x is <=2 or >=16;
            if(gallery)cells[x,z]=CellDef.Floor1;
            if(x is 0 or 18||z==0||z==depth-1)
                cells[x,z]=new CellDef{Kind=CellKind.Pillar,Tier=gallery?1:0,ObstacleHeight=.5f};
        }
        foreach(int z in new[]{stair,stair+1,aft-1,aft})
        {
            cells[3,z]=CellDef.Ramp0To1(-1,0);
            cells[15,z]=CellDef.Ramp0To1(1,0);
        }
        cells[9,mid-1]=new CellDef{Kind=CellKind.Pillar,ObstacleHeight=5.2f};
        cells[5,mid+2]=cells[13,mid+2]=new CellDef{Kind=CellKind.Pillar,ObstacleHeight=1.4f};
        return new StageLayout
        {
            Id=SeaSick,Name="Sea Sick",Width=width,Height=depth,Cells=cells,
            Spawns=[(4,2),(14,2),(4,depth-3),(14,depth-3),(1,stair),(17,stair),(1,aft),(17,aft)],
            SoftBlockDensity=1,MaxSoftBlocks=compact ? 28 : 48,OpeningCoverPerSpawn=1,
            CoverAreas=[new("port-forward",.25,4,8,2,mid-1),new("starboard-forward",.25,10,14,2,mid-1),
                new("port-aft",.25,4,8,mid+1,depth-3),new("starboard-aft",.25,10,14,mid+1,depth-3)],
            // On the shorter deck the stairs end one row earlier. Leave a full
            // escape lane from each corner beyond the opening fireball radius.
            ClearCells=Enumerable.Range(1,width-2).SelectMany(x=>Enumerable.Range(1,depth-2).Select(z=>(X:x,Z:z)))
                .Where(c=>c.X is <=3 or >=15 or 9 || (compact && c.X is 4 or 14) ||
                    c.Z==stair || c.Z==stair+1 || c.Z==mid || c.Z==aft-1 || c.Z==aft).ToHashSet(),
        };
    }
}
