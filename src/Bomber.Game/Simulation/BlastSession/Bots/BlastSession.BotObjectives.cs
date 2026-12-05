// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

public sealed partial class BlastSession
{
    private bool BotAttackDue(BlastPlayer bot) =>
        _roundTimer-_aiLastThreat.GetValueOrDefault(bot.Id)>_aiProfile.EngagementSeconds;

    private bool BotCoverAt(int cell) => _softBlocks.IsAlive(_aiGraph.X(cell),_aiGraph.Z(cell))&&
        Math.Abs(_stage.SurfaceAt(_aiGraph.X(cell)+.5f,_aiGraph.Z(cell)+.5f)-_aiGraph.Height[cell])<1;

    private void BotBuildPursuit(BlastPlayer bot,int start)
    {
        _aiPursuitStart=-1;_aiNeedsBreach=false;
        if(!BotAttackDue(bot))return;
        BotPursuitDistances(bot,false);
        _aiNeedsBreach=_aiPursuit[start]<0;
        // A sealed route needs demolition before pursuit. Ignoring crates here
        // identifies a frontier; only the timed tactical search may move the bot.
        if(_aiNeedsBreach)BotPursuitDistances(bot,true);
        _aiPursuitStart=_aiPursuit[start];
    }

    private void BotPursuitDistances(BlastPlayer bot,bool throughCover)
    {
        Array.Fill(_aiPursuit,-1);
        int tail=0;
        foreach(var enemy in _players.Values)
        {
            if(!IsRival(bot.Id,enemy)||!enemy.Alive||enemy.Ghost)continue;
            var (x,z)=BotLeadPosition(enemy);
            int cell=_aiGraph.Cell(x,z,enemy.Y);
            if(cell<0||!_aiGraph.Walkable[cell]||_aiPursuit[cell]>=0)continue;
            _aiPursuit[cell]=0;_aiQueue[tail++]=cell;
        }
        BotExpandPursuit(tail, throughCover);
    }

    private void BotExpandPursuit(int tail, bool throughCover, int openStart = -1)
    {
        int head = 0;
        while(head<tail)
        {
            int cell=_aiQueue[head++];
            for(int edge=_aiGraph.IncomingStarts[cell];edge<_aiGraph.IncomingStarts[cell+1];edge++)
            {
                int previous=_aiGraph.IncomingEdges[edge];
                if(_aiPursuit[previous]>=0||(!throughCover&&previous!=openStart&&BotCoverAt(previous)))continue;
                _aiPursuit[previous]=_aiPursuit[cell]+1;_aiQueue[tail++]=previous;
            }
        }
    }

    private void BotThinkAsGhost(BlastPlayer ghost, float dt)
    {
        if (ghost.LatchedToId is { } id && _players.TryGetValue(id, out var host))
        {
            ghost.Input = BotPossessionInput(ghost, host);
            return;
        }
        if (ghost.Falling) return; // retain the approach direction for air correction
        ghost.Input = default;
        if (ghost.StunTimer > 0 || ghost.Airborne) return;
        int start = _aiGraph.Cell(ghost.X, ghost.Z, ghost.Y);
        if (start < 0 || !_aiGraph.Walkable[start]) return;

        // Ghosts can cross bombs and blasts, but use the same directed terrain
        // edges as living players to find a rival they can actually reach.
        Array.Fill(_aiPursuit, -1);
        int tail = 0;
        BlastPlayer? nearby = null;
        foreach (var rival in _players.Values)
        {
            if (!CanTargetHost(ghost, rival)) continue;
            int cell = _aiGraph.Cell(rival.X, rival.Z, rival.Y);
            if (cell < 0 || !_aiGraph.Walkable[cell] || BotCoverAt(cell)) continue;
            if (cell == start)
            {
                if (Math.Abs(ghost.Y - rival.Y) >= GripHeight) continue;
                if (nearby is null || Dist2(ghost.X, ghost.Z, rival.X, rival.Z) < Dist2(ghost.X, ghost.Z, nearby.X, nearby.Z))
                    nearby = rival;
            }
            if (_aiPursuit[cell] < 0)
            {
                _aiPursuit[cell] = 0;
                _aiQueue[tail++] = cell;
            }
        }
        if (nearby is not null)
        {
            ghost.Input = GhostInputToward(nearby.X - ghost.X, nearby.Z - ghost.Z, PlayerSpeed * dt);
            return;
        }
        BotExpandPursuit(tail, throughCover: false, openStart: start);
        int waypoint = -1;
        if (_aiPursuit[start] > 0)
        {
            for (int d = 0; d < 4; d++)
            {
                int next = _aiGraph.Edges[start * 4 + d];
                if (next < 0 || _aiPursuit[next] != _aiPursuit[start] - 1) continue;
                waypoint = next;
                break;
            }
        }
        else if (ghost.ReleasedHostId is { } released && _players.TryGetValue(released, out var previous))
        {
            // Back away when the former host is the only rival within reach.
            float distance = Dist2(ghost.X, ghost.Z, previous.X, previous.Z);
            for (int d = 0; d < 4; d++)
            {
                int next = _aiGraph.Edges[start * 4 + d];
                if (next < 0 || BotCoverAt(next)) continue;
                float nextDistance = Dist2(_aiGraph.X(next) + .5f, _aiGraph.Z(next) + .5f, previous.X, previous.Z);
                if (nextDistance <= distance) continue;
                waypoint = next;
                distance = nextDistance;
            }
        }
        if (waypoint < 0) return;

        float x = _aiGraph.X(waypoint) + .5f, z = _aiGraph.Z(waypoint) + .5f;
        float centerX = _aiGraph.X(start) + .5f, centerZ = _aiGraph.Z(start) + .5f;
        if (x != centerX && Math.Abs(ghost.Z - centerZ) > .07f) x = centerX;
        if (z != centerZ && Math.Abs(ghost.X - centerX) > .07f) z = centerZ;
        ghost.Input = GhostInputToward(x - ghost.X, z - ghost.Z, PlayerSpeed * dt);
    }

    private InputState BotPossessionInput(BlastPlayer ghost, BlastPlayer host)
    {
        // Default to the direction of the grab. The host also turns under this
        // input, so its facing would feed the ghost's own steering back to it.
        float dx = ghost.FacingX, dz = ghost.FacingZ;
        float best = 3.5f * 3.5f;
        foreach (var bomb in _bombs)
        {
            if (bomb.Exploded || bomb.IsRemote || bomb.State is not (BombState.Resting or BombState.Rolling)) continue;
            float distance = Dist2(host.X, host.Z, bomb.X, bomb.Z);
            if (distance >= best || Math.Abs(host.Y - BombY(bomb)) >= .75f) continue;
            if (BlastGeometry.Occluded(_stage, _softBlocks, host.X, host.Y + .35f, host.Z, bomb.X, BombY(bomb) + .35f, bomb.Z)) continue;
            dx = bomb.X - host.X;
            dz = bomb.Z - host.Z;
            best = distance;
        }
        return GhostInputToward(dx, dz, .1f);
    }

    private static InputState GhostInputToward(float dx, float dz, float step)
    {
        float distance = MathF.Sqrt(dx * dx + dz * dz);
        float scale = 1 / Math.Max(step, distance);
        return new InputState(dx * scale, dz * scale, false, false, false);
    }
}
