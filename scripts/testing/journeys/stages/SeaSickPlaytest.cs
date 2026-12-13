using Godot;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Effects;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Rendering;
using BlastCircuit.UI.Menu;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task SeaSickTour()
    {
        Event("sea-sick-policy",new{ordinaryInputs=true,stateMutation=false,rocking="presentation parent only",current=false,sliding=false});
        if(_root.ActiveSession!=null){_root.Back();await Frames(3);}
        var quality=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        if(quality==GraphicsPreset.Low)await SelectGraphics(GraphicsPreset.Medium);
        _root.Navigate("Setup");await Frames(8);
        var state=_root.FindChild("SetupSettings",true,false)!;
        var menu=(ArcadeMenu)state.GetParent().GetParent().GetParent();
        menu.Configure(new SessionSettings(),1);NamedButton("StageSelector").GrabFocus();
        for(int i=0;i<16&&menu.Settings.Stage!=BlastStages.SeaSick;i++)await KeyPress(Key.Right);
        Check(menu.Settings.Stage==BlastStages.SeaSick,"native arena selector reaches Sea Sick");
        var miniature=AuditDescendants(_root).OfType<TempleStageView>().Single(t=>t.GetParent().Name=="ArenaDiorama"&&t.IsVisibleInTree());
        Check(miniature.Layout.Id==BlastStages.SeaSick&&miniature.Scenery==null,"Sea Sick miniature uses the actual ship without exterior life");
        Check(miniature.FindChild("CutterShippingLanes",true,false)==null,"setup miniature skips the passing traffic");
        Check(AuditDescendants(miniature).Any(n=>n.Name.ToString().StartsWith("MainMast")),"setup miniature retains the ship's signature mast");
        await Capture("sea-sick-menu-miniature");

        _root.StartLocal(new SessionSettings(Stage:BlastStages.SeaSick,Bots:0,SuddenDeath:false),4);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"ordinary four-player Sea Sick battle starts",150);
        Check(State.GetProperty("players").GetArrayLength()==4&&Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!).Sum(b=>System.Numerics.BitOperations.PopCount((uint)b))==28,"four original corner starts receive generous barrel groves");
        var arena=LightingArena;var terrain=AuditDescendants(arena).OfType<TempleStageView>().Single();
        Check(AuditDescendants(arena).Count(n=>n.HasMeta("sea_sick_barrel"))==28,"actual destructible cover renders as twenty-eight barrels");
        Check(AuditDescendants(terrain).Count(n=>n.Name.ToString().StartsWith("ForwardPost"))==2,"actual deck has two short forward posts");
        var problems=AuditModelProblems(terrain,out int meshes,out int vertices);
        Check(problems.Count==0&&meshes>100,$"ship geometry is finite, correctly wound and textured: {string.Join("; ",problems.Take(4))}");
        var ocean=terrain.GetNode<MeshInstance3D>("ShipOcean");var seaPose=ocean.GlobalTransform;
        var signal=terrain.GetNode<Node3D>("MastSignalPennant");var signalPose=signal.Transform;
        var lanes=terrain.GetNode<Node3D>("CutterShippingLanes");var lanesPose=lanes.GlobalTransform;
        var steamer=lanes.GetNode<Node3D>("CutterMailSteamer");var steamerStart=steamer.Position;
        var sloop=lanes.GetNode<Node3D>("CutterDispatchSloop");var sloopStart=sloop.Position;
        var shoal=terrain.GetNode<Node3D>("CutterSignalShoal");var shoalStart=shoal.GlobalPosition;
        var surf=terrain.Scenery!.GetNode<MeshInstance3D>("SignalShoalSurf");
        Check(!AuditDescendants(lanes).OfType<CollisionObject3D>().Any()&&steamerStart.Z>terrain.Depth+1f&&sloopStart.Z<-2f,
            "both traffic lanes are outboard and collision free");

        var shipPose=arena.StageAssemblyTransform;var actor=Player.Clone();await Frames(70);
        Check(!arena.StageAssemblyTransform.IsEqualApprox(shipPose)&&ocean.GlobalTransform.IsEqualApprox(seaPose),"ship rocks coherently against a stationary ocean");
        Check(lanes.GlobalTransform.IsEqualApprox(lanesPose)&&steamer.Position.X<steamerStart.X-.4f&&sloop.Position.X<sloopStart.X-.3f,
            "both vessels sail past the cutter in fixed ocean space");
        Check(shoal.GlobalPosition.X<shoalStart.X-.25f&&shoal.GlobalPosition.Z==shoalStart.Z,
            "the lighthouse shoal passes astern outside the rocking ship");
        Check(!signal.Transform.IsEqualApprox(signalPose),"core mast signal pennant shares the pausable ship life clock");
        if(!_headless)
        {
            var cloth=signal.GetNode<MeshInstance3D>("CutterSignalCloth");var camera=GetViewport().GetCamera3D()!;
            var viewport=GetViewport().GetVisibleRect().Size;
            var points=Enumerable.Range(0,8).Select(i=>camera.UnprojectPosition(cloth.ToGlobal(cloth.Mesh.GetAabb().GetEndpoint(i)))/viewport).ToArray();
            Check(points.All(p=>p.X>.025f&&p.X<.975f&&p.Y>.145f&&p.Y<.90f),"mast signal pennant is actually framed below the HUD in the ordinary battle camera");
        }
        Check(Player.GetProperty("x").GetSingle()==actor.GetProperty("x").GetSingle()&&Player.GetProperty("z").GetSingle()==actor.GetProperty("z").GetSingle(),"rendered ship motion leaves accepted idle positions unchanged");
        foreach(var point in new[]{new System.Numerics.Vector3(4.5f,0,6.5f),new System.Numerics.Vector3(1.5f,1,7.5f),new System.Numerics.Vector3(17.5f,1,7.5f)})
        {
            var hit=arena.ArenaPoint(arena.ScreenPoint(point));
            Check(hit.HasValue&&System.Numerics.Vector2.Distance(hit.Value,new(point.X,point.Z))<.025f,"pointer projection picks the rendered rocking deck at "+point);
        }
        foreach(var size in new[]{new Vector2I(1280,800),new Vector2I(1280,720)})
        {if(!_headless)await ResizeWindow(size);CheckFraming(BlastStages.SeaSick,GetWindow().Size);await Capture($"sea-sick-opening-{size.X}x{size.Y}");}
        if(!_headless)await ResizeWindow(new(1280,800));
        foreach(var preset in new[]{GraphicsPreset.Low,GraphicsPreset.Medium,GraphicsPreset.High})
        {
            await SelectGraphics(preset);
            bool showTraffic=preset!=GraphicsPreset.Low;
            Check(terrain.Scenery!.IsVisibleInTree()==showTraffic,"Sea Sick scenery follows "+preset);
            Check(signal.IsVisibleInTree()&&shoal.IsVisibleInTree()&&ocean.IsVisibleInTree(),"signal pennant, lighthouse shoal and ocean remain core on "+preset);
            Check(steamer.IsVisibleInTree()==showTraffic&&sloop.IsVisibleInTree()==showTraffic,"passing traffic follows "+preset);
            if(!showTraffic)
            {
                var (steamerAt,sloopAt,shoalAt)=(steamer.Position,sloop.Position,shoal.GlobalPosition);
                await Frames(24);
                Check(steamer.Position==steamerAt&&sloop.Position==sloopAt&&shoal.GlobalPosition!=shoalAt,
                    "Low skips traffic motion without freezing the lighthouse shoal");
            }
            Check(surf.IsVisibleInTree()==showTraffic,"signal shoal surf follows "+preset);
            Check(((ShaderMaterial)ocean.MaterialOverride).Shader==ArtMaterials.SeaWaterShaderFor(preset),"thin hull contact keeps all shared ocean features at "+preset);
            Check(terrain.GetNode<OmniLight3D>("SternLantern/SternLanternGlow").IsVisibleInTree()==(preset!=GraphicsPreset.Low),"stern lantern keeps emissive-only Low policy at "+preset);
            await Capture("sea-sick-"+GraphicsQuality.ToWire(preset));
        }
        await SelectLocalLighting(StageTime.Night);await Capture("sea-sick-night");await SelectLocalLighting(lighting);
        await KeyPress(Key.Escape);Check(_root.ScreenName=="Pause","Sea Sick pauses through the ordinary menu");
        var paused=arena.StageAssemblyTransform;int snapshots=_root.SnapshotCount;
        var pausedTraffic=steamer.Position;var pausedShoal=shoal.GlobalPosition;var pausedSurf=surf.GlobalPosition;
        var sea=(ShaderMaterial)ocean.MaterialOverride;
        float pausedWake=sea.GetShaderParameter("ambient_clock").AsSingle();
        await Frames(20);
        Check(arena.StageAssemblyTransform.IsEqualApprox(paused)&&_root.SnapshotCount==snapshots,"local pause freezes both ship motion and authority");
        Check(steamer.Position==pausedTraffic&&shoal.GlobalPosition==pausedShoal&&surf.GlobalPosition==pausedSurf
            &&sea.GetShaderParameter("ambient_clock").AsSingle()==pausedWake,
            "local pause freezes the passing coast, traffic and cutter wake");
        var pausedSignal=signal.Transform;await Frames(12);
        Check(signal.Transform.IsEqualApprox(pausedSignal),"ordinary pause freezes the core signal pennant too");
        await ActivateNamed("ResumeGame");await Frames(12);
        Check(!arena.StageAssemblyTransform.IsEqualApprox(paused),"resuming restarts the gentle ship sway");
        Check(steamer.Position.X<pausedTraffic.X&&sea.GetShaderParameter("ambient_clock").AsSingle()>pausedWake,
            "resuming restarts both the traffic and directional wake");
        if(!_headless)
        {
            var camera=GetViewport().GetCamera3D()!;var pose=camera.Transform;
            camera.Position=new(25,17,28);camera.LookAt(new Vector3(9.5f,.5f,9.5f));
            await Capture("sea-sick-oblique-inspection");camera.Transform=pose;
        }
        await CheckSeaSickSceneryLoop(terrain,surf,steamer,sloop,shoal);
        _root.Back();await Frames(3);

        _root.StartLocal(new SessionSettings(Stage:BlastStages.SeaSick,Bots:0),1,practice:true);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"cleared ship exploration starts",150);
        await GrappleWalk(0,4,4);await GrappleWalk(0,1,4);
        Check(Math.Abs(Player.GetProperty("y").GetSingle()-1)<.02f,"ordinary port stairs reach the side gallery");
        await Capture("sea-sick-port-gallery");
        await GrappleWalk(0,1,11);await GrappleWalk(0,4,11);await GrappleWalk(0,14,11);await GrappleWalk(0,17,11);
        Check(Math.Abs(Player.GetProperty("y").GetSingle()-1)<.02f,"ordinary starboard stairs reach the opposite gallery");
        Input(0,new PlayerInput(1,0));await Frames(45);Input(0,default);
        Check(Player.GetProperty("x").GetSingle()<18&&Player.GetProperty("alive").GetBoolean(),"gunwale blocks actual walking off the ship");
        await Capture("sea-sick-cleared-deck");
        Input(0,new PlayerInput(0,0,A:true,B:true));await Frames(2);
        Input(0,new PlayerInput(0,0,B:true,Aim:true,AimTarget:new System.Numerics.Vector2(13.5f,11.5f)));await Frames(6);
        Check(Player.GetProperty("carrying").GetString()=="bomb","ordinary gallery carry creates a real throw guide");
        var guide=AuditDescendants(LightingArena).OfType<BombThrowPreview>().Single();
        var endpoint=AuditDescendants(guide).OfType<ThrowEndpointReticle>().Single();
        var marker=guide.GetChildren().OfType<MeshInstance3D>().Last();
        var projected=GetViewport().GetCamera3D()!.UnprojectPosition(marker.GlobalPosition);
        Check(!endpoint.EdgeClamped&&endpoint.Position.DistanceTo(projected)<.75f,"screen reticle stays on the actual rocking-deck landing marker");
        await Capture("sea-sick-gallery-aim");Input(0,default);_root.Back();await Frames(3);
        await SeaSickLootBattle();

        _root.StartLocal(new SessionSettings(Stage:BlastStages.SeaSick,Bots:7,SuddenDeath:false),1);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"eight-player ship CPU battle starts",150);
        bool bomb=false,blast=false;
        for(int i=0;i<300&&_root.ScreenName=="Match";i++)
        {bomb|=State.GetProperty("bombs").GetArrayLength()>0;blast|=State.GetProperty("hazards").GetArrayLength()>0;await Frames(1);}
        Check(bomb&&blast,"Sea Sick CPU battle navigates and produces real bombs and blasts");
        await Capture("sea-sick-eight-player-combat");_root.Back();await Frames(3);

        _root.StartLocal(new SessionSettings(Stage:BlastStages.SeaSick,Bots:0,RoundSeconds:60,Ghosts:false),3);
        await WaitState(s=>s.GetProperty("meteors").GetArrayLength()>0,"Sea Sick Hurry publishes a fixed fireball target",180);
        Check(State.GetProperty("hurryMode").GetString()=="meteors"&&State.GetProperty("closedLeft").GetInt32()==0,"fireballs replace closing ship walls");
        await Capture("sea-sick-fireball-warning");Input(0,new PlayerInput(0,1));await Frames(25);Input(0,default);
        await WaitState(s=>s.GetProperty("hazards").GetArrayLength()>0,"ship fireball reaches its real impact",90);
        Check(Player.GetProperty("alive").GetBoolean(),"ordinary movement escapes the fixed ship fireball target");
        await Capture("sea-sick-fireball-impact");_root.Back();await Frames(3);
        await SelectGraphics(quality);menu.Configure(new SessionSettings(),1);_root.Navigate("Modes");
    }

    private async Task CheckSeaSickSceneryLoop(TempleStageView terrain,Node3D surf,Node3D steamer,Node3D sloop,Node3D shoal)
    {
        Node3D[] landmarks=[steamer,sloop,shoal];
        var camera=GetViewport().GetCamera3D()!;
        float width=GetViewport().GetVisibleRect().Size.X;
        var previous=landmarks.Select(node=>node.GlobalPosition).ToArray();
        var wraps=new int[landmarks.Length];
        var passes=new int[landmarks.Length];
        var wasVisible=new bool[landmarks.Length];
        var surfOffset=surf.GlobalPosition-shoal.GlobalPosition;
        bool offscreenWraps=true;
        float maxSurfDrift=0;
        int emptySeconds=0,longestGap=0;
        // Advance the presentation clock without skipping ahead in the match.
        for(int second=1;second<=300;second++)
        {
            terrain._Process(1);
            bool visible=false;
            for(int i=0;i<landmarks.Length;i++)
            {
                var position=landmarks[i].GlobalPosition;
                if(position.X>previous[i].X)
                {
                    wraps[i]++;
                    var node=landmarks[i];
                    var bounds=AuditSubtreeBounds(node,node.GlobalTransform*node.Transform.AffineInverse());
                    if(node==shoal)bounds=bounds.Merge(AuditSubtreeBounds(surf,surf.GetParent<Node3D>().GlobalTransform));
                    for(int corner=0;corner<8;corner++)
                    {
                        var point=bounds.GetEndpoint(corner);
                        offscreenWraps&=camera.UnprojectPosition(point+previous[i]-position).X<0
                            &&camera.UnprojectPosition(point).X>width;
                    }
                }
                bool landmarkVisible=camera.IsPositionInFrustum(position+Vector3.Up);
                if(landmarkVisible&&!wasVisible[i])passes[i]++;
                wasVisible[i]=landmarkVisible;
                visible|=landmarkVisible;
                previous[i]=position;
            }
            maxSurfDrift=Math.Max(maxSurfDrift,(surf.GlobalPosition-shoal.GlobalPosition).DistanceTo(surfOffset));
            emptySeconds=visible?0:emptySeconds+1;
            longestGap=Math.Max(longestGap,emptySeconds);
            if(second is 28 or 45 or 95 or 150 or 268)await Capture($"sea-sick-loop-{second}s",0);
        }
        Event("sea-sick-loop",new{wraps,passes,offscreenWraps,maxSurfDrift,longestGap});
        Check(wraps.All(count=>count>=2)&&passes.All(count=>count>=3),
            $"all three ocean landmarks return repeatedly: {string.Join(", ",wraps)} wraps, {string.Join(", ",passes)} visible passes");
        Check(offscreenWraps,"landmarks and their wake or surf cross the loop seam outside the battle frame");
        Check(maxSurfDrift<.001f,"signal shoal surf remains aligned through every pass");
        Check(longestGap<=8,$"passing scenery continues through a five-minute round (longest gap {longestGap}s)");
    }

    private async Task SeaSickLootBattle()
    {
        var stage=BlastStages.Get(BlastStages.SeaSick,2);
        _root.StartLocal(new SessionSettings(Stage:stage.Id,Bots:0,SuddenDeath:false,Ghosts:false)
            {Advanced=new AdvancedRules{DropPercent=100,DisabledItems="remote,red,bounce,heart,focus,tiny,big,haste,slow"}},2);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"ordinary ship loot battle starts",150);
        bool Covered((int X,int Z) c){var bits=Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!);int i=c.Z*19+c.X;return (bits[i/8]&(1<<(i%8)))!=0;}
        var start=(X:(int)Player.GetProperty("x").GetSingle(),Z:(int)Player.GetProperty("z").GetSingle());
        var opening=LootReachable(stage,start,Covered,7).OrderBy(c=>c.Value)
            .SelectMany(c=>new[]{(1,0),(-1,0),(0,1),(0,-1)}.Select(d=>(From:c.Key,Cover:(X:c.Key.X+d.Item1,Z:c.Key.Z+d.Item2))))
            .First(c=>stage.At(c.Cover.X,c.Cover.Z).IsPassable&&Covered(c.Cover));
        await GrappleWalk(0,opening.From.X,opening.From.Z);
        Input(0,new PlayerInput(0,0,A:true));await Frames(2);Input(0,default);await Frames(2);
        Check(State.GetProperty("bombs").GetArrayLength()==1,"ordinary primary tap places one deck bomb");
        var retreat=LootReachable(stage,opening.From,Covered,6).Where(c=>(c.Key.X-opening.From.X)*(c.Key.X-opening.From.X)+(c.Key.Z-opening.From.Z)*(c.Key.Z-opening.From.Z)>=9).OrderBy(c=>c.Value).First().Key;
        await GrappleWalk(0,retreat.X,retreat.Z);
        await WaitState(s=>s.GetProperty("bombs").GetArrayLength()==0&&s.GetProperty("hazards").GetArrayLength()==0,"real ship fuse and blast finish",180);
        Check(!Covered(opening.Cover)&&Player.GetProperty("alive").GetBoolean(),"real explosion breaks a barrel and retreat survives");
        Check(State.GetProperty("items").EnumerateArray().Any(i=>i.GetProperty("cx").GetInt32()==opening.Cover.X&&i.GetProperty("cz").GetInt32()==opening.Cover.Z),"destroyed barrel reveals a real upgrade");
        await Capture("sea-sick-barrel-reward");long serial=Player.GetProperty("pickupSerial").GetInt64();
        await GrappleWalk(0,opening.Cover.X,opening.Cover.Z);
        Check(Player.GetProperty("pickupSerial").GetInt64()>serial,"ordinary walking collects the barrel upgrade");
        await Capture("sea-sick-collected-upgrade");_root.Back();await Frames(3);
    }

    private async Task SeaSickNetworkTour()
    {
        foreach(var hosting in new[]{"server","peer"})
        {
            var settings=new SessionSettings(Stage:BlastStages.SeaSick,Bots:0,SuddenDeath:false)
                {Hosting=hosting,Advanced=new AdvancedRules{BlockPercent=0}};
            await _root.StartOnlineAsync(new Uri(_server),"Ship host",settings,NetworkMode.CreatePrivate);
            var host=(NetworkSession)_root.ActiveSession!;
            await using var peer=await JoinStageObserver(new Uri(_server),"Ship observer",settings,host);
            bool stageSeen=false,gallerySeen=false,bombSeen=false;
            bool observingAction=false;
            using var live=KeepFixtureLive(peer,frame=>
            {
                var kind=frame.GetProperty("t").GetString();
                var data=frame.GetProperty("d");
                if(kind=="stage")stageSeen|=data.GetProperty("id").GetString()==BlastStages.SeaSick;
                if(kind!="state"||!observingAction)return;
                gallerySeen|=data.GetProperty("players").EnumerateArray().Any(p=>p.GetProperty("id").GetString()==host.PlayerId&&Math.Abs(p.GetProperty("y").GetSingle()-1)<.03f);
                bombSeen|=data.GetProperty("bombs").EnumerateArray().Any(b=>b.GetProperty("ownerId").GetString()==host.PlayerId&&Math.Abs(b.GetProperty("y").GetSingle()-1)<.03f);
            });
            try
            {
                var clock=System.Diagnostics.Stopwatch.StartNew();
                while(host.Party?.CanStart!=true&&clock.Elapsed.TotalSeconds<20){await Frames(1);await Task.Delay(16);}
                Check(host.Party?.CanStart==true,hosting+" Sea Sick room admits two compatible humans");host.RequestStart();
                await WaitState(s=>s.GetProperty("phase").GetInt32()==1,hosting+" starts real ship authority",900);
                await MoveTo(4.5f,4.5f,240);await MoveTo(1.5f,4.5f,240);
                Check(Math.Abs(Player.GetProperty("y").GetSingle()-1)<.03f,hosting+" ordinary port stairs reach the gallery");
                observingAction=true;
                Input(0,new PlayerInput(0,0,A:true));await Frames(3);Input(0,default);
                clock.Restart();
                while(clock.Elapsed.TotalSeconds<8&&!(stageSeen&&gallerySeen&&bombSeen))
                {await Frames(1);await Task.Delay(16);}
                Check(stageSeen&&gallerySeen&&bombSeen,hosting+" observer receives the ship, gallery player and supported bomb");
                await Capture("sea-sick-network-"+hosting);_root.Back();await Frames(3);
            }
            finally{Input(0,default);if(_root.ActiveSession!=null){_root.Back();await Frames(3);}}
        }
    }
}
