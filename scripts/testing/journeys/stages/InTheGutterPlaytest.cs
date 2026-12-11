using Godot;
using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Rendering;
using BlastCircuit.UI.Menu;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task InTheGutterTour()
    {
        Event("gutter-policy",new{ordinaryInputs=true,stateMutation=false,shallowWater="safe floor",current="authority-owned"});
        var quality=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        try
        {
            _root.Navigate("Setup");await Frames(6);
            var menu=AuditDescendants(_root).OfType<ArcadeMenu>().Single();
            menu.Configure(new SessionSettings(),1);NamedButton("StageSelector").GrabFocus();
            for(int n=0;n<7;n++)await KeyPress(Key.Right);
            Check(menu.Settings.Stage==BlastStages.InTheGutter,"native arena dial reaches In the Gutter");
            await Capture("in-the-gutter-menu-miniature");
            _root.StartLocal(new SessionSettings(Stage:BlastStages.InTheGutter,Bots:0,SuddenDeath:false),4);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"ordinary Gutter battle starts",180);
            var terrain=AuditDescendants(LightingArena).OfType<TempleStageView>().Single();
            Check(terrain.Layout.Id==BlastStages.InTheGutter&&State.GetProperty("players").GetArrayLength()==4,"four original-relative post starts use accepted Gutter layout");
            Check(terrain.GetNodeOrNull<MeshInstance3D>("GutterShallowWater")!=null&&AuditDescendants(terrain).OfType<Node3D>().Any(n=>n.Name=="CopperLockIrisGimbal"),"shallow water and the central tracking eye render in the actual arena");
            Check(terrain.Scenery!=null&&!AuditDescendants(terrain.Scenery).OfType<CollisionObject3D>().Any(),"toy lock surroundings add no gameplay collision");
            var playable=new Rect2(-.35f,-.35f,terrain.Width+.7f,terrain.Depth+.7f);
            var intrusions=AuditDescendants(terrain.Scenery!).OfType<MeshInstance3D>().Where(n=>n.Mesh!=null).Where(n=>
            {
                var bounds=(terrain.GlobalTransform.AffineInverse()*n.GlobalTransform)*n.Mesh.GetAabb();
                return bounds.End.Y>=0&&playable.Intersects(new Rect2(bounds.Position.X,bounds.Position.Z,bounds.Size.X,bounds.Size.Z));
            }).Select(n=>n.Name.ToString()).ToArray();
            Check(intrusions.Length==0,"detailed waterworks stay outside the court's standing volume: "+string.Join(',',intrusions));
            await Capture("in-the-gutter-four-player-opening");
            if(!_headless)
            {
                foreach(var preset in new[]{GraphicsPreset.Low,GraphicsPreset.Medium,GraphicsPreset.High})
                {
                    await SelectGraphics(preset);CheckFraming(BlastStages.InTheGutter,GetWindow().Size);
                    if(preset!=GraphicsPreset.Low)CheckGutterHarborFraming(terrain);
                    var material=(ShaderMaterial)terrain.GetNode<MeshInstance3D>("GutterShallowWater").MaterialOverride;
                    Check(material.Shader==ArtMaterials.GutterWaterShaderFor(preset),"Gutter water follows the shared "+preset+" water identity");
                    await Capture("in-the-gutter-"+GraphicsQuality.ToWire(preset));
                }
                await SelectLocalLighting(StageTime.Night);await Capture("in-the-gutter-night");
                await SelectLocalLighting(StageTime.Midday);
                var camera=_root.GetViewport().GetCamera3D()!;var pose=camera.Transform;
                camera.Position=new(29,21,32);camera.LookAt(new Vector3(10.5f,.8f,10.5f));
                await Capture("in-the-gutter-oblique-inspection");
                // The lock inspection crops the eastern outer water. Move the
                // inspection camera only, leaving normal battle framing intact.
                camera.Position=new(31.5f,5.5f,5.6f);camera.LookAt(new Vector3(24.9f,-.35f,-1.5f));
                await Capture("in-the-gutter-harbor-inspection");camera.Transform=pose;
            }
            _root.Back();await Frames(3);
            _root.StartLocal(new SessionSettings(Stage:BlastStages.InTheGutter,Bots:0,SuddenDeath:false)
                {Advanced=new AdvancedRules{BlockPercent=0}},2,practice:true);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"clear shallow-water exploration starts",180);
            Input(0,new PlayerInput(0,1));await Frames(42);Input(0,default);await Frames(8);
            Check(Player.GetProperty("alive").GetBoolean()&&Player.GetProperty("y").GetSingle()==0,"ordinary walking drops from the post into safe shallow water");
            await Capture("in-the-gutter-safe-shallow-court");
            Input(0,new PlayerInput(0,0,A:true));await Frames(2);Input(0,default);
            Check(State.GetProperty("bombs").GetArrayLength()>0,"ordinary primary input places a live bomb in the current");
            await Capture("in-the-gutter-current-and-bomb");
            // Keep the shallow-court player out of the bomb blast so the hit
            // witness cannot accidentally observe a respawn on the first cap.
            Input(0,new PlayerInput(0,-1));await Frames(26);Input(0,default);
            await KeyPress(Key.Escape);var paused=State.GetProperty("gutter").GetProperty("time").GetSingle();int snapshots=_root.SnapshotCount;
            await Frames(12);
            Check(_root.SnapshotCount==snapshots&&State.GetProperty("gutter").GetProperty("time").GetSingle()==paused,"pause freezes accepted current schedule");
            await ActivateNamed("ResumeGame");
            var jet=(MeshInstance3D)LightingArena.FindChild("CopperLockIrisJet",true,false)!;
            var splash=(MeshInstance3D)LightingArena.FindChild("CopperLockIrisSplash",true,false)!;
            var warning=(Node3D)LightingArena.FindChild("CopperLockPressureWarning",true,false)!;
            var bird=(Node3D)LightingArena.FindChild("CopperLockSongbirdBody",true,false)!;
            await WaitState(s=>s.GetProperty("gutter").GetProperty("eye").GetProperty("locked").GetBoolean(),
                "songbird locks a point before the pressure burst",200);
            var target=State.GetProperty("gutter").GetProperty("eye");
            var targetXZ=new Vector2(target.GetProperty("x").GetSingle(),target.GetProperty("z").GetSingle());
            var camper=State.GetProperty("players")[1];
            static Vector2 Xz(Vector3 point)=>new(point.X,point.Z);
            Check(target.GetProperty("y").GetSingle()==GutterRules.CapHeight&&warning.Visible&&
                Xz(warning.Position).IsEqualApprox(targetXZ)&&
                targetXZ.IsEqualApprox(new(camper.GetProperty("x").GetSingle(),camper.GetProperty("z").GetSingle())),
                "the dry-cap ring marks the actual camper rather than the entire cap");
            await Capture("in-the-gutter-iris-lock",0);
            var trackingPose=bird.Transform;
            await WaitState(s=>s.GetProperty("gutter").GetProperty("time").GetSingle()>=GutterRules.IrisShotAt-.24f,
                "the bird draws back before firing",45);
            Check(!bird.Transform.IsEqualApprox(trackingPose)&&!jet.Visible,"wind-up changes the bird pose before release");
            await Capture("in-the-gutter-iris-windup",0);
            await KeyPress(Key.Escape);
            var pausedPose=bird.Transform;
            await Frames(12);
            Check(bird.Transform.IsEqualApprox(pausedPose)&&!jet.Visible,"pause holds the bird's wind-up before the shot");
            await ActivateNamed("ResumeGame");
            await WaitState(_=>jet.Visible,"accepted aim launches a visible water dart",45);
            var initialJet=jet.Position;
            await Frames(1);
            var advance=jet.Position-initialJet;
            Check(jet.Visible&&advance.Length()>.1f&&Xz(advance).Normalized().Dot((targetXZ-Xz(initialJet)).Normalized())>.99f,
                "the water dart travels straight toward the marked point");
            await Capture("in-the-gutter-iris-jet",0);
            await WaitState(_=>splash.Visible,"water dart arrives as a visible splash",35);
            Check(Xz(splash.Position).IsEqualApprox(targetXZ)&&!warning.Visible,"splash replaces the ring at the exact marked point");
            await WaitState(s=>s.GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="gutter-pressure"),
                "a stationary camper takes the non-damaging pressure hit",40);
            Check(Player.GetProperty("alive").GetBoolean()&&Player.GetProperty("y").GetSingle()==0,
                "the player who reached the court stays safe from the pressure shot");
            await Capture("in-the-gutter-iris-splash");
            _root.Back();await Frames(3);
            _root.StartLocal(new SessionSettings(Stage:BlastStages.InTheGutter,Bots:7,SuddenDeath:false),1);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"eight-player waterworks CPU battle starts",180);
            bool bomb=false,blast=false;
            for(int n=0;n<300&&_root.ScreenName=="Match";n++)
            {bomb|=State.GetProperty("bombs").GetArrayLength()>0;blast|=State.GetProperty("hazards").GetArrayLength()>0;await Frames(1);}
            Check(bomb&&blast,"CPU players leave posts and create real bombs and explosions");
            if(!_headless)CheckGutterHarborFraming(AuditDescendants(LightingArena).OfType<TempleStageView>().Single());
            await Capture("in-the-gutter-eight-player-battle");_root.Back();await Frames(3);
            _root.StartLocal(new SessionSettings(Stage:BlastStages.InTheGutter,Bots:0,RoundSeconds:60,Ghosts:false)
                {Advanced=new AdvancedRules{BlockPercent=0}},8);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==2,"Gutter enters real sudden death",180);
            bool swept=false;
            bool SawCrush(JsonElement state)=>state.GetProperty("events").EnumerateArray().Any(e=>
                e.GetProperty("kind").GetString()=="death"&&e.GetProperty("reason").GetString()=="columns");
            await WaitState(s=>
            {
                swept|=SawCrush(s);
                return s.GetProperty("closedLeft").GetInt32()>=3;
            },"both grates enter the shallow court",690);
            Check(State.GetProperty("hurryMode").GetString()=="columns"&&State.GetProperty("closedLeft").GetInt32()==State.GetProperty("closedRight").GetInt32(),"closing grates track bilateral authoritative column hazard");
            Check(AuditDescendants(LightingArena).OfType<Node3D>().Any(n=>n.Name.ToString().StartsWith("CopperLockGatePanel")),"opaque metal grates replace generic red translucent walls");
            var westGate=AuditDescendants(LightingArena).OfType<Node3D>().Single(n=>n.Name=="CopperLockWestMachine").GetNode<Node3D>("CopperLockGatePanel");
            float gateX=westGate.Position.X,initialGateX=gateX;
            for(int frame=0;frame<12;frame++)
            {
                await Frames(1);Check(westGate.Position.X>=gateX-.001f,"accepted closure snapshots never pull the advancing gate backward");
                gateX=westGate.Position.X;
            }
            Check(Math.Abs(gateX-initialGateX-12f/30/6)<.02f,
                "Gutter grates advance about one sixth of a column per second between authority closures");
            await Capture("in-the-gutter-closing-grates");
            await WaitState(s=>swept||SawCrush(s),"grates crush exposed seats with the columns reason",480);
            await Capture("in-the-gutter-grate-crush");
        }
        finally
        {
            Input(0,default);Input(1,default);_root.Navigate("Modes");await Frames(3);
            if(!_headless){await SelectGraphics(quality);await SelectLocalLighting(lighting);}
        }
    }

    private void CheckGutterHarborFraming(TempleStageView terrain)
    {
        var harbor=terrain.Scenery!.GetNode<Node3D>("CopperLockHarborLife");
        var camera=GetViewport().GetCamera3D()!;
        var viewport=GetViewport().GetVisibleRect();
        var openWater=viewport.Grow(-8);
        foreach(var name in new[]{"CopperLockWorkLighter","CopperLockMooringDolphin"})
        {
            var prop=harbor.GetNode<Node3D>(name);
            var bounds=AuditSubtreeBounds(prop,harbor.GlobalTransform);
            var center=camera.UnprojectPosition(bounds.GetCenter());
            Check(prop.IsVisibleInTree()&&openWater.HasPoint(center)&&center.Y>viewport.Size.Y*.13f,
                $"ordinary Gutter framing shows {name} below the HUD at {center}");
        }
    }

    private async Task InTheGutterNetworkTour()
    {
        var witnesses=new List<object>();
        foreach(var hosting in new[]{"server","peer"})
        {
            var settings=new SessionSettings(Stage:BlastStages.InTheGutter,Bots:0,SuddenDeath:false)
                {Hosting=hosting,Advanced=new AdvancedRules{BlockPercent=0}};
            await _root.StartOnlineAsync(new Uri(_server),"Waterworks host",settings,NetworkMode.CreatePrivate);
            var host=(NetworkSession)_root.ActiveSession!;
            await using var peer=await JoinStageObserver(new Uri(_server),"Waterworks observer",settings,host);
            bool stageSeen=false;
            using var live=KeepFixtureLive(peer,frame=>
            {
                if(frame.GetProperty("t").ValueEquals("stage"))
                    stageSeen|=frame.GetProperty("d").GetProperty("id").ValueEquals(BlastStages.InTheGutter);
            });
            try
            {
                var clock=System.Diagnostics.Stopwatch.StartNew();
                while(host.Party?.CanStart!=true&&clock.Elapsed.TotalSeconds<20)
                {await Frames(1);await Task.Delay(16);}
                Check(host.Party?.CanStart==true,hosting+" admits two compatible Gutter clients");host.RequestStart();
                await WaitState(s=>s.GetProperty("phase").GetInt32()==1,hosting+" starts real Gutter authority",900);
                Check(_root.LatestStage!.Value.GetProperty("id").GetString()==BlastStages.InTheGutter,hosting+" accepts the correct stage");
                Check(Player.GetProperty("y").GetSingle()==2,hosting+" starts on the real elevated post before dropping");
                float startX=Player.GetProperty("x").GetSingle(),startZ=Player.GetProperty("z").GetSingle();
                long releaseSequence=host.InputSequence;int pulses=0;
                // Flow continues after release, so a stationary X target is not a
                // valid arrival condition. Walk along Z off the actual post into
                // the clear cross-channel, observing each released input at authority.
                while(Player.GetProperty("z").GetSingle()<8.5f&&pulses<8)
                {
                    releaseSequence=await NetworkPulse(host,new PlayerInput(0,1),milliseconds:180);pulses++;
                    await WaitState(_=>Player.GetProperty("ack").GetInt64()>releaseSequence,
                        hosting+" authority acknowledges the ordinary released drop input",180);
                }
                Input(0,default);
                int releasedSnapshots=_root.SnapshotCount;
                await WaitState(_=>_root.SnapshotCount>=releasedSnapshots+3&&Player.GetProperty("ack").GetInt64()>releaseSequence,
                    hosting+" observes fresh authority after the final movement release",180);
                await WaitState(_=>Player.GetProperty("alive").GetBoolean()&&Player.GetProperty("y").GetSingle()==0,
                    hosting+" ordinary movement drops onto safe shallow floor",180);
                float floorX=Player.GetProperty("x").GetSingle(),floorZ=Player.GetProperty("z").GetSingle();
                var acceptedStage=_root.LatestStage!.Value;int width=acceptedStage.GetProperty("width").GetInt32();
                var floor=acceptedStage.GetProperty("cells")[(int)MathF.Floor(floorZ)*width+(int)MathF.Floor(floorX)];
                Check(floorZ>=8.5f&&floorZ<11.5f&&floor.GetProperty("k").GetInt32()==(int)CellKind.Floor&&floor.GetProperty("t").GetInt32()==0,
                    hosting+" released walk reaches the actual clear shallow cross-channel");
                Event("gutter-network-released-drop",new{hosting,pulses,startX,startZ,floorX,floorZ,releaseSequence,
                    ack=Player.GetProperty("ack").GetInt64(),current=State.GetProperty("gutter").GetProperty("x").GetSingle()});
                await ObserveGutterBomb(hosting,host,peer,acceptedStage,()=>stageSeen,witnesses);
                await Capture("in-the-gutter-network-"+hosting);
            }
            finally
            {
                Input(0,default);_root.Back();await Frames(3);
            }
        }
    }
    private async Task ObserveGutterBomb(string hosting,NetworkSession host,NetworkSession peer,
        JsonElement stage,Func<bool> stageSeen,List<object> witnesses)
    {
        var initial=State;
        int round=initial.GetProperty("round").GetInt32(),width=stage.GetProperty("width").GetInt32();
        var cells=stage.GetProperty("cells");
        long firstEvent=initial.GetProperty("presentationSeq").GetInt64(),release=-1,maxAck=-1;
        string owner=host.PlayerId!;
        var party=host.Party!;
        int hostGeneration=host.ConnectionGeneration,peerGeneration=peer.ConnectionGeneration;
        bool MatchesSession(NetworkSession session,int generation)=>session.ConnectionGeneration==generation&&
            session.Party is {Phase:"playing"} current&&current.Match==party.Match&&current.Epoch==party.Epoch;
        bool SameMatch()=>MatchesSession(host,hostGeneration)&&MatchesSession(peer,peerGeneration);
        bool Shallow(JsonElement point)
        {
            float x=point.GetProperty("x").GetSingle(),z=point.GetProperty("z").GetSingle();
            if(point.GetProperty("y").GetSingle()!=0||x<0||x>=width||z<8.5f||z>=11.5f)return false;
            var tile=cells[(int)z*width+(int)x];
            return tile.GetProperty("k").GetInt32()==(int)CellKind.Floor&&tile.GetProperty("t").GetInt32()==0;
        }

        var actions=new Dictionary<long,JsonElement>();
        var hostGround=new HashSet<string>();var observerGround=new HashSet<string>();
        var hostSamples=new List<object>();var observerSamples=new List<object>();
        bool currentSeen=false;
        int lastHostRound=round,lastObserverRound=round;
        string? bombId=null;
        using var hostStates=host.CaptureAuthorityStates();
        using var observerStates=peer.CaptureAuthorityStates();
        var clock=System.Diagnostics.Stopwatch.StartNew();
        try
        {
            release=await NetworkPulse(host,new PlayerInput(0,0,A:true));
            do
            {
                Read(hostStates.Drain(),true);Read(observerStates.Drain(),false);
                bombId=actions.Values.FirstOrDefault(e=>e.GetProperty("kind").ValueEquals("bomb-drop")&&
                    e.GetProperty("playerId").ValueEquals(owner)&&Shallow(e)) is {ValueKind:JsonValueKind.Object} drop
                    ?drop.GetProperty("entityId").GetString():null;
                if(!SameMatch()||lastHostRound>round&&lastObserverRound>round||
                    (maxAck>release&&bombId!=null&&hostGround.Contains(bombId)&&observerGround.Contains(bombId)&&stageSeen()&&currentSeen))break;
                await Frames(1);await Task.Delay(16);
            }while(clock.Elapsed.TotalSeconds<8);
        }
        finally
        {
            var receipt=new{hosting,party.Match,party.Epoch,round,release,maxAck,lastHostRound,lastObserverRound,bombId,
                stageSeen=stageSeen(),currentSeen,hostGround,observerGround,actions=actions.Values,hostSamples,observerSamples};
            witnesses.Add(receipt);
            Event("gutter-network-bomb",receipt);
            System.IO.File.WriteAllText(System.IO.Path.Combine(_output,"network-diagnostics.json"),JsonSerializer.Serialize(witnesses));
        }
        Check(SameMatch(),hosting+" primary input and observations belong to the same joined match");
        Check(maxAck>release,hosting+" authority acknowledges input after the primary release in the action round");
        Check(bombId!=null,hosting+" authority records a fresh host bomb drop on the shallow cross-channel tile");
        Check(hostGround.Contains(bombId!),hosting+" host receives the live ground bomb in the action round");
        Check(stageSeen(),hosting+" observer receives the real Gutter stage");
        Check(currentSeen,hosting+" observer receives the accepted current schedule in the action round");
        Check(observerGround.Contains(bombId!),hosting+" observer receives the same live ground bomb in the action round");

        void Read(IReadOnlyList<JsonElement> states,bool fromHost)
        {
            foreach(var state in states)
            {
                int seenRound=state.GetProperty("round").GetInt32();
                var actor=state.GetProperty("players").EnumerateArray().FirstOrDefault(p=>p.GetProperty("id").ValueEquals(owner));
                long ack=actor.ValueKind==JsonValueKind.Object?actor.GetProperty("ack").GetInt64():-1;
                var bombs=state.GetProperty("bombs").EnumerateArray().Where(b=>b.GetProperty("ownerId").ValueEquals(owner)).ToArray();
                var samples=fromHost?hostSamples:observerSamples;
                if(samples.Count<128)samples.Add(new{round=seenRound,ack,phase=state.GetProperty("phase"),time=state.GetProperty("serverTime"),bombs});
                if(fromHost)
                {
                    lastHostRound=Math.Max(lastHostRound,seenRound);
                    foreach(var e in state.GetProperty("events").EnumerateArray())
                    {
                        long sequence=e.GetProperty("seq").GetInt64();
                        if(sequence>firstEvent&&e.GetProperty("round").GetInt32()==round)actions.TryAdd(sequence,e);
                    }
                }
                else lastObserverRound=Math.Max(lastObserverRound,seenRound);
                if(seenRound!=round)continue;
                if(fromHost)maxAck=Math.Max(maxAck,ack);
                else currentSeen|=state.GetProperty("gutter").ValueKind==JsonValueKind.Object;
                var ground=fromHost?hostGround:observerGround;
                foreach(var b in bombs)
                    if(b.GetProperty("state").GetInt32()==(int)BombState.Resting&&Shallow(b))ground.Add(b.GetProperty("id").GetString()!);
            }
        }
    }
    private async Task CopperLockShapes()
    {
        Event("copper-lock-shape-policy",new{authorityUnchanged=true,coreMachinesOnLow=true,materials="blocked palette; detail review pending"});
        var quality=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        try
        {
            await SelectLocalLighting(StageTime.Midday);
            _root.StartLocal(new SessionSettings(Stage:BlastStages.InTheGutter,Bots:0,SuddenDeath:false),8);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"Copper Lock shape study enters actual eight-player battle",180);
            var terrain=AuditDescendants(LightingArena).OfType<TempleStageView>().Single();
            var core=AuditDescendants(terrain).OfType<Node3D>().Where(n=>n.Name.ToString().StartsWith("CopperLock")).ToArray();
            Check(core.Count(n=>n.Name.ToString().StartsWith("CopperLockFatGateBar"))==12,"two portcullises have six chunky bars each");
            Check(core.Count(n=>n.Name=="CopperLockDriveGear")==2,"both core sluice machines have one large drive gear");
            Check(core.Count(n=>n.Name.ToString().StartsWith("CopperLockBollardCap"))==4,"four original-relative posts have rounded bollard caps");
            Check(!AuditDescendants(terrain).Any(n=>n.Name=="GutterFlowTracers"||n.Name=="GutterLockHouse"),"scanline traces and cloned houses are removed");
            foreach(var node in core.OfType<MeshInstance3D>().Where(n=>n.Name.ToString().StartsWith("CopperLockRing")||
                n.Name.ToString().StartsWith("CopperLockBowedGantry")||n.Name=="CopperLockSignalRail"||n.Name=="CopperLockCulvertArch"||n.Name=="CopperLockSolidGearDisc"||n.Name=="CopperLockHalfRoundCoping"||n.Name=="CopperLockCurvedWeirWater"))
            {
                bool clockwise=true;int triangles=0;
                for(int surface=0;surface<node.Mesh.GetSurfaceCount();surface++)
                {
                    var arrays=node.Mesh.SurfaceGetArrays(surface);
                    var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                    var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
                    var indices=arrays[(int)Mesh.ArrayType.Index].VariantType==Variant.Type.Nil?
                        Enumerable.Range(0,vertices.Length).ToArray():arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
                    for(int i=0;i<indices.Length;i+=3)
                    {
                        int a=indices[i],b=indices[i+1],c=indices[i+2];
                        var cross=(vertices[b]-vertices[a]).Cross(vertices[c]-vertices[a]);
                        clockwise&=cross.LengthSquared()>1e-10f&&cross.Dot(normals[a]+normals[b]+normals[c])<0;triangles++;
                    }
                }
                Check(clockwise&&triangles>0,"actual indexed Copper Lock faces are nondegenerate and clockwise against their outward normals: "+node.Name);
            }
            if(!_headless)
            {
                foreach(var preset in new[]{GraphicsPreset.Low,GraphicsPreset.High})
                {
                    await SelectGraphics(preset);
                    Check(core.Where(n=>n.Name=="CopperLockWestMachine"||n.Name=="CopperLockEastMachine").All(n=>n.IsVisibleInTree()),
                        "arena body and both hero machines remain visible at "+preset);
                    Check(preset!=GraphicsPreset.Low||terrain.Scenery?.IsVisibleInTree()!=true,"Low hides exterior scenery while preserving core architecture");
                    Check(terrain.GetNode<MeshInstance3D>("CopperLockOuterWater").IsVisibleInTree(),"core outer water remains visible at "+preset);
                    await Capture("copper-lock-shapes-"+GraphicsQuality.ToWire(preset));
                }
                var camera=_root.GetViewport().GetCamera3D()!;var pose=camera.Transform;
                camera.Position=new(31,22,32);camera.LookAt(new Vector3(10.5f,1.2f,10.5f));
                await Capture("copper-lock-shapes-oblique");camera.Transform=pose;
                await SelectLocalLighting(StageTime.Night);await Capture("copper-lock-shapes-night");
            }
            else Check(core.Any(n=>n.Name=="CopperLockWestMachine")&&core.Any(n=>n.Name=="CopperLockEastMachine"),
                "headless shape scene retains both actual hero machines");
        }
        finally
        {
            Input(0,default);_root.Navigate("Modes");await Frames(3);
            if(!_headless){await SelectGraphics(quality);await SelectLocalLighting(lighting);}
        }
    }

    private async Task GutterWaterContact()
    {
        Check(!_headless,"shallow water contact regression requires actual rendered pixels");
        var quality=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        var size=GetWindow().Size;
        try
        {
            await ResizeWindow(new(1280,800));await SelectGraphics(GraphicsPreset.High);
            _root.StartLocal(new SessionSettings(Stage:BlastStages.InTheGutter,Bots:0,SuddenDeath:false),4);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"water-contact regression enters actual Gutter battle",180);
            var terrain=AuditDescendants(LightingArena).OfType<TempleStageView>().Single();
            CheckCopperWaterInputs(terrain);
            var water=(ShaderMaterial)terrain.GetNode<MeshInstance3D>("GutterShallowWater").MaterialOverride;
            var tracer=terrain.GutterWakeMaterial!;
            Check(water.Shader==ArtMaterials.GutterWaterShaderFor(GraphicsPreset.High),"regression observes the actual specialized High surface");
            Check(water.Shader.Code.Contains("#define SCENE_REFLECTIONS",StringComparison.Ordinal),"Gutter High retains the full scene-reflection branch");
            Check(ArtMaterials.WaterShaderFor(GraphicsPreset.High).Code.Contains("float jitter=fract(",StringComparison.Ordinal),"other stages retain their established jittered High reflection");
            var shader=water.Shader;string original=shader.Code,originalTracer=tracer.Shader.Code;
            string clocked=original.Replace("TIME","gutter_test_clock",StringComparison.Ordinal)
                .Replace("uniform float flood_amount=0.0;","uniform float gutter_test_clock=4.0;\nuniform float flood_amount=0.0;",StringComparison.Ordinal);
            var defects=new List<string>();
            try
            {
                // Pin only cosmetic water/tracer clocks. Real characters, opaque
                // scene inputs, shadows, terrain, cover and authority remain active.
                tracer.Shader.Code=originalTracer.Replace("current_clock*","4.0*",StringComparison.Ordinal);
                foreach(var time in new[]{StageTime.Midday,StageTime.Night})
                {
                    await SelectLocalLighting(time);shader.Code=clocked;await Frames(6);
                    await Capture("gutter-contact-"+time.ToString().ToLowerInvariant()+"-high",0);
                    string reflectedPath=_screenshots[^1];
                    using var reflected=Image.LoadFromFile(reflectedPath);
                    int reflectedNoise=GutterContactSpeckles(reflected);
                    shader.Code=clocked.Replace("#define SCENE_REFLECTIONS","",StringComparison.Ordinal);await Frames(6);
                    await Capture("gutter-contact-"+time.ToString().ToLowerInvariant()+"-reflection-control",0);
                    using var control=Image.LoadFromFile(_screenshots[^1]);
                    int controlNoise=GutterContactSpeckles(control),mirrored=0;
                    for(int y=(int)(reflected.GetHeight()*.24f);y<(int)(reflected.GetHeight()*.84f);y++)
                    for(int x=(int)(reflected.GetWidth()*.19f);x<(int)(reflected.GetWidth()*.81f);x++)
                    {
                        var delta=reflected.GetPixel(x,y)-control.GetPixel(x,y);
                        if(Math.Max(Math.Abs(delta.R),Math.Max(Math.Abs(delta.G),Math.Abs(delta.B)))>.04f)mirrored++;
                    }
                    Event("gutter-water-contact",new{lighting=time.ToString(),reflectedNoise,controlNoise,mirrored});
                    if(reflectedNoise>controlNoise+150)defects.Add(time+" reflected contacts have isolated fringe pixels: "+reflectedNoise+" vs "+controlNoise);
                    if(mirrored<250)defects.Add(time+" High lost actual opaque-scene reflections: "+mirrored);
                    shader.Code=clocked;
                }
            }
            finally{shader.Code=original;tracer.Shader.Code=originalTracer;}
            Check(defects.Count==0,"shallow contacts stay smooth while High retains actual post and cover reflections"+
                (defects.Count==0?"":": "+string.Join("; ",defects)));
        }
        finally
        {
            Input(0,default);_root.Navigate("Modes");await Frames(3);
            await SelectGraphics(quality);await SelectLocalLighting(lighting);await ResizeWindow(size);
        }
    }

    private static int GutterContactSpeckles(Image image)
    {
        int count=0,width=image.GetWidth(),height=image.GetHeight();
        float Bright(Color c)=>(c.R+c.G+c.B)/3;
        for(int y=(int)(height*.24f);y<(int)(height*.84f);y++)
        for(int x=(int)(width*.19f);x<(int)(width*.81f);x++)
        {
            var c=image.GetPixel(x,y);
            if(c.G<=c.R*1.05f||c.B<=c.R*1.05f||c.G<=80f/255)continue;
            float value=Bright(c);
            float[] neighbors=[Bright(image.GetPixel(x+1,y)),Bright(image.GetPixel(x-1,y)),
                Bright(image.GetPixel(x,y+1)),Bright(image.GetPixel(x,y-1))];
            if(neighbors.Count(v=>value-v>13f/255)>=3&&value-neighbors.Average()>18f/255)count++;
        }
        return count;
    }

}
