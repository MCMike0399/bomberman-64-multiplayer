// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
using Bomber.Game.Simulation.Rules;

namespace Bomber.Game.Simulation.Stages;

public static partial class BlastStages
{
    public const string RockGarden = "rock-garden";
    /// <summary>Fireball impact strength; the warning ring and CPU danger use the matching radius.</summary>
    public const int MeteorFireLevel=2;
    public const float MeteorBlastRadius=MeteorFireLevel*.9f+.4f;

    // Reference composition: an enclosed lawn, five isolated round columns,
    // a central paved cross and four boulder groves. Units/extra seats are our tuning.
    private static StageLayout BuildRockGarden(bool expanded = false)
    {
        int size=expanded ? 23 : 19;
        int mid=size/2, far=size-3, inner=expanded ? 6 : 5, opposite=size-1-inner;
        var cells=Fill(size,size,CellDef.Floor0);
        for(int n=0;n<size;n++)
        {
            cells[n,0]=cells[n,size-1]=CellDef.Pillar;
            cells[0,n]=cells[size-1,n]=CellDef.Pillar;
        }
        foreach(var (x,z) in new[]{(mid,3),(3,mid),(mid,mid),(size-4,mid),(mid,size-4)})
            cells[x,z]=new CellDef{Kind=CellKind.Pillar,ObstacleHeight=x==mid&&z==mid?1.35f:BombThrowRules.PillarHeight};
        return new StageLayout
        {
            Id=RockGarden,Name="Rock Garden",Width=size,Height=size,Cells=cells,
            // First four seats retain the screenshot's quadrant arrangement.
            Spawns=[(inner,inner),(opposite,inner),(inner,opposite),(opposite,opposite),
                (2,2),(far,2),(2,far),(far,far)],
            SoftBlockDensity=1,MaxSoftBlocks=expanded ? 92 : 64,OpeningCoverPerSpawn=1,
            CoverAreas=expanded ? [
                new("central-paving",.09,8,14,8,14){Centers=[(9,11),(11,9),(13,11),(11,13)]},
                new("northwest",.2275,1,10,1,10){Centers=[(4,4),(5,8),(8,4)]},
                new("northeast",.2275,12,21,1,10){Centers=[(18,4),(17,8),(14,4)]},
                new("southwest",.2275,1,10,12,21){Centers=[(4,18),(5,14),(8,18)]},
                new("southeast",.2275,12,21,12,21){Centers=[(18,18),(17,14),(14,18)]}] : [
                new("central-paving",.125,6,12,6,12){Centers=[(7,9),(9,7),(11,9),(9,11)]},
                new("northwest",.21875,1,8,1,8){Centers=[(4,3),(4,6)]},
                new("northeast",.21875,10,17,1,8){Centers=[(14,3),(14,6)]},
                new("southwest",.21875,1,8,10,17){Centers=[(4,12),(6,15)]},
                new("southeast",.21875,10,17,10,17){Centers=[(14,12),(12,15)]}],
            // A perimeter loop joins the corner starts; inner spawn avenues feed
            // the continuous routes around each side of the center column.
            ClearCells=Enumerable.Range(1,size-2).SelectMany(x=>Enumerable.Range(1,size-2).Select(z=>(X:x,Z:z)))
                .Where(c=>c.X==2 || c.X==far || c.Z==2 || c.Z==far ||
                    Math.Abs(c.X-mid)==1 || Math.Abs(c.Z-mid)==1 ||
                    c.X>=inner && c.X<=opposite && (c.Z==inner || c.Z==opposite) ||
                    Math.Abs(c.X-mid)<=3 && Math.Abs(c.Z-mid)<=3 && Math.Abs(c.X-mid)+Math.Abs(c.Z-mid)>3).ToHashSet(),
        };
    }
}
