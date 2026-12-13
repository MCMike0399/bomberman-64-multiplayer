using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;
using System.Numerics;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task BlastHitbox()
    {
        Event("blast-hitbox-policy",new{stage="sunken-temple",ordinaryInput=true,stateMutation=false});
        await ThrownBlastContacts();
        foreach(int pumps in new[]{3,0})
        {
            if(_root.ActiveSession!=null){_root.Back();await Frames(3);}
            for(int seat=0;seat<3;seat++)Input(seat,default);
            _root.StartLocal(new SessionSettings(Stage:"sunken-temple",Bots:0){Advanced=new AdvancedRules{
                DisabledItems="fire,bomb,red,bounce,heart,focus,tiny,big,haste,slow"}},3,practice:true);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"overhead blast training reaches fight",150);
            await GrappleWalk(0,10,13);
            Check(GrapplePlayer(0).GetProperty("remote").GetBoolean(),"thrower collects the stock remote pickup");
            await GrappleWalk(0,12,6);await GrappleWalk(1,12,12);
            Input(0,new PlayerInput(0,1));await Frames(1);
            Input(0,new PlayerInput(0,0,A:true,B:true));await Frames(2);
            Input(0,new PlayerInput(0,1,B:true,Aim:true));
            await WaitState(_=>GrappleValue(GrapplePlayer(0),"aimRange")>=6,"thrower aims down the temple toward the victim",30);
            Input(0,new PlayerInput(0,0,B:true,Aim:true));await Frames(2);
            for(int pump=0;pump<pumps;pump++)
            {
                Input(0,new PlayerInput(0,0,A:true,B:true,Aim:true));await Frames(2);
                Input(0,new PlayerInput(0,0,B:true,Aim:true));await Frames(18);
            }
            Check(HandlingBomb.GetProperty("pumps").GetInt32()==pumps,"real pump presses set the requested bomb size");
            await Capture($"blast-hitbox-{pumps}-held");
            Input(0,default);
            bool overlap=false;
            for(int frame=0;frame<110;frame++)
            {
                await Frames(1);
                var bomb=HandlingBomb;var victim=GrapplePlayer(1);
                float x=AimNumber(bomb,"x"),y=AimNumber(bomb,"y"),z=AimNumber(bomb,"z");
                float px=AimNumber(victim,"x"),py=AimNumber(victim,"y"),pz=AimNumber(victim,"z");
                float radius=bomb.GetProperty("effectiveLevel").GetInt32()*.9f+.4f,dx=x-px,dz=z-pz;
                float bodyY=Math.Clamp(y,py,py+BlastGeometry.PlayerHeight);
                if(dx*dx+dz*dz+(y-py)*(y-py)<=radius*radius ||
                    dx*dx+dz*dz+(y-bodyY)*(y-bodyY)>radius*radius)continue;
                Event("overhead-body-overlap",new{pumps,bomb,victim});
                await Capture($"blast-hitbox-{pumps}-overhead",0);
                string id=victim.GetProperty("id").GetString()!;
                Input(0,new PlayerInput(0,0,R:true));
                await WaitState(s=>s.GetProperty("events").EnumerateArray().Any(e=>
                    e.GetProperty("kind").GetString()=="death"&&e.GetProperty("playerId").GetString()==id&&
                    e.GetProperty("reason").GetString()=="explosion"),"overhead explosion kills the body-overlapped victim",12);
                Check(State.GetProperty("bombs").GetArrayLength()==0,"remote command detonates the actual thrown bomb");
                var blast=State.GetProperty("events").EnumerateArray().Single(e=>e.GetProperty("kind").GetString()=="blast");
                dx=AimNumber(blast,"x")-px;dz=AimNumber(blast,"z")-pz;y=AimNumber(blast,"y");
                bodyY=Math.Clamp(y,py,py+BlastGeometry.PlayerHeight);
                Check(dx*dx+dz*dz+(y-py)*(y-py)>radius*radius&&
                    dx*dx+dz*dz+(y-bodyY)*(y-bodyY)<=radius*radius,
                    "actual detonation reaches the body while the feet remain outside its sphere");
                await Capture($"blast-hitbox-{pumps}-explosion");
                Input(0,default);overlap=true;break;
            }
            Check(overlap,"ordinary thrown bomb reaches the victim's body while its feet remain outside the blast sphere");
        }
        await BlastLateEntry();
        _root.Back();await Frames(3);
    }

    private async Task ThrownBlastContacts()
    {
        if(_root.ActiveSession!=null){_root.Back();await Frames(3);}
        for(int seat=0;seat<4;seat++)Input(seat,default);
        _root.StartLocal(new SessionSettings(Stage:BlastStages.SunkenTemple,Bots:0,SuddenDeath:false,Ghosts:false)
        {
            Advanced = new AdvancedRules { DropPercent = 0, BlockRespawnSeconds = 0 }
        },4,seed:64);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"blast contact battle reaches fight",150);
        await GrappleWalk(0,12,20);
        await GrappleWalk(1,13,20);
        await GrappleWalk(2,16,20);
        Input(1,new PlayerInput(.4f,0));
        await WaitState(_=>AimNumber(GrapplePlayer(1),"x")>=14.1f,"victim positions its side at the blast rim",20);
        Input(1,default);
        await Frames(2);

        (int X,int Z) near=(15,21),corner=(14,21),shielded=(15,22);
        var stage=BlastStages.Get(BlastStages.SunkenTemple);
        byte[] cover=[];
        void ReadCover()=>cover=Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!);
        bool HasCover((int X,int Z) cell)
        {
            int index=cell.Z*stage.Width+cell.X;
            return (cover[index/8]&(1<<(index%8)))!=0;
        }
        ReadCover();
        Check(HasCover(near)&&HasCover(corner)&&HasCover(shielded),"seeded stock Temple has three live blocks at the target");
        Input(0,new PlayerInput(0,0,A:true,B:true));await Frames(2);
        Input(0,new PlayerInput(0,0,B:true,AimTarget:new(15.86f,20.78f)));await Frames(2);
        Input(0,default);
        bool BombIs(BombState expected)=>State.GetProperty("bombs").EnumerateArray()
            .Any(b=>b.GetProperty("state").GetInt32()==(int)expected);
        await WaitState(_=>BombIs(BombState.Flying),"aimed bomb takes flight",12);
        await WaitState(_=>BombIs(BombState.Resting),"aimed timed bomb touches down before ignition",65);
        await Capture("thrown-contact-touchdown",0);
        await WaitState(s=>s.GetProperty("hazards").GetArrayLength()==1,"ordinary thrown fuse produces one blast",90);

        var hazard=State.GetProperty("hazards")[0];
        Vector2 center=new(AimNumber(hazard,"x"),AimNumber(hazard,"z"));
        float radius=AimNumber(hazard,"r");
        var rim=GrapplePlayer(1);var inside=GrapplePlayer(2);
        float rimDistance=Vector2.Distance(center,new(AimNumber(rim,"x"),AimNumber(rim,"z")));
        float insideDistance=Vector2.Distance(center,new(AimNumber(inside,"x"),AimNumber(inside,"z")));
        float cornerCenter=Vector2.Distance(center,new(corner.X+.5f,corner.Z+.5f));
        float cornerEdge=Vector2.Distance(center,new(corner.X+1,corner.Z));
        float shieldedEdge=Vector2.Distance(center,new(Math.Clamp(center.X,shielded.X,shielded.X+1),shielded.Z));
        Check(AimNumber(hazard,"y")==0&&insideDistance<radius&&rimDistance>radius&&rimDistance<radius+.4f&&
            cornerCenter>radius&&cornerEdge<radius&&shieldedEdge<radius,
            "the landed sphere reaches a block corner and a player side while excluding their centers");
        ReadCover();
        await Capture("thrown-contact-ignition",0);
        Check(!HasCover(near)&&!HasCover(corner)&&HasCover(shielded),
            "one thrown blast breaks both exposed blocks and leaves the block behind the shield");
        await WaitState(s=>s.GetProperty("events").EnumerateArray().Count(e=>e.GetProperty("kind").GetString()=="death")==2,
            "the expanding thrown blast reaches both victims",8);
        var events=State.GetProperty("events").EnumerateArray().ToArray();
        int blastTick=events.Single(e=>e.GetProperty("kind").GetString()=="blast").GetProperty("tick").GetInt32();
        var deaths=events.Where(e=>e.GetProperty("kind").GetString()=="death").ToArray();
        string rimId=rim.GetProperty("id").GetString()!,insideId=inside.GetProperty("id").GetString()!;
        int DeathTick(string id)=>deaths.Single(e=>e.GetProperty("playerId").GetString()==id).GetProperty("tick").GetInt32();
        Check(deaths.Length==2&&deaths.Select(e=>e.GetProperty("playerId").GetString()).ToHashSet()
                .SetEquals(new[]{rimId,insideId})&&
            deaths.All(e=>e.GetProperty("reason").GetString()=="explosion"&&
                e.GetProperty("causedBy").GetString()==GrapplePlayer(0).GetProperty("id").GetString()),
            "the same blast hits both victims once and credits its thrower");
        Check(DeathTick(rimId)>DeathTick(insideId)&&DeathTick(rimId)-blastTick<=3,
            "the expanding blast reaches the nearer player before the rim player");
        var effect=Presentation.GetProperty("explosions").EnumerateArray().Single();
        Check(AimNumber(effect,"extent")>=rimDistance-BlastGeometry.PlayerRadius-.01f,
            "the fireball reaches the rim player's body by the accepted hit snapshot");
        Event("thrown-blast-contacts",new{hazard,effect,rimDistance,insideDistance,cornerCenter,cornerEdge,shieldedEdge,
            nearSurvived=HasCover(near),cornerSurvived=HasCover(corner),shieldedSurvived=HasCover(shielded),deaths});
        await Capture("thrown-contact-blast",0);
    }

    private async Task BlastLateEntry()
    {
        foreach(int pumps in new[]{0,3})
        {
            _root.Back();await Frames(3);
            for(int seat=0;seat<3;seat++)Input(seat,default);
            _root.StartLocal(new SessionSettings(Stage:"sunken-temple",Bots:0){Advanced=new AdvancedRules{
                DisabledItems="fire,bomb,red,bounce,heart,focus,tiny,big,haste,slow"}},3,practice:true);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"late-entry training reaches fight",150);
            await GrappleWalk(0,10,13);
            await GrappleWalk(0,12,13);await GrappleWalk(0,12,20);
            await GrappleWalk(1,8,12);await GrappleWalk(1,8,20);
            await GrappleWalk(1,12,20);await GrappleWalk(1,12,25);
            var thrower=GrapplePlayer(0);
            var target=new Vector2(AimNumber(thrower,"x"),AimNumber(thrower,"z"));
            Input(0,new PlayerInput(0,0,A:true,B:true));await Frames(2);
            for(int pump=0;pump<pumps;pump++)
            {
                Input(0,new PlayerInput(0,0,B:true));await Frames(2);
                Input(0,new PlayerInput(0,0,A:true,B:true));await Frames(20);
            }
            Input(0,new PlayerInput(0,0,B:true,AimTarget:target));await Frames(2);
            Input(0,new PlayerInput(-1,0));await Frames(32);
            Input(0,default);await Frames(30);
            var bomb=HandlingBomb;
            float bx=AimNumber(bomb,"x"),bz=AimNumber(bomb,"z"),radius=bomb.GetProperty("effectiveLevel").GetInt32()*.9f+.4f;
            Check(bomb.GetProperty("pumps").GetInt32()==pumps,"late-entry fixture completes requested pumps");
            Input(1,new PlayerInput(0,-1));
            await WaitState(_=>AimNumber(GrapplePlayer(1),"z")<=bz+radius+.6f,"victim approaches outside the blast",100);
            Input(1,default);await Frames(2);
            string id=GrapplePlayer(1).GetProperty("id").GetString()!;
            bool Died()=>State.GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="death"&&
                e.GetProperty("playerId").GetString()==id&&e.GetProperty("reason").GetString()=="explosion");
            Input(0,new PlayerInput(0,0,R:true));await Frames(2);
            Check(State.GetProperty("hazards").GetArrayLength()==1&&!Died(),"victim survives ignition outside the blast");
            Event("late-entry-ignition",new{pumps,bomb,victim=GrapplePlayer(1)});
            await Capture($"blast-late-entry-{pumps}-ignition",0);
            bool FireballActive()=>Presentation.GetProperty("explosions").EnumerateArray().Any(e=>
                e.GetProperty("hazard").GetBoolean()&&AimNumber(e,"extent")>=radius-.01f);
            if(pumps==0)
            {
                await KeyPress(Godot.Key.Escape);
                Check(_root.ScreenName=="Pause","local pause opens during the small blast");
                await Frames(30);
                await ActivateNamed("ResumeGame");
                Check(_root.ScreenName=="Match"&&State.GetProperty("hazards").GetArrayLength()==1,
                    "resume returns to a still-dangerous blast");
                Event("blast-resume",new{hazard=State.GetProperty("hazards")[0],effects=Presentation.GetProperty("explosions")});
                Check(FireballActive(),"resume shows the still-dangerous fireball before the player moves");
                await Capture("blast-resume",0);
            }
            Input(1,new PlayerInput(0,-1));
            await WaitState(_=>Died(),"entering the visible active bloom kills the victim",8);
            Input(1,default);
            var hazard=State.GetProperty("hazards")[0];
            Check(AimNumber(hazard,"age")>0&&AimNumber(hazard,"age")<.4f,"late-entry death occurs during the hazard window");
            var death=State.GetProperty("events").EnumerateArray().Single(e=>e.GetProperty("kind").GetString()=="death"&&
                e.GetProperty("playerId").GetString()==id);
            float dx=AimNumber(death,"x")-bx,dz=AimNumber(death,"z")-bz;
            float reach=radius+BlastGeometry.PlayerRadius;
            Check(dx*dx+dz*dz<=reach*reach,"late-entry death overlaps the actual blast sphere");
            Event("late-entry-hit",new{pumps,hazard,death});
            Check(FireballActive(),"late-entry damage has a visible full-size fireball at contact");
            await Capture($"blast-late-entry-{pumps}-hit",0);
            for(int i=0;i<14&&State.GetProperty("hazards").GetArrayLength()>0;i++)
            {
                Check(FireballActive(),"the fireball stays active through the last dangerous snapshot");
                await Frames(1);
            }
            Check(State.GetProperty("hazards").GetArrayLength()==0&&
                Presentation.GetProperty("explosions").EnumerateArray().Single().GetProperty("phase").GetString()=="vapor",
                "the first safe snapshot ends the active fireball");
            await Capture($"blast-late-entry-{pumps}-safe",0);
        }
    }

}
