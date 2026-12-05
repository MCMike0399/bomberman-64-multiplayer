using Bomber.Game.Simulation.State;
using Bomber.Game.Simulation.Stages;

// Regressions for the 2026-11-29 decisive-play work. Thresholds sit between the
// measured main baseline and the current policy; see PlayQualityDiagnostics and
// TournamentDiagnostics for the full measurements and trace modes.
static class PlayQualityChecks
{
    public static int Run()
    {
        int checks=0;
        void Check(bool passed,string name){if(!passed)throw new Exception(name);checks++;Console.WriteLine("PASS "+name);}

        var blockedTurn=PlayQualityDiagnostics.Run("up-and-down","medium",9876,4,2400);
        Check(blockedTurn.LongestDitherStreak<=150,
            $"CPU abandons a blocked Up & Down turn instead of alternating sidesteps ({blockedTurn.LongestDitherStreak} reversals)");

        // All-CPU matches on every arena: CPUs walked a step forward and a step back
        // about 35 times a bot-minute (main a96bfd13), one bot for 314 reversals in a row,
        // and killed themselves more often than each other.
        var results=PlayQualityDiagnostics.Matrix(PlayQualityDiagnostics.Stages,PlayQualityDiagnostics.Levels,PlayQualityDiagnostics.Seeds,[4,8],2700);
        var all=PlayQualityDiagnostics.Summarize("all",results);
        Check(all.Runs==180,"play-quality matrix covers 10 arenas, 3 levels, 3 seeds and 4/8 CPUs");
        Check(all.DithersPerBotMinute<=26,$"CPUs rarely reverse after a short step in all-CPU matches ({all.DithersPerBotMinute:F1} per bot-minute; main 35.1)");
        Check(all.LongestDitherStreak<=150,$"no CPU dithers for minutes on end ({all.LongestDitherStreak} reversals in a row; main 314)");
        foreach(string level in PlayQualityDiagnostics.Levels)
        {
            var only=results.Where(r=>r.Difficulty==level).ToList();var scope=PlayQualityDiagnostics.Summarize(level,only);
            float throws=only.Sum(r=>r.Throws)/(only.Sum(r=>r.EligibleBotTicks)/1800f);
            Check(scope.DithersPerBotMinute<=30,$"{level} CPUs rarely reverse after a short step ({scope.DithersPerBotMinute:F1} per bot-minute; main Easy 19.4, Medium 46.8, Hard 40.0)");
            // Lobs complement placement; a CPU throwing every few seconds stops being fair to dodge.
            Check(throws>=.5f&&throws<=(level=="hard"?4:3),$"{level} CPUs throw now and then, not constantly ({throws:F2} per bot-minute)");
        }
        int self=results.Sum(r=>r.SelfKills),rival=results.Sum(r=>r.RivalKills);
        Check(self<=.45f*(self+rival),$"most CPU deaths come from rivals, not their own bombs ({self} self, {rival} rival; main 311/258)");
        Check(all.RivalKillsPerMinute>=1.2,$"CPU fights end in kills ({all.RivalKillsPerMinute:F2} rival kills per match-minute; main 0.99)");

        // Mixed levels in one match, seats rotated. On main Easy won the most rounds.
        var tournament=TournamentDiagnostics.Run(PlayQualityDiagnostics.Stages,[64,9876,123,7],1,9000);
        var wins=tournament.RoundWins;
        Check(wins["hard"]>wins["medium"]&&wins["medium"]>wins["easy"],
            $"Hard beats Medium and Medium beats Easy in mixed matches (round wins {wins["easy"]}/{wins["medium"]}/{wins["hard"]})");

        // Owners ignore their own waiting remote only while nothing else can set it off.
        {
            var arena=Fixture.Flat();var graph=Bomber.Game.Simulation.Ai.NavigationGraph.For(arena);
            var soft=new Bomber.Game.Simulation.State.SoftBlockGrid(arena.Width,arena.Height);
            var field=new Bomber.Game.Simulation.Ai.TimedDangerField(graph,arena);
            int ownerCell=graph.Cell(2.5f,5.5f);
            BlastBomb Remote(string owner,float x,int fire)=>new(){Id="r-"+owner+x,OwnerId=owner,IsRemote=true,X=x,Z=5.5f,CellX=(int)x,CellZ=5,FireLevel=fire};
            bool OwnerSafe(IReadOnlyList<BlastBomb> bombs,IReadOnlyList<BlastMeteor>? meteors=null)
            {field.Build(soft,bombs,Array.Empty<BlastHazard>(),meteors);return field.Safe(ownerCell,0,4.05f,"owner");}
            var own=Remote("owner",4.5f,3);
            field.Build(soft,[own],Array.Empty<BlastHazard>());
            Check(field.Safe(ownerCell,0,4.05f,"owner")&&!field.Safe(ownerCell,0,4.05f,"rival")&&!field.Safe(ownerCell,0,4.05f),
                "an owner does not flee its own waiting remote; rivals still treat it as live");
            Check(!OwnerSafe([own,new BlastBomb{Id="fuse",OwnerId="rival",X=6f,Z=5.5f,CellX=6,CellZ=5,FuseTimer=2f}]),
                "an owner treats its own remote as live when a rival's visible fuse will chain it");
            float meteorZ=5.5f+BlastStages.MeteorBlastRadius+.3f;
            Check(!OwnerSafe([own],[new BlastMeteor{Id="m",X=4.5f,Z=meteorZ,Remaining=1.5f}]),
                "an owner treats its own remote as live when a warned meteor will ignite it");
            Check(!OwnerSafe([own,Remote("rival",6f,1)]),
                "an owner treats its own remote as live when a rival's waiting remote can ignite it");
        }

        // A remote whose target left waited forever, holding a bomb slot and keeping
        // its area looking imminently dangerous to every CPU.
        {
            var f=new Fixture(Fixture.Flat(spawns:[(3,3),(10,10)]),2,64,"medium");
            f.Session.AiTestAddHuman("cpu-1",1);f.Step(61);
            var bot=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-0");var human=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-1");
            bot.HasRemote=true;
            var remote=new BlastBomb{Id="stale-remote",OwnerId=bot.Id,IsRemote=true,X=3.5f,Z=9.5f,CellX=3,CellZ=9};
            f.Session.AiTestAddBomb(remote);
            int fired=-1;
            for(int tick=0;tick<240&&fired<0;tick++){human.InvincibleTimer=2;human.Input=default;f.Step();if(remote.Exploded)fired=tick;}
            Check(fired>=0&&bot.Alive,$"a CPU clears a remote that no longer threatens anything once it is safe to ({(fired<0?"never":fired/30f+" s")})");
        }

        // A rival behind a long wall is a few cells away by air and many on foot. The second
        // run emulates the carried-fuse rule of PR #152 (a held fuse burns outside charging):
        // the bomb must leave the hand before it can burst there and land clear of the thrower.
        foreach(bool burning in new[]{false,true})
        {
            var stage=Fixture.Flat(23,17,[(8,3),(12,3)]);
            for(int z=1;z<13;z++)stage.Cells[10,z]=CellDef.Pillar;
            var f=new Fixture(stage,2,64,"hard");
            f.Session.AiTestAddHuman("cpu-1",1);f.Session.AiTestPosition("cpu-1",12.5f,3.5f);f.Step(61);
            var bot=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-0");var human=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-1");
            var flying=new HashSet<string>();float landed=float.PositiveInfinity,fuseAtRelease=-1,clearOfThrower=0;int pumps=-1;bool burstInHand=false;
            BlastBomb? held=null;
            for(int tick=0;tick<450&&!float.IsFinite(landed);tick++)
            {
                human.InvincibleTimer=2;human.Input=default;f.Step();
                if(held is not null&&held.State==BombState.Carried&&burning&&held.RequestedPumps==0&&held.ChargeRemaining<=0)
                {held.FuseTimer-=1/30f;if(held.FuseTimer<=0)burstInHand=true;}
                foreach(var b in f.Session.AiTestBombs)if(b.OwnerId==bot.Id)
                {
                    if(b.State==BombState.Carried)held=b;
                    if(b.State==BombState.Flying&&flying.Add(b.Id)){fuseAtRelease=b.FuseTimer;pumps=b.Pumps;}
                    else if(b.State==BombState.Resting&&flying.Remove(b.Id))
                    {
                        landed=MathF.Sqrt((b.X-human.X)*(b.X-human.X)+(b.Z-human.Z)*(b.Z-human.Z));
                        clearOfThrower=MathF.Sqrt((b.X-bot.X)*(b.X-bot.X)+(b.Z-bot.Z)*(b.Z-bot.Z))-b.BlastRadius;
                    }
                }
            }
            f.Step(90);
            string label=burning?"with a burning carried fuse":"with a paused carried fuse";
            Check(landed<=1.6f&&pumps>=1&&bot.X<10&&clearOfThrower>0&&!burstInHand&&bot.Alive,
                $"Hard CPU lobs a charged bomb over a wall onto a rival {label} ({(float.IsFinite(landed)?$"{landed:F2} cells from the target, pumps {pumps}, released with {fuseAtRelease:F2} s, {clearOfThrower:F2} cells outside its own blast":"no throw")}, alive={bot.Alive})");
        }
        return checks;
    }
}
