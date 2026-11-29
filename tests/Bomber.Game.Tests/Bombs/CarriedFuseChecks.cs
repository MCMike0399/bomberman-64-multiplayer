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
            Step(m,10);
            Assert(Bomb(m).GetProperty("pumps").GetInt32()==1,"Fixture charge did not complete.");
            Assert(Number(Bomb(m),"fuse")>=BlastBomb.FuseSeconds-6*Tick,"Completed charge did not restart the fuse.");
        });
        Check("a charge pressed on the last tick still completes instead of exploding",()=>{
            var m=Match();Lift(m);var fuse=Number(Bomb(m),"fuse");Step(m,(int)MathF.Ceiling(fuse/Tick)-3);
            Assert(Bombs(m)==1,"Fixture exploded before the late charge.");
            m.SetInput(0,new PlayerInput(0,0,A:true));m.Tick();m.SetInput(0,default);Step(m,16);
            Assert(Bombs(m)==1&&Bomb(m).GetProperty("pumps").GetInt32()==1,"Late charge exploded mid-charge.");
            Assert(Number(Bomb(m),"fuse")>BlastBomb.FuseSeconds-.2f,"Late charge did not restart the fuse.");
        });
        Check("after the third level the fuse counts down and further presses cannot stall",()=>{
            var m=Match();Lift(m);Pump(m,3);
            Assert(Bomb(m).GetProperty("pumps").GetInt32()==3,"Fixture did not reach maximum charge.");
            var maxed=Number(Bomb(m),"fuse");
            Assert(maxed>BlastBomb.FuseSeconds-.5f,"Third level did not restart the fuse.");
            var ticks=(int)MathF.Ceiling(maxed/Tick);
            for(int i=0;i<ticks-2;i+=4){m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,2);m.SetInput(0,default);Step(m,2);}
            Assert(Bomb(m).GetProperty("pumps").GetInt32()==3&&Number(Bomb(m),"fuse")<.25f,"Presses after maximum charge reset the fuse.");
            Step(m,8);
            Assert(Bombs(m)==0,"Maximum charged bomb never exploded in hand.");
        });
        Check("a throw keeps the remaining carried fuse instead of restarting it",()=>{
            var m=Match();Lift(m);Step(m,30);var held=Number(Bomb(m),"fuse");
            m.SetInput(0,new PlayerInput(0,0,B:true));Step(m,2);m.SetInput(0,default);
            var thrown=Number(Bomb(m),"fuse");
            Assert(Bomb(m).GetProperty("state").GetInt32()==3,"Fixture did not throw.");
            Assert(thrown<held&&thrown>held-3*Tick-.011f,$"Throw changed the fuse: held={held}, thrown={thrown}.");
        });
        Check("a late long throw lands before exploding and goes off shortly after touchdown",()=>{
            // Carry-held creation throws on carry release; Aim plants the carrier while the range grows.
            var m=Match();m.SetInput(0,new PlayerInput(0,0,B:true));Step(m,2);m.SetInput(0,new PlayerInput(0,0,A:true,B:true));Step(m,2);
            Assert(Player(m).GetProperty("carrying").GetString()=="bomb","Fixture did not create overhead.");
            m.SetInput(0,new PlayerInput(0,1,B:true,Aim:true));Step(m,36);
            Assert(Number(Player(m),"aimRange")>6,"Fixture did not aim a long lob.");
            m.SetInput(0,new PlayerInput(0,0,B:true,Aim:true));Step(m,8);
            var thrownWith=Number(Bomb(m),"fuse");
            Assert(thrownWith<1.2f,"Fixture fuse was not nearly spent before the throw.");
            m.SetInput(0,default);
            int landedTick=-1,explodedTick=-1;
            for(int tick=1;tick<=120;tick++){
                m.Tick();if(tick%2==1)continue; // snapshots publish every second tick
                if(Bombs(m)==0){explodedTick=tick;break;}
                if(landedTick<0&&Bomb(m).GetProperty("state").GetInt32()==0)landedTick=tick;
            }
            Assert(landedTick>0,$"Late throw exploded in the air instead of landing (fuse at throw {thrownWith}).");
            Assert(explodedTick>landedTick&&(explodedTick-landedTick)*Tick<=BlastBomb.ThrownLandingFuseSeconds+.1f,
                $"Late throw did not explode shortly after touchdown: landed={landedTick}, exploded={explodedTick}, fuse at throw={thrownWith}.");
        });
        Check("creating a bomb overhead starts its spawn fuse burning",()=>{
            var m=Match();m.SetInput(0,new PlayerInput(0,0,B:true));m.Tick();m.SetInput(0,new PlayerInput(0,0,A:true,B:true));Step(m,2);
            Assert(Player(m).GetProperty("carrying").GetString()=="bomb","Carry plus primary did not create overhead.");
            var start=Number(Bomb(m),"fuse");Step(m,15);
            Assert(start>BlastBomb.FuseSeconds-.1f&&Number(Bomb(m),"fuse")<start-.45f,"Overhead creation did not burn the spawn fuse.");
        });
        Check("bouncing bombs restart their own 3.5-second fuse when lifted",()=>{
            var m=Match(item:"bounce");Assert(Player(m).GetProperty("bombType").GetString()=="bounce","Fixture missing bounce equipment.");
            Plant(m);Step(m,30);m.SetInput(0,new PlayerInput(0,0,B:true));Step(m,2);
            Assert(Number(Bomb(m),"fuse")>3.4f,"Bouncing lift did not restart its 3.5-second fuse.");
            Step(m,(int)(3.5f/Tick)+4);
            Assert(Bombs(m)==0,"Carried bouncing bomb outlived its fuse.");
        });
        Check("red bombs follow the carried fuse",()=>{
            var m=Match(item:"red");Lift(m);var fuse=Number(Bomb(m),"fuse");Step(m,(int)MathF.Ceiling(fuse/Tick)+2);
            Assert(Bombs(m)==0,"Carried red bomb outlived its spawn fuse.");
        });
        Check("remote bombs are excluded and still wait while carried and charged",()=>{
            var m=Match(item:"remote");Assert(Player(m).GetProperty("bombType").GetString()=="remote","Fixture missing remote equipment.");
            Lift(m);Assert(Bomb(m).GetProperty("remote").GetBoolean(),"Fixture bomb is not remote.");
            var fuse=Number(Bomb(m),"fuse");Pump(m,3);Step(m,150);
            Assert(Bombs(m)==1&&Player(m).GetProperty("carrying").GetString()=="bomb","Carried remote exploded on a fuse.");
            Assert(Number(Bomb(m),"fuse")==fuse,"Carried remote fuse changed.");
        });
        return count;
    }

    static LocalMatch Match(string? item=null)
    {
        var c=new CellDef[21,21];for(int x=0;x<21;x++)for(int z=0;z<21;z++)c[x,z]=CellDef.Floor0;
        var m=new LocalMatch(new MatchOptions{HumanPlayers=2,BotPlayers=0,Practice=true},new StageLayout{Id="fixture",Width=21,Height=21,Cells=c,
            Spawns=[(6,6),(18,18)],SoftBlockDensity=0,InitialItems=item is null?[]:[(6,6,item)]});
        Step(m,64);return m;
    }
    static void Plant(LocalMatch m){m.SetInput(0,new PlayerInput(0,0,A:true));m.Tick();m.SetInput(0,default);m.Tick();Assert(Bombs(m)==1,"Fixture did not plant.");}
    static void Lift(LocalMatch m){m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,10);Assert(Player(m).GetProperty("carrying").GetString()=="bomb","Fixture did not lift.");m.SetInput(0,default);Step(m,2);}
    static void Pump(LocalMatch m,int pumps){for(int i=0;i<pumps;i++){m.SetInput(0,new PlayerInput(0,0,A:true));Step(m,2);m.SetInput(0,default);Step(m,14);}}
    static void Step(LocalMatch m,int ticks){for(int i=0;i<ticks;i++)m.Tick();}
    static JsonElement State(LocalMatch m){using var d=JsonDocument.Parse(m.StateJson!);return d.RootElement.GetProperty("d").Clone();}
    static JsonElement Player(LocalMatch m,int index=0)=>State(m).GetProperty("players")[index];
    static JsonElement Bomb(LocalMatch m)=>State(m).GetProperty("bombs")[0];
    static int Bombs(LocalMatch m)=>State(m).GetProperty("bombs").GetArrayLength();
    static IEnumerable<JsonElement> Events(LocalMatch m)=>State(m).GetProperty("events").EnumerateArray();
    static float Number(JsonElement element,string property)=>element.GetProperty(property).GetSingle();
    static void Assert(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
}
