// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
namespace Bomber.Game.Simulation.Stages;

public static partial class BlastStages
{
    public const string GreedyTrap="greedy-trap";

    private static StageLayout BuildGreedyTrap(bool expanded = false)
    {
        int size=expanded ? 23 : 19;
        int mid=size/2, near=expanded ? 6 : 5, far=size-1-near;
        var cells=Fill(size,size,CellDef.Floor2);
        for(int z=0;z<size;z++)for(int x=0;x<size;x++)
        {
            // The near wall is cut down for the battle camera, while keeping the
            // same impassable perimeter. There is no water in the turquoise pit.
            if(x==0||z==0||x==size-1||z==size-1)
                cells[x,z]=new CellDef{Kind=CellKind.Pillar,Tier=2,ObstacleHeight=z==size-1?.48f:z==0?2.2f:1.8f};
            else if(x>=near && x<=far && z>=near && z<=far)
                cells[x,z]=x>near && x<far && z>near && z<far?CellDef.Floor0:CellDef.Floor1;
        }
        // Two long returns to the upper court. The west/east notches are
        // dead-end middle landings, not additional upper exits.
        for(int step=0;step<2;step++)
        {
            cells[mid,near-1-step]=CellDef.Ramp(1+step*.5f,1.5f+step*.5f,0,-1);
            cells[mid,far+1+step]=CellDef.Ramp(1+step*.5f,1.5f+step*.5f,0,1);
        }
        foreach(int x in new[]{near-2,near-1,far+1,far+2})cells[x,mid]=CellDef.Floor1;
        foreach(int z in new[]{near+1,far-1})
        {
            cells[near+1,z]=CellDef.Ramp(0,1,-1,0);
            cells[far-1,z]=CellDef.Ramp(0,1,1,0);
        }
        // Upper stockpiles frame four corner courts. The lower treasure cache
        // varies within four pockets around a clear cross; the middle ring stays empty.
        var clear=Enumerable.Range(0,size).SelectMany(x=>Enumerable.Range(0,size).Select(z=>(X:x,Z:z)))
            .Where(c=>cells[c.X,c.Z].Tier==1 || (cells[c.X,c.Z].Tier==0
                ? c.X==near+1 || c.X==mid || c.X==far-1 || c.Z==near+1 || c.Z==mid || c.Z==far-1
                : c.X==2 || c.X==mid || c.X==size-3 || c.Z==2 || c.Z==mid || c.Z==size-3)).ToHashSet();
        return new StageLayout
        {
            Id=GreedyTrap,Name="Greedy Trap",Width=size,Height=size,Cells=cells,
            Spawns=expanded ? [(2,2),(20,2),(2,20),(20,20),(11,2),(11,20),(2,11),(20,11)] : [(2,2),(16,2),(2,16),(16,16),(6,2),(12,2),(6,16),(12,16)],
            OpeningCoverPerSpawn=0,SoftBlockDensity=1,MaxSoftBlocks=expanded ? 96 : 64,
            CoverAreas=expanded ? [
                new("reward-pit",.25,8,14,8,14,0,0),
                new("northwest-stockpile",.1875,1,10,1,10,2,2){Centers=[(5,4),(4,8)]},
                new("northeast-stockpile",.1875,12,21,1,10,2,2){Centers=[(17,4),(18,8)]},
                new("southwest-stockpile",.1875,1,10,12,21,2,2){Centers=[(5,18),(4,14)]},
                new("southeast-stockpile",.1875,12,21,12,21,2,2){Centers=[(17,18),(18,14)]}] : [
                new("reward-pit",.1875,7,11,7,11,0,0),
                new("northwest-stockpile",.203125,1,8,1,8,2,2){Centers=[(4,4),(3,6)]},
                new("northeast-stockpile",.203125,10,17,1,8,2,2){Centers=[(14,4),(15,6)]},
                new("southwest-stockpile",.203125,1,8,10,17,2,2){Centers=[(4,14),(3,12)]},
                new("southeast-stockpile",.203125,10,17,10,17,2,2){Centers=[(14,14),(15,12)]}],
            ClearCells=clear,
        };
    }
}
