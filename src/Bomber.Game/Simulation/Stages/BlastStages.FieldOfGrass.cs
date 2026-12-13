// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
namespace Bomber.Game.Simulation.Stages;

public static partial class BlastStages
{
    public const string FieldOfGrass="field-of-grass";

    // Official guide p103: a grassy valley between two continuous side slopes.
    // Dimensions, eight starts and regional randomized cover are project tuning.
    private static float StageLayoutSurface(CellDef cell) => cell.Kind==CellKind.Ramp
        ?cell.RampFromTier+(cell.RampToTier-cell.RampFromTier)*.5f:cell.Tier;

    private static StageLayout BuildFieldOfGrass(bool compact = false)
    {
        int width=compact ? 21 : 25, depth=compact ? 15 : 19;
        int mid=depth/2;
        var cells=Fill(width,depth,CellDef.Floor0);
        for(int x=1;x<width-1;x++)for(int z=1;z<depth-1;z++)
            cells[x,z]=Math.Min(x,width-1-x) switch
            {
                <=2=>CellDef.Floor2,
                3=>CellDef.Ramp(1,2,x<width/2 ? -1 : 1,0),
                4=>CellDef.Ramp(0,1,x<width/2 ? -1 : 1,0),
                _=>CellDef.Floor0
            };
        for(int x=0;x<width;x++)foreach(int z in new[]{0,depth-1})
            {
                float support=StageLayoutSurface(cells[x,1]);
                int tier=(int)MathF.Floor(support);
                cells[x,z]=new(){Kind=CellKind.Pillar,Tier=tier,ObstacleHeight=support-tier+.65f};
            }
        for(int z=0;z<depth;z++)foreach(int x in new[]{0,width-1})
            cells[x,z]=new(){Kind=CellKind.Pillar,Tier=2,ObstacleHeight=.65f};
        return new StageLayout
        {
            Id=FieldOfGrass,Name="Field of Grass",Width=width,Height=depth,Cells=cells,
            Spawns=compact ? [(2,3),(18,3),(2,11),(18,11),(2,6),(18,6),(2,8),(18,8)] : [(2,3),(width-3,3),(2,15),(width-3,15),(2,7),(width-3,7),(2,11),(width-3,11)],
            SoftBlockDensity=1,MaxSoftBlocks=compact ? 20 : 32,OpeningCoverPerSpawn=0,SoftBlockHeight=1.05f,
            CoverAreas=[new("north-meadow",.5,6,width-7,2,mid-1),new("south-meadow",.5,6,width-7,mid+1,depth-3)],
            // The central crossing and bank approaches remain readable escape routes.
            ClearCells=Enumerable.Range(1,depth-2).SelectMany(z=>new[]{(5,z),(width-6,z)})
                .Concat(Enumerable.Range(1,width-2).Select(x=>(x,mid))).ToHashSet()
        };
    }
}
