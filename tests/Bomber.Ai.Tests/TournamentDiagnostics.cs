using System.Collections;
using System.Reflection;
using System.Text.Json;
using Bomber.Game.Simulation;
using Bomber.Game.Simulation.Stages;

// Mixed-difficulty matches: does Hard actually beat Medium, and Medium beat Easy?
// Seats rotate through every assignment so spawn positions cannot favor a level.
static class TournamentDiagnostics
{
    internal static readonly string[] Levels=["easy","medium","hard"];
    internal sealed record Result(Dictionary<string,int> RoundWins,Dictionary<string,int> Deaths,Dictionary<string,int> SelfKills,int Rounds,int Draws,int Matches);

    internal static Result Run(IReadOnlyList<string> stages,IReadOnlyList<int> seeds,int perLevel,int ticks)
    {
        var cases=(from s in stages from seed in seeds from rotation in Enumerable.Range(0,3) select (s,seed,rotation)).ToArray();
        var partial=new Result[cases.Length];
        Parallel.For(0,cases.Length,i=>partial[i]=Match(cases[i].s,cases[i].seed,cases[i].rotation,perLevel,ticks));
        Dictionary<string,int> Sum(Func<Result,Dictionary<string,int>> pick)=>Levels.ToDictionary(l=>l,l=>partial.Sum(r=>pick(r).GetValueOrDefault(l)));
        return new(Sum(r=>r.RoundWins),Sum(r=>r.Deaths),Sum(r=>r.SelfKills),partial.Sum(r=>r.Rounds),partial.Sum(r=>r.Draws),partial.Length);
    }

    static Result Match(string stageId,int seed,int rotation,int perLevel,int ticks)
    {
        int bots=perLevel*3;
        var f=new Fixture(BlastStages.Get(stageId),bots,seed,"medium",suddenDeath:true,roundSeconds:120);
        var level=new Dictionary<string,string>();
        for(int i=0;i<bots;i++){string id="cpu-"+i,l=Levels[(i+rotation)%3];level[id]=l;f.Session.AiTestSetDifficulty(id,l);}
        var events=(IEnumerable)typeof(BlastSession).GetField("_presentationEvents",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(f.Session)!;
        long last=0;var wins=new Dictionary<string,int>();var deaths=new Dictionary<string,int>();var self=new Dictionary<string,int>();int rounds=0,draws=0;
        for(int tick=0;tick<ticks&&f.State!=Burbuja.Realtime.Abstractions.LobbyState.Ended;tick++)
        {
            f.Step();
            foreach(var e in events)
            {
                var t=e.GetType();long seq=(long)t.GetProperty("Seq")!.GetValue(e)!;if(seq<=last)continue;last=seq;
                string kind=(string)t.GetProperty("Kind")!.GetValue(e)!;string? player=(string?)t.GetProperty("PlayerId")!.GetValue(e);
                if(kind=="round-over"){rounds++;if(player is not null&&level.TryGetValue(player,out var w))wins[w]=wins.GetValueOrDefault(w)+1;else draws++;}
                else if(kind=="death"&&player is not null&&level.TryGetValue(player,out var d))
                {
                    deaths[d]=deaths.GetValueOrDefault(d)+1;
                    if((string?)t.GetProperty("CausedBy")!.GetValue(e)==player)self[d]=self.GetValueOrDefault(d)+1;
                }
            }
        }
        return new(wins,deaths,self,rounds,draws,1);
    }

    public static void Run(string[] args)
    {
        string[] stages=args.FirstOrDefault(a=>a.StartsWith("--stages="))?[9..].Split(',')??PlayQualityDiagnostics.Stages;
        int[] seeds=args.FirstOrDefault(a=>a.StartsWith("--seeds="))?[8..].Split(',').Select(int.Parse).ToArray()??[64,9876,123,7];
        int perLevel=int.Parse(args.FirstOrDefault(a=>a.StartsWith("--per-level="))?[12..]??"1");
        int ticks=int.Parse(args.FirstOrDefault(a=>a.StartsWith("--ticks="))?[8..]??"9000");
        var clock=System.Diagnostics.Stopwatch.StartNew();
        var r=Run(stages,seeds,perLevel,ticks);
        Console.WriteLine($"{r.Matches} matches, {r.Rounds} rounds ({r.Draws} draws) in {clock.Elapsed.TotalSeconds:F1}s, {perLevel} CPU(s) per level");
        foreach(var l in Levels)
            Console.WriteLine($"{l,-7} round wins {r.RoundWins[l],4} ({100.0*r.RoundWins[l]/Math.Max(1,r.Rounds-r.Draws),5:F1}%)  deaths {r.Deaths[l],4}  self-inflicted {r.SelfKills[l],4}");
        string? output=args.FirstOrDefault(a=>a.StartsWith("--output="))?[9..];
        if(output!=null)File.WriteAllText(output,JsonSerializer.Serialize(r,new JsonSerializerOptions{WriteIndented=true})+"\n");
    }
}
