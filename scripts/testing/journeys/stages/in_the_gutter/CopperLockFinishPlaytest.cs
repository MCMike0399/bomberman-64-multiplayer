using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Rendering;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task CopperLockCombatTour()
    {
        Check(!_headless,"Copper Lock colored combat review requires actual rendered frames");
        var quality=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        try
        {
            await SelectGraphics(GraphicsPreset.High);await SelectLocalLighting(StageTime.Midday);
            _root.StartLocal(new SessionSettings(Stage:BlastStages.InTheGutter,Bots:7,SuddenDeath:false,RoundSeconds:300),1,seed:64);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"eight-player colored Copper Lock battle starts",180);
            bool bomb=false,blast=false;
            for(int n=0;n<330&&_root.ScreenName=="Match";n++)
            {
                bomb|=State.GetProperty("bombs").GetArrayLength()>0;
                blast|=State.GetProperty("hazards").GetArrayLength()>0;
                if(bomb&&blast)break;
                await Frames(1);
            }
            Check(bomb&&blast&&State.GetProperty("players").GetArrayLength()==8,"real eight-player AI combat produces accepted bombs and blasts");
            CheckFraming(BlastStages.InTheGutter,GetWindow().Size);
            await Capture("copper-lock-finish-high-battle");
            await SelectGraphics(GraphicsPreset.Low);
            var terrain=AuditDescendants(LightingArena).OfType<TempleStageView>().Single();
            Check(terrain.GetNode<MeshInstance3D>("CopperLockOuterWater").IsVisibleInTree(),"Low keeps the connected channel's outer water");
            Check(terrain.FindChild("CopperLockWestMachine",true,false) is Node3D left&&left.IsVisibleInTree()&&
                terrain.FindChild("CopperLockEastMachine",true,false) is Node3D right&&right.IsVisibleInTree(),"Low retains both hero sluice machines");
            await Capture("copper-lock-finish-low-battle");
            await SelectGraphics(GraphicsPreset.High);await SelectLocalLighting(StageTime.Night);
            await Capture("copper-lock-finish-night-battle");
            var camera=_root.GetViewport().GetCamera3D()!;var pose=camera.Transform;
            camera.Position=new(33,23,35);camera.LookAt(new Vector3(10.5f,1.3f,10.5f));
            await Capture("copper-lock-finish-oblique");camera.Transform=pose;
            Event("copper-lock-real-combat",new{seed=64,bomb,blast,round=State.GetProperty("round").GetInt32(),
                alive=State.GetProperty("players").EnumerateArray().Count(p=>p.GetProperty("alive").GetBoolean()),participants=8});
        }
        finally
        {
            Input(0,default);_root.Navigate("Modes");await Frames(3);
            await SelectGraphics(quality);await SelectLocalLighting(lighting);
        }
    }

    private async Task CopperLockCurrentChange()
    {
        var quality=_root.Preferences.Graphics;var lighting=_root.Preferences.StageLighting;
        try
        {
            if(!_headless){await SelectGraphics(GraphicsPreset.High);await SelectLocalLighting(StageTime.Midday);}
            // Seed selection is the existing local QA seam, not state mutation.
            // Seed 64 changes from westward to eastward during its second cycle.
            _root.StartLocal(new SessionSettings(Stage:BlastStages.InTheGutter,Bots:0,SuddenDeath:false,RoundSeconds:300)
                {Advanced=new AdvancedRules{BlockPercent=0}},4,seed:64);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"current witness starts an ordinary seeded match",180);
            var terrain = AuditDescendants(LightingArena).OfType<TempleStageView>().Single();
            (Node3D Gear, MeshInstance3D Axle, MeshInstance3D Rail, MeshInstance3D Link, MeshInstance3D Lens) Drive(string end)
            {
                var machine = terrain.GetNode<Node3D>("CopperLock" + end + "Machine");
                var gear = machine.GetNode<Node3D>("CopperLockDriveGear");
                return (gear, gear.GetNode<MeshInstance3D>("CopperLockRoundAxleCap"),
                    machine.GetNode<MeshInstance3D>("CopperLockSignalRail"),
                    machine.GetNode<MeshInstance3D>("CopperLockEngineLink"),
                    machine.GetNode<MeshInstance3D>("CopperLockWorkLantern/CopperLockWorkLampLens"));
            }
            var west = Drive("West");
            var east = Drive("East");
            var gears = new[] { west.Gear, east.Gear };
            Check(gears.All(gear => gear.HasNode("CopperLockDriveGearMarker")),
                "both drive wheels have a visible mark to follow through rotation");
            Check(terrain.FindChildren("CopperLockTravelLens", "", true, false).Count == 0,
                "the end lamps no longer have direction glyphs");
            Check(terrain.FindChildren("CopperLockDriftingLeaf*", "", true, false).Count == 0,
                "no loose amber leaf meshes float over the ordinary court");
            var stream = (ShaderMaterial)terrain.GetNode<MeshInstance3D>("CopperLockSurfaceStream").MaterialOverride;
            static bool Lit(MeshInstance3D node) => node.IsVisibleInTree() &&
                ((StandardMaterial3D)node.MaterialOverride).EmissionEnergyMultiplier > 1.25f;
            static bool Dark(MeshInstance3D node) => node.IsVisibleInTree() &&
                ((StandardMaterial3D)node.MaterialOverride).EmissionEnergyMultiplier == 0;
            float AcceptedFlow() => State.GetProperty("gutter").GetProperty("x").GetSingle();
            float StreamDistance() => stream.GetShaderParameter("distance_travelled").AsSingle();

            async Task CheckCurrent(int direction, string end, string captureSuffix = "")
            {
                await WaitState(s => direction * s.GetProperty("gutter").GetProperty("x").GetSingle() > 2f,
                    "actual water begins pushing " + end, 315);
                await Frames(3);
                var (gear, axle, rail, link, lens) = direction < 0 ? west : east;
                var (idleGear, idleAxle, idleRail, idleLink, idleLens) = direction < 0 ? east : west;
                Check(Lit(axle) && Lit(rail) && Lit(link) && Lit(lens) &&
                    Dark(idleAxle) && Dark(idleRail) && Dark(idleLink) && Dark(idleLens),
                    "only the " + end + " drive lights its axle, gantry rail, engine link and work lamp");
                var pose = gear.Basis;
                var idlePose = idleGear.Basis;
                float streamStart = StreamDistance();
                await Capture("copper-lock-current-" + end + captureSuffix + "-start", 0);
                await Frames(12);
                Check(direction * pose.X.Cross(gear.Basis.X).Z > .18f && idleGear.Basis.IsEqualApprox(idlePose),
                    "only the " + end + " marked drive wheel spins");
                Check(direction * (StreamDistance() - streamStart) > .3f &&
                    Mathf.IsEqualApprox(stream.GetShaderParameter("flow").AsSingle(), AcceptedFlow() / GutterRules.CurrentSpeed),
                    "surface ripples travel " + end + " with the accepted current");
                Check(Mathf.IsEqualApprox(terrain.GutterWakeMaterial!.GetShaderParameter("current").AsSingle(),
                        AcceptedFlow() / GutterRules.CurrentSpeed),
                    "post wakes follow the " + end + " current");
                await Capture("copper-lock-current-" + end + captureSuffix);
            }

            if (!_headless)
            {
                var camera = _root.GetViewport().GetCamera3D()!;
                var pose = camera.Transform;
                var (horizontal, vertical) = (camera.HOffset, camera.VOffset);
                var iris = (Node3D)terrain.FindChild("CopperLockIrisGimbal", true, false)!;
                try
                {
                    var target = iris.GlobalPosition;
                    camera.HOffset = 0;
                    camera.VOffset = 0;
                    camera.GlobalPosition = target + iris.GlobalBasis.Z.Normalized() * 5.8f + Vector3.Up * 2.8f;
                    camera.LookAt(target + Vector3.Up * .40f);
                    await Capture("copper-lock-eye-inspection", 0);
                }
                finally
                {
                    camera.Transform = pose;
                    camera.HOffset = horizontal;
                    camera.VOffset = vertical;
                }
            }

            await CheckCurrent(-1, "west");
            await KeyPress(Key.Escape);
            var pausedGears = gears.Select(gear => gear.Basis).ToArray();
            var harbor = terrain.Scenery!.GetNode<Node3D>("CopperLockHarborLife");
            var lighter = harbor.GetNode<Node3D>("CopperLockWorkLighter");
            var line = harbor.GetNode<Node3D>("CopperLockMooringLine");
            var pausedLighter = lighter.Transform;
            var pausedLine = line.Transform;
            float pausedDistance = StreamDistance();
            await Frames(12);
            Check(StreamDistance() == pausedDistance &&
                gears.Select((gear, index) => gear.Basis.IsEqualApprox(pausedGears[index])).All(frozen => frozen),
                "pausing holds water motion and both wheels in place");
            Check(lighter.Transform.IsEqualApprox(pausedLighter)&&line.Transform.IsEqualApprox(pausedLine),
                "pausing freezes both the lighter and its mooring line");
            await ActivateNamed("ResumeGame");
            await CheckCurrent(1, "east");

            await WaitState(s => s.GetProperty("gutter").GetProperty("time").GetSingle() > 2 * GutterRules.CycleSeconds + .1f,
                "the real cycle reaches calm after both directions", 315);
            var calmGears = gears.Select(gear => gear.Basis).ToArray();
            float calmDistance = StreamDistance();
            await Frames(12);
            Check(AcceptedFlow() == 0 && Dark(east.Rail) && Dark(west.Rail) && Dark(east.Link) && Dark(west.Link) &&
                Dark(east.Lens) && Dark(west.Lens) && Dark(east.Axle) && Dark(west.Axle) &&
                stream.GetShaderParameter("flow").AsSingle() == 0 && StreamDistance() == calmDistance &&
                gears.Select((gear, index) => gear.Basis.IsEqualApprox(calmGears[index])).All(stopped => stopped),
                "calm extinguishes both drives, clears the directional ripples and stops both wheels");
            await Capture("copper-lock-current-calm");

            if (!_headless)
            {
                await SelectGraphics(GraphicsPreset.Low);
                await SelectLocalLighting(StageTime.Night);
            }
            await CheckCurrent(-1, "west", "-restart");
        }
        finally
        {
            Input(0,default);_root.Navigate("Modes");await Frames(3);
            if(!_headless){await SelectGraphics(quality);await SelectLocalLighting(lighting);}
        }
    }
}
