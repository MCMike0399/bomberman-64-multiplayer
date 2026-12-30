using Godot;
using BlastCircuit.Arena.Models;
using BlastCircuit.InputDevices;
using BlastCircuit.UI.Hud;
using Bomber.Client.Sessions;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task FreeCamera() => await WithControllerFocusRetries(FreeCameraAttempt, "free-camera");

    private async Task FreeCameraAttempt()
    {
        const int pad = 1001;
        var hub = ControllerHub.Current;
        hub.OverrideDevicesForPlaytest(QaPads);
        bool metrics = _root.Preferences.PerformanceMetrics;
        try
        {
            _root.StartLocal(new SessionSettings(Stage: "sunken-temple", Bots: 0, Wins: 1, SuddenDeath: false, Ghosts: false), 2, seed: 64);
            await WaitState(s => s.GetProperty("phase").GetInt32() == 1, "local battle reaches ordinary play", 220);
            await ControllerFocusReady();
            var battle = GetViewport().GetCamera3D()!;
            var battlePose = battle.GlobalTransform;
            var seabed = AuditDescendants(LightingArena).OfType<MeshInstance3D>().Single(mesh => mesh.Name == "Seabed");
            bool FloorReceivesShadows() => !((StandardMaterial3D)seabed.MaterialOverride).DisableReceiveShadows;
            Check(!FloorReceivesShadows(), "battle skips shadows on the hidden ocean floor");
            if (!metrics) await KeyPress(Key.F3);
            var performance = AuditDescendants(_root).OfType<PerformanceBar>().Single();
            var hud = AuditDescendants(_root).OfType<BattleHud>().Single();
            var nameplates = (CanvasItem)LightingArena.FindChild("PlayerNameplates", true, false)!;
            Check(performance.IsVisibleInTree() && hud.IsVisibleInTree(), "ordinary battle renders the HUD and enabled metrics");
            Check(nameplates.IsVisibleInTree(), "ordinary battle shows the player nameplates");

            await KeyPress(Key.Escape);
            Check(_root.ScreenName == "Pause" && NamedButton("ResumeGame").HasFocus(), "Esc opens Pause on Resume");
            await KeyPress(Key.Down);
            Check(NamedButton("OpenFreeCamera").HasFocus(), "Free camera follows Resume in keyboard navigation");
            await KeyPress(Key.Enter);
            var camera = GetViewport().GetCamera3D()!;
            Check(_root.ScreenName == "FreeCamera" && camera != battle && camera.Transform.IsFinite(),
                "Free camera opens on a separate viewport camera");
            Check(FloorReceivesShadows(), "Free camera keeps shadows on the floor visible below a flood");
            int snapshots = _root.SnapshotCount;
            var frame = (Control)_root.FindChild("FreeCameraFrame", true, false)!;
            Check(!frame.IsVisibleInTree() && VisibleText(_root).Contains("Match frozen"), "local camera opens frozen without framing lines");
            await Capture("free-camera-controls");
            await KeyPress(Key.G);
            Check(frame.IsVisibleInTree() && VisibleText(_root).Contains("Thirds"), "G adds a thirds grid");
            await Capture("free-camera-thirds");
            CtlButton(pad, JoyButton.Back, true);
            await ControllerFrames(3);
            CtlButton(pad, JoyButton.Back, false);
            Check(frame.IsVisibleInTree() && VisibleText(_root).Contains("9:16") && VisibleText(_root).Contains("D-pad up"),
                "controller cycles to vertical framing and shows the matching buttons");
            await Capture("free-camera-vertical");
            Check(!hud.IsVisibleInTree() && !performance.IsVisibleInTree() && _root.ThrowPreviews.Count == 0,
                "Free camera hides the battle interface and performance overlay");
            Check(!nameplates.IsVisibleInTree(), "the free view excludes player nameplates");

            var overview = camera.GlobalTransform;
            async Task<float> DragAngle()
            {
                var right = camera.GlobalBasis.X;
                Godot.Input.ParseInputEvent(new InputEventMouseMotion
                {
                    ButtonMask = MouseButtonMask.Left, Relative = new(80, 0), ScreenRelative = new(80, 0)
                });
                Godot.Input.FlushBufferedEvents();
                await ControllerFrames(2);
                return right.AngleTo(camera.GlobalBasis.X);
            }

            float normal = await DragAngle();
            await KeyPress(Key.Minus);
            await KeyPress(Key.R);
            float slow = await DragAngle();
            Check(normal > .1f && Mathf.IsEqualApprox(slow * 2, normal) && VisibleText(_root).Contains("Speed 0.5×"),
                "minus halves mouse orbit and the rate survives a framing reset");
            CtlButton(pad, JoyButton.RightShoulder, true);
            await ControllerFrames(2);
            CtlButton(pad, JoyButton.RightShoulder, false);
            Check(Mathf.IsEqualApprox(await DragAngle(), normal), "right shoulder restores normal orbit speed");
            await KeyPress(Key.R);
            await KeyPress(Key.Tab);
            Check(VisibleText(_root).Contains("Following P1"), "Tab focuses the first player");
            Check(FrameSubject(camera, TraversalModel(0)), "the first rendered player is centered in the camera");
            CtlButton(pad, JoyButton.DpadRight, true);
            await ControllerFrames(2);
            CtlButton(pad, JoyButton.DpadRight, false);
            var subject = TraversalModel(1);
            Check(VisibleText(_root).Contains("Following P2") && FrameSubject(camera, subject),
                "Switch USB publication cycles to and centers the second player");
            var angle = camera.GlobalBasis;
            CtlAxis(pad, JoyAxis.RightX, .14f);
            CtlAxis(pad, JoyAxis.RightY, .12f);
            await ControllerFrames(8);
            Check(camera.GlobalBasis.IsEqualApprox(angle), "right-stick drift leaves free-camera framing still");
            CtlAxis(pad, JoyAxis.RightY, 0);
            var eye = camera.GlobalPosition;
            CtlAxis(pad, JoyAxis.RightX, .85f);
            await ControllerFrames(16);
            CtlAxis(pad, JoyAxis.RightX, 0);
            Check((camera.GlobalPosition-eye).Dot(angle.X)<-.2f && FrameSubject(camera, subject),
                "pushing the right stick right moves the camera eye left around its subject");
            eye = camera.GlobalPosition;
            angle = camera.GlobalBasis;
            CtlAxis(pad, JoyAxis.RightX, -.85f);
            await ControllerFrames(16);
            CtlAxis(pad, JoyAxis.RightX, 0);
            Check((camera.GlobalPosition-eye).Dot(angle.X)>.2f && FrameSubject(camera, subject),
                "pushing the right stick left moves the camera eye right around its subject");
            var horizontal = camera.GlobalBasis;
            CtlAxis(pad, JoyAxis.RightY, .6f);
            await ControllerFrames(10);
            CtlAxis(pad, JoyAxis.RightY, 0);
            await ControllerFrames(2);
            var vertical = camera.GlobalBasis;
            await ControllerFrames(6);
            Check(Mathf.Abs(horizontal.Z.Y - vertical.Z.Y) > .05f && camera.GlobalBasis.IsEqualApprox(vertical),
                "right-stick vertical input pitches the camera and centering stops the orbit");
            var triggerDistance = camera.GlobalPosition.DistanceTo(subject.GlobalPosition);
            CtlAxis(pad, JoyAxis.TriggerRight, .8f);
            await ControllerFrames(10);
            CtlAxis(pad, JoyAxis.TriggerRight, 0);
            var zoomedIn = camera.GlobalPosition.DistanceTo(subject.GlobalPosition);
            Check(zoomedIn<triggerDistance-.3f,"the right trigger zooms in on the followed subject");
            CtlAxis(pad, JoyAxis.TriggerLeft, .8f);
            await ControllerFrames(10);
            CtlAxis(pad, JoyAxis.TriggerLeft, 0);
            Check(camera.GlobalPosition.DistanceTo(subject.GlobalPosition)>zoomedIn+.3f,
                "the left trigger zooms back out from the followed subject");
            await KeyPress(Key.Key1);
            var start = camera.GlobalTransform;
            await KeyPress(Key.Space);
            Check(camera.GlobalTransform.IsEqualApprox(start) && VisibleText(_root).Contains("Set end"),
                "playback with a missing end leaves the shot alone and explains the next step");
            await DragAngle();
            var end = camera.GlobalTransform;
            CtlButton(pad, JoyButton.Y, true);
            await ControllerFrames(2);
            CtlButton(pad, JoyButton.Y, false);
            await KeyPress(Key.Equal);
            await KeyPress(Key.Equal);
            Check(VisibleText(_root).Contains("Shot ready · 2 s"), "top face marks the end and double speed halves shot duration");
            await Capture("free-camera-follow");

            await KeyPress(Key.H);
            Check(!((Control)_root.FindChild("FreeCameraGuide", true, false)!).IsVisibleInTree()
                && !frame.IsVisibleInTree() && Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Hidden, "H hides controls, framing and cursor");
            await KeyPress(Key.Space);
            await ControllerFrames(25);
            float travel = start.Basis.X.AngleTo(camera.GlobalBasis.X) / start.Basis.X.AngleTo(end.Basis.X);
            Check(travel is > .35f and < .65f && FrameSubject(camera, subject),
                "hidden playback reaches the middle of the orbit after one second with P2 centered");
            await Capture("free-camera-clean");
            await ControllerFrames(36);
            Check(camera.GlobalTransform.IsEqualApprox(end), "the shot settles at its saved end");
            CtlAxis(pad, JoyAxis.RightX, .32f);
            CtlButton(pad, JoyButton.RightStick, true);
            await ControllerFrames(6);
            CtlButton(pad, JoyButton.RightStick, false);
            Check(camera.GlobalPosition.DistanceTo(start.Origin) < .15f, "stick click replays from the start");
            CtlAxis(pad, JoyAxis.RightX, 0);
            await ControllerFrames(15);
            Check(camera.GlobalPosition.DistanceTo(start.Origin) > .2f, "a tilted stick click plays through release");
            CtlAxis(pad, JoyAxis.RightX, -.65f);
            await ControllerFrames(4);
            CtlAxis(pad, JoyAxis.RightX, 0);
            await ControllerFrames(2);
            var interrupted = camera.GlobalTransform;
            await ControllerFrames(5);
            Check(camera.GlobalTransform.IsEqualApprox(interrupted), "manual orbit takes over without residual movement");
            CtlButton(pad, JoyButton.RightStick, true);
            await ControllerFrames(3);
            CtlAxis(pad, JoyAxis.RightX, .32f);
            await ControllerFrames(3);
            CtlAxis(pad, JoyAxis.RightX, 0);
            await ControllerFrames(2);
            CtlAxis(pad, JoyAxis.RightX, -.32f);
            CtlButton(pad, JoyButton.RightStick, false);
            await ControllerFrames(3);
            CtlAxis(pad, JoyAxis.RightX, 0);
            await ControllerFrames(18);
            Check(camera.GlobalPosition.DistanceTo(start.Origin) > .4f,
                "a centered click followed by a wobble during press and release keeps playing");
            CtlAxis(pad, JoyAxis.RightX, .32f);
            await ControllerFrames(2);
            var stop = camera.GlobalTransform;
            CtlButton(pad, JoyButton.RightStick, true);
            await ControllerFrames(3);
            CtlButton(pad, JoyButton.RightStick, false);
            CtlAxis(pad, JoyAxis.RightX, 0);
            await ControllerFrames(6);
            Check(camera.GlobalTransform.IsEqualApprox(stop), "a tilt just before the stop click cannot restart the shot");
            await KeyPress(Key.Minus);
            await KeyPress(Key.G);
            Check(!frame.IsVisibleInTree(), "G cycles vertical marks off with the controls hidden");
            await KeyPress(Key.G);
            Check(frame.IsVisibleInTree() && !((Control)_root.FindChild("FreeCameraGuide", true, false)!).IsVisibleInTree(),
                "framing lines can be checked without the control panel");
            await KeyPress(Key.G);
            Godot.Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = new(200, 200), Pressed = true });
            Godot.Input.ParseInputEvent(new InputEventScreenTouch { Index = 0, Position = new(200, 200), Pressed = false });
            await ControllerFrames(3);
            Check(VisibleText(_root).Contains("Following P2"), "a tap restores the controls after losing a keyboard or gamepad");
            Check(frame.IsVisibleInTree(), "restoring the guide brings the crop marks back");
            await KeyPress(Key.G);
            Check(!frame.IsVisibleInTree(), "cycling past vertical turns the guides off");
            angle = camera.GlobalBasis;
            Godot.Input.ParseInputEvent(new InputEventMouseMotion
            {
                ButtonMask = MouseButtonMask.Left, Relative = new(45, 14), ScreenRelative = new(45, 14)
            });
            Godot.Input.FlushBufferedEvents();
            await ControllerFrames(3);
            Check(!camera.GlobalBasis.IsEqualApprox(angle) && FrameSubject(camera, subject),
                "mouse drag orbits while the player stays centered");
            var beforeZoom = camera.GlobalPosition.DistanceTo(subject.GlobalPosition);
            Godot.Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.WheelUp, Pressed = true });
            await ControllerFrames(3);
            Check(camera.GlobalPosition.DistanceTo(subject.GlobalPosition) < beforeZoom,
                "mouse wheel zooms in on the selected subject");
            CtlKey(Key.D, true);
            await ControllerFrames(12);
            CtlKey(Key.D, false);
            await ControllerFrames(3);
            Check(VisibleText(_root).Contains("Free camera · Arena") && !FrameSubject(camera, subject),
                "panning releases player follow and translates the view");
            await KeyPress(Key.R);
            Check(camera.GlobalTransform.IsEqualApprox(overview), "R restores the fitted arena overview");
            Check(_root.SnapshotCount == snapshots && battle.GlobalTransform.IsEqualApprox(battlePose),
                "camera input leaves local authority paused and the battle camera fixed");

            await KeyPress(Key.Minus);
            await KeyPress(Key.Escape);
            await ActivateNamed("OpenFreeCamera");
            await KeyPress(Key.Space);
            Check(camera.GlobalTransform.IsEqualApprox(overview) && VisibleText(_root).Contains("Speed 0.5×")
                && VisibleText(_root).Contains("Set start and end"), "reopening keeps speed and clears saved angles");
            await KeyPress(Key.Equal);
            float playerX = CtlPlayer(0).GetProperty("x").GetSingle();
            await KeyPress(Key.P);
            CtlKey(Key.D, true);
            CtlKey(Key.J, true);
            await ControllerFrames(12);
            CtlKey(Key.J, false);
            CtlKey(Key.D, false);
            Check(_root.SnapshotCount > snapshots && GetViewport().GetCamera3D() == camera
                && !camera.GlobalPosition.IsEqualApprox(overview.Origin) && !hud.IsVisibleInTree(),
                "P lets local action advance while the free camera pans without the HUD");
            Check(Mathf.IsEqualApprox(CtlPlayer(0).GetProperty("x").GetSingle(), playerX)
                && State.GetProperty("bombs").GetArrayLength() == 0,
                "live camera keys cannot steer the local player or plant a bomb");
            Check(VisibleText(_root).Contains("Match live"), "the guide distinguishes live action from shot playback");
            await Capture("free-camera-live");
            await KeyPress(Key.H);
            await KeyPress(Key.P);
            snapshots = _root.SnapshotCount;
            await ControllerFrames(8);
            Check(_root.SnapshotCount == snapshots && Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Hidden,
                "P freezes the local simulation without revealing the guide or cursor");
            CtlButton(pad, JoyButton.B, true);
            await ControllerFrames(5);
            CtlButton(pad, JoyButton.B, false);
            Check(_root.SnapshotCount > snapshots, "live action resumes from the frozen frame");
            await KeyPress(Key.Escape);
            snapshots = _root.SnapshotCount;
            await ActivateNamed("OpenFreeCamera");
            await ControllerFrames(6);
            Check(_root.SnapshotCount == snapshots && _root.ScreenName == "FreeCamera",
                "leaving live view pauses the match and the next camera visit starts frozen");
            CtlAxis(pad, JoyAxis.RightX, .75f);
            await KeyPress(Key.Escape);
            Check(!FloorReceivesShadows(), "returning to battle skips ocean floor shadows again");
            Check(_root.ScreenName == "Pause" && GetViewport().GetCamera3D() == battle
                && NamedButton("OpenFreeCamera").HasFocus(), "Back restores the battle camera and its menu opener");
            await KeyPress(Key.Escape);
            Check(_root.ScreenName == "Match" && hud.IsVisibleInTree() && performance.IsVisibleInTree() && nameplates.IsVisibleInTree()
                && _root.SnapshotCount > snapshots, "resuming restores the HUD and advances the local match");
            CtlButton(pad, JoyButton.LeftShoulder, true);
            CtlButton(pad, JoyButton.LeftShoulder, false);
            await ControllerFrames(4);
            Check(CtlPlayer(1).GetProperty("carrying").GetString() == "bomb"
                && !CtlPlayer(1).GetProperty("aimSet").GetBoolean(),
                "right stick held across the camera exit does not aim a newly carried bomb");
            CtlAxis(pad, JoyAxis.RightX, 0);
            await ControllerFrames(2);
            CtlAxis(pad, JoyAxis.RightX, .75f);
            await ControllerFrames(4);
            Check(CtlPlayer(1).GetProperty("aimSet").GetBoolean(),
                "centering and aiming again returns the right stick to the carrier");
            await Capture("free-camera-resumed");

            CtlAxis(pad, JoyAxis.RightX, 0);
            await KeyPress(Key.Escape);
            await ActivateNamed("OpenFreeCamera");
            await KeyPress(Key.Tab);
            await KeyPress(Key.Tab);
            await KeyPress(Key.H);
            await KeyPress(Key.P);
            await WaitState(_ => !CtlPlayer(1).GetProperty("alive").GetBoolean(),
                "the carried bomb fuses and eliminates its carrier during a clean live take", 180);
            await WaitState(_ => _root.ScreenName == "Results", "local Results take over from live camera", 450);
            Check(GetViewport().GetCamera3D() == battle && Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Visible
                && !((Control)_root.FindChild("FreeCameraGuide", true, false)!).IsVisibleInTree(),
                "local Results restore the battle camera and cursor with the guide closed");
        }
        finally
        {
            CtlReleaseAll();
            hub.RestorePhysicalDevicesForPlaytest();
            _root.Navigate("Modes");
            if (_root.Preferences.PerformanceMetrics != metrics) await KeyPress(Key.F3);
        }
    }

    private bool FrameSubject(Camera3D camera, BomberModel actor)
    {
        var screen = camera.UnprojectPosition(actor.GlobalPosition) / GetViewport().GetVisibleRect().Size;
        return !camera.IsPositionBehind(actor.GlobalPosition) && screen.DistanceTo(Vector2.One / 2) < .23f;
    }
}
