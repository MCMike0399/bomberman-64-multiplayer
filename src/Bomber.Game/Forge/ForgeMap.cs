using System.Collections.Immutable;

namespace Bomber.Game.Forge;

public sealed record ForgeMap(string Name, int Width, int Height, ImmutableArray<ForgeCell> Cells)
{
    public bool Equals(ForgeMap? other) => ReferenceEquals(this, other) || other is not null
        && Name == other.Name && Width == other.Width && Height == other.Height
        && Cells.AsSpan().SequenceEqual(other.Cells.AsSpan());

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Name);
        hash.Add(Width);
        hash.Add(Height);
        foreach (var cell in Cells.AsSpan()) hash.Add(cell);
        return hash.ToHashCode();
    }
}
