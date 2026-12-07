using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Models;
using BlastCircuit.Rendering;
using BlastCircuit.UI.Menu;
using BlastCircuit.Arena.Stages;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task TopRulesTour()
    {
        Event("top-rules-policy", new { ordinaryInput = true, stateMutation = false, cameras = "normal battle", stage = "top-rules" });
        if (_root.ActiveSession != null) { _root.Back(); await Frames(3); }
        _root.Navigate("Setup"); await Frames(8);
        var state = _root.FindChild("SetupSettings", true, false)!;
        var menu = (ArcadeMenu)state.GetParent().GetParent().GetParent();
        menu.Configure(new SessionSettings(), 1);
        NamedButton("StageSelector").GrabFocus();
        for (int i = 0; i < 3; i++) await KeyPress(Key.Right);
        Check(menu.Settings.Stage == BlastStages.TopRules, "native arena dial reaches Top Rules");
        await Capture("top-rules-menu-miniature");
        _root.StartLocal(new SessionSettings(Stage: BlastStages.TopRules, Bots: 0), 4);
        await Frames(8);
        Check(State.GetProperty("players").GetArrayLength() == 4, "four real players start on the outer bridge ends");
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"four-player castle opening reaches fight",150);
        await Frames(20);
        await Capture("top-rules-four-player-opening");
        var originalQuality=_root.Preferences.Graphics;
        await SelectGraphics(GraphicsPreset.Low);
        _root.StartLocal(new SessionSettings(Stage:BlastStages.TopRules,Bots:0,RoundSeconds:60),4);
        await Frames(110);
        // The crag also has quality controls; the historical reuse bound is for stone.
        var stoneShader=AuditDescendants(LightingArena).OfType<TempleStageView>().Single().CastleWallMaterial.Shader;
        var lowStone=AuditDescendants(LightingArena).OfType<MeshInstance3D>().Select(n=>n.MaterialOverride)
            .OfType<ShaderMaterial>().Where(m=>m.Shader==stoneShader).Distinct().ToArray();
        Check(lowStone.Length>0&&lowStone.All(m=>m.GetShaderParameter("quality_detail").AsSingle()==0),"restarted castle cover and closing walls retain Low shader detail");
        Check(lowStone.Length<=3,"castle rounds reuse bounded terrain-owned stone materials");
        await SelectGraphics(originalQuality);
        _root.Back(); await Frames(3);
        _root.Navigate("Practice"); await Frames(3);
        await ActivateNamed("LaunchMatch");
        await WaitState(s => s.GetProperty("phase").GetInt32() == 1, "ordinary menu launch starts Top Rules practice", 150);
        Check(_root.LatestStage!.Value.GetProperty("id").GetString() == BlastStages.TopRules, "practice retains the selected castle");
        var terrain=AuditDescendants(LightingArena).OfType<TempleStageView>().Single();
        var foundation=terrain.GetNode<MeshInstance3D>("CastleFoundation");
        var court=terrain.GetNode<MeshInstance3D>("CastleCourt");
        Check(foundation.Position.Y+foundation.Mesh.GetAabb().End.Y < court.Position.Y+court.Mesh.GetAabb().End.Y-.02f,"red court and foundation have separate depth planes");
        float crown=terrain.GetChildren().OfType<MeshInstance3D>()
            .Where(n=>Math.Abs(n.Position.X-5.5f)<.01f&&Math.Abs(n.Position.Z-.5f)<.01f)
            .Max(n=>n.Position.Y+n.Mesh.GetAabb().End.Y);
        Check(Math.Abs(crown-terrain.AimObstacleHeight(5,0)*TempleStageView.HeightScale)<.01f,"visible rear wall crown and shared throw collision agree");
        foreach (var size in new[] { new Vector2I(1280, 720), new Vector2I(1280, 800) })
        {
            await ResizeWindow(size); CheckFraming(BlastStages.TopRules, size);
            await Capture($"top-rules-overview-{size.X}x{size.Y}");
        }
        await MoveTo(5.5f, 1.5f, 80); await MoveTo(2.5f, 1.5f, 80);
        await MoveTo(2.5f, 6.5f, 80);
        Check(Player.GetProperty("y").GetSingle() == 0, "rear-left green stairs descend to the red court");
        await MoveTo(5.5f, 6.5f, 80);
        Check(Player.GetProperty("y").GetSingle() == 0, "player walks beneath the left bridge without snapping upward");
        await Capture("top-rules-lower-underpass");
        Input(0, new PlayerInput(0, 0, A: true, B: true)); await Frames(2);
        Input(0, new PlayerInput(0, 0, B: true, Aim: true)); await Frames(5);
        Check(_root.ThrowPreviews.Any(p => p.EndpointMarkerVisible && p.Y == 0), "lower-story aim preview includes the bridge ceiling");
        await Capture("top-rules-under-bridge-aim");
        Input(0, default); await Frames(2);
        // A genuine low-ceiling self-hit can include two seconds of knockdown before retreat.
        await MoveTo(2.5f, 6.5f, 160);
        await WaitState(s => s.GetProperty("bombs").GetArrayLength() == 0, "lower-story throw completes its ordinary fuse", 150);
        Check(Player.GetProperty("y").GetSingle() == 0, "lower throw preserves the player's story");
        await MoveTo(16.5f, 6.5f, 180);
        Check(Player.GetProperty("y").GetSingle() == 0, "continuous red floor crosses beneath all three lanes");
        await MoveTo(16.5f, 1.5f, 80);
        Check(Player.GetProperty("y").GetSingle() == BlastStages.TopRulesUpperTier, "rear-right stairs regain the upper perimeter");
        await MoveTo(13.5f, 1.5f, 80); await MoveTo(13.5f, 8.5f, 100); await MoveTo(5.5f, 8.5f, 120);
        Check(Player.GetProperty("y").GetSingle() == BlastStages.TopRulesUpperTier, "three pale junctions form a continuous raised crosswalk");
        await Capture("top-rules-upper-crosswalk");
        await MoveTo(5.5f, 15.5f, 100); await MoveTo(2.5f, 15.5f, 80); await MoveTo(2.5f, 10.5f, 80);
        Check(Player.GetProperty("y").GetSingle() == 0, "front-left staircase reaches the court");
        if (!_headless)
        {
            await MoveTo(4.5f, 10.5f, 80);
            await MoveTo(4.5f, 14.25f, 100);
            Input(0, new PlayerInput(0, 1));
            await Frames(14);
            Input(0, default);
            await Frames(6);
            Check(Player.GetProperty("y").GetSingle() == 0 && Player.GetProperty("z").GetSingle() > 14.5f,
                "a live bomber walks against the near lower-court rim");
            await TopRulesNearWallVisibility("top-rules-near-wall-1280x800");
            await ResizeWindow(new(1280,720));
            await TopRulesNearWallVisibility("top-rules-near-wall-1280x720");
            var courtLighting = _root.Preferences.StageLighting;
            await SelectGraphics(GraphicsPreset.Low);
            await SelectLocalLighting(StageTime.Night);
            await TopRulesNearWallVisibility("top-rules-near-wall-low-night", compareClosedWall: true);
            await SelectLocalLighting(courtLighting);
            await SelectGraphics(originalQuality);
            await ResizeWindow(new(1280,800));
            await MoveTo(4.5f, 10.5f, 120);
        }
        await MoveTo(16.5f, 10.5f, 180); await MoveTo(16.5f, 15.5f, 80);
        Check(Player.GetProperty("y").GetSingle() == BlastStages.TopRulesUpperTier, "front-right staircase completes all four connections");
        await Capture("top-rules-front-stairs");
        var lighting = _root.Preferences.StageLighting;
        await SelectLocalLighting(StageTime.Night); await Capture("top-rules-night");
        await SelectLocalLighting(lighting);
        _root.Back(); await Frames(3);
        _root.StartLocal(new SessionSettings(Stage: BlastStages.TopRules, Bots: 7, SuddenDeath: false), 1);
        await WaitState(s => s.GetProperty("phase").GetInt32() == 1, "eight-player castle battle begins", 150);
        await Frames(360);
        Check(State.GetProperty("events").EnumerateArray().Any(e => e.GetProperty("kind").GetString() == "blast"), "real CPU battle produces explosions in the castle");
        await Capture("top-rules-eight-player-battle");
        _root.Back(); await Frames(3);
        await TopRulesDroppedLoot();
        _root.StartLocal(new SessionSettings(Stage: BlastStages.TopRules, Bots: 0, RoundSeconds: 60, Ghosts: false), 2);
        await WaitState(s => s.GetProperty("phase").GetInt32() == 2, "short castle battle enters sudden death", 150);
        await WaitState(s => s.GetProperty("closedLeft").GetInt32() >= 3, "sudden-death side walls close inward", 150);
        Check(State.GetProperty("closedLeft").GetInt32() == State.GetProperty("closedRight").GetInt32(), "castle compression is symmetric");
        await Capture("top-rules-inward-walls");
        _root.Back(); await Frames(3);
        menu.Configure(new SessionSettings(), 1);
    }
    private async Task TopRulesNearWallVisibility(string capture, bool compareClosedWall = false)
    {
        var bomber = TraversalModel(0);
        var camera = GetViewport().GetCamera3D()!;
        await Capture(capture, 8);
        using var image = Image.LoadFromFile(Path.Combine(_output, capture + ".png"));
        var center = bomber.GlobalPosition;
        var pixelScale = (Vector2)image.GetSize() / camera.GetViewport().GetVisibleRect().Size;
        var upperLeft = camera.UnprojectPosition(center + new Vector3(-.50f, 1.48f, .25f)) * pixelScale;
        var lowerRight = camera.UnprojectPosition(center + new Vector3(.50f, .40f, .25f)) * pixelScale;
        int CountGlovePixels(Image sample)
        {
            int count = 0;
            for (int y = (int)upperLeft.Y; y < (int)lowerRight.Y; y++)
            for (int x = (int)upperLeft.X; x < (int)lowerRight.X; x++)
            {
                var pixel = sample.GetPixel(x, y);
                // Under dim moonlight use the glove's blue-to-red ratio to distinguish
                // it from the red court, while retaining the chroma floor and pixel count.
                bool gloveColor = compareClosedWall ? pixel.B > pixel.R * .70f
                    : pixel.R > .24f && pixel.B > .22f;
                if (gloveColor && pixel.R > pixel.G + .12f &&
                    pixel.B > pixel.G + .085f && pixel.R > pixel.B + .025f)
                    count++;
            }
            return count;
        }
        int pinkPixels = CountGlovePixels(image);
        if (!compareClosedWall)
        {
            Event("top-rules-near-wall-visibility", new { capture, actor = center.ToString(), pinkPixels });
            Check(pinkPixels >= 20, "normal battle camera shows the lower bomber's pink gloves beside the near wall");
            return;
        }

        // The control keeps the same camera, live actor, Night lighting and Low preset.
        // Only the near-wall opening is disabled, so masonry must hide the glove signal.
        const string openingCount = "court_cutaway_count";
        var wallMaterials = AuditDescendants(LightingArena).OfType<MeshInstance3D>()
            .Select(mesh => mesh.MaterialOverride).OfType<ShaderMaterial>().Distinct()
            .Where(material => material.Shader?.Code.Contains("#define COURT_CUTAWAY", StringComparison.Ordinal) == true)
            .Select(material => (Material: material, Count: material.GetShaderParameter(openingCount).AsInt32()))
            .Where(wall => wall.Count > 0).ToArray();
        Check(wallMaterials.Length == 2, "night castle opens both the near wall masonry and coping");
        string control = capture + "-closed-control";
        try
        {
            foreach (var wall in wallMaterials) wall.Material.SetShaderParameter(openingCount, 0);
            await Capture(control, 8);
        }
        finally
        {
            foreach (var wall in wallMaterials) wall.Material.SetShaderParameter(openingCount, wall.Count);
        }
        using var closed = Image.LoadFromFile(Path.Combine(_output, control + ".png"));
        int closedPixels = CountGlovePixels(closed);
        Event("top-rules-near-wall-visibility", new { capture, actor = center.ToString(), pinkPixels, closedPixels });
        Check(closedPixels <= 5, "the same Night view with the cutaway closed hides the glove signal");
        Check(pinkPixels - closedPixels >= 20, "the open Night cutaway reveals the lower bomber's pink gloves");
    }

    private async Task TopRulesDroppedLoot()
    {
        var rules=new AdvancedRules{DropPercent=100,ItemSeconds=60,DisabledItems=string.Join(',',AdvancedRules.ItemTypes.Where(t=>t!="red"))};
        _root.StartLocal(new SessionSettings(Stage:BlastStages.TopRules,Bots:0,SuddenDeath:false,Ghosts:false){Advanced=rules},3);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"castle loot journey enters ordinary three-player battle",150);
        var layout=BlastStages.Get(BlastStages.TopRules);
        var bits=Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!);
        bool Covered(int x,int z){int i=z*layout.Width+x;return (bits[i/8]&(1<<(i%8)))!=0;}
        int crateZ=new[]{7,9}.First(z=>Covered(3,z));
        await MoveTo(5.5f,1.5f,80);await MoveTo(2.5f,1.5f,80);await MoveTo(2.5f,6.5f,100);
        await MoveTo(4.5f,6.5f,80);await MoveTo(4.5f,crateZ+.5f,80);
        Input(0,new PlayerInput(-1,0));await Frames(1);
        Input(0,new PlayerInput(0,0,A:true));await Frames(2);Input(0,default);
        await MoveTo(4.5f,6.5f,80);await MoveTo(8.5f,6.5f,80);
        await WaitState(s=>s.GetProperty("bombs").GetArrayLength()==0&&s.GetProperty("hazards").GetArrayLength()==0,"crate opening finishes its real fuse and blast",150);
        Check(State.GetProperty("items").EnumerateArray().Any(i=>i.GetProperty("type").GetString()=="red"),"destroyed castle masonry reveals real equipment");
        await MoveTo(4.5f,6.5f,80);await MoveTo(4.5f,crateZ+.5f,80);await MoveTo(3.5f,crateZ+.5f,80);
        Check(Player.GetProperty("bombType").GetString()=="red","ordinary collection equips the red bomb");
        await MoveTo(4.5f,crateZ+.5f,80);await MoveTo(4.5f,6.5f,80);await MoveTo(5.5f,6.5f,80);
        Input(0,new PlayerInput(0,0,A:true));await Frames(2);Input(0,default);
        await WaitState(s=>!Player.GetProperty("alive").GetBoolean(),"real blast drops the equipped item under a bridge",150);
        await Frames(4);
        // Denser courts can leave several revealed rewards. Identify the actual
        // death drop under this bridge, rather than assuming it is the only red item.
        var item=State.GetProperty("items").EnumerateArray().Single(i=>i.GetProperty("type").GetString()=="red"&&
            i.GetProperty("cx").GetInt32()==5&&i.GetProperty("cz").GetInt32()==6);
        Check(item.GetProperty("cx").GetInt32()==5&&item.GetProperty("cz").GetInt32()==6&&item.GetProperty("y").GetSingle()==0,"death-drop snapshot retains lower-floor support");
        var pickup=AuditDescendants(LightingArena).OfType<PowerupModel>().Single(p=>p.Kind=="red"&&
            Math.Abs(p.Position.X-5.5f)<.01f&&Math.Abs(p.Position.Z-6.5f)<.01f);
        Check(Math.Abs(pickup.Position.Y-.48f)<.01f,"actual pickup mesh uses accepted lower-floor height instead of the bridge top");
        await Capture("top-rules-real-loot-under-bridge");
        _root.Back();await Frames(3);
    }

}
