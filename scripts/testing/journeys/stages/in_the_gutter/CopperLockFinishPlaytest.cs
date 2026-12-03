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
            var gears = AuditDescendants(terrain).OfType<Node3D>().Where(n => n.Name == "CopperLockDriveGear").ToArray();
            Check(gears.Length == 2 && gears.All(gear => gear.HasNode("CopperLockDriveGearMarker")),
                "both drive wheels have a visible mark to follow through rotation");
            Check(terrain.FindChildren("CopperLockPressureDial", "", true, false).Count == 1,
                "one gantry owns the large round pressure dial");
            var leaves = AuditDescendants(terrain).OfType<Node3D>()
                .Where(node => node.Name.ToString().StartsWith("CopperLockDriftingLeaf")).ToArray();
            MeshInstance3D Arrow(string end) => (MeshInstance3D)terrain.FindChild("CopperLock" + end + "Lantern", true, false)!
                .FindChild("CopperLockTravelLens", true, false)!;
            var east = Arrow("East");
            var west = Arrow("West");
            var stream = (ShaderMaterial)terrain.GetNode<MeshInstance3D>("CopperLockSurfaceStream").MaterialOverride;
            float Brightness(MeshInstance3D arrow) => ((StandardMaterial3D)arrow.MaterialOverride).EmissionEnergyMultiplier;
            float AcceptedFlow() => State.GetProperty("gutter").GetProperty("x").GetSingle();
            float StreamDistance() => stream.GetShaderParameter("distance_travelled").AsSingle();

            async Task CheckCurrent(int direction, MeshInstance3D active, MeshInstance3D idle, string end, string captureSuffix = "")
            {
                await WaitState(s => direction * s.GetProperty("gutter").GetProperty("x").GetSingle() > 2f,
                    "actual water begins pushing " + end, 315);
                await Frames(3);
                Check(active.IsVisibleInTree() && direction * active.GlobalBasis.X.X > .9f &&
                    Brightness(active) > 1.25f && Brightness(idle) == 0,
                    "the lit arrow points " + end + " along the accepted push");
                var gearPoses = gears.Select(gear => gear.Basis).ToArray();
                float streamStart = StreamDistance();
                var leaf = leaves.OrderBy(node => Mathf.Abs(node.Position.X - terrain.Width / 2f)).First();
                float leafStart = leaf.Position.X;
                await Frames(12);
                Check(gears.Select((gear, index) => direction * gearPoses[index].X.Cross(gear.Basis.X).Z)
                    .All(motion => motion > .18f), "marked wheels turn visibly with the " + end + " current");
                Check(direction * (StreamDistance() - streamStart) > .3f &&
                    Mathf.IsEqualApprox(stream.GetShaderParameter("flow").AsSingle(), AcceptedFlow() / GutterRules.CurrentSpeed),
                    "surface foam moves and points " + end + " with the accepted current");
                Check(direction * (leaf.Position.X - leafStart) > .15f &&
                    Mathf.IsEqualApprox(terrain.GutterWakeMaterial!.GetShaderParameter("current").AsSingle(),
                        AcceptedFlow() / GutterRules.CurrentSpeed),
                    "leaves and post wakes follow the " + end + " current");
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

            await CheckCurrent(-1, east, west, "west");
            await KeyPress(Key.Escape);
            var pausedGears = gears.Select(gear => gear.Basis).ToArray();
            float pausedDistance = StreamDistance();
            await Frames(12);
            Check(StreamDistance() == pausedDistance &&
                gears.Select((gear, index) => gear.Basis.IsEqualApprox(pausedGears[index])).All(frozen => frozen),
                "pausing holds moving foam and both wheels in place");
            await ActivateNamed("ResumeGame");
            await CheckCurrent(1, west, east, "east");

            await WaitState(s => s.GetProperty("gutter").GetProperty("time").GetSingle() > 2 * GutterRules.CycleSeconds + .1f,
                "the real cycle reaches calm after both directions", 315);
            var calmGears = gears.Select(gear => gear.Basis).ToArray();
            float calmDistance = StreamDistance();
            await Frames(12);
            Check(AcceptedFlow() == 0 && Brightness(east) == 0 && Brightness(west) == 0 &&
                stream.GetShaderParameter("flow").AsSingle() == 0 && StreamDistance() == calmDistance &&
                gears.Select((gear, index) => gear.Basis.IsEqualApprox(calmGears[index])).All(stopped => stopped),
                "calm extinguishes both arrows, clears the moving foam and stops the wheels");
            await Capture("copper-lock-current-calm");

            if (!_headless)
            {
                await SelectGraphics(GraphicsPreset.Low);
                await SelectLocalLighting(StageTime.Night);
            }
            await CheckCurrent(-1, east, west, "west", "-restart");
        }
        finally
        {
            Input(0,default);_root.Navigate("Modes");await Frames(3);
            if(!_headless){await SelectGraphics(quality);await SelectLocalLighting(lighting);}
        }
    }
}
