using Godot;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Effects;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Rendering;
using BlastCircuit.UI.Menu;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.Rules;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task LostAtSeaMaterialWitness()
    {
        var original=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        try
        {
            if(!_headless){await SelectGraphics(GraphicsPreset.High);await SelectLocalLighting(StageTime.Midday);}
            _root.StartLocal(new SessionSettings(Stage:BlastStages.LostAtSea,Bots:0,SuddenDeath:false)
                {Advanced=new AdvancedRules{BlockPercent=0}},8);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"material witness enters an ordinary eight-human clear-deck battle",150);
            await GrappleWalk(3,18,15);
            foreach(int seat in new[]{3,6})
            {
                Input(seat,new PlayerInput(-1,0));
                await WaitState(_=>GrapplePlayer(seat).GetProperty("x").GetSingle()<=16.5f,"ordinary input moves suit onto glass: "+seat,80);
                Input(seat,default);await Frames(45);
                var player=GrapplePlayer(seat);
                Check(player.GetProperty("x").GetSingle() is >=3 and <18&&player.GetProperty("z").GetSingle() is >=3 and <18,
                    "blue/purple suit really stands on the physical glass floor: "+seat);
            }
            await Capture("glass-material-blue-purple-high-midday");
            if(!_headless)await SelectLocalLighting(StageTime.Night);
            await Capture("glass-material-blue-purple-high-night");
            if(!_headless){await SelectGraphics(GraphicsPreset.Medium);await SelectLocalLighting(StageTime.Afternoon);}
            await Capture("glass-material-blue-purple-medium-afternoon");
            if(!_headless){await SelectGraphics(GraphicsPreset.Low);await SelectLocalLighting(StageTime.Midday);}
            await Capture("glass-material-blue-purple-low-midday");
            if(!_headless)
            {
                await SelectLocalLighting(StageTime.Night);
                var terrain=AuditDescendants(_root.GetChildren().OfType<ArenaView>().Single()).OfType<TempleStageView>().Single();
                var lenses=AuditDescendants(terrain).OfType<MeshInstance3D>().Where(n=>n.Name=="BeaconLampLens"||n.Name=="BeaconCapLens").ToArray();
                Check(lenses.Length==8&&lenses.All(n=>n.MaterialOverride is StandardMaterial3D
                    {ShadingMode:BaseMaterial3D.ShadingModeEnum.Unshaded,EmissionEnabled:true,EmissionEnergyMultiplier:>1}),
                    "four real beacon side and cap lenses retain warm emission without Low bloom");
                Check(!AuditDescendants(terrain).OfType<OmniLight3D>().Any(n=>n.LightEnergy>0),
                    "Low signal lenses do not require local point lights");
                await Capture("glass-material-blue-purple-low-night");
            }
        }
        finally
        {
            foreach(int seat in new[]{0,3,6})Input(seat,default);
            if(_root.ActiveSession!=null){_root.Back();await Frames(3);}
            if(!_headless){await SelectGraphics(original);await SelectLocalLighting(lighting);}
        }
    }

    private async Task LostAtSeaSlideWitness()
    {
        Event("glass-slide-witness-policy",new{ordinaryInputs=true,stateMutation=false,
            scope="real player glass travel and rim traction; real kicked shot resting at the far rim/boundary"});
        _root.StartLocal(new SessionSettings(Stage:BlastStages.LostAtSea,Bots:0,SuddenDeath:false),1,practice:true);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"slide witness enters normal clear-deck Practice",150);
        await GrappleWalk(0,2,8);Input(0,new PlayerInput(1,0));
        await WaitState(_=>Player.GetProperty("x").GetSingle()>=10,"actual player crosses the glass",150);
        await Capture("glass-slide-player-crossing",0);
        await WaitState(_=>Player.GetProperty("x").GetSingle()>=18.1f,"actual player reaches the grippy rim",150);
        Input(0,default);await Frames(3);float stopped=Player.GetProperty("x").GetSingle();await Frames(12);
        Check(Math.Abs(Player.GetProperty("x").GetSingle()-stopped)<.01f,"player release on the rim stops without glass coast");
        await Capture("glass-slide-player-stopped-on-rim",0);
        Input(0,new PlayerInput(-1,0));
        await WaitState(_=>Player.GetProperty("x").GetSingle()<=10.5f,"ordinary return reaches the middle of the glass",150);
        Input(0,default);await Frames(45);
        Input(0,new PlayerInput(0,0,A:true));await Frames(2);Input(0,default);await Frames(2);
        Input(0,new PlayerInput(-1,0,A:true));await Frames(2);Input(0,default);
        await WaitState(s=>s.GetProperty("bombs").EnumerateArray().Any(b=>b.GetProperty("state").GetInt32()==1),"ordinary kick sends a real bomb over the glass",30);
        await Capture("glass-slide-real-kicked-shot",0);
        await WaitState(s=>s.GetProperty("bombs").EnumerateArray().Any(b=>b.GetProperty("state").GetInt32()==0&&b.GetProperty("x").GetSingle()<3),
            "real kicked shot comes to rest at the far rim/boundary",90);
        await Capture("glass-slide-shot-resting-at-far-rim",0);
        await Frames(24);Input(0,default);_root.Back();await Frames(3);
    }

    private async Task LostAtSeaDepthWitness()
    {
        Check(!_headless, "under-glass visibility requires an actual renderer");
        Event("glass-depth-witness-policy", new { controls = "paired images with presentation frozen and subject visible/hidden" });
        var original = _root.Preferences.Graphics;
        var lighting = _root.Preferences.StageLighting;
        try
        {
            foreach (var (preset, time) in new[]
            {
                (GraphicsPreset.High, StageTime.Midday), (GraphicsPreset.Medium, StageTime.Midday),
                (GraphicsPreset.Low, StageTime.Midday), (GraphicsPreset.High, StageTime.Night),
                (GraphicsPreset.Low, StageTime.Night),
            })
            {
                string label = $"{GraphicsQuality.ToWire(preset)}-{StageLighting.ToWire(time)}";
                await SelectGraphics(preset);
                await SelectLocalLighting(time);
                _root.StartLocal(new SessionSettings(Stage: BlastStages.LostAtSea, Bots: 0, SuddenDeath: false), 1, practice: true);
                await WaitState(s => s.GetProperty("phase").GetInt32() == 1, "depth witness enters clear-deck Practice on " + label, 150);
                var terrain = AuditDescendants(LightingArena).OfType<TempleStageView>().Single();
                var ray = terrain.GetNode<Node3D>("ObservatoryStingray");
                for (int sample = 0; sample < 345 && !RayCrossingNearPanes(ray); sample++) await Frames(4);
                Check(ray.IsVisibleInTree() && RayCrossingNearPanes(ray), "the live stingray crosses the near panes on " + label);
                terrain.SetProcess(false);
                try
                {
                    await CheckGlassSubjectPixels(ray, label);
                    if (preset == GraphicsPreset.High && time == StageTime.Midday)
                        await CheckGlassSubjectPixels(terrain.Scenery!.GetNode<Node3D>("SunkenWreck"), label);
                }
                finally { terrain.SetProcess(true); }

                if (preset == GraphicsPreset.High && time == StageTime.Midday)
                    await CheckStingrayRoute(terrain, ray);
                if (preset == GraphicsPreset.Low && time == StageTime.Midday)
                {
                    for (int sample = 0; sample < 200 && OpenWaterSide(terrain, ray.Position) != "east"; sample++) await Frames(4);
                    Check(OpenWaterSide(terrain, ray.Position) == "east", "the Low stingray reaches shallow open water");
                    await CheckStingrayInOpenWater(terrain, ray, "low-midday-east");
                }
                _root.Back();
                await Frames(3);
            }
        }
        finally
        {
            if (_root.ActiveSession != null) { _root.Back(); await Frames(3); }
            await SelectGraphics(original);
            await SelectLocalLighting(lighting);
        }
    }

    private static bool RayCrossingNearPanes(Node3D ray) =>
        ray.Position is { X: >= 11.5f and <= 12.7f, Y: > -1.1f, Z: >= 12.5f and <= 13.3f }
        && ray.Basis.Z.X < -.6f;

    private async Task CheckGlassSubjectPixels(Node3D subject, string label)
    {
        var bounds = AuditSubtreeBounds(subject, subject.GetParent<Node3D>().GlobalTransform);
        var camera = _root.GetViewport().GetCamera3D()!;
        var min = new Vector2(float.MaxValue, float.MaxValue);
        var max = new Vector2(float.MinValue, float.MinValue);
        for (int i = 0; i < 8; i++)
        {
            var projected = camera.UnprojectPosition(bounds.GetEndpoint(i));
            min = min.Min(projected);
            max = max.Max(projected);
        }

        string name = subject.Name.ToString();
        await Capture($"glass-depth-{name}-{label}-visible");
        string visible = _screenshots[^1];
        try
        {
            subject.Visible = false;
            await Capture($"glass-depth-{name}-{label}-hidden-control");
        }
        finally { subject.Visible = true; }
        using var before = Image.LoadFromFile(visible);
        using var after = Image.LoadFromFile(_screenshots[^1]);
        var logical = _root.GetViewport().GetVisibleRect().Size;
        var scale = new Vector2(before.GetWidth() / logical.X, before.GetHeight() / logical.Y);
        var roi = new Rect2(min * scale, (max - min) * scale).Grow(15);
        int x0 = Math.Clamp((int)roi.Position.X, 0, before.GetWidth()), x1 = Math.Clamp((int)roi.End.X, 0, before.GetWidth());
        int y0 = Math.Clamp((int)roi.Position.Y, 0, before.GetHeight()), y1 = Math.Clamp((int)roi.End.Y, 0, before.GetHeight());
        int changed = 0;
        float maximum = 0;
        for (int y = y0; y < y1; y++)
        for (int x = x0; x < x1; x++)
        {
            var a = before.GetPixel(x, y);
            var b = after.GetPixel(x, y);
            float delta = Math.Max(Math.Abs(a.R - b.R), Math.Max(Math.Abs(a.G - b.G), Math.Abs(a.B - b.B))) * 255;
            maximum = Math.Max(maximum, delta);
            if (delta >= 6) changed++;
        }
        Event("glass-depth-pixel-witness", new { name, label, changed, maximum });
        Check(changed >= 200 && maximum >= 10, $"{name} visibly affects rendered pixels at the normal camera on {label}");
    }

    private async Task CheckStingrayRoute(TempleStageView terrain, Node3D ray)
    {
        await KeyPress(Key.Escape);
        await Frames(3);
        var paused = ray.Transform;
        await Frames(15);
        Check(ray.Transform.IsEqualApprox(paused), "the stingray freezes when the player pauses");
        await ActivateNamed("ResumeGame");

        var origin = ray.Position;
        bool crossed = false, underEastPontoon = false, underSouthPontoon = false, returned = false;
        var visited = new HashSet<string>();
        for (int sample = 0; sample < 250 && !returned; sample++)
        {
            await Frames(6);
            var point = ray.Position;
            if (!crossed && point.X > terrain.Width * .62f && point.Z < terrain.Depth - 3 && point.Y > -1.3f)
            {
                crossed = true;
                await Capture("stingray-across-the-glass", 0);
            }
            if (!underEastPontoon && crossed && point.X > terrain.Width - 2 && point.X < terrain.Width && point.Y < -2)
            {
                underEastPontoon = true;
                await Capture("stingray-under-east-pontoon", 0);
            }
            if (underEastPontoon && OpenWaterSide(terrain, point) is {} side && visited.Add(side))
                await CheckStingrayInOpenWater(terrain, ray, "high-midday-" + side);
            if (!underSouthPontoon && visited.Count == 4 && point.Z > terrain.Depth - 2 && point.Z < terrain.Depth && point.Y < -2)
            {
                underSouthPontoon = true;
                await Capture("stingray-under-south-pontoon", 0);
            }
            returned = underSouthPontoon && point.DistanceTo(origin) < .65f;
        }
        Check(crossed && underEastPontoon && visited.Count == 4 && underSouthPontoon && returned,
            "the stingray crosses the glass, dives under the east pontoon, visits all four sides and returns under the south pontoon");
        await Capture("stingray-back-under-the-glass", 0);
    }

    private static string? OpenWaterSide(TempleStageView terrain, Vector3 point) => point switch
    {
        { Y: > -1.75f, Z: > 3f and < 10f } when point.X > terrain.Width + 4f => "east",
        { Y: > -1.65f, X: > 8f and < 16f, Z: < -3.7f } => "north",
        { Y: > -1.75f, X: < -4f, Z: > 10f and < 15f } => "west",
        { Y: > -1.85f, X: > 11f and < 13.5f } when point.Z > terrain.Depth + .9f => "south",
        _ => null,
    };

    private async Task CheckStingrayInOpenWater(TempleStageView terrain, Node3D ray, string label)
    {
        var camera = _root.GetViewport().GetCamera3D()!;
        Vector2 center = camera.UnprojectPosition(ray.GlobalPosition) / _root.GetViewport().GetVisibleRect().Size;
        Check(center.X is > .015f and < .985f && center.Y is > .10f and < 1.02f,
            "the ordinary camera frames the ray's open-water pass on " + label);
        terrain.SetProcess(false);
        try { await CheckGlassSubjectPixels(ray, "open-water-" + label); }
        finally { terrain.SetProcess(true); }
    }

    private async Task LostAtSeaShapeStudy()
    {
        Event("glass-buoy-shape-policy",new{ordinaryInputs=true,stateMutation=false,artApproval=false,
            brief="Fable Glass Buoy: massing and three values before decorative finishing"});
        var original=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        try
        {
            foreach(var (preset,time,label) in new[]{(GraphicsPreset.High,StageTime.Midday,"high-midday"),
                (GraphicsPreset.High,StageTime.Night,"high-night"),(GraphicsPreset.Low,StageTime.Midday,"low-midday"),
                (GraphicsPreset.Low,StageTime.Night,"low-night")})
            {
                if(_root.ActiveSession!=null){_root.Back();await Frames(3);}
                if(!_headless){await SelectGraphics(preset);await SelectLocalLighting(time);}
                _root.StartLocal(new SessionSettings(Stage:BlastStages.LostAtSea,Bots:7,SuddenDeath:false),1);
                await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"Glass Buoy shape study enters "+label,150);
                var arena=_root.GetChildren().OfType<ArenaView>().Single();
                var terrain=AuditDescendants(arena).OfType<TempleStageView>().Single();
                Check(AuditDescendants(terrain).OfType<Node3D>().Count(n=>n.Name.ToString().StartsWith("GlassBuoyCornerFloat"))==4,
                    "shape study consumes the rebuilt pontoon and four fat corner floats");
                var ocean=terrain.GetChildren().OfType<MeshInstance3D>().Single(n=>n.Name=="ObservationSea");
                Check(((ShaderMaterial)ocean.MaterialOverride).Shader==ArtMaterials.WaterShaderFor(GraphicsQuality.Current),
                    "real shared premium ocean remains part of arena terrain on "+label);
                CheckClockwiseMeshes(AuditDescendants(terrain).OfType<MeshInstance3D>()
                    .Where(n=>n.Name=="SlipperyVioletGlass"||n.Name.ToString().StartsWith("GlassBuoy")||n.Name=="ObservationSea")
                    .Select(n=>(n.Mesh,n.Name.ToString(),n.Name=="SlipperyVioletGlass"||n.Name=="GlassBuoyRimDeck"||n.Name=="ObservationSea")));
                var intrusions=SceneryIntrusions(terrain);
                Check(intrusions.Count==0,"wreck and surrounding props stay outside the player's standing volume");
                CheckFraming(BlastStages.LostAtSea,GetWindow().Size);
                await WaitState(s=>s.GetProperty("hazards").EnumerateArray().Any(h=>h.GetProperty("x").GetSingle() is >=3 and <18&&h.GetProperty("z").GetSingle() is >=3 and <18),
                    "ordinary eight-player combat produces a real blast on the glass",600);
                Check(State.GetProperty("players").GetArrayLength()==8,"shape study retains the actual eight-player battle roster");
                await Capture("glass-buoy-shape-"+label+"-combat");
                if(!_headless&&time==StageTime.Midday&&preset==GraphicsPreset.High)
                {
                    var camera=_root.GetViewport().GetCamera3D()!;var pose=camera.Transform;
                    var (h,v)=(camera.HOffset,camera.VOffset);
                    try
                    {
                        camera.HOffset=0;camera.VOffset=0;
                        camera.Position=new(terrain.Width+7,16,terrain.Depth+14);
                        camera.LookAt(new Vector3(terrain.Width/2f,-.45f,terrain.Depth/2f));
                        await Capture("glass-buoy-shape-oblique-inspection");
                    }
                    finally{camera.Transform=pose;camera.HOffset=h;camera.VOffset=v;}
                }
            }
        }
        finally
        {
            Input(0,default);Input(1,default);
            if(_root.ActiveSession!=null){_root.Back();await Frames(3);}
            if(!_headless){await SelectGraphics(original);await SelectLocalLighting(lighting);}
        }
    }

    private async Task LostAtSeaTour()
    {
        Event("lost-at-sea-policy",new{ordinaryInputs=true,stateMutation=false,reference="official guide p107",surface="slippery violet glass with nonslip silver rim"});
        var original=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        try
        {
            _root.Navigate("Setup");await Frames(5);
            var menu=_root.FindChildren("*","",true,false).OfType<ArcadeMenu>().Single();
            menu.Configure(new SessionSettings(Stage:BlastStages.LostAtSea),1);await Frames(8);
            Check(menu.Settings.Stage==BlastStages.LostAtSea,"native setup selects Lost at Sea");await Capture("lost-at-sea-menu-miniature");
            _root.StartLocal(new SessionSettings(Stage:BlastStages.LostAtSea,Bots:0,SuddenDeath:false),4);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"four-player observation deck starts",150);
            Check(State.GetProperty("players").GetArrayLength()==4,"original four-corner opening is supported");
            await Capture("lost-at-sea-four-player-opening");_root.Back();await Frames(3);
            _root.StartLocal(new SessionSettings(Stage:BlastStages.LostAtSea,Bots:0,SuddenDeath:false),8);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"eight-player observation deck starts",150);
            Check(State.GetProperty("players").GetArrayLength()==8,"observation deck supports eight ordinary rim starts");
            var arena=_root.GetChildren().OfType<ArenaView>().Single();
            var terrain=AuditDescendants(arena).OfType<TempleStageView>().Single();
            Check(AuditDescendants(terrain).OfType<Node3D>().Count(n=>n.Name.ToString().StartsWith("CoralOrangeTower"))==4,"actual deck renders four tall orange towers");
            Check(AuditDescendants(arena).OfType<Node3D>().Count(n=>n.Name.ToString().StartsWith("ObservationCargo"))==32,"actual accepted cargo renders as thirty-two X-braced crates");
            Check(AuditDescendants(terrain).OfType<MeshInstance3D>().Count(n=>n.Name.ToString().StartsWith("SalvageGripTread"))==4,
                "each beacon has a grippy runway connected to the rim");
            Check(AuditDescendants(terrain).OfType<MeshInstance3D>().Any(n=>n.Name=="SlipperyVioletGlass"),"actual play surface uses original violet observation glass");
            CheckClockwiseMeshes(AuditDescendants(terrain).OfType<MeshInstance3D>()
                .Where(n=>n.Name=="SlipperyVioletGlass"||n.Name.ToString().StartsWith("GlassBuoy")||n.Name=="ObservationSea")
                .Select(n=>(n.Mesh,n.Name.ToString(),n.Name=="SlipperyVioletGlass"||n.Name=="GlassBuoyRimDeck"||n.Name=="ObservationSea")));
            CheckClockwiseMeshes(AuditDescendants(terrain).OfType<MeshInstance3D>()
                .Where(n=>n.Name.ToString().StartsWith("SalvageGripTread")||n.Name=="SalvageBeaconSector")
                .Select(n=>(n.Mesh,n.Name.ToString(),true)));
            CheckFraming(BlastStages.LostAtSea,GetWindow().Size);
            var battleCamera = _root.GetViewport().GetCamera3D()!;
            float deckLeft = battleCamera.UnprojectPosition(terrain.ToGlobal(new Vector3(0, 0, terrain.Depth))).X;
            float deckRight = battleCamera.UnprojectPosition(terrain.ToGlobal(new Vector3(terrain.Width, 0, terrain.Depth))).X;
            float screenFraction = (deckRight - deckLeft) / _root.GetViewport().GetVisibleRect().Size.X;
            Event("lost-at-sea-deck-width", new { screenFraction });
            Check(screenFraction >= .64f, "the near deck spans at least 64% of the ordinary battle window");
            await Capture("lost-at-sea-eight-player-opening");
            foreach(var preset in new[]{GraphicsPreset.Low,GraphicsPreset.Medium,GraphicsPreset.High})
            {
                if(!_headless)await SelectGraphics(preset);
                await Capture("lost-at-sea-"+GraphicsQuality.ToWire(preset));
            }
            var ray = terrain.GetNode<Node3D>("ObservatoryStingray");
            Check(!AuditDescendants(ray).OfType<CollisionObject3D>().Any(), "the stingray has no gameplay collision");
            var before = ray.Position;
            await Frames(30);
            Check(ray.Position.DistanceTo(before) > 1f, "the stingray swims beneath the observation deck");
            Check(SceneryIntrusions(terrain, ray).Count == 0, "the stingray stays below the standing volume");
            await Capture("lost-at-sea-marine-life-motion");
            if(!_headless)foreach(var time in new[]{StageTime.Morning,StageTime.Afternoon,StageTime.Night})
            {await SelectLocalLighting(time);await Capture("lost-at-sea-lighting-"+StageLighting.ToWire(time));}
            _root.Back();await Frames(3);

            _root.StartLocal(new SessionSettings(Stage:BlastStages.LostAtSea,Bots:0,SuddenDeath:false),1,practice:true);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"slippery glass exploration starts",150);
            await GrappleWalk(0,2,8);
            Input(0,new PlayerInput(0,1));await Frames(8);Input(0,default);await Frames(3);
            float rimZ=Player.GetProperty("z").GetSingle();await Frames(12);
            Check(Math.Abs(Player.GetProperty("z").GetSingle()-rimZ)<.01f,"ordinary release stops immediately on the silver rim");
            await GrappleWalk(0,2,8);Input(0,new PlayerInput(1,0));
            await WaitState(_=>Player.GetProperty("x").GetSingle()>=8,"ordinary movement enters the violet glass",100);
            float releaseX=Player.GetProperty("x").GetSingle();Input(0,default);await Frames(10);
            Check(Player.GetProperty("x").GetSingle()>releaseX+.5f,"actual authority coasts after stick release on glass");
            await Capture("lost-at-sea-real-glass-coast");await Frames(45);
            float stopped=Player.GetProperty("x").GetSingle();await Frames(8);
            Check(Math.Abs(Player.GetProperty("x").GetSingle()-stopped)<.02f,"neutral glass friction eventually settles actual movement");

            Input(0,new PlayerInput(0,0,A:true));await Frames(2);Input(0,default);await Frames(2);
            Check(State.GetProperty("bombs").GetArrayLength()==1,"ordinary bomb placement is stable on glass");
            Input(0,new PlayerInput(1,0,A:true));await Frames(2);Input(0,default);
            await WaitState(s=>s.GetProperty("bombs").EnumerateArray().Any(b=>b.GetProperty("state").GetInt32()==1),"ordinary primary kick launches the glass bomb",30);
            var moving=State.GetProperty("bombs")[0];float bombX=moving.GetProperty("x").GetSingle(),fuse=moving.GetProperty("fuse").GetSingle();
            await Frames(8);
            Check(State.GetProperty("bombs")[0].GetProperty("x").GetSingle()>bombX+1&&State.GetProperty("bombs")[0].GetProperty("fuse").GetSingle()<fuse,"kicked glass bomb keeps momentum and its real fuse");
            await Capture("lost-at-sea-kicked-bomb-glass-slide");
            await WaitState(s=>s.GetProperty("bombs").EnumerateArray().Any(b=>b.GetProperty("state").GetInt32()==0&&b.GetProperty("x").GetSingle()>=18),
                "the actual kicked glass shot comes to rest in the outer rim/boundary region",75);
            await Capture("lost-at-sea-kicked-bomb-resting-at-rim",0);
            _root.Back();await Frames(3);

            _root.StartLocal(new SessionSettings(Stage:BlastStages.LostAtSea,Bots:7,SuddenDeath:false),1);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"eight-player slippery CPU battle starts",150);
            bool bombs=false,blasts=false;
            for(int tick=0;tick<300&&_root.ScreenName=="Match";tick++)
            {bombs|=State.GetProperty("bombs").GetArrayLength()>0;blasts|=State.GetProperty("hazards").GetArrayLength()>0;await Frames(1);}
            Check(bombs&&blasts,"real eight-player CPUs navigate glass and generate bombs and explosions");await Capture("lost-at-sea-eight-player-combat");
            _root.Back();await Frames(3);
            if(!_headless)await SelectGraphics(GraphicsPreset.Low);
            _root.StartLocal(new SessionSettings(Stage:BlastStages.LostAtSea,Bots:0,RoundSeconds:60,Ghosts:false),3,seed:64);
            await WaitState(s=>s.GetProperty("seaSurge").ValueKind==System.Text.Json.JsonValueKind.Object,
                "Lost at Sea Hurry publishes its active beacon",180);
            var warning=State.GetProperty("seaSurge");
            Check(State.GetProperty("hurryMode").GetString()=="sea-surge"&&warning.GetProperty("beacon").GetInt32()==0&&
                State.GetProperty("meteors").GetArrayLength()==0&&State.GetProperty("closedLeft").GetInt32()==0,
                "Hurry selects the northwest beacon and its own surge");
            var sector=(MeshInstance3D)LightingArena.FindChild("SalvageBeaconSector",true,false)!;
            await WaitState(_=>sector.Visible,"the northwest hazard footprint is visible before impact on Low",15);
            var sectorPaint=(ShaderMaterial)sector.MaterialOverride;
            Check(sectorPaint.GetShaderParameter("blast").AsBool()&&!sectorPaint.GetShaderParameter("impact").AsBool(),
                "the marked sector charges red before the accepted blast");
            var active=(MeshInstance3D)LightingArena.FindChild("CoralOrangeTower6_6",true,false)!.FindChild("BeaconLampLens",true,false)!;
            var idle=(MeshInstance3D)LightingArena.FindChild("CoralOrangeTower14_6",true,false)!.FindChild("BeaconLampLens",true,false)!;
            Check(((StandardMaterial3D)active.MaterialOverride).EmissionEnergyMultiplier>
                ((StandardMaterial3D)idle.MaterialOverride).EmissionEnergyMultiplier+1,"only the active beacon brightens");
            await Capture("lost-at-sea-beacon-warning-low",0);
            if(!_headless)await SelectGraphics(GraphicsPreset.High);
            var deckLight=(OmniLight3D)LightingArena.FindChild("BeaconWarmLight",true,false)!;
            Check(!deckLight.Visible,"decorative deck light yields to the active beacon");
            float LensEnergy(string lantern)=>((StandardMaterial3D)((MeshInstance3D)LightingArena.FindChild(lantern,true,false)!
                .FindChild("SurgeCountInLens",true,false)!).MaterialOverride).EmissionEnergyMultiplier;
            Check(LensEnergy("SurgeCountInLantern0_0")>LensEnergy("SurgeCountInLantern1_0")+1,
                "the northwest rim lanterns count in the warning while other sectors stay dark");
            var grip=(MeshInstance3D)LightingArena.FindChild("SalvageGripTread0",true,false)!;
            Check(((ShaderMaterial)grip.MaterialOverride).GetShaderParameter("brace").AsSingle()==0,
                "the charging blast offers no tread brace");
            var swellCrest=(Node3D)LightingArena.FindChild("OceanSwellCrest0",true,false)!;
            await WaitState(s=>s.GetProperty("seaSurge").GetProperty("age").GetSingle()>=2.2f,"the warning reaches its last lantern",90);
            Check(!swellCrest.Visible&&LensEnergy("SurgeCountInLantern0_2")>1&&
                !AuditDescendants(LightingArena).OfType<ExplosionView>().Any(),
                "three lanterns finish the countdown without a wave or premature blast");
            await Capture("lost-at-sea-beacon-warning-high",0);
            await WaitState(s=>s.GetProperty("seaSurge").GetProperty("age").GetSingle()>=LostAtSeaRules.WarningSeconds,
                "the marked sector reaches its accepted blast",160);
            Check(!Player.GetProperty("alive").GetBoolean()&&State.GetProperty("players")[1].GetProperty("alive").GetBoolean(),
                "the explosion eliminates the player in its footprint and spares the opposite side");
            await WaitState(_=>sectorPaint.GetShaderParameter("impact").AsBool(),"the sector flashes on the accepted impact",10);
            Check(AuditDescendants(LightingArena).OfType<ExplosionView>().Count()==4&&
                AuditDescendants(LightingArena).OfType<BurnoutEffect>().Count()==1&&!swellCrest.Visible,
                "the sector renders fireballs and a burn-out instead of a water exit");
            await Capture("lost-at-sea-beacon-impact",3);
            await WaitState(s=>s.GetProperty("seaSurge").ValueKind==System.Text.Json.JsonValueKind.Null&&deckLight.Visible,
                "decorative deck light returns after the blast fades",40);
            if(!_headless)
            {
                // Four idle corner seats: the fifth surge of an ordinary round is the first swell set.
                _root.Back();await Frames(3);
                _root.StartLocal(new SessionSettings(Stage:BlastStages.LostAtSea,Bots:0,RoundSeconds:300,SuddenDeath:false),4,seed:64);
                await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"four-seat ordinary round starts",150);
                await WaitState(s=>s.GetProperty("seaSurge").ValueKind==System.Text.Json.JsonValueKind.Object&&
                    s.GetProperty("seaSurge").GetProperty("twin").GetBoolean(),"the fifth surge arrives as a swell set",3000);
                await WaitState(s=>s.GetProperty("seaSurge").GetProperty("age").GetSingle()>=2.2f,"the swell set reaches its last lantern",90);
                var sectors=new[]{"SalvageBeaconSector","SalvageSwellSetSector","OceanSwellCrest0","OceanSwellCrest1"}
                    .Select(name=>(Node3D)LightingArena.FindChild(name,true,false)!).ToArray();
                Check(sectors.All(node=>node.Visible)&&sectors.Take(2).Cast<MeshInstance3D>().All(node=>
                    !((ShaderMaterial)node.MaterialOverride).GetShaderParameter("blast").AsBool()),
                    "an ordinary swell set marks two sectors and rolls two ocean swells");
                int bracing=Enumerable.Range(0,LostAtSeaRules.BeaconCount).Count(index=>
                    ((ShaderMaterial)((MeshInstance3D)LightingArena.FindChild("SalvageGripTread"+index,true,false)!).MaterialOverride)
                    .GetShaderParameter("brace").AsSingle()>0);
                Check(bracing==2,"both flooding sectors' rubber treads signal an ordinary brace point");
                await Capture("lost-at-sea-swell-set-warning",0);
                await WaitState(s=>s.GetProperty("seaSurge").GetProperty("age").GetSingle()>=LostAtSeaRules.WarningSeconds+.15f,
                    "the swell set breaks over both sectors",40);
                await Capture("lost-at-sea-swell-set-impact",0);
            }
        }
        finally
        {
            Input(0,default);Input(1,default);
            if(_root.ActiveSession!=null){_root.Back();await Frames(3);}
            if(!_headless){await SelectGraphics(original);await SelectLocalLighting(lighting);}
        }
    }

    private async Task LostAtSeaNetworkTour()
    {
        foreach(var mode in new[]{NetworkMode.CreatePrivate,NetworkMode.CreatePeer})
        {
            var settings=new SessionSettings(Stage:BlastStages.LostAtSea,Bots:0,RoundSeconds:80)
                {Hosting=mode==NetworkMode.CreatePeer?"peer":"server",Advanced=new AdvancedRules{BlockPercent=0}};
            await _root.StartOnlineAsync(new Uri(_server),"Sea host",settings,mode);
            var host=(NetworkSession)_root.ActiveSession!;
            await using var observer=await NetworkSession.ConnectAsync(new Uri(_server),"Sea observer",settings,NetworkMode.JoinCode,host.JoinCode);
            Action pump=()=>observer.Advance(1d/30);GetTree().ProcessFrame+=pump;
            try
            {
                var clock=System.Diagnostics.Stopwatch.StartNew();
                while(host.Party?.CanStart!=true&&clock.Elapsed.TotalSeconds<20){await Frames(1);await Task.Delay(16);}
                Check(host.Party?.CanStart==true,mode+" observation room admits two compatible humans");host.RequestStart();
                await WaitState(s=>s.GetProperty("phase").GetInt32()==1,mode+" starts the real glass authority",900);
                Check(_root.LatestStage!.Value.GetProperty("id").GetString()==BlastStages.LostAtSea,mode+" renders the actual observation-deck stage");
                await MoveTo(2.5f,8.5f,240);Input(0,new PlayerInput(1,0));
                clock.Restart();
                while(Player.GetProperty("x").GetSingle()<8&&clock.Elapsed.TotalSeconds<8){await Frames(1);await Task.Delay(16);}
                Check(Player.GetProperty("x").GetSingle()>=8,mode+" ordinary input crosses the rim onto glass");
                Input(0,default);float released=Player.GetProperty("x").GetSingle();clock.Restart();
                while(Player.GetProperty("x").GetSingle()<released+.35f&&clock.Elapsed.TotalSeconds<3){await Frames(1);await Task.Delay(16);}
                Check(Player.GetProperty("x").GetSingle()>released+.3f,mode+" authoritative glass inertia survives actual network input release");
                bool stageSeen=false,coastSeen=false,surgeSeen=false,blastWarningSeen=false,blastSeen=false;clock.Restart();
                while(clock.Elapsed.TotalSeconds<32&&!(stageSeen&&coastSeen&&surgeSeen&&blastWarningSeen&&blastSeen))
                {
                    await Frames(1);await Task.Delay(16);
                    foreach(var frame in observer.DrainMessages())
                    {
                        var kind=frame.GetProperty("t").GetString();var data=frame.GetProperty("d");
                        if(kind=="stage")stageSeen|=data.GetProperty("id").GetString()==BlastStages.LostAtSea;
                        if(kind=="state")
                        {
                            coastSeen|=data.GetProperty("players").EnumerateArray().Any(p=>p.GetProperty("id").GetString()==host.PlayerId&&p.GetProperty("x").GetSingle()>released+.3f);
                            var surge=data.GetProperty("seaSurge");
                            if(surge.ValueKind==System.Text.Json.JsonValueKind.Object)
                            {
                                surgeSeen|=surge.GetProperty("brace").GetBoolean();
                                blastWarningSeen|=!surge.GetProperty("brace").GetBoolean()&&
                                    surge.GetProperty("age").GetSingle()<LostAtSeaRules.WarningSeconds;
                            }
                            blastSeen|=data.GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="sea-surge-blast");
                        }
                    }
                }
                Check(stageSeen&&coastSeen,mode+" second client observes the real stage and inertial ground movement");
                Check(surgeSeen,mode+" second client receives the ordinary beacon warning");
                Check(blastWarningSeen&&blastSeen,mode+" second client receives the Hurry blast warning and accepted impact");
                await Capture("lost-at-sea-network-"+mode.ToString().ToLowerInvariant());
            }
            finally{Input(0,default);GetTree().ProcessFrame-=pump;if(_root.ActiveSession!=null){_root.Back();await Frames(3);}}
        }
    }
}
