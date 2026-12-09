using System.Collections.Immutable;
namespace Bomber.Game.Forge;
public sealed record ForgeMap(string Name, int Width, int Height, ImmutableArray<ForgeCell> Cells);
