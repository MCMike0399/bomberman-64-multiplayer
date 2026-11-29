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

        // All-CPU matches on every arena: CPUs walked a step forward and a step back
        // about 35 times a bot-minute (main a96bfd13), one bot for 314 reversals in a row,
        // and killed themselves more often than each other.
        var results=PlayQualityDiagnostics.Matrix(PlayQualityDiagnostics.Stages,PlayQualityDiagnostics.Levels,PlayQualityDiagnostics.Seeds,[4,8],2700);
        var all=PlayQualityDiagnostics.Summarize("all",results);
        Check(all.Runs==180,"play-quality matrix covers 10 arenas, 3 levels, 3 seeds and 4/8 CPUs");
        Check(all.DithersPerBotMinute<=26,$"CPUs rarely reverse after a short step in all-CPU matches ({all.DithersPerBotMinute:F1} per bot-minute; main 35.1)");
        Check(all.LongestDitherStreak<=150,$"no CPU dithers for minutes on end ({all.LongestDitherStreak} reversals in a row; main 314)");
        int self=results.Sum(r=>r.SelfKills),rival=results.Sum(r=>r.RivalKills);
        Check(self<=.45f*(self+rival),$"most CPU deaths come from rivals, not their own bombs ({self} self, {rival} rival; main 311/258)");
        Check(all.RivalKillsPerMinute>=1.2,$"CPU fights end in kills ({all.RivalKillsPerMinute:F2} rival kills per match-minute; main 0.99)");

        // Mixed levels in one match, seats rotated. On main Easy won the most rounds.
        var tournament=TournamentDiagnostics.Run(PlayQualityDiagnostics.Stages,[64,9876,123,7],1,9000);
        var wins=tournament.RoundWins;
        Check(wins["hard"]>wins["medium"]&&wins["medium"]>wins["easy"],
            $"Hard beats Medium and Medium beats Easy in mixed matches (round wins {wins["easy"]}/{wins["medium"]}/{wins["hard"]})");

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

        // A rival behind a long wall is a few cells away by air and many on foot.
        {
            var stage=Fixture.Flat(23,17,[(8,3),(12,3)]);
            for(int z=1;z<13;z++)stage.Cells[10,z]=CellDef.Pillar;
            var f=new Fixture(stage,2,64,"hard");
            f.Session.AiTestAddHuman("cpu-1",1);f.Session.AiTestPosition("cpu-1",12.5f,3.5f);f.Step(61);
            var bot=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-0");var human=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-1");
            var flying=new HashSet<string>();float landed=float.PositiveInfinity;
            for(int tick=0;tick<450&&!float.IsFinite(landed);tick++)
            {
                human.InvincibleTimer=2;human.Input=default;f.Step();
                foreach(var b in f.Session.AiTestBombs)if(b.OwnerId==bot.Id)
                {
                    if(b.State==BombState.Flying)flying.Add(b.Id);
                    else if(b.State==BombState.Resting&&flying.Remove(b.Id))landed=MathF.Sqrt((b.X-human.X)*(b.X-human.X)+(b.Z-human.Z)*(b.Z-human.Z));
                }
            }
            Check(landed<=1.6f&&bot.X<10,$"Hard CPU lobs a charged bomb over a wall onto a rival instead of only walking around ({(float.IsFinite(landed)?landed.ToString("F2")+" cells from the target":"no throw")})");
        }
        return checks;
    }
}
