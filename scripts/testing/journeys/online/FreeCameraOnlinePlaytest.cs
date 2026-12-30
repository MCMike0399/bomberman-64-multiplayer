using Godot;
using BlastCircuit.Arena.Models;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task FreeCameraOnline() => await WithControllerFocusRetries(FreeCameraOnlineAttempt, "free-camera-online");

    private async Task FreeCameraOnlineAttempt()
    {
        var server = new Uri(_server);
        var settings = new SessionSettings(Stage: "sea-sick", Bots: 0, Wins: 1, Ghosts: false) { Hosting = "server" };
        await using var owner = await NetworkSession.ConnectAsync(server, "Camera host", settings, NetworkMode.CreatePrivate);
        using var liveOwner = KeepFixtureLive(owner);
        try
        {
            await _root.StartOnlineAsync(server, "Camera guest", settings, NetworkMode.JoinCode, owner.JoinCode);
            var guest = (NetworkSession)_root.ActiveSession!;
            for (int i = 0; i < 450 && owner.Party?.CanStart != true; i++)
            {
                await Frames(1);
                await Task.Delay(16);
            }
            Check(owner.Party?.CanStart == true, "two clients join the same server room");
            owner.RequestStart();
            await WaitState(s => s.GetProperty("phase").GetInt32() == 1, "online battle reaches ordinary play", 900);
            await ControllerFocusReady();
            var battle = GetViewport().GetCamera3D()!;
            await KeyPress(Key.Escape);
            await ActivateNamed("OpenFreeCamera");
            await KeyPress(Key.Tab);
            var camera = GetViewport().GetCamera3D()!;
            var subject = AuditDescendants(LightingArena).OfType<BomberModel>().Single(b => b.DisplayName == "Camera host");
            Check(_root.ScreenName == "FreeCamera" && camera != battle && FrameSubject(camera, subject),
                "an online guest can follow the host from the in-match menu");

            Check(VisibleText(_root).Contains("Online match live") && !VisibleText(_root).Contains("Freeze match"),
                "online camera explains live play without offering a freeze control");
            await KeyPress(Key.P);
            int snapshots = _root.SnapshotCount;
            var position = camera.GlobalPosition;
            float shipClock = LightingArena.ShipMotionClock;
            await WaitState(_ => _root.SnapshotCount > snapshots + 4 && LightingArena.ShipMotionClock > shipClock + .25f,
                "P cannot freeze online simulation or ship motion", 180);
            Check(!camera.GlobalPosition.IsEqualApprox(position) && FrameSubject(camera, subject),
                "follow tracks the rendered player as the deck rocks");
            await KeyPress(Key.Key1);
            CtlKey(Key.Right, true);
            await ControllerFrames(9);
            CtlKey(Key.Right, false);
            await KeyPress(Key.Key2);
            await KeyPress(Key.Space);
            var heading = camera.GlobalBasis.X;
            await ControllerFrames(24);
            Check(VisibleText(_root).Contains("Playing") && heading.AngleTo(camera.GlobalBasis.X) > .03f
                && FrameSubject(camera, subject), "a saved orbit keeps the live host centered as the deck moves");
            await Capture("free-camera-online-follow");

            var guestStart = Position();
            CtlKey(Key.D, true);
            CtlKey(Key.J, true);
            await ControllerFrames(15);
            CtlKey(Key.D, false);
            CtlKey(Key.J, false);
            await Frames(5);
            Check(Position().DistanceTo(guestStart) < .05f && State.GetProperty("bombs").GetArrayLength() == 0,
                "camera input cannot steer the guest bomber or place a bomb online");
            await KeyPress(Key.Tab);
            await KeyPress(Key.H);

            owner.SendInput(0, new PlayerInput(0, 0, A: true));
            await Task.Run(async () =>
            {
                await Task.Delay(100).ConfigureAwait(false);
                owner.SendInput(0, default);
            });
            await WaitState(s => !s.GetProperty("players")[0].GetProperty("alive").GetBoolean(),
                "the followed player is eliminated by a real server-simulated bomb", 900);
            await KeyPress(Key.H);
            Check(VisibleText(_root).Contains("Free camera · Arena") && GetViewport().GetCamera3D() == camera,
                "elimination releases the subject and keeps the camera available");
            await KeyPress(Key.H);
            await WaitState(_ => _root.ScreenName == "Results", "online Results take over from the camera", 900);
            Check(GetViewport().GetCamera3D() == battle && ReferenceEquals(_root.ActiveSession, guest),
                "the round transition restores the standard camera in the same room");
            Check(!((Control)_root.FindChild("FreeCameraGuide", true, false)!).IsVisibleInTree()
                && Godot.Input.MouseMode == Godot.Input.MouseModeEnum.Visible, "Results restore the pointer and hide the camera guide");
            await Capture("free-camera-online-results");

            Vector2 Position()
            {
                var player = State.GetProperty("players").EnumerateArray().Single(p => p.GetProperty("id").GetString() == guest.PlayerId);
                return new(player.GetProperty("x").GetSingle(), player.GetProperty("z").GetSingle());
            }
        }
        finally
        {
            CtlReleaseAll();
            _root.Navigate("Modes");
        }
    }
}
