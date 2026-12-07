using System.Runtime.CompilerServices;
using Bomber.Game.Simulation.Stages;

namespace Bomber.Game.Simulation.Ai;

/// <summary>Height-aware directed walk edges. A bridge and its underpass are distinct nodes.</summary>
internal sealed class NavigationGraph
{
    private static readonly ConditionalWeakTable<StageLayout, NavigationGraph> Cache = new();
    private static readonly ConditionalWeakTable<StageLayout, NavigationGraph> GhostCache = new();
    private readonly StageLayout _stage;
    private readonly int _plane;
    public int PlaneCount=>_plane;
    public int Width { get; }
    public int Count { get; }
    public int[] Edges { get; }
    public int[] IncomingStarts { get; }
    public int[] IncomingEdges { get; }
    public bool[] Walkable { get; }
    public float[] Height { get; }
    public static NavigationGraph For(StageLayout stage) => Cache.GetValue(stage, s => new(s, ghost: false));
    public static NavigationGraph ForGhost(StageLayout stage) => GhostCache.GetValue(stage, s => new(s, ghost: true));
    private NavigationGraph(StageLayout stage, bool ghost)
    {
        _stage = stage; Width = stage.Width; _plane = stage.Width * stage.Height;
        bool layered = stage.Cells.Cast<CellDef>().Any(c => c.Below is { IsPassable: true });
        Count = _plane * (layered ? 2 : 1);
        Edges = new int[Count * 4]; Array.Fill(Edges, -1);
        Walkable = new bool[Count]; Height = new float[Count];
        for (int node = 0; node < Count; node++)
        {
            int x = X(node), z = Z(node);
            var cell = node < _plane ? stage.At(x,z) : stage.At(x,z).Below;
            Walkable[node] = cell is not null && stage.IsMovementSurface(x, z, cell, ghost);
            Height[node] = node < _plane ? stage.SurfaceAt(x+.5f,z+.5f) : stage.SurfaceAt(x+.5f,z+.5f,float.NegativeInfinity);
        }
        ReadOnlySpan<int> dx = [0,-1,1,0], dz = [-1,0,0,1];
        for (int node = 0; node < Count; node++)
        {
            if (!Walkable[node]) continue;
            int x = X(node), z = Z(node); float y = Height[node];
            bool ramp = layered && stage.AtHeight(x,z,y).Kind == CellKind.Ramp;
            for (int d = 0; d < 4; d++)
            {
                int nx = x+dx[d], nz = z+dz[d];
                // A climbing foot reaches the ramp's lip before selecting the next layer.
                // The ramp center may still be low enough to select the deck's underside.
                float exitY = ramp && stage.At(nx,nz).Below is not null
                    ? stage.SurfaceAt(x+.5f+dx[d]*.499f,z+.5f+dz[d]*.499f,y) : y;
                if (stage.CanWalk(x,z,nx,nz,exitY,ghost))
                    Edges[node*4+d] = Cell(nx+.5f,nz+.5f,exitY);
            }
        }
        // Reverse the actual directed edges: a downward drop must not invent a climb.
        IncomingStarts = new int[Count + 1];
        foreach (int next in Edges) if (next >= 0) IncomingStarts[next + 1]++;
        for (int i = 1; i <= Count; i++) IncomingStarts[i] += IncomingStarts[i - 1];
        IncomingEdges = new int[IncomingStarts[Count]];
        var write = (int[])IncomingStarts.Clone();
        for (int node = 0; node < Count; node++)
            for (int d = 0; d < 4; d++)
            {
                int next = Edges[node * 4 + d];
                if (next >= 0) IncomingEdges[write[next]++] = node;
            }
    }
    public int X(int node) => node % Width;
    public int Z(int node) => node % _plane / Width;
    public int Cell(float x,float z,float y=float.PositiveInfinity)
    {
        int cx=(int)MathF.Floor(x),cz=(int)MathF.Floor(z);
        if(cx<0||cz<0||cx>=Width||cz>=_stage.Height)return -1;
        int node=cz*Width+cx;
        var top=_stage.At(cx,cz);
        if(top.Below is not null && ReferenceEquals(_stage.AtHeight(cx,cz,y),top.Below))
            return node + _plane < Count && Walkable[node + _plane] ? node + _plane : -1;
        return node;
    }
}
