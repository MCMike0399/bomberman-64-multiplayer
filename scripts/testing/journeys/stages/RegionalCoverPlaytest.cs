using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using BlastCircuit.Arena.Effects;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Rendering;
using Godot;
namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task RegionalCoverTour()
    {
        var previousPreset=_root.Preferences.Graphics;
        if(!_headless)await SelectGraphics(GraphicsPreset.High);
        if((_scenario is "cover-layout" or "cover-regression")&&!_headless)await ResizeWindow(new Vector2I(1600,1000));
        foreach(var (id,budget) in new[]{(BlastStages.SunkenTemple,90),(BlastStages.RockGarden,64),
            (BlastStages.UpAndDown,36),(BlastStages.TopRules,48),(BlastStages.BlizzardBattle,64),(BlastStages.GreedyTrap,64)})
        {
            Input(0,default);Input(1,default);
            _root.StartLocal(new SessionSettings(Stage:id,Bots:0,SuddenDeath:false,Ghosts:false){Advanced=new AdvancedRules{DropPercent=100,
                BlockRespawnSeconds=10,DisabledItems="remote,red,bounce,heart,focus,tiny,big,haste,slow"}},2);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"regional cover battle starts: "+id,150);
            var stage=BlastStages.Get(id);byte[] bits=Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!);
            bool Covered((int X,int Z) c){int index=c.Z*stage.Width+c.X;return (bits[index/8]&(1<<(index%8)))!=0;}
            string initialCover=Convert.ToBase64String(bits);
            int count=bits.Sum(b=>System.Numerics.BitOperations.PopCount((uint)b));
            Check(count==budget,"normal battle supplies its authored regional cover budget: "+id);
            Check(State.GetProperty("items").GetArrayLength()==0,"normal battle rewards must be revealed through real destruction: "+id);
            Event("regional-cover-layout",new {stage=id,seed=64,blocks=count,preset=_root.Preferences.Graphics.ToString(),lighting=_root.Preferences.StageLighting.ToString(),camera="ordinary battle camera",humans=2,bots=0,practice=false});
            await Capture("regional-cover-"+id);
            if(id==BlastStages.SunkenTemple)
            {
                await GrappleWalk(0,12,13);await GrappleWalk(0,8,13);await GrappleWalk(0,8,20);
                Check(Player.GetProperty("y").GetSingle()==0,"protected stair and court lanes lead to the lower reward area");
                await Capture("regional-court-clear-route");
                var reachable=LootReachable(stage,((int)Player.GetProperty("x").GetSingle(),(int)Player.GetProperty("z").GetSingle()),Covered,6);
                var opening=reachable.SelectMany(from=>new[]{(1,0),(-1,0),(0,1),(0,-1)}.Select(d=>(From:from.Key,Cover:(X:from.Key.X+d.Item1,Z:from.Key.Z+d.Item2),Distance:from.Value)))
                    .Where(c=>c.Cover.Z>=21&&stage.At(c.Cover.X,c.Cover.Z).Kind==CellKind.Floor&&stage.At(c.Cover.X,c.Cover.Z).Tier==0&&Covered(c.Cover)&&stage.CanCross(c.From.X,c.From.Z,c.Cover.X,c.Cover.Z))
                    .OrderBy(c=>c.Distance).First();
                var retreat=LootReachable(stage,opening.From,Covered,6).Where(c=>stage.At(c.Key.X,c.Key.Z).Tier==0&&
                    (c.Key.X-opening.From.X)*(c.Key.X-opening.From.X)+(c.Key.Z-opening.From.Z)*(c.Key.Z-opening.From.Z)>=9).OrderBy(c=>c.Value).First().Key;
                await GrappleWalk(0,opening.From.X,opening.From.Z);
                Input(0,new PlayerInput(opening.Cover.X-opening.From.X,opening.Cover.Z-opening.From.Z));await Frames(1);
                Input(0,new PlayerInput(0,0,A:true));await Frames(2);Input(0,default);await Frames(2);
                Check(State.GetProperty("bombs").GetArrayLength()==1,"ordinary bomb is planted beside a lower-court cluster");
                await GrappleWalk(0,retreat.X,retreat.Z);
                await WaitState(s=>s.GetProperty("bombs").GetArrayLength()==0&&s.GetProperty("hazards").GetArrayLength()==0,"lower-court opening completes its real fuse and blast",150);
                Check(Player.GetProperty("alive").GetBoolean(),"court has a usable retreat route from the farming bomb");
                bits=Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!);
                Check(!Covered(opening.Cover),"real explosion opens the lower-court cover cluster");
                var reward=State.GetProperty("items").EnumerateArray().First(i=>i.GetProperty("type").GetString() is "fire" or "bomb");
                await Capture("regional-court-revealed-reward");
                int fire=Player.GetProperty("fire").GetInt32(),bombs=Player.GetProperty("bombs").GetInt32();
                await GrappleWalk(0,reward.GetProperty("cx").GetInt32(),reward.GetProperty("cz").GetInt32());
                Check(Player.GetProperty("fire").GetInt32()>fire||Player.GetProperty("bombs").GetInt32()>bombs,"visiting the court yields an actual stacking upgrade");
                await Capture("regional-court-collected-upgrade");
                await GrappleWalk(0,opening.From.X,opening.From.Z);
                await WaitState(s=>s.GetProperty("coverWarnings").EnumerateArray().Any(warning=>
                    warning.GetProperty("x").GetInt32()==opening.Cover.X&&warning.GetProperty("z").GetInt32()==opening.Cover.Z&&
                    warning.GetProperty("remaining").GetSingle()<2.2f),
                    "destroyed sandstone warns at the cleared cell before it returns",380);
                string warningName=$"CoverWarning_{opening.Cover.X}_{opening.Cover.Z}";
                Check(LightingArena.FindChild(warningName,true,false) is CoverRespawnWarning warning&&warning.IsVisibleInTree(),
                    "white warning particles exist at the accepted sandstone cell");
                await Capture("block-respawn-warning");
                await GrappleWalk(0,opening.Cover.X,opening.Cover.Z);
                await WaitState(s=>s.GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="death"&&
                    e.GetProperty("reason").GetString()=="block-respawn"),"standing in the warning causes a real crush",260);
                bits=Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!);
                Check(Covered(opening.Cover)&&!Player.GetProperty("alive").GetBoolean(),"crush restores the same sandstone and eliminates its occupant");
                await Frames(3);
                Check(LightingArena.FindChild(warningName,true,false)==null,"warning particles clear when the sandstone returns");
                var coverBase=new Vector2(opening.Cover.X+.5f,opening.Cover.Z+.5f);
                bool AtCover(Node3D node)=>new Vector2(node.Position.X,node.Position.Z).DistanceTo(coverBase)<.01f;
                var rise=AuditDescendants(LightingArena).OfType<CoverRiseEffect>().FirstOrDefault(AtCover);
                var pop=AuditDescendants(LightingArena).OfType<CoverPopEffect>().FirstOrDefault(AtCover);
                Check(rise!=null,"restored sandstone grows out of its cell instead of popping in");
                Check(pop!=null&&!AuditDescendants(LightingArena).OfType<BurnoutEffect>().Any(),"returning cover uses a dedicated crush stand-in");
                if(rise!=null&&pop!=null)await InspectCoverPop(rise,pop,stage.SoftBlockHeight*TempleStageView.HeightScale);
            }
            _root.Back();await Frames(3);
            _root.StartLocal(new SessionSettings(Stage:id,Bots:0,SuddenDeath:false,Ghosts:false){Advanced=new AdvancedRules{DropPercent=100,DisabledItems="remote,red,bounce,heart,focus,tiny,big,haste,slow"}},2,seed:9876);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"alternate seeded cover starts: "+id,150);
            Check(Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!).Sum(b=>System.Numerics.BitOperations.PopCount((uint)b))==budget,"alternate seed retains the full cover budget: "+id);
            Check(State.GetProperty("softBlocks").GetString()!=initialCover,"a different seed generates a different full-density layout: "+id);
            Event("regional-cover-layout",new {stage=id,seed=9876,blocks=budget,preset=_root.Preferences.Graphics.ToString(),lighting=_root.Preferences.StageLighting.ToString(),camera="ordinary battle camera",humans=2,bots=0,practice=false});
            await Capture("regional-cover-"+id+"-seed-9876");
            _root.Back();await Frames(3);
        }
        var pinnedSeed=_root.LocalMatchSeedOverride;
        try
        {
            _root.LocalMatchSeedOverride=null;
            string? previous=null;
            for(int attempt=0;attempt<3;attempt++)
            {
                _root.StartLocal(new SessionSettings(Stage:BlastStages.BlizzardBattle,Bots:0),2);
                await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"ordinary unpinned local start reaches fight",150);
                string opening=State.GetProperty("softBlocks").GetString()!;
                if(previous!=null)Check(opening!=previous,"ordinary local starts choose fresh layouts without a supplied seed");
                previous=opening;_root.Back();await Frames(3);
            }
        }
        finally {_root.LocalMatchSeedOverride=pinnedSeed;}
        if(!_headless)await SelectGraphics(previousPreset);
    }

    /// <summary>Step both cosmetic effects together on the restored battle block.</summary>
    private async Task InspectCoverPop(CoverRiseEffect rise,CoverPopEffect pop,float height)
    {
        var battle=_root.GetViewport().GetCamera3D()!;
        var camera=new Camera3D {Fov=40,Near=.05f,Far=100};_root.AddChild(camera);
        rise.ProcessMode=pop.ProcessMode=ProcessModeEnum.Disabled;
        try
        {
            var cover=rise.GlobalPosition+new Vector3(0,.5f,0);
            camera.Position=cover+new Vector3(.8f,3.8f,2.4f);camera.LookAt(cover);camera.MakeCurrent();
            Event("cover-rise-inspection",new {age=rise.Age,scale=new[]{rise.Cover.Scale.X,rise.Cover.Scale.Y}});
            await Capture("block-respawn-rise",0);
            foreach(var (age,label) in new[]{(.17f,"impact"),(.52f,"hold"),(.99f,"dust")})
            {
                pop._Process(Math.Max(0,age-pop.Age));
                if(label!="dust")rise._Process(Math.Max(0,age-rise.Age));
                if(label=="dust")Check(!pop.Puppet.IsVisibleInTree(),"the flattened player disappears into dust");
                else
                {
                    var pose=pop.Puppet.GlobalBasis;
                    Check(pop.Puppet.IsVisibleInTree()&&pose.Z.Y>.05f&&pose.Z.Length()<pose.X.Length()*.25f,
                        "victim lies face up and paper thin during "+label);
                    float surface=rise.Cover.GlobalPosition.Y+height*rise.Cover.GlobalBasis.Y.Length();
                    Check(Mathf.Abs(pop.Puppet.GlobalPosition.Y-surface)<.12f,"victim stays against the block during "+label);
                }
                await Capture("block-respawn-"+label,0);
                if(label=="hold")
                {
                    battle.MakeCurrent();
                    await Capture("block-respawn-crush",0);
                    camera.MakeCurrent();
                }
            }
        }
        finally
        {
            battle.MakeCurrent();camera.QueueFree();
            if(IsInstanceValid(rise))rise.ProcessMode=ProcessModeEnum.Inherit;
            if(IsInstanceValid(pop))pop.ProcessMode=ProcessModeEnum.Inherit;
        }
        await Frames(20);
        Check(!IsInstanceValid(pop)&&!IsInstanceValid(rise),"crush and rise effects clean themselves up");
    }
}
