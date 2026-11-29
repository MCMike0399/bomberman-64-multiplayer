using System.Collections;
using System.Reflection;
using System.Text.Json;
using Bomber.Game.Simulation;
using Bomber.Game.Simulation.Ai;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

// What a spectator notices in an all-CPU match: bots walking a step forward and a
// step back, busy without getting anywhere, versus decisive fights that end rounds.
// Every bot is observed, not only the first slot, because duels involve two bots.
static class PlayQualityDiagnostics
{
    internal static readonly string[] Stages=["sunken-temple","rock-garden","up-and-down","top-rules","blizzard-battle","greedy-trap","field-of-grass","in-the-gutter","sea-sick","lost-at-sea"];
    internal static readonly string[] Levels=["easy","medium","hard"];
    internal static readonly int[] Seeds=[64,9876,123];
    const int Sample=3;            // ticks per heading sample (0.1 s)
    const float MinSample=.06f;    // cells moved in a sample to count as walking
    const float ShortLeg=1.5f;     // a reversal after less than this many cells is a dither
    const int Window=60;           // two-second efficiency window
    const float BusyPath=1.5f,NowhereNet=.6f;

    internal sealed record Result(string Stage,string Difficulty,int Seed,int Bots,int ActiveTicks,int EligibleBotTicks,
        int MovingBotTicks,int Reversals,int ShortReversals,int DitherReversals,int Windows,int NowhereWindows,int InputFlips,
        int Bombs,int RivalThreatBombs,int Rounds,int HurryRounds,int RivalKills,int SelfKills,int EnvironmentDeaths,
        int LongestDitherStreak,string WorstBot,int WorstBotDithers,int WorstTick,int SelfStunned,int SelfChained,int SelfPlanned,int Throws,int HeadHits,int SelfThrown);

    static T Field<T>(BlastSession session,string name)=>(T)typeof(BlastSession).GetField(name,BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(session)!;

    sealed class Track
    {
        public float SX,SZ,PX,PZ;public bool SampleEligible;
        public int LegDir=-1;public float LegLength;
        public int LastOwnBombTick=-1000;
        public int Dithers,Streak,LastDitherTick=-1000;
        public float InX,InZ;
        public readonly float[] HX=new float[Window+1],HZ=new float[Window+1];public readonly bool[] HE=new bool[Window+1];
    }

    internal static Result Run(string stageId,string level,int seed,int bots,int ticks=2700,Action<int,BlastPlayer,string>? onDither=null)
    {
        var arena=BlastStages.Get(stageId);var f=new Fixture(arena,bots,seed,level);
        var soft=Field<SoftBlockGrid>(f.Session,"_softBlocks");
        var events=(IEnumerable)typeof(BlastSession).GetField("_presentationEvents",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(f.Session)!;
        long lastSeq=0;var tracks=new Dictionary<string,Track>();var known=new HashSet<string>();
        int active=0,eligibleTicks=0,moving=0,reversals=0,shortRev=0,dither=0,windows=0,nowhere=0,flips=0,bombs=0,threats=0;
        int rounds=0,hurryRounds=0,rivalKills=0,selfKills=0,envDeaths=0,longest=0,worstTick=0;bool hurrySeen=false;
        int selfStunned=0,selfChained=0,selfPlanned=0,selfThrown=0;var fuses=new Dictionary<string,(string Owner,float Fuse,bool Remote)>();
        var stunnedBefore=new Dictionary<string,bool>();int throwsSeen=0,headHits=0;var flying=new HashSet<string>();var thrownIds=new HashSet<string>();
        for(int tick=0;tick<ticks;tick++)
        {
            f.Step();
            if(f.State==Burbuja.Realtime.Abstractions.LobbyState.Ended)break;
            foreach(var e in events)
            {
                var t=e.GetType();long seq=(long)t.GetProperty("Seq")!.GetValue(e)!;if(seq<=lastSeq)continue;lastSeq=seq;
                string kind=(string)t.GetProperty("Kind")!.GetValue(e)!;
                if(kind=="round-over"){rounds++;if(hurrySeen)hurryRounds++;hurrySeen=false;}
                else if(kind=="knockdown"&&(string?)t.GetProperty("Reason")!.GetValue(e)=="falling-bomb")headHits++;
                else if(kind=="death")
                {
                    string? victim=(string?)t.GetProperty("PlayerId")!.GetValue(e),cause=(string?)t.GetProperty("CausedBy")!.GetValue(e);
                    if(cause is null)envDeaths++;else if(cause==victim)
                    {
                        selfKills++;
                        // Classify: knocked down first, own bomb ignited early by a chain, or a plain planning failure.
                        bool chained=fuses.Any(kv=>kv.Value.Owner==victim&&!kv.Value.Remote&&kv.Value.Fuse>.15f&&!f.Session.AiTestBombs.Any(b=>b.Id==kv.Key&&!b.Exploded));
                        bool thrown=fuses.Any(kv=>kv.Value.Owner==victim&&thrownIds.Contains(kv.Key)&&!f.Session.AiTestBombs.Any(b=>b.Id==kv.Key&&!b.Exploded));
                        if(thrown)selfThrown++;
                        if(stunnedBefore.GetValueOrDefault(victim!))selfStunned++;else if(chained)selfChained++;else selfPlanned++;
                    }
                    else rivalKills++;
                    onDither?.Invoke(tick,f.Session.AiTestPlayers.First(x=>x.Id==victim),$"DEATH cause={cause??"env"} reason={t.GetProperty("Reason")!.GetValue(e)}");
                }
            }
            foreach(var b in f.Session.AiTestBombs)
            {
                if(b.State==BombState.Flying&&!b.Exploded&&flying.Add(b.Id)){throwsSeen++;thrownIds.Add(b.Id);}
                // A thrown bomb threatens where it lands; count that like a placement.
                if(b.State==BombState.Resting&&flying.Remove(b.Id)&&f.Session.AiTestPhase is RoundPhase.Fight or RoundPhase.Hurry)
                    foreach(var p in f.Session.AiTestPlayers)if(p.Id!=b.OwnerId&&p.Alive&&!p.Ghost&&
                        BlastGeometry.Contains(arena,soft,b.X,b.Tier,b.Z,b.BlastRadius,p.X,p.Y,p.Z,b.IsRed)){threats++;break;}
            }
            fuses.Clear();foreach(var b in f.Session.AiTestBombs)if(!b.Exploded)fuses[b.Id]=(b.OwnerId??"",b.FuseTimer,b.IsRemote);
            foreach(var p in f.Session.AiTestPlayers)stunnedBefore[p.Id]=p.StunTimer>0||p.CarriedById!=null||p.KnockdownReason!=null;
            var phase=f.Session.AiTestPhase;
            if(phase is not (RoundPhase.Fight or RoundPhase.Hurry)){foreach(var tr in tracks.Values){tr.LegDir=-1;tr.SampleEligible=false;Array.Clear(tr.HE);}continue;}
            if(phase==RoundPhase.Hurry)hurrySeen=true;
            active++;
            foreach(var bomb in f.Session.AiTestBombs)if(known.Add(bomb.Id))
            {
                bombs++;
                if(tracks.TryGetValue(bomb.OwnerId??"",out var owner))owner.LastOwnBombTick=tick;
                foreach(var p in f.Session.AiTestPlayers)if(p.Id!=bomb.OwnerId&&p.Alive&&!p.Ghost&&
                    BlastGeometry.Contains(arena,soft,bomb.X,bomb.Tier,bomb.Z,bomb.BlastRadius,p.X,p.Y,p.Z,bomb.IsRed)){threats++;break;}
            }
            foreach(var p in f.Session.AiTestPlayers)
            {
                if(!tracks.TryGetValue(p.Id,out var tr))tracks[p.Id]=tr=new Track{SX=p.X,SZ=p.Z,PX=p.X,PZ=p.Z};
                bool eligible=p.Alive&&!p.Ghost&&p.CarriedById==null&&p.StunTimer<=0&&!p.Airborne&&!p.Falling&&p.KickWindupRemaining<=0&&p.KickRecoveryRemaining<=0;
                int slot=tick%(Window+1);tr.HX[slot]=p.X;tr.HZ[slot]=p.Z;tr.HE[slot]=eligible;
                if(!eligible){tr.LegDir=-1;tr.SampleEligible=false;tr.PX=p.X;tr.PZ=p.Z;continue;}
                eligibleTicks++;
                float step=MathF.Sqrt((p.X-tr.PX)*(p.X-tr.PX)+(p.Z-tr.PZ)*(p.Z-tr.PZ));tr.PX=p.X;tr.PZ=p.Z;
                if(step>.02f&&p.Input.Length>.05f)moving++;
                // Commanded heading reversals, even inside one cell.
                if(p.Input.Length>.3f)
                {
                    float ix=p.Input.X/p.Input.Length,iz=p.Input.Z/p.Input.Length;
                    if(tr.InX*ix+tr.InZ*iz<-.5f)flips++;
                    tr.InX=ix;tr.InZ=iz;
                }
                if(tick%Sample==0)
                {
                    if(tr.SampleEligible)
                    {
                        float dx=p.X-tr.SX,dz=p.Z-tr.SZ;
                        if(MathF.Abs(dx)+MathF.Abs(dz)>=MinSample)
                        {
                            int dir=MathF.Abs(dx)>=MathF.Abs(dz)?(dx>0?0:2):(dz>0?1:3);
                            float along=MathF.Max(MathF.Abs(dx),MathF.Abs(dz));
                            if(dir==tr.LegDir)tr.LegLength+=along;
                            else
                            {
                                if(tr.LegDir>=0&&(dir+2)%4==tr.LegDir)
                                {
                                    reversals++;
                                    if(tr.LegLength<ShortLeg)
                                    {
                                        shortRev++;
                                        // Walking off a just-placed bomb is the intended placement retreat.
                                        if(tick-tr.LastOwnBombTick>45)
                                        {
                                            dither++;tr.Dithers++;
                                            tr.Streak=tick-tr.LastDitherTick<60?tr.Streak+1:1;tr.LastDitherTick=tick;
                                            if(tr.Streak>longest){longest=tr.Streak;worstTick=tick;}
                                            onDither?.Invoke(tick,p,$"leg={tr.LegLength:F2}");
                                        }
                                    }
                                }
                                tr.LegDir=dir;tr.LegLength=along;
                            }
                        }
                    }
                    tr.SX=p.X;tr.SZ=p.Z;tr.SampleEligible=true;
                }
                if(tick%30==0&&tick>=Window)
                {
                    bool all=true;float path=0;
                    for(int i=0;i<Window&&all;i++)
                    {
                        int a=(tick-Window+i)%(Window+1),b=(tick-Window+i+1)%(Window+1);
                        all=tr.HE[a]&&tr.HE[b];
                        path+=MathF.Sqrt((tr.HX[b]-tr.HX[a])*(tr.HX[b]-tr.HX[a])+(tr.HZ[b]-tr.HZ[a])*(tr.HZ[b]-tr.HZ[a]));
                    }
                    if(all)
                    {
                        windows++;
                        int s=(tick-Window)%(Window+1);
                        float net=MathF.Sqrt((p.X-tr.HX[s])*(p.X-tr.HX[s])+(p.Z-tr.HZ[s])*(p.Z-tr.HZ[s]));
                        if(path>BusyPath&&net<NowhereNet&&tick-tr.LastOwnBombTick>Window)nowhere++;
                    }
                }
            }
        }
        var worst=tracks.OrderByDescending(kv=>kv.Value.Dithers).FirstOrDefault();
        return new(stageId,level,seed,bots,active,eligibleTicks,moving,reversals,shortRev,dither,windows,nowhere,flips,bombs,threats,
            rounds,hurryRounds,rivalKills,selfKills,envDeaths,longest,worst.Key??"",worst.Value?.Dithers??0,worstTick,selfStunned,selfChained,selfPlanned,throwsSeen,headHits,selfThrown);
    }

    internal static List<Result> Matrix(IReadOnlyList<string> stages,IReadOnlyList<string> levels,IReadOnlyList<int> seeds,IReadOnlyList<int> roster,int ticks)
    {
        var cases=(from s in stages from l in levels from seed in seeds from b in roster select (s,l,seed,b)).ToArray();
        var results=new Result[cases.Length];
        Parallel.For(0,cases.Length,i=>{var c=cases[i];results[i]=Run(c.s,c.l,c.seed,c.b,ticks);});
        return results.ToList();
    }

    internal sealed record Summary(string Scope,int Runs,double BotMinutes,double DithersPerBotMinute,double ShortReversalsPerBotMinute,
        double NowhereShare,double InputFlipsPerBotMinute,double MovingShare,double ThreatsPerBotMinute,double RoundsPerMinute,
        double RivalKillsPerMinute,double SelfKillsPerMinute,double HurryRoundShare,int LongestDitherStreak);

    internal static Summary Summarize(string scope,IEnumerable<Result> rs)
    {
        var r=rs.ToList();double bm=r.Sum(x=>x.EligibleBotTicks)/1800.0,m=r.Sum(x=>x.ActiveTicks)/1800.0;int rounds=r.Sum(x=>x.Rounds);
        return new(scope,r.Count,Math.Round(bm,1),R(r.Sum(x=>x.DitherReversals)/bm),R(r.Sum(x=>x.ShortReversals)/bm),
            R((double)r.Sum(x=>x.NowhereWindows)/Math.Max(1,r.Sum(x=>x.Windows))),R(r.Sum(x=>x.InputFlips)/bm),
            R((double)r.Sum(x=>x.MovingBotTicks)/Math.Max(1,r.Sum(x=>x.EligibleBotTicks))),R(r.Sum(x=>x.RivalThreatBombs)/bm),
            R(rounds/m),R(r.Sum(x=>x.RivalKills)/m),R(r.Sum(x=>x.SelfKills)/m),R((double)r.Sum(x=>x.HurryRounds)/Math.Max(1,rounds)),
            r.Count==0?0:r.Max(x=>x.LongestDitherStreak));
        static double R(double v)=>Math.Round(v,3);
    }

    static List<Summary> Summaries(List<Result> results)
    {
        var list=new List<Summary>{Summarize("all",results)};
        foreach(var l in results.Select(r=>r.Difficulty).Distinct())list.Add(Summarize(l,results.Where(r=>r.Difficulty==l)));
        foreach(var b in results.Select(r=>r.Bots).Distinct())list.Add(Summarize($"{b}-bots",results.Where(r=>r.Bots==b)));
        foreach(var s in results.Select(r=>r.Stage).Distinct())list.Add(Summarize(s,results.Where(r=>r.Stage==s)));
        return list;
    }

    static void Print(List<Summary> list)
    {
        Console.WriteLine($"{"scope",-16}{"runs",5}{"botmin",8}{"dith/m",8}{"short/m",8}{"nowhere",8}{"flips/m",8}{"moving",7}{"thr/m",7}{"rnd/m",7}{"kill/m",7}{"self/m",7}{"hurry",7}{"streak",7}");
        foreach(var s in list)Console.WriteLine($"{s.Scope,-16}{s.Runs,5}{s.BotMinutes,8:F0}{s.DithersPerBotMinute,8:F2}{s.ShortReversalsPerBotMinute,8:F2}{s.NowhereShare,8:P1}{s.InputFlipsPerBotMinute,8:F1}{s.MovingShare,7:P0}{s.ThreatsPerBotMinute,7:F2}{s.RoundsPerMinute,7:F2}{s.RivalKillsPerMinute,7:F2}{s.SelfKillsPerMinute,7:F2}{s.HurryRoundShare,7:P0}{s.LongestDitherStreak,7}");
    }

    public static void Run(string[] args)
    {
        string? output=args.FirstOrDefault(a=>a.StartsWith("--output="))?[9..];
        string? compare=args.FirstOrDefault(a=>a.StartsWith("--compare="))?[10..];
        int ticks=int.Parse(args.FirstOrDefault(a=>a.StartsWith("--ticks="))?[8..]??"2700");
        string[] stages=args.FirstOrDefault(a=>a.StartsWith("--stages="))?[9..].Split(',')??Stages;
        string[] levels=args.FirstOrDefault(a=>a.StartsWith("--levels="))?[9..].Split(',')??Levels;
        int[] seeds=args.FirstOrDefault(a=>a.StartsWith("--seeds="))?[8..].Split(',').Select(int.Parse).ToArray()??Seeds;
        int[] roster=args.FirstOrDefault(a=>a.StartsWith("--bots="))?[7..].Split(',').Select(int.Parse).ToArray()??[4,8];
        string? deep=args.FirstOrDefault(a=>a.StartsWith("--deep-trace="))?[13..];
        if(deep!=null){PlayQualityTrace.Run(deep);return;}
        string? trace=args.FirstOrDefault(a=>a.StartsWith("--pq-trace="))?[11..];
        if(trace!=null)
        {
            // stage,level,seed,bots: print every dither with its tick and bot.
            var p=trace.Split(',');
            var r=Run(p[0],p[1],int.Parse(p[2]),int.Parse(p[3]),ticks,(tick,bot,info)=>Console.WriteLine($"T{tick,5} {bot.Id} ({bot.X:F2},{bot.Z:F2}) {info}"));
            Console.WriteLine(JsonSerializer.Serialize(r));return;
        }
        var clock=System.Diagnostics.Stopwatch.StartNew();
        var results=Matrix(stages,levels,seeds,roster,ticks);
        var summaries=Summaries(results);
        Print(summaries);
        Console.WriteLine($"{results.Count} runs in {clock.Elapsed.TotalSeconds:F1}s; self-kills {results.Sum(r=>r.SelfKills)}: stunned {results.Sum(r=>r.SelfStunned)}, chained early {results.Sum(r=>r.SelfChained)}, plain {results.Sum(r=>r.SelfPlanned)}; rival kills {results.Sum(r=>r.RivalKills)}; bombs {results.Sum(r=>r.Bombs)}; throws {results.Sum(r=>r.Throws)} (easy {results.Where(r=>r.Difficulty=="easy").Sum(r=>r.Throws)}, medium {results.Where(r=>r.Difficulty=="medium").Sum(r=>r.Throws)}, hard {results.Where(r=>r.Difficulty=="hard").Sum(r=>r.Throws)}), head hits {results.Sum(r=>r.HeadHits)}, self-kills by own thrown bomb {results.Sum(r=>r.SelfThrown)}");
        foreach(var w in results.OrderByDescending(r=>r.LongestDitherStreak).Take(8))
            Console.WriteLine($"worst streak {w.LongestDitherStreak} at T{w.WorstTick}: {w.Stage} {w.Difficulty} seed={w.Seed} bots={w.Bots} ({w.WorstBot} {w.WorstBotDithers} dithers)");
        if(output!=null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output))!);
            File.WriteAllText(output,JsonSerializer.Serialize(new{results,summaries},new JsonSerializerOptions{WriteIndented=true})+"\n");
        }
        if(compare!=null)
        {
            var before=JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(compare)).GetProperty("summaries").EnumerateArray()
                .ToDictionary(e=>e.GetProperty("Scope").GetString()!,e=>e);
            Console.WriteLine("\nbefore -> after");
            foreach(var s in summaries)if(before.TryGetValue(s.Scope,out var b))
                Console.WriteLine($"{s.Scope,-16} dith/m {b.GetProperty("DithersPerBotMinute").GetDouble(),6:F2}->{s.DithersPerBotMinute,-6:F2} nowhere {b.GetProperty("NowhereShare").GetDouble(),6:P1}->{s.NowhereShare,-6:P1} "+
                    $"flips/m {b.GetProperty("InputFlipsPerBotMinute").GetDouble(),5:F1}->{s.InputFlipsPerBotMinute,-5:F1} thr/m {b.GetProperty("ThreatsPerBotMinute").GetDouble(),5:F2}->{s.ThreatsPerBotMinute,-5:F2} "+
                    $"rnd/m {b.GetProperty("RoundsPerMinute").GetDouble(),5:F2}->{s.RoundsPerMinute,-5:F2} kill/m {b.GetProperty("RivalKillsPerMinute").GetDouble(),5:F2}->{s.RivalKillsPerMinute,-5:F2} "+
                    $"self/m {b.GetProperty("SelfKillsPerMinute").GetDouble(),5:F2}->{s.SelfKillsPerMinute,-5:F2} streak {b.GetProperty("LongestDitherStreak").GetInt32()}->{s.LongestDitherStreak}");
        }
    }
}

static class PlayQualityTrace
{
    static object? F(object o,string name)=>o.GetType().GetField(name,System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.Instance)?.GetValue(o);
    /// <summary>--deep-trace=stage,level,seed,bots,botId,from,to prints one bot's planner state per tick.</summary>
    public static void Run(string spec)
    {
        // bots: a CPU count, "idle", or "idle:N" for N starting bombs (the agency comparison uses 3).
        var p=spec.Split(',');var arena=BlastStages.Get(p[0]);bool idle=p[3].StartsWith("idle");
        int? capacity=p[3].StartsWith("idle:")?int.Parse(p[3][5..]):null;
        var f=new Fixture(arena,idle?2:int.Parse(p[3]),int.Parse(p[2]),p[1],startingBombs:capacity);
        BlastPlayer? human=null;
        if(idle)
        {
            // Same setup as AgencyDiagnostics.IdleHuman: cpu-0 is an idle, renewed-invulnerable player.
            f.Session.AiTestAddHuman("cpu-0",0);var spawn=arena.Spawns[0];f.Session.AiTestPosition("cpu-0",spawn.X+.5f,spawn.Z+.5f);f.Step(61);
            human=f.Session.AiTestPlayers.Single(x=>x.Id=="cpu-0");
        }
        string id=p[4];int from=int.Parse(p[5]),to=int.Parse(p[6]);var graph=NavigationGraph.For(arena);
        // Optional extra fields: x:z cells whose danger interval to print.
        var cells=p.Length>7?p.Skip(7).Select(c=>{var xz=c.Split(':');return (X:int.Parse(xz[0]),Z:int.Parse(xz[1]));}).ToArray():null;
        var motions=(System.Collections.IDictionary)F(f.Session,"_botMotion")!;var goals=(Dictionary<string,int>)F(f.Session,"_aiCommittedGoals")!;
        for(int tick=0;tick<=to;tick++)
        {
            if(human!=null){human.InvincibleTimer=2;human.Input=default;}
            f.Step();if(tick<from)continue;
            var bot=f.Session.AiTestPlayers.Single(x=>x.Id==id);
            var m=motions.Contains(id)?motions[id]:null;int cell=graph.Cell(bot.X,bot.Z,bot.Y);
            string C(int c)=>c<0?"-":$"({graph.X(c)},{graph.Z(c)})";
            int goal=goals.TryGetValue(id,out int g)?g:-1;
            string bombs=string.Join(" ",f.Session.AiTestBombs.Where(b=>b.OwnerId==id&&!b.Exploded).Select(b=>$"{b.Mode}@({b.X:F1},{b.Z:F1}) fuse={b.FuseTimer:F1}"));
            Console.WriteLine($"T{tick} {f.Session.AiTestPhase} cell={C(cell)} pos=({bot.X:F2},{bot.Z:F2}) in=({bot.Input.X:F2},{bot.Input.Z:F2},{(bot.Input.A?"A":"")}{(bot.Input.R?"R":"")}) "+
                $"wp={(m==null?"-":C((int)F(m,"Waypoint")!))} goal={C(goal)} avoid={(m==null?"-":C((int)F(m,"Avoid")!))} rec={(m==null?0:(int)F(m,"RecoveryUntil")!-tick)} roam={(m==null?"-":C((int)F(m,"Roam")!))} "+
                $"step={(m==null?"-":C((int)F(m,"StepTo")!))} bored={(m==null?0:(int)F(m,"BoredUntil")!-tick)} type={bot.BombType} fire={bot.FireLevel} active={bot.ActiveBombs}/{bot.BombCapacity} [{bombs}] "+
                "others="+string.Join(" ",f.Session.AiTestPlayers.Where(x=>x!=bot&&x.Alive&&!x.Ghost).Select(x=>$"{x.Id}({x.X:F1},{x.Z:F1})")));
            if(Environment.GetEnvironmentVariable("PROBE")=="1"&&cell>=0)
            {
                var mi=typeof(BlastSession).GetMethod("BotDirectionMoves",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
                var collide=typeof(BlastSession).GetMethod("CollidesWithSolid",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)!;
                Console.WriteLine("   moves N/S/E/W "+string.Join(" ",new[]{(0f,-1f),(0f,1f),(1f,0f),(-1f,0f)}.Select(d=>mi.Invoke(f.Session,[bot,cell,d.Item1,d.Item2]))));
                Console.WriteLine("   collideN "+collide.Invoke(f.Session,[bot.X,bot.Z-.6f,bot.Tier,bot]));
            }
            if(cells is not null)
            {
                var danger=(TimedDangerField)F(f.Session,"_aiDanger")!;
                Console.WriteLine("   danger "+string.Join(" ",cells.Select(c=>{int g2=graph.Cell(c.X+.5f,c.Z+.5f);return g2<0?"":$"({c.X},{c.Z})[{danger.Begin(g2,id):F2},{danger.End(g2,id):F2}]";})));
            }
        }
    }
}
