using Godot;
using BlastCircuit.App;
using BlastCircuit.InputDevices;
using BlastCircuit.UI.Hud;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Rendering;
namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task CircuitWorkshopTour()
    {
        var quality=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        try
        {
            var cases=_headless?new[]{(GraphicsPreset.Medium,StageTime.Midday,"headless-geometry")}:
                new[]{(GraphicsPreset.Low,StageTime.Midday,"low-midday"),(GraphicsPreset.Low,StageTime.Night,"low-night"),
                    (GraphicsPreset.Medium,StageTime.Midday,"medium-midday"),(GraphicsPreset.Medium,StageTime.Night,"medium-night"),
                    (GraphicsPreset.High,StageTime.Midday,"high-midday"),(GraphicsPreset.High,StageTime.Night,"high-night")};
            foreach(var(preset,time,label)in cases)
            {
                if(_root.ActiveSession!=null){_root.Back();await Frames(3);}
                _root.Navigate("Modes");await Frames(3);
                if(!_headless){await SelectGraphics(preset);await SelectLocalLighting(time);}
                _root.Navigate("Tutorial");await Frames(4);await ActivateNamed("Lesson_move");
                await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"workshop enters the actual movement lesson: "+label,150);
                var terrain=AuditDescendants(_root.GetChildren().OfType<ArenaView>().Single()).OfType<TempleStageView>().Single();
                var top=AuditDescendants(terrain).OfType<MeshInstance3D>().Single(n=>n.Name=="WorkshopMeasuredWorktop");
                CheckWorkshopWorktop(top);
                foreach(var fender in AuditDescendants(terrain).OfType<MeshInstance3D>().Where(n=>n.Name=="WorkshopMainFender"||n.Name=="WorkshopLandingFender"))
                    CheckWorkshopWorktop(fender,false);
                CheckWorkshopSupport(top);
                var raft=AuditDescendants(terrain).OfType<Node3D>().Single(n=>n.Name=="TargetRaft");
                Check(raft.GetParent()==terrain&&raft.IsVisibleInTree(),"target raft remains a visible core teaching object: "+label);
                Check(_root.FindChildren("*","",true,false).OfType<TutorialHud>().Any(h=>h.IsVisibleInTree()),
                    "real lesson instructions remain visible above the workshop: "+label);
                if(time==StageTime.Night)
                {
                    var lamps=AuditDescendants(terrain).OfType<MeshInstance3D>().Where(n=>n.Name=="WorkshopFlagLamp").ToArray();
                    Check(lamps.Length==4&&lamps.All(n=>n.MaterialOverride is StandardMaterial3D{EmissionEnabled:true,EmissionEnergyMultiplier:>1}),
                        "actual flag lamps retain warm emission at Night: "+label);
                }
                await Capture("circuit-workshop-lesson-"+label);
                if(!_headless&&preset==GraphicsPreset.High&&time==StageTime.Midday)
                    for(int frame=0;frame<6;frame++)
                    {await Frames(15);await Capture("circuit-bench-shared-breeze-"+frame,0);}
                for(int frame=0;frame<70&&!State.GetProperty("tutorial").GetProperty("complete").GetBoolean();frame++)
                {Input(0,new(1,0));await Frames(1);}
                Input(0,default);
                Check(State.GetProperty("tutorial").GetProperty("complete").GetBoolean(),"accepted movement still clears the lesson across measured inlays: "+label);
                CheckWorkshopSupport(top);
            }
            _root.StartTutorial("terrain");
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"workshop enters actual terrain lesson",150);
            await MoveTo(11.5f,12.5f,100);await MoveTo(11.5f,1.5f,200);
            Check(Player.GetProperty("y").GetSingle()>1.95f,"ordinary lesson input reaches both unchanged ramps and the high target");
            var finalTerrain=AuditDescendants(_root.GetChildren().OfType<ArenaView>().Single()).OfType<TempleStageView>().Single();
            CheckWorkshopSupport(AuditDescendants(finalTerrain).OfType<MeshInstance3D>().Single(n=>n.Name=="WorkshopMeasuredWorktop"));
            await Capture("circuit-workshop-real-terrace-lesson");
        }
        finally
        {
            Input(0,default);if(_root.ActiveSession!=null){_root.Back();await Frames(3);}
            _root.Navigate("Modes");await Frames(3);
            if(!_headless){await SelectGraphics(quality);await SelectLocalLighting(lighting);}
            _root.Navigate("Modes");await Frames(3);
        }
    }

    private void CheckWorkshopWorktop(MeshInstance3D top,bool requireUp=true)
    {
        var arrays=top.Mesh.SurfaceGetArrays(0);var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var normals=arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
        bool upward=indices.Length>0;
        for(int i=0;i<indices.Length;i+=3)
        {
            int a=indices[i],b=indices[i+1],c=indices[i+2];
            var normal=(vertices[c]-vertices[a]).Cross(vertices[b]-vertices[a]).Normalized();
            upward&=(!requireUp||normal.Y>0)&&normal.Dot(normals[a])>(requireUp?.99f:.5f);
        }
        Check(upward,requireUp?"actual indexed workshop worktop triangles and normals face upward":
            "actual indexed fender triangles agree with their outward normals: "+top.Name);
    }

    private void CheckWorkshopSupport(MeshInstance3D top)
    {
        float x=Player.GetProperty("x").GetSingle(),z=Player.GetProperty("z").GetSingle();
        var arrays=top.Mesh.SurfaceGetArrays(0);var vertices=arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var indices=arrays[(int)Mesh.ArrayType.Index].AsInt32Array();float? support=null;
        for(int i=0;i<indices.Length;i+=3)
        {
            var a=vertices[indices[i]];var b=vertices[indices[i+1]];var c=vertices[indices[i+2]];
            float d=(b.Z-c.Z)*(a.X-c.X)+(c.X-b.X)*(a.Z-c.Z);if(Math.Abs(d)<.00001f)continue;
            float u=((b.Z-c.Z)*(x-c.X)+(c.X-b.X)*(z-c.Z))/d;
            float v=((c.Z-a.Z)*(x-c.X)+(a.X-c.X)*(z-c.Z))/d;
            if(u>=-.001f&&v>=-.001f&&u+v<=1.001f){support=u*a.Y+v*b.Y+(1-u-v)*c.Y;break;}
        }
        Check(support is {} y&&Math.Abs(y-Player.GetProperty("y").GetSingle()*TempleStageView.HeightScale)<.025f,
            "real lesson actor feet meet the actual rendered workshop support plane");
    }

    private async Task TutorialTour()
    {
        _root.Navigate("Modes");await Frames(4);await Click("Tutorial");
        Check(_root.ScreenName=="Tutorial","mode button opens dedicated how-to section");
        await Capture("tutorial-browser");
        async Task Lesson(string id)
        {
            if(_root.ScreenName!="Tutorial")_root.Navigate("Tutorial");
            await Frames(4);await ActivateNamed("Lesson_"+id);
            await WaitState(s=>s.TryGetProperty("tutorial",out var t)&&t.ValueKind==System.Text.Json.JsonValueKind.Object&&t.GetProperty("id").GetString()==id&&s.GetProperty("phase").GetInt32()!=0,"lesson launches through menu: "+id,150);
            Check(_root.LatestStage?.GetProperty("id").GetString()=="circuit-garden","tutorial owns a separate authored arena");
        }
        bool Cleared()=>State.GetProperty("tutorial").GetProperty("complete").GetBoolean();
        async Task CheckLessonBlastFade(string outcome)
        {
            Check(Presentation.GetProperty("explosions").GetArrayLength()==1,
                $"the deciding blast appears in the {outcome} lesson");
            await Frames(30);
            Check(State.GetProperty("tutorial").GetProperty(outcome).GetBoolean()&&
                State.GetProperty("hazards").GetArrayLength()==1&&Presentation.GetProperty("explosions").GetArrayLength()==0,
                $"the deciding blast fades while the {outcome} lesson stays frozen");
        }
        await Lesson("move");
        await Capture("tutorial-garden-move");
        for(int frame=0;frame<70&&!Cleared();frame++){Input(0,new(1,0));await Frames(1);}
        Input(0,default);await Frames(3);
        Check(Cleared(),"movement clears from actual accepted travel");
        Check(_root.Preferences.CompletedTutorials.Contains("move"),"clear mark saved in device preferences");
        Check(PlayerPreferences.Load(_root.PreferencesPath).CompletedTutorials.Contains("move"),"clear mark survives preferences reload");
        await Capture("tutorial-lesson-clear");
        Check(VisibleText(_root).Contains("Esc: lessons"),"completed lesson copy describes its Back action");
        CtlButton(0,JoyButton.Start,true);await Frames(1);CtlButton(0,JoyButton.Start,false);await Frames(2);
        Check(NamedButton("TutorialNext").HasFocus()&&_root.ScreenName=="Match","Start on lesson clear focuses Next without opening pause");
        await ActivateNamed("TutorialNext");
        await WaitState(s=>s.GetProperty("tutorial").GetProperty("id").GetString()=="bomb"&&s.GetProperty("phase").GetInt32()==1,"next enters bomb lesson",150);
        Input(0,new(0,0,A:true));await Frames(2);Input(0,default);
        await WaitState(s=>s.GetProperty("tutorial").GetProperty("failed").GetBoolean(),"being caught fails the safety objective",100);
        CtlButton(0,JoyButton.Start,true);await Frames(1);CtlButton(0,JoyButton.Start,false);await Frames(2);
        Check(NamedButton("TutorialRetry").HasFocus()&&_root.ScreenName=="Match","Start on failed lesson focuses Retry");
        await CheckLessonBlastFade("failed");
        await Capture("tutorial-retry");
        await ActivateNamed("TutorialRetry");
        await WaitState(s=>!s.GetProperty("tutorial").GetProperty("failed").GetBoolean()&&s.GetProperty("phase").GetInt32()==1,"retry rebuilds a clean lesson",150);
        Input(0,new(0,0,A:true));await Frames(2);Input(0,new(-1,0));await Frames(25);Input(0,default);await Frames(90);
        Check(Cleared(),"plant and retreat clears after the real blast expires");
        await KeyPress(Key.Escape);Check(_root.ScreenName=="Tutorial"&&NamedButton("Lesson_bomb").HasFocus(),"Esc on lesson clear returns to the current lesson in the browser");
        if(!_headless)
        {
            var hub=ControllerHub.Current;
            try
            {
                foreach(var pad in QaPads)
                {
                    CtlReleaseAll();hub.OverrideDevicesForPlaytest([pad]);await Lesson("carry");
                    await ControllerFocusReady();_root.InjectInput(0,null);
                    var family=ControllerProfile.Family(pad.Name);
                    CtlButton(pad.RuntimeId,JoyButton.LeftShoulder,true);await ControllerFrames(3);
                    CtlButton(pad.RuntimeId,JoyButton.LeftShoulder,false);await ControllerFrames(3);
                    Check(Player.GetProperty("carrying").GetString()=="bomb",pad.Name+": releasing shoulder leaves the real tutorial bomb overhead");
                    Check(VisibleText(_root).Contains("Press "+ControllerProfile.ButtonName(family,JoyButton.LeftShoulder)),pad.Name+": instructions use active family labels");
                    await Capture("tutorial-carry-"+family);
                    CtlButton(pad.RuntimeId,ControllerProfile.BombButton(family),true);await ControllerFrames(2);
                    CtlButton(pad.RuntimeId,ControllerProfile.BombButton(family),false);await ControllerFrames(3);
                    Check(Cleared(),pad.Name+": real throw clears tutorial");
                    CtlButton(pad.RuntimeId,ControllerProfile.ConfirmButton(family),true);await ControllerFrames(2);
                    CtlButton(pad.RuntimeId,ControllerProfile.ConfirmButton(family),false);await ControllerFrames(3);
                    Check(State.GetProperty("tutorial").GetProperty("id").GetString()=="primary-hold",pad.Name+": controller confirms Next lesson");
                }
            }
            finally {CtlReleaseAll();hub.RestorePhysicalDevicesForPlaytest();}
        }
        await Lesson("red");await MoveTo(9.5f,12.5f,100);await MoveTo(11.0f,12.5f,100);
        Input(0,new(0,0,A:true));await Frames(2);Input(0,new(-1,0));await Frames(25);Input(0,default);
        await WaitState(s=>s.GetProperty("hazards").GetArrayLength()>0,"power bomb creates a real blast",150);
        await Capture("tutorial-power-blast");
        await WaitState(_=>Cleared(),"power lesson clears only after its blast destroys cover",60);
        await Lesson("heart");await MoveTo(9.5f,12.5f,100);
        Input(0,new(0,0,A:true));await Frames(2);Input(0,default);
        await WaitState(_=>Cleared(),"a heart absorbs the blast and completes the lesson",100);
        await CheckLessonBlastFade("complete");
        await Lesson("expiry");await MoveTo(9.5f,12.5f,100);
        Check(VisibleText(_root).Contains("Tiny 10s"),"tutorial shows the promised live Tiny countdown");
        await Frames(45);Check(!VisibleText(_root).Contains("Tiny 10s")&&VisibleText(_root).Contains("Tiny "),"tutorial status countdown decreases while effect is active");
        await Capture("tutorial-live-countdown");
        // Every lesson can be selected without prerequisites; initial setups are product-authored.
        foreach(string id in new[]{"pump","aim","items","effects","grapple","ghost","flood","duel"})
        {
            await Lesson(id);await Capture("tutorial-"+id);
            var hud=_root.GetChildren().OfType<CanvasLayer>().SelectMany(layer=>layer.GetChildren()).OfType<TutorialHud>().Single();
            Check(hud.Visible,"tutorial instructions remain visible: "+id);
            Check(!State.GetProperty("tutorial").GetProperty("complete").GetBoolean(),"opening a lesson never awards completion: "+id);
            foreach(string name in new[]{"TutorialHeader","TutorialInstructions"})
            {
                var panel=(Control)hud.FindChild(name,true,false);var rect=panel.GetGlobalRect();
                Check(rect.Position.Y>=0&&rect.End.Y<=GetViewport().GetVisibleRect().Size.Y+1,"tutorial panel fits viewport: "+id+" "+name);
            }
        }
        await Lesson("flood");await MoveTo(11.5f,12.5f,100);await MoveTo(11.5f,6.5f,130);await Frames(300);
        Check(State.GetProperty("hurryMode").GetString()=="water"&&State.GetProperty("waterRiseRate").GetSingle()>0,"flood lesson publishes its real water policy");
        Input(0,new(0,0,A:true,B:true));await Frames(2);Input(0,new(0,1,B:true,Aim:true));await Frames(60);Input(0,new(0,0,B:true,Aim:true));await Frames(3);
        Check(_root.ThrowPreviews.Any(p=>p.EndpointMarkerVisible&&Math.Abs(p.Y-State.GetProperty("waterLevel").GetSingle())<.1f),"tutorial aim terminates at the rising water plane");
        await Capture("tutorial-flood-aim");
        await Lesson("duel");
        await KeyPress(Key.Escape);Check(_root.ScreenName=="Pause","Escape pauses the local lesson");
        long snapshots=_root.SnapshotCount;await Frames(12);Check(_root.SnapshotCount==snapshots,"pause stops local tutorial authority");
        await KeyPress(Key.Escape);Check(_root.ScreenName=="Match","Escape resumes the same lesson");
        await KeyPress(Key.Escape);await ActivateNamed("PauseRetryLesson");
        await WaitState(s=>s.GetProperty("tutorial").GetProperty("id").GetString()=="duel"&&s.GetProperty("phase").GetInt32()==1,"pause retry restarts lesson through native button",150);
        await KeyPress(Key.Escape);await Capture("tutorial-pause");await ActivateNamed("LeaveGame");
        await Frames(4);Check(_root.ScreenName=="Tutorial","pause leave returns to lessons");
        Check(NamedButton("Lesson_move").Text.StartsWith("★"),"browser retains completion marks");
        await Capture("tutorial-progress");
        await ActivateNamed("TutorialFreePractice");await Frames(75);
        Check(_root.LatestStage?.GetProperty("id").GetString()=="circuit-garden"&&State.GetProperty("tutorial").ValueKind==System.Text.Json.JsonValueKind.Null,"free practice opens garden without lesson rules");
        Check(State.GetProperty("items").GetArrayLength()>0,"free practice exposes the equipment collection");
        CtlButton(0,JoyButton.Start,true);await Frames(1);CtlButton(0,JoyButton.Start,false);await Frames(2);
        Check(_root.ScreenName=="Pause","Start in free practice still opens pause after completed lessons");
        await KeyPress(Key.Escape);
        await Capture("tutorial-free-practice");
        _root.Back();_root.Navigate("Modes");await Frames(3);
        _root.StartLocal(new Bomber.Client.Sessions.SessionSettings());
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"ordinary battle works after tutorial exit",150);
        Check(State.GetProperty("tutorial").ValueKind==System.Text.Json.JsonValueKind.Null&&_root.LatestStage?.GetProperty("id").GetString()=="sunken-temple","normal battle has no tutorial rules or garden terrain");
        Check(!_root.FindChildren("*","",true,false).OfType<TutorialHud>().Any(h=>h.IsVisibleInTree()),"tutorial overlay is hidden after leaving training");
        _root.Back();await Frames(3);
    }
}
