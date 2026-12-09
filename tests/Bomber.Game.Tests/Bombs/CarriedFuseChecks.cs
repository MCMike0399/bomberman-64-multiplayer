using System.Text.Json;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

/// <summary>Carried fuse (2026-11-29): grabbing a timed bomb restarts its spawn fuse, which keeps
/// burning overhead. Each completed charge level restarts it again until the third level; charging
/// holds it. Remote bombs are excluded and still wait for their owner's command.</summary>
internal static class CarriedFuseChecks
{
    const float Tick=1f/LocalMatch.TickRate;

    public static int Run()
    {
        var count=0;
        void Check(string name,Action check){check();count++;Console.WriteLine("PASS "+name);}
        Check("lifting a ground bomb restarts its spawn fuse and keeps it burning overhead",()=>{
            var m=Match();Plant(m);Step(m,30);
            Assert(Number(Bomb(m),"fuse")<BlastBomb.FuseSeconds-.9f,"Fixture fuse did not burn on the ground.");
            m.SetInput(0,new PlayerInput(0,0,B:true));Step(m,2);
            Assert(Player(m).GetProperty("carrying").GetString()=="bomb","Fixture did not pick up the bomb.");
            var lifted=Number(Bomb(m),"fuse");
            Assert(lifted>=BlastBomb.FuseSeconds-2*Tick-.011f,$"Lift did not restart the spawn fuse: {lifted}.");
            Step(m,15);
            Assert(Number(Bomb(m),"fuse")<lifted-.45f,"Carried fuse did not burn.");
        });
        Check("an uncharged carried bomb explodes overhead after one spawn fuse",()=>{
            var m=Match();Lift(m);var fuse=Number(Bomb(m),"fuse");
            var ticks=(int)MathF.Ceiling(fuse/Tick);
            Step(m,ticks-4);
            Assert(Bombs(m)==1&&Player(m).GetProperty("carrying").GetString()=="bomb","Carried bomb exploded early.");
            Step(m,6);
            Assert(Bombs(m)==0,"Carried bomb outlived its spawn fuse.");
            Assert(Events(m).Any(e=>e.GetProperty("kind").GetString()=="blast"),"Carried fuse ended without a blast.");
            Assert(Player(m).GetProperty("carrying").ValueKind==JsonValueKind.Null,"Carrier still holds an exploded bomb.");
            Assert(Events(m).Any(e=>e.GetProperty("kind").GetString()!="blast"&&e.TryGetProperty("playerId",out var id)&&id.ValueKind==JsonValueKind.String&&id.GetString()==Player(m).GetProperty("id").GetString()&&e.GetProperty("kind").GetString()!="bomb-carry"&&e.GetProperty("kind").GetString()!="lift"&&e.GetProperty("kind").GetString()!="bomb-drop"),
                "Camping carrier escaped its own overhead blast: "+string.Join(",",Events(m).Select(e=>e.GetProperty("kind").GetString())));
            Assert(Player(m).GetProperty("activeBombs").GetInt32()==0,"Exploded carried bomb kept its capacity slot.");
        });
        Check("each completed charge level restarts the fuse and charging holds it",()=>{
            var m=Match();Lift(m);Step(m,45);
            var before=Number(Bomb(m),"fuse");
            Assert(before<BlastBomb.FuseSeconds-1.4f,"Fixture fuse did not burn before charging.");
            m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,2);m.SetInput(0,default);
            Assert(Bomb(m).GetProperty("charging").GetBoolean(),"Charge was not accepted.");
            var charging=Number(Bomb(m),"fuse");
            Assert(charging>before-3*Tick-.011f&&charging<=before,"Accepted charge changed the fuse before completing.");
            Step(m,4);
            Assert(Math.Abs(Number(Bomb(m),"fuse")-charging)<.001f,"Fuse burned during an incomplete charge.");
            Step(m,12);
            Assert(Bomb(m).GetProperty("pumps").GetInt32()==1,"Fixture charge did not complete.");
            Assert(Number(Bomb(m),"fuse")>=BlastBomb.FuseSeconds-6*Tick,"Completed charge did not restart the fuse.");
        });
        Check("a charge pressed on the last tick still completes instead of exploding",()=>{
            var m=Match();Lift(m);var fuse=Number(Bomb(m),"fuse");Step(m,(int)MathF.Ceiling(fuse/Tick)-3);
            Assert(Bombs(m)==1,"Fixture exploded before the late charge.");
            m.SetInput(0,new PlayerInput(0,0,A:true));m.Tick();m.SetInput(0,default);Step(m,18);
            Assert(Bombs(m)==1&&Bomb(m).GetProperty("pumps").GetInt32()==1,"Late charge exploded mid-charge.");
            Assert(Number(Bomb(m),"fuse")>BlastBomb.FuseSeconds-.2f,"Late charge did not restart the fuse.");
        });
        Check("after the third level the fuse counts down and further presses cannot stall",()=>{
            var m=Match();Lift(m);Pump(m,3);
            Assert(Bomb(m).GetProperty("pumps").GetInt32()==3,"Fixture did not reach maximum charge.");
            var maxed=Number(Bomb(m),"fuse");
            Assert(maxed>BlastBomb.FuseSeconds-.5f,"Third level did not restart the fuse.");
            while(Bombs(m)>0&&Number(Bomb(m),"fuse")>.24f)
            {
                m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,2);m.SetInput(0,default);Step(m,2);
                Assert(Bombs(m)>0&&Number(Bomb(m),"fuse")<maxed,"Presses after maximum charge reset or stopped the fuse.");
                maxed=Number(Bomb(m),"fuse");
            }
            Assert(Bombs(m)==1&&Bomb(m).GetProperty("pumps").GetInt32()==3,"Maximum charge changed before the fuse ended.");
            Step(m,10);
            Assert(Bombs(m)==0,"Maximum charged bomb never exploded in hand.");
        });
        Check("a throw keeps the remaining carried fuse instead of restarting it",()=>{
            var m=Match();Lift(m);Step(m,30);var held=Number(Bomb(m),"fuse");
            m.SetInput(0,new PlayerInput(0,0,B:true));Step(m,2);m.SetInput(0,default);
            var thrown=Number(Bomb(m),"fuse");
            Assert(Bomb(m).GetProperty("state").GetInt32()==3,"Fixture did not throw.");
            Assert(thrown<held&&thrown>held-3*Tick-.011f,$"Throw changed the fuse: held={held}, thrown={thrown}.");
        });
        foreach(var (mode,pumps) in new (string? Mode,int Pumps)[]{(null,0),("red",0),("bounce",0),("bounce",1)})
        Check($"late {mode??"normal"} throw ({pumps} pumps) grants about .7 seconds after settling",()=>{
            var m=Match(item:mode);ThrowLate(m,pumps);

            int landed=-1,exploded=-1;
            bool bounced=false;
            for(int tick=1;tick<=150;tick++)
            {
                m.Tick();
                if(Bombs(m)==0){exploded=tick;break;}
                var bomb=Bomb(m);
                bounced|=bomb.GetProperty("bounces").GetInt32()>0;
                if(landed<0&&bomb.GetProperty("state").GetInt32()==(int)BombState.Resting)landed=tick;
            }
            Assert(bounced==(pumps>0),"The fixture did not exercise the intended rebound path.");
            Assert(landed>0&&exploded>landed,$"Late throw did not settle before exploding (landed {landed}, removed {exploded}).");
            float delay=(exploded-landed)*Tick;
            Assert(delay is >=.63f and <=.77f,$"Expected about .7 seconds after settling, got {delay:F3}s.");
            Assert(Events(m).Any(e=>e.GetProperty("kind").GetString()=="blast"),"Timed bomb disappeared without a blast.");
        });
        Check("a player beside the landing can run clear after a short reaction delay",()=>{
            foreach(bool dodge in new[]{false,true})
            {
                var m=Match(nearLanding:true);ThrowLate(m,0);
                for(int tick=0;tick<90&&Bombs(m)==1&&Bomb(m).GetProperty("state").GetInt32()!=(int)BombState.Resting;tick++)m.Tick();
                Assert(Bombs(m)==1&&Bomb(m).GetProperty("state").GetInt32()==(int)BombState.Resting,"Fixture never reached touchdown.");
                Assert(!Player(m,1).GetProperty("stunned").GetBoolean(),"Fixture was hit by the bomb instead of just threatened by its blast.");
                Step(m,13);
                var victim=Player(m,1).GetProperty("id").GetString();
                if(dodge)m.SetInput(1,new PlayerInput(1,0));
                for(int tick=0;tick<40&&!Events(m).Any(e=>e.GetProperty("kind").GetString()=="blast");tick++)m.Tick();
                Assert(Events(m).Any(e=>e.GetProperty("kind").GetString()=="blast"),"The landed bomb did not detonate.");
                Step(m,14); // Observe both the expanding front and the active hazard after ignition.
                bool hit=Events(m).Any(e=>e.GetProperty("kind").GetString()=="death"&&e.GetProperty("playerId").GetString()==victim);
                Assert(hit!=dodge,"Standing still should take the blast, while running away after touchdown should escape.");
            }
        });
        Check("creating a bomb overhead starts its spawn fuse burning",()=>{
            var m=Match();m.SetInput(0,new PlayerInput(0,0,B:true));m.Tick();m.SetInput(0,new PlayerInput(0,0,A:true,B:true));Step(m,2);
            Assert(Player(m).GetProperty("carrying").GetString()=="bomb","Carry plus primary did not create overhead.");
            var start=Number(Bomb(m),"fuse");Step(m,15);
            Assert(start>BlastBomb.FuseSeconds-.1f&&Number(Bomb(m),"fuse")<start-.45f,"Overhead creation did not burn the spawn fuse.");
        });
        foreach(string mode in new[]{"red","bounce"})
        Check($"{mode} uses the ordinary 2.5-second planted and carried fuses",()=>{
            var m=Match(item:mode);
            Assert(Player(m).GetProperty("bombType").GetString()==mode,"Fixture missing equipment.");
            Plant(m);
            Assert(Number(Bomb(m),"fuse") is >2.39f and <=2.5f,"Planted fuse differs from a normal bomb.");
            Step(m,30);m.SetInput(0,new PlayerInput(0,0,B:true));Step(m,2);
            Assert(Number(Bomb(m),"fuse") is >2.39f and <=2.5f,"Lift did not restart the ordinary fuse.");
            m.SetInput(0,default);Step(m,68);
            Assert(Bombs(m)==1,"Carried bomb exploded early.");
            Step(m,10);
            Assert(Bombs(m)==0&&Events(m).Any(e=>e.GetProperty("kind").GetString()=="blast"),"Carried bomb outlived the ordinary fuse.");
        });
        Check("remote bombs are excluded and still wait while carried and charged",()=>{
            var m=Match(item:"remote");Assert(Player(m).GetProperty("bombType").GetString()=="remote","Fixture missing remote equipment.");
            Lift(m);Assert(Bomb(m).GetProperty("remote").GetBoolean(),"Fixture bomb is not remote.");
            var fuse=Number(Bomb(m),"fuse");Pump(m,3);Step(m,150);
            Assert(Bombs(m)==1&&Player(m).GetProperty("carrying").GetString()=="bomb","Carried remote exploded on a fuse.");
            Assert(Number(Bomb(m),"fuse")==fuse,"Carried remote fuse changed.");
        });
        foreach(var (ability,early,late) in new (string? Ability,int Early,int Late)[]{(null,14,18),("focus",5,8)})
        Check($"{ability??"ordinary"} charge has a deliberate wind-up",()=>{
            var m=Match(item:ability);Lift(m);
            if(ability is not null)m.Tick(); // Observe Focus on the fifth charge tick, not the preceding snapshot.
            m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,2);m.SetInput(0,default);
            Step(m,early-2);
            Assert(Bomb(m).GetProperty("pumps").GetInt32()==0,"Charge finished too early.");
            Step(m,late-early);
            Assert(Bomb(m).GetProperty("pumps").GetInt32()==1,"Charge did not finish within the intended wind-up.");
        });
        return count;
    }

    static LocalMatch Match(string? item=null,bool nearLanding=false)
    {
        var c=new CellDef[21,21];for(int x=0;x<21;x++)for(int z=0;z<21;z++)c[x,z]=CellDef.Floor0;
        var m=new LocalMatch(new MatchOptions{HumanPlayers=2,BotPlayers=0,Practice=true},new StageLayout{Id="fixture",Width=21,Height=21,Cells=c,
            Spawns=[(6,6),nearLanding?(7,13):(18,18)],SoftBlockDensity=0,InitialItems=item is null?[]:[(6,6,item)]});
        Step(m,64);return m;
    }
    static void ThrowLate(LocalMatch m,int pumps)
    {
        Lift(m);Pump(m,pumps);
        while(Bombs(m)==1&&Number(Bomb(m),"fuse")>.20f)m.Tick();
        Assert(Bombs(m)==1,"Fixture ran out of fuse before the throw.");
        m.SetInput(0,new PlayerInput(0,0,B:true,AimTarget:new(6.5f,pumps>0?10.5f:13.5f)));m.Tick();
        m.SetInput(0,default);
    }
    static void Plant(LocalMatch m){m.SetInput(0,new PlayerInput(0,0,A:true));m.Tick();m.SetInput(0,default);m.Tick();Assert(Bombs(m)==1,"Fixture did not plant.");}
    static void Lift(LocalMatch m){m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,10);Assert(Player(m).GetProperty("carrying").GetString()=="bomb","Fixture did not lift.");m.SetInput(0,default);Step(m,2);}
    static void Pump(LocalMatch m,int pumps){for(int i=0;i<pumps;i++){m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,2);m.SetInput(0,default);Step(m,16);}}
    static void Step(LocalMatch m,int ticks){for(int i=0;i<ticks;i++)m.Tick();}
    static JsonElement State(LocalMatch m){using var d=JsonDocument.Parse(m.StateJson!);return d.RootElement.GetProperty("d").Clone();}
    static JsonElement Player(LocalMatch m,int index=0)=>State(m).GetProperty("players")[index];
    static JsonElement Bomb(LocalMatch m)=>State(m).GetProperty("bombs")[0];
    static int Bombs(LocalMatch m)=>State(m).GetProperty("bombs").GetArrayLength();
    static IEnumerable<JsonElement> Events(LocalMatch m)=>State(m).GetProperty("events").EnumerateArray();
    static float Number(JsonElement element,string property)=>element.GetProperty(property).GetSingle();
    static void Assert(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
}
