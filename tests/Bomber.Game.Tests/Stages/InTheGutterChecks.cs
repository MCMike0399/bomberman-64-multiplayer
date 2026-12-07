using System.Numerics;
using System.Reflection;
using Bomber.Game.Matches;
using Bomber.Game.Simulation;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;
using static GameFixtures;

internal static class InTheGutterChecks
{
    public static int Run()
    {
        int checks=0;
        void Check(string name,Action test){test();checks++;Console.WriteLine("PASS In the Gutter "+name);}
        var stage=BlastStages.Get(BlastStages.InTheGutter);
        Check("shallow safe court, five posts and eight starts",()=>
        {
            Assert(stage.Id==BlastStages.InTheGutter&&stage.Width==21&&stage.Height==21,"Unknown stage fell back to another map.");
            Assert(!stage.RisingWater&&stage.Spawns.Distinct().Count()==8,"Current court needs eight safe starts without a flood.");
            Assert(stage.Cells.Cast<CellDef>().All(c=>!c.IsElimination),"Shallow court accidentally drowns players.");
            Assert(stage.Spawns.Take(4).All(c=>stage.SurfaceAt(c.X+.5f,c.Z+.5f)==2),"First four starts must occupy the tall post caps.");
            Assert(stage.At(10,10).Kind==CellKind.Pillar&&stage.At(10,10).ObstacleHeight==1.1f,"Center flow-marker post is missing.");
            Assert(stage.Spawns.Skip(4).All(c=>stage.At(c.X,c.Z).IsPassable&&stage.At(c.X,c.Z).Tier==0),"Extra seats need ground-level routes.");
        });
        Check("cover settings and connected spawn exits",()=>
        {
            foreach(int percent in new[]{0,50,100})
            {
                var match=new LocalMatch(new MatchOptions{Stage=stage.Id,HumanPlayers=8,BotPlayers=0,Seed=64,Advanced=new AdvancedRules{BlockPercent=percent}});
                var bits=Convert.FromBase64String(State(match).GetProperty("softBlocks").GetString()!);
                int count=bits.Sum(b=>BitOperations.PopCount((uint)b));
                Assert(count==48*percent/100,"Waterworks cover density ignores advanced settings.");
                foreach(var spawn in stage.Spawns)
                    Assert((bits[(spawn.Z*stage.Width+spawn.X)/8]&(1<<((spawn.Z*stage.Width+spawn.X)%8)))==0,"Cover occupies a spawn.");
            }
        });
        Check("flow is seeded bounded lateral water with calm",()=>
        {
            var states=new HashSet<int>();
            for(int tick=0;tick<6000;tick++)
            {
                float flow=GutterRules.Current(tick/30f,64,1);
                Assert(float.IsFinite(flow)&&Math.Abs(flow)<=GutterRules.CurrentSpeed,"Current exceeds its published budget.");
                Assert(flow==GutterRules.Current(tick/30f,64,1),"Current schedule is nondeterministic.");
                states.Add(Math.Sign(flow));
            }
            Assert(states.SetEquals([-1,0,1]),"Current never changes direction or calms.");
        });
        Check("current moves floor players but leaves post tops still",()=>
        {
            var match=Match();Fight(match);var session=Session(match);
            var p=session.AiTestPlayers.First();session.AiTestPosition(p.Id,10.5f,5.5f);
            float x=p.X;Step(match,30);
            Assert(p.Alive&&p.X<x-.5f&&Math.Abs(p.Z-5.5f)<.01f,"Safe shallow current fails to carry an idle player.");
            var elevated=session.AiTestPlayers.Skip(1).First();float topX=elevated.X,topZ=elevated.Z;
            Step(match,30);
            Assert(elevated.X==topX&&elevated.Z==topZ&&elevated.Y==2,"Current pushes a dry elevated start.");
        });
        Check("ordinary movement drops safely from a post",()=>
        {
            var match=Match();Fight(match);match.SetInput(0,new PlayerInput(0,1));Step(match,35);match.SetInput(0,default);
            Assert(Player(match).GetProperty("alive").GetBoolean()&&Player(match).GetProperty("y").GetSingle()==0,"Dropping into shallow water kills or leaves the player floating.");
        });
        Check("the iris marks the actual camper and applies one small, non-stunning knock",()=>
        {
            var match=Match();Fight(match);
            System.Text.Json.JsonElement Eye()=>State(match).GetProperty("gutter").GetProperty("eye");
            match.SetInput(0,new PlayerInput(0,1));Step(match,38);match.SetInput(0,default);
            for(int tick=0;tick<160&&!Eye().GetProperty("locked").GetBoolean();tick++)match.Tick();
            var camper=State(match).GetProperty("players")[1];
            static Vector2 Position(System.Text.Json.JsonElement p)=>new(p.GetProperty("x").GetSingle(),p.GetProperty("z").GetSingle());
            var start=Position(camper);
            Assert(Eye().GetProperty("locked").GetBoolean()&&Eye().GetProperty("y").GetSingle()==2&&
                Vector2.Distance(Position(Eye()),start)<.01f,"The marker does not center on the actual dry-cap target.");
            Assert(camper.GetProperty("y").GetSingle()==2,"The pressure shot landed before its warning.");
            var pressureEvents=new HashSet<long>();
            float peak=2;
            for(int tick=0;tick<85;tick++)
            {
                match.Tick();
                var state=State(match);
                camper=state.GetProperty("players")[1];
                peak=Math.Max(peak,camper.GetProperty("y").GetSingle());
                Assert(!camper.GetProperty("stunned").GetBoolean(),"A light pressure hit must not stun like a throw.");
                foreach(var e in state.GetProperty("events").EnumerateArray())
                    if(e.GetProperty("kind").GetString()=="gutter-pressure")pressureEvents.Add(e.GetProperty("seq").GetInt64());
            }
            var distance=Vector2.Distance(start,Position(camper));
            Assert(camper.GetProperty("alive").GetBoolean()&&camper.GetProperty("y").GetSingle()==2&&
                distance is >.25f and <.75f&&peak is >2 and <2.12f,
                $"Expected a short knock that settles on the cap. Travel was {distance:F2}, peak height {peak:F2}.");
            Assert(pressureEvents.Count==1&&State(match).GetProperty("hazards").GetArrayLength()==0,
                "One shot must not repeat or create a damaging blast.");
        });
        Check("the iris rotates its cap priority even with full cover",()=>
        {
            var match=new LocalMatch(new MatchOptions{Stage=stage.Id,HumanPlayers=4,BotPlayers=0,Seed=64,
                SuddenDeath=false,Advanced=new(){BlockPercent=100}});
            Fight(match);
            var pressureEvents=new Dictionary<long,string?>();
            for(int sample=0;sample<36*3;sample++)
            {
                Step(match,10);
                foreach(var e in State(match).GetProperty("events").EnumerateArray())
                    if(e.GetProperty("kind").GetString()=="gutter-pressure")
                        pressureEvents[e.GetProperty("seq").GetInt64()]=e.GetProperty("playerId").GetString();
            }
            var players=State(match).GetProperty("players");
            Assert(players.GetArrayLength()==4&&players.EnumerateArray().All(p=>p.GetProperty("alive").GetBoolean()),
                "A light pressure shot eliminated a camper.");
            Assert(pressureEvents.Count==4&&pressureEvents.Values.Distinct().Count()==4,
                "Four cycles must mark and nudge each idle camper once.");
        });
        Check("leaving the warned cap avoids the pressure hit",()=>
        {
            var match=Match();Fight(match);
            System.Text.Json.JsonElement Eye()=>State(match).GetProperty("gutter").GetProperty("eye");
            for(int tick=0;tick<160&&!Eye().GetProperty("locked").GetBoolean();tick++)match.Tick();
            Assert(Eye().GetProperty("locked").GetBoolean()&&Eye().GetProperty("y").GetSingle()==2,"Missing cap warning.");
            var aim=Eye();
            match.SetInput(0,new PlayerInput(-1,0));Step(match,22);match.SetInput(0,default);
            Assert(Eye().GetProperty("locked").GetBoolean()&&Eye().GetProperty("x").GetSingle()==aim.GetProperty("x").GetSingle(),
                "The shot followed a player after locking.");
            Step(match,40);
            Assert(Player(match).GetProperty("alive").GetBoolean()&&Player(match).GetProperty("y").GetSingle()==0,
                "The ordinary exit did not reach the safe court.");
            Assert(!State(match).GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="gutter-pressure"&&
                e.GetProperty("playerId").GetString()==Player(match).GetProperty("id").GetString()),"The shot hit after the player left the cap.");
        });
        Check("a targeted player can sidestep the shot without leaving the cap",()=>
        {
            var match=Match();Fight(match);
            System.Text.Json.JsonElement Eye()=>State(match).GetProperty("gutter").GetProperty("eye");
            for(int tick=0;tick<160&&!Eye().GetProperty("locked").GetBoolean();tick++)match.Tick();
            Assert(Eye().GetProperty("locked").GetBoolean(),"No shot telegraph to dodge.");
            var aim=Eye();
            match.SetInput(0,new PlayerInput(1,0));Step(match,8);match.SetInput(0,default);
            Assert(MathF.Abs(Eye().GetProperty("x").GetSingle()-aim.GetProperty("x").GetSingle())<.001f,
                "A marked shot changes target during its wind-up.");
            Step(match,65);
            var player=Player(match);
            Assert(player.GetProperty("alive").GetBoolean()&&player.GetProperty("y").GetSingle()==2,
                "The shot knocked a player who dodged the marked point while staying on the cap.");
            Assert(!State(match).GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="gutter-pressure"),
                "A shot outside the marked point still counted as a hit.");
        });
        Check("current advects free bombs without changing fuse or held attachment",()=>
        {
            var match=Match();Fight(match);var session=Session(match);
            var bomb=Bomb("free",10.5f,5.5f);session.AiTestAddBomb(bomb);Step(match,30);
            Assert(bomb.X<10&&Math.Abs(bomb.Z-5.5f)<.001f,"A free bomb does not follow lateral current.");
            Assert(Math.Abs(bomb.FuseTimer-9)<.01f,"Current alters the real bomb clock.");
            var cap=Bomb("on-cap",4.5f,4.5f);cap.Tier=2;cap.LandingY=2;session.AiTestAddBomb(cap);
            Step(match,12);Assert(cap.X==4.5f&&cap.Z==4.5f,"A dry post-top bomb is pushed by water.");
            match.SetInput(1,new PlayerInput(0,0,A:true,B:true));Step(match,3);
            var carrier=session.AiTestPlayers.Skip(1).First();
            Assert(carrier.CarryingBombId is not null,"Ordinary button input did not lift a real bomb.");
            var held=session.AiTestBombs.Single(b=>b.Id==carrier.CarryingBombId);Step(match,12);
            Assert(held.State==BombState.Carried&&Math.Abs(held.X-carrier.X)<.01f,"Water separates a held bomb from its carrier.");
        });
        Check("reversing travel reverses the pull on players and bombs",()=>
        {
            var match=Match();Fight(match);var session=Session(match);
            var player=session.AiTestPlayers.First();
            foreach(int direction in new[]{-1,1})
            {
                for(int tick=0;tick<1200&&State(match).GetProperty("gutter").GetProperty("x").GetSingle()*direction<1.8f;tick++)
                    match.Tick();
                Assert(State(match).GetProperty("gutter").GetProperty("x").GetSingle()*direction>=1.8f,
                    "The accepted flow never reached the other direction.");
                session.AiTestPosition(player.Id,10.5f,6.5f);
                var bomb=Bomb("direction-"+direction,10.5f,9.5f);session.AiTestAddBomb(bomb);
                Step(match,20);
                Assert((player.X-10.5f)*direction>.85f&&(bomb.X-10.5f)*direction>1.15f,
                    "Players and free bombs did not follow the strengthened flow together.");
            }
        });
        Check("posts and bodies obstruct bomb advection",()=>
        {
            var match=Match();Fight(match);var session=Session(match);
            var bomb=Bomb("post-side",6.5f,4.5f);session.AiTestAddBomb(bomb);Step(match,30);
            Assert(bomb.X>=6+BlastBomb.Radius-.01f,"Grounded bomb passes through a tall post.");
            var owner=session.AiTestPlayers.First();session.AiTestPosition(owner.Id,11.5f,8.5f);
            // Negative current cannot deepen the initial overlap with the downstream body.
            var near=Bomb("body-side",11.9f,8.5f);near.OwnerId=owner.Id;near.OwnerMayLeave=true;session.AiTestAddBomb(near);
            float gap=near.X-owner.X;
            for(int i=0;i<12;i++){match.Tick();Assert(near.X-owner.X>=gap-.001f||near.X-owner.X>=.74f,"Current drags a bomb through its owner.");gap=near.X-owner.X;}
        });
        Check("airborne throws do not inherit shallow water force",()=>
        {
            var match=Match();Fight(match);var session=Session(match);
            var bomb=Bomb("air",10.5f,5.5f);bomb.State=BombState.Flying;bomb.FlyY=3;bomb.FlyVY=5;bomb.FlyVZ=2;
            session.AiTestAddBomb(bomb);Step(match,10);
            Assert(Math.Abs(bomb.X-10.5f)<.001f,"Water current incorrectly bends an airborne throw.");
        });
        Check("closing grates publish columns and continuously eliminate swept players",()=>
        {
            var match=new LocalMatch(new MatchOptions{Stage=stage.Id,HumanPlayers=8,BotPlayers=0,Seed=64,RoundSeconds=60,Advanced=new AdvancedRules{BlockPercent=0}});
            Step(match,250);var state=State(match);
            Assert(state.GetProperty("hurryMode").GetString()=="columns"&&state.GetProperty("closedLeft").GetInt32()>=1,"Closing grates did not begin on both sides.");
            var session=Session(match);var p=session.AiTestPlayers.First();session.AiTestPosition(p.Id,.5f,8.5f);Step(match,2);
            Assert(!p.Alive,"Current can carry a living player into an already closed column.");
        });
        Console.WriteLine($"Passed {checks} In the Gutter integration checks.");
        return checks;
    }
    private static LocalMatch Match()=>new(new MatchOptions{Stage=BlastStages.InTheGutter,HumanPlayers=2,BotPlayers=0,Seed=64,Practice=true,Advanced=new AdvancedRules{BlockPercent=0}});
    private static BlastSession Session(LocalMatch match)=>(BlastSession)typeof(LocalMatch).GetField("_session",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(match)!;
    private static BlastBomb Bomb(string id,float x,float z)=>new(){Id=id,X=x,Z=z,CellX=(int)x,CellZ=(int)z,FuseTimer=10,LandingY=0};
}
