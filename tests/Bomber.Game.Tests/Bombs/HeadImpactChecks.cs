using System.Text.Json;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;

/// <summary>A bomb landing on a head knocks the player down once, then falls beside them
/// and keeps burning. It must not juggle on the same head: repeated knockdowns stun-lock
/// the victim, and a bomb that never touches down can hold its fuse indefinitely.</summary>
internal static class HeadImpactChecks
{
    internal sealed record Trace(int Knockdowns,int FirstHitTick,int FirstLandingTick,int ExplosionTick,float LandingClearance,bool VictimAlive,string Log);

    /// <summary>Thrower in slot 0 lobs one bomb at <paramref name="target"/> (pointer aim);
    /// slot 1 stands still at (6.5, <paramref name="victimZ"/>).</summary>
    internal static Trace Throw(System.Numerics.Vector2 target,float victimZ=10.5f,int pumps=0,int ticks=200,bool self=false,int? wallZ=null)
    {
        var c=new CellDef[21,21];for(int x=0;x<21;x++)for(int z=0;z<21;z++)c[x,z]=z==wallZ?CellDef.Pillar:CellDef.Floor0;
        var m=new LocalMatch(new MatchOptions{HumanPlayers=2,BotPlayers=0,Practice=false},
            new StageLayout{Id="fixture",Width=21,Height=21,Cells=c,Spawns=[(6,6),(6,(int)victimZ)],SoftBlockDensity=0});
        Step(m,64);
        m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,10);m.SetInput(0,default);Step(m,2);
        if(Player(m,0).GetProperty("carrying").GetString()!="bomb")throw new InvalidOperationException("Fixture did not lift.");
        for(int i=0;i<pumps;i++){m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,2);m.SetInput(0,default);Step(m,16);}
        m.SetInput(0,new PlayerInput(0,0,AimTarget:target));m.Tick();
        m.SetInput(0,new PlayerInput(0,0,B:true,AimTarget:target));m.Tick();m.SetInput(0,default);
        int index=self?0:1,knockdowns=0,landing=-1,explosion=-1,hit=-1;float clearance=-1;bool flying=true;
        var log=new System.Text.StringBuilder();var seen=new HashSet<long>();
        for(int tick=0;tick<ticks;tick++)
        {
            m.Tick();
            var state=State(m);var victim=state.GetProperty("players")[index];
            bool stunned=victim.GetProperty("stunned").GetBoolean();
            if(stunned&&hit<0)hit=tick;
            string victimId=victim.GetProperty("id").GetString()!;
            foreach(var e in state.GetProperty("events").EnumerateArray())
                if(e.GetProperty("kind").GetString()=="knockdown"&&e.TryGetProperty("playerId",out var who)&&who.GetString()==victimId&&seen.Add(e.GetProperty("seq").GetInt64()))knockdowns++;
            var bombs=state.GetProperty("bombs");
            if(bombs.GetArrayLength()>0)
            {
                var b=bombs[0];string st=b.GetProperty("state").GetInt32() switch{0=>"resting",1=>"rolling",2=>"carried",_=>"flying"};
                if(flying&&st!="flying"&&landing<0)
                {
                    landing=tick;
                    float dx=b.GetProperty("x").GetSingle()-victim.GetProperty("x").GetSingle(),dz=b.GetProperty("z").GetSingle()-victim.GetProperty("z").GetSingle();
                    clearance=MathF.Sqrt(dx*dx+dz*dz);
                }
                flying=st=="flying";
                log.Append($"t{tick} {st} y={b.GetProperty("y").GetSingle():F2} fuse={b.GetProperty("fuse").GetSingle():F2} stunned={stunned}\n");
            }
            else if(explosion<0&&state.GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="blast"))explosion=tick;
            if(explosion>=0&&tick>explosion+3)break;
        }
        var alive=State(m).GetProperty("players")[index];
        return new(knockdowns,hit,landing,explosion,clearance,alive.GetProperty("alive").GetBoolean()&&!alive.GetProperty("ghost").GetBoolean(),log.ToString());
    }

    public static int Run()
    {
        int count=0;
        void Check(string name,Action check){check();count++;Console.WriteLine("PASS "+name);}
        foreach(int pumps in new[]{0,1,3})
            Check($"a bomb thrown onto a head knocks the victim down once and falls beside them (pumps={pumps})",()=>Expect(Throw(new(6.5f,10.5f),pumps:pumps),"enemy"));
        Check("a lob onto the thrower's own head knocks them down once and falls beside them",()=>Expect(Throw(new(6.5f,6.5f),self:true),"self"));
        Check("a glancing head hit still knocks down once and lands clear",()=>Expect(Throw(new(6.75f,10.6f)),"glancing"));
        Check("a head hit against a wall glances back into the open instead of dropping onto the victim",()=>Expect(Throw(new(6.5f,10.5f),pumps:3,wallZ:11),"wall"));
        Check("a second bomb chains a knockdown on a downed player after the impact cooldown",ChainTwoBombs);
        return count;
    }
    static void Expect(Trace t,string name)
    {
        if(t.FirstHitTick<0)throw new InvalidOperationException($"{name}: fixture throw missed the head.");
        if(t.Knockdowns!=1)throw new InvalidOperationException($"{name}: one bomb knocked the same head down {t.Knockdowns} times (juggle).\n{t.Log}");
        // The hop off a head lasts well under a second; the bomb then rests beside the
        // victim or has already burst on its own fuse.
        int end=t.FirstLandingTick>=0?t.FirstLandingTick:t.ExplosionTick;
        if(end<0||end-t.FirstHitTick>30)throw new InvalidOperationException($"{name}: bomb stayed airborne over the head for {(end<0?"ever":(end-t.FirstHitTick)/30f+" s")}.\n{t.Log}");
        if(t.FirstLandingTick>=0&&t.LandingClearance<.55f)throw new InvalidOperationException($"{name}: bomb came to rest {t.LandingClearance:F2} cells from the victim, on top of them.");
    }

    public static void Measure()
    {
        foreach(var (name,trace) in new[]{
            ("enemy head, no pumps",Throw(new(6.5f,10.5f))),("enemy head, 3 pumps",Throw(new(6.5f,10.5f),pumps:3)),
            ("own head, range 0",Throw(new(6.5f,6.5f),self:true)),("wall behind victim",Throw(new(6.5f,10.5f),pumps:3,wallZ:11))})
            Console.WriteLine($"{name}: knockdowns={trace.Knockdowns} hit={trace.FirstHitTick} firstLanding={trace.FirstLandingTick} explosion={trace.ExplosionTick} clearance={trace.LandingClearance:F2} alive={trace.VictimAlive}\n{trace.Log}");
    }

    /// <summary>Successive contacts still chain (iteration-19 rule: no blast immunity while
    /// down); only one bomb's single flight is limited to one knockdown per head.</summary>
    static void ChainTwoBombs()
    {
        var c=new CellDef[21,21];for(int x=0;x<21;x++)for(int z=0;z<21;z++)c[x,z]=CellDef.Floor0;
        var m=new LocalMatch(new MatchOptions{HumanPlayers=2,BotPlayers=0,Practice=false},
            new StageLayout{Id="fixture",Width=21,Height=21,Cells=c,Spawns=[(6,6),(6,10)],SoftBlockDensity=0});
        Step(m,64);var target=new System.Numerics.Vector2(6.5f,10.5f);
        m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,10);m.SetInput(0,default);Step(m,2);
        m.SetInput(0,new PlayerInput(0,0,AimTarget:target));m.Tick();
        m.SetInput(0,new PlayerInput(0,0,B:true,AimTarget:target));m.Tick();m.SetInput(0,default);m.Tick();
        // Create a second bomb overhead and hold it past the first impact's cooldown.
        m.SetInput(0,new PlayerInput(0,0,A:true,B:true,AimTarget:target));m.Tick();
        m.SetInput(0,new PlayerInput(0,0,B:true,AimTarget:target));Step(m,14);
        m.SetInput(0,new PlayerInput(0,0,AimTarget:target));m.Tick();m.SetInput(0,default);
        var knockdowns=new List<long>();var seen=new HashSet<long>();long recovered=-1;
        for(int tick=0;tick<90;tick++)
        {
            m.Tick();
            foreach(var e in State(m).GetProperty("events").EnumerateArray())
            {
                if(!seen.Add(e.GetProperty("seq").GetInt64())||!e.TryGetProperty("playerId",out var who)||who.GetString()!=Player(m,1).GetProperty("id").GetString())continue;
                string kind=e.GetProperty("kind").GetString()!;
                if(kind=="knockdown")knockdowns.Add(e.GetProperty("tick").GetInt64());
                if(kind=="recover"&&recovered<0)recovered=e.GetProperty("tick").GetInt64();
            }
        }
        if(knockdowns.Count!=2)throw new InvalidOperationException($"Two bombs on a downed head produced {knockdowns.Count} knockdowns.");
        if(knockdowns[1]-knockdowns[0]<10)throw new InvalidOperationException("Second contact ignored the impact cooldown.");
        if(recovered>=0&&recovered<knockdowns[1])throw new InvalidOperationException("Second hit waited for full recovery instead of chaining the knockdown.");
    }

    static void Step(LocalMatch m,int ticks){for(int i=0;i<ticks;i++)m.Tick();}
    static JsonElement State(LocalMatch m){using var d=JsonDocument.Parse(m.StateJson!);return d.RootElement.GetProperty("d").Clone();}
    static JsonElement Player(LocalMatch m,int index)=>State(m).GetProperty("players")[index];
}
