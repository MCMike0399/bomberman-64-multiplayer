using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

public sealed partial class BlastSession
{
    public const int CoverWarningSeconds = 3;
    private const int CoverWarningTicks = CoverWarningSeconds * LocalMatch.TickRate;
    private readonly Dictionary<(int X, int Z), int> _coverRespawns = [];

    private void ScheduleCoverRespawn(int x, int z)
    {
        if (!_practice && _advanced.BlockRespawnSeconds > 0)
            _coverRespawns[(x, z)] = _tickCount + _advanced.BlockRespawnSeconds * LocalMatch.TickRate;
    }

    private void TickCoverRespawns()
    {
        List<(int X, int Z)>? restored = null;
        foreach (var (cell, dueTick) in _coverRespawns)
        {
            var (x, z) = cell;
            float floor = _stage.SurfaceAt(x + .5f, z + .5f);
            if (x < _closedLeft || x >= _stage.Width - _closedRight || FloodRules.Submerged(floor, _waterLevel))
            {
                _coverRespawns.Remove(cell);
                continue;
            }
            if (_tickCount < dueTick) continue;
            _coverRespawns.Remove(cell);
            _softBlocks.Set(x, z, true);
            (restored ??= []).Add(cell);
        }
        if (restored is null) return;

        // Resolve the original body volumes together. Eliminating a carrier releases
        // their held player, which would otherwise change the next overlap check.
        var occupants = _players.Values.Where(player => player.Alive && !player.PendingRoundStart &&
            restored.Any(cell => CircleOverlapsCell(player.X, player.Z, cell.X, cell.Z) &&
                PlayerOverlapsSoftBlock(cell.X, cell.Z, player.Y)))
            .OrderBy(player => player.CarriedById is null).ToArray();
        foreach (var player in occupants)
        {
            if (!player.Ghost) Eliminate(null, player, "block-respawn");
            if (player.Ghost)
            {
                DetachIfLatched(player);
                ClearRecovery(player);
                ReturnGhostToLand(player, player.Y);
            }
        }

        foreach (var (x, z) in restored)
        {
            // Clear embedded items (including death drops) and release bomb capacity.
            int tier = _stage.At(x, z).Tier;
            _items.RemoveAll(item => item.CellX == x && item.CellZ == z && item.Tier == tier);
            _bombs.RemoveAll(bomb =>
            {
                if (bomb.Exploded || bomb.State == BombState.Carried || !CircleOverlapsCell(bomb.X, bomb.Z, x, z, BlastBomb.Radius) ||
                    !OverlapsCoverHeight(x, z, BombY(bomb), 2 * BlastBomb.Radius)) return false;
                DecrementOwnerBombs(bomb.OwnerId);
                return true;
            });
        }
    }

    private IEnumerable<((int X, int Z) Cell, float Seconds)> CoverWarnings()
    {
        foreach (var (cell, dueTick) in _coverRespawns)
        {
            int ticks = dueTick - _tickCount;
            if (ticks is >= 0 and <= CoverWarningTicks) yield return (cell, (float)ticks / LocalMatch.TickRate);
        }
    }

    private void AddCoverWarnings(Ai.TimedDangerField field)
    {
        foreach (var (cell, seconds) in CoverWarnings())
        {
            var (x, z) = cell;
            int graphCell = _aiGraph.Cell(x + .5f, z + .5f, _stage.SurfaceAt(x + .5f, z + .5f));
            if (graphCell >= 0) field.AddClosingCell(graphCell, seconds);
        }
    }
}
