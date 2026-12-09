// Adapted from burbuja-kernel Example.Blast, MIT (copyright 2026 MCMike0399).
// Product-owned simulation; original baseline b0758339984bbeead1b3d1236f31e980aaa5f20e.
using Burbuja.Realtime.Abstractions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation;

/// <summary>Round lifecycle and stage-owned sudden-death hazards.</summary>
public sealed partial class BlastSession
{
    // ─── round lifecycle ─────────────────────────────────────────────────────

    private void StartRound(ISessionContext context, int roundNum)
    {
        _roundNum = roundNum;
        _phase = RoundPhase.Ready;
        _phaseTimer = 2f;
        _roundTimer = 0;
        _fightTicks = 0;
        _weatherTime=0;
        _gutterIrisLock=null;
        _gutterIrisFired=false;
        _waterLevel = FloodRules.InactiveLevel;
        _waterfallStarted = false;
        _closedLeft = 0;
        _closedRight = 0;
        _meteorTimer=0;_meteorSequence=0;_meteors.Clear();
        if(_stage.Id==BlastStages.LostAtSea)ResetSeaSurge();

        _bombs.Clear();
        _presentedKickContacts.Clear();
        _hazards.Clear();
        _items.Clear();
        _coverRespawns.Clear();
        PlaceOpeningItems(_stage.InitialItems, _stage.KeepInitialItemsUntilCollected ? -1 : _advanced.ItemSeconds);
        if (_practice && _tutorialLesson is null) PlaceOpeningItems(PracticeItems(context.Random), _advanced.ItemSeconds);

        // Restore pending joiners and reset living players.
        foreach (var p in _players.Values)
        {
            p.PendingRoundStart = false;
            p.Ghost = false;
            p.Alive = true;
            ClearRecovery(p);ClearKick(p);
            p.InvincibleTimer = 0;
            p.CarryingBombId = null;
            ClearThrowAim(p);
            p.CarryFromPrimary=false;p.LatchedBombCarry=false;p.PrimaryBombCandidateId=null;p.PrimaryHoldTimer=0;
            p.CarryingPlayerId = null;
            p.LatchedToId = null;
            p.ReleasedHostId = null;
            p.LatchTimer = 0;
            p.LatchReverseCount = 0;
            p.ActiveBombs = 0;
            PowerUpRules.Reset(p,_advanced);
            p.ClearInput();
            p.PrevA = false;
            p.PrevB = false;
            p.PrevR = false;p.PrevStop=false;
        }

        // Assign spawn positions.
        var spawns = _stage.Spawns;
        var idx = 0;
        foreach (var p in _players.Values.OrderBy(p => p.Slot))
        {
            var sp = spawns[idx % spawns.Length];
            p.X = sp.X + 0.5f;
            p.Z = sp.Z + 0.5f;
            p.SurfaceY = _stage.SurfaceAt(p.X, p.Z);
            p.Tier = (int)MathF.Round(p.SurfaceY);
            p.FacingX = 0;
            p.FacingZ = 1;
            p.FacingReleaseHold = 0;
            idx++;
        }

        // Generate soft blocks (deterministic from match seed + round number).
        PlaceSoftBlocks(context.Random);
        PrepareTutorial();
        BotReset();
        Present("round-ready");

        // Tell all connected players about the round reset via stage update.
        foreach (var player in context.Players)
            SendStage(context, player.PlayerId);
    }

    private void EnterFight(ISessionContext context)
    {
        _phase = RoundPhase.Fight;
        _roundTimer = 0;
        Present("fight");
        BeginTutorialFight();
    }

    private void SimulateRound(ISessionContext context, float dt)
    {
        if (!_practice || _tutorialLesson?.Id=="duel") _roundTimer = ++_fightTicks * dt;
        if(_stage.Id is BlastStages.BlizzardBattle or BlastStages.InTheGutter)_weatherTime+=dt;
        if(_stage.Id==BlastStages.InTheGutter)UpdateGutterIris();
        var timeLeft = _roundSeconds - _roundTimer;

        // Trigger hurry.
        if (!_practice && _suddenDeath && _phase == RoundPhase.Fight && timeLeft <= HurryRules.WindowSeconds(_roundSeconds))
        {
            _phase = RoundPhase.Hurry;
            Present("hurry");
            if(_stage.Id==BlastStages.LostAtSea)_seaSurgeDelay=Math.Min(_seaSurgeDelay,SeaHurrySurgeDelay);
            // Remove all ghosts when hurry starts.
            foreach (var p in _players.Values)
                if (p.Ghost && !p.PendingRoundStart)
                {
                    p.Alive = false;
                    p.Ghost = false;
                    DropCarriedBombs(p);
                    DetachIfLatched(p);
                }
        }

        // Temple flooding replaces the legacy maps' closing-column hazard.
        if (_phase == RoundPhase.Hurry && HasBattleFlood)
        {
            _waterLevel = WaterLevelAfter(0);
            if (!_waterfallStarted)
            {
                _waterfallStarted = true;
                Present("waterfall", magnitude: FloodRules.RisePerSecond(_stage.Id, _roundSeconds), y: _waterLevel);
            }
        }
        if (_phase == RoundPhase.Hurry && UsesHurryWalls)
        {
            int closed = ClosedWallPairsAt(timeLeft);
            if (closed > _closedLeft)
            {
                _closedLeft = _closedRight = closed;
                KillInClosedColumns(context);
            }
        }

        if(_phase==RoundPhase.Hurry&&BlastStages.UsesMeteors(_stage.Id))TickGardenMeteors(context,dt,timeLeft);

        // A permanent departure can leave no opposing side. A reconnecting
        // player still owns their seat and does not concede their team.
        if (_teamRules.Enabled)
        {
            var remaining = _players.Values.FirstOrDefault();
            if (remaining is not null && _players.Values.All(p => IsAlly(remaining,p)))
            {
                EndRound(context, null, "forfeit", TeamOf(remaining));
                return;
            }
        }

        // Ordinary Survival draws at the time limit. Tally resolves the score leader.
        if (!_practice && timeLeft <= 0)
        {
            if (_tally is {} tally) EndTally(context, tally.TimeLimitWinner(_players.Values.Select(p=>p.Slot)), targetReached:false);
            else EndRound(context, null, "time_up");
            return;
        }

        foreach(var player in _players.Values)
        {
            player.StatusRemaining=Math.Max(0,player.StatusRemaining-dt);
            if(player.StatusRemaining==0 || !player.Alive || player.Ghost){player.StatusEffect="none";player.StatusRemaining=0;}
        }
        foreach (var p in _players.Values)
        {
            if (!p.IsBot || !p.Alive || p.PendingRoundStart) continue;
            if (p.Ghost) BotThinkAsGhost(p, dt);
            else BotThink(p, dt);
        }

        // Process inputs and apply physics.
        BeginBodyContacts();
        ProcessInputs(context, dt);
        DriftBlizzardPlayers(dt);
        DriftGutterPlayers(dt);
        if(_stage.Id==BlastStages.InTheGutter)ResolveGutterIris();
        TickPlayerCarrying(dt);
        ResolveBodyContacts(dt);
        if(_stage.Id==BlastStages.LostAtSea&&!_practice)TickSeaSurge(dt,timeLeft);
        UpdateGhostContacts();
        DrownSubmergedEntities();
        if(_phase==RoundPhase.Hurry&&_stage.Id is BlastStages.BlizzardBattle or BlastStages.InTheGutter)KillInClosedColumns(context);
        TickBombs(context, dt);
        TickHazards(context, dt);
        // Only blast ignition breaks cover, so a lingering bloom cannot undo a scheduled return.
        TickCoverRespawns();
        TickItems(context);

        TickTutorial(dt);

        if (_tally is {} activeTally)
        {
            if (activeTally.TargetWinner is {} winner) { EndTally(context, winner, targetReached:true); return; }
            foreach (var p in _players.Values)
            {
                if (p.Alive || !activeTally.TakeDueRespawn(p.Slot, _fightTicks)) continue;
                RespawnPracticePlayer(p);
                Present("respawn", p.Id, p.Id, p.X, p.Y, p.Z, reason: "tally");
            }
            return;
        }
        if (_practice) return;
        BlastPlayer? survivor = null;
        foreach (var player in _players.Values)
        {
            if (!player.Alive || player.Ghost) continue;
            if (survivor is not null && !IsAlly(survivor, player)) return;
            survivor = player;
        }
        // A near hit must not freeze the round while the same bloom is still reaching an exposed finalist.
        if (survivor is not null && _hazards.Any(h => h.Age < BlastGeometry.ExpansionSeconds &&
            _players.Values.Any(p => BlastCanHit(h, h.Radius, p)))) return;
        if (survivor is null) EndRound(context, null, "no_survivors");
        else if (_teamRules.Enabled) EndRound(context, null, "last_team_standing", TeamOf(survivor));
        else EndRound(context, survivor.Id, "last_standing");
    }

    private void EndTally(ISessionContext context, int? winnerSlot, bool targetReached)
    {
        var winner = winnerSlot is {} slot ? _players.Values.First(p => p.Slot == slot) : null;
        var reason = targetReached ? "score_limit" : winner is null ? "score_draw" : "score_time";
        _pendingMatchResult = new MatchResult(winner is null ? "draw" : winner.IsBot ? "bot_won" : "won",
            winner is null || winner.IsBot ? [] : [winner.Id], BuildScoreboard(reason));
        _phase = RoundPhase.Over;
        _coverRespawns.Clear();
        _phaseTimer = 3f;
        Present("round-over", playerId: winner?.Id, reason: reason, matchWon: winner is not null);
        BroadcastState(context);
    }

    private bool HasBattleFlood => !_practice && _suddenDeath && _stage.RisingWater;

    private float WaterLevelAfter(float seconds) => _tutorialLesson?.Id == "flood"
        ? _waterLevel + Math.Max(0, seconds) * FloodRules.TutorialRisePerSecond
        : HasBattleFlood ? FloodRules.Level(_stage.Id, _roundTimer + Math.Max(0, seconds), _roundSeconds)
        : FloodRules.InactiveLevel;
    private bool WaterUnsafe(float x,float z,float seconds=0,float y=float.PositiveInfinity) =>
        _stage.AtHeight((int)MathF.Floor(x),(int)MathF.Floor(z),y).IsElimination ||
        FloodRules.Submerged(_stage.SurfaceAt(x,z,y),WaterLevelAfter(seconds));

    private void DrownSubmergedEntities()
    {
        if (_phase != RoundPhase.Hurry || (!_stage.RisingWater && _tutorialLesson?.Id!="flood")) return;
        foreach (var player in _players.Values)
            if (player.Alive && !player.PendingRoundStart && FloodRules.Submerged(player.Y,_waterLevel))
            { DropCarriedBombs(player); Eliminate(null,player,"water"); }
        // Submerged bombs fizzle instead of detonating; water is lethal independently of hearts.
        foreach (var bomb in _bombs)
            if (!bomb.Exploded && bomb.State != BombState.Carried && FloodRules.Submerged(BombY(bomb),_waterLevel))
            { bomb.Exploded=true; DecrementOwnerBombs(bomb.OwnerId); }
        _items.RemoveAll(item=>FloodRules.Submerged(_stage.SurfaceAt(item.X,item.Z,item.Tier),_waterLevel));
    }

    private void EndRound(ISessionContext context, string? winnerId, string reason, BattleTeam team = BattleTeam.None)
    {
        _phase = RoundPhase.Over;
        _coverRespawns.Clear();
        _phaseTimer = 3f;
        bool matchWon = false;
        if (team != BattleTeam.None)
        {
            int wins = _teamWins[team] = _teamWins.GetValueOrDefault(team) + 1;
            matchWon = wins >= _winsTarget || reason == "forfeit";
            if (matchWon)
            {
                var humans = _players.Values.Where(p => TeamOf(p) == team && !p.IsBot).OrderBy(p => p.Slot).Select(p => p.Id).ToArray();
                _pendingMatchResult = new MatchResult(humans.Length == 0 ? "bot_won" : "won", humans, BuildScoreboard(reason, team));
            }
        }
        else if (winnerId is not null && _players.TryGetValue(winnerId, out var winner))
        {
            matchWon = ++winner.Wins >= _winsTarget;
            if (matchWon)
                _pendingMatchResult = winner.IsBot
                    ? new MatchResult("bot_won", [], BuildScoreboard(reason))
                    : new MatchResult("won", [winnerId], BuildScoreboard(reason));
        }
        Present("round-over", playerId: winnerId, reason: reason, team: team, matchWon: team != BattleTeam.None && matchWon);
        BroadcastState(context); // Deliver the finish and winning point immediately, even on an odd tick.
    }

    private void AdvanceRound(ISessionContext context)
    {
        if (_pendingMatchResult is {} result)
        {
            _matchEndScheduled = true;
            BroadcastState(context);
            context.EndMatch(result);
            return;
        }
        StartRound(context, _roundNum + 1);
    }

    // ─── hurry: column closure ────────────────────────────────────────────────

    private bool UsesHurryWalls => !_stage.RisingWater && !BlastStages.UsesMeteors(_stage.Id) &&
        _stage.Id != BlastStages.LostAtSea && _tutorialLesson is null;

    private int ClosedWallPairsAt(double timeLeft) =>
        (int)HurryRules.WallProgress(_stage.Width, _roundSeconds, timeLeft);

    private void KillInClosedColumns(ISessionContext context)
    {
        foreach (var p in _players.Values)
        {
            if (!p.Alive || p.Ghost) continue;
            if ((int)p.X < _closedLeft || (int)p.X >= _stage.Width - _closedRight)
                {if(_stage.Id==BlastStages.BlizzardBattle)Eliminate(null,p,"avalanche");else HitPlayer(context, p, "columns");}
        }
        // Also explode resting bombs in closed columns.
        foreach (var b in _bombs.ToList())
        {
            if (b.State != BombState.Resting) continue;
            if (b.CellX < _closedLeft || b.CellX >= _stage.Width - _closedRight)
                ExplodeBomb(context, b);
        }
    }
}
