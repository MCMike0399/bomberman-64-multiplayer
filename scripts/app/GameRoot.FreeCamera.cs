using Godot;
using BlastCircuit.Arena;
using BlastCircuit.InputDevices;
using BlastCircuit.UI;
using Bomber.Client.Controls;

namespace BlastCircuit.App;

public partial class GameRoot
{
    private const string FreeCameraScreen = "FreeCamera";
    private static readonly Color FrameLine = new(StudioTheme.Cream, .7f), FrameShade = new(StudioTheme.Night, .5f);
    private HBoxContainer? _cameraTouchBar;
    private Button? _cameraTouchLive;
    private PanelContainer _freeCameraGuide = null!, _cameraMatchBadge = null!;
    private Label _freeCameraTitle = null!, _cameraMatchState = null!, _cameraSpeedText = null!, _cameraShotText = null!;
    private HBoxContainer _cameraControls = null!;
    private Control _cameraFrame = null!;
    private CameraFrame _cameraFrameMode;
    private int _cameraSpeedStep;
    private bool _waitForCameraNeutral;
    private int? _clickedStick, _shotInterruptedByStick;
    private float CameraSpeed => Mathf.Pow(2, _cameraSpeedStep);
    private CameraStatus? _shownCameraStatus;
    private ControllerFamily _cameraFamily;

    private enum CameraFrame { Off, Thirds, Vertical }
    private readonly record struct CameraStatus(string? Subject, int Speed, bool Start, bool End, bool Playing,
        bool Live, bool CanToggle, CameraFrame Frame, ControllerFamily Family, bool Touch);
    private readonly record struct CameraControl(string Verb, params string[] Keys);

    private bool CanOpenFreeCamera => _session is not null && _router.Session == "Match" && LatestStage.HasValue && LatestState.HasValue;

    private void BuildFreeCameraGuide(CanvasLayer layer)
    {
        _cameraFrame = new Control { Name = "FreeCameraFrame", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _cameraFrame.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _cameraFrame.Draw += DrawCameraFrame;
        layer.AddChild(_cameraFrame);
        _freeCameraGuide = new PanelContainer
        {
            Name = "FreeCameraGuide", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = 1, AnchorBottom = 1,
            GrowHorizontal = Control.GrowDirection.Both, GrowVertical = Control.GrowDirection.Begin,
            OffsetTop = -20, OffsetBottom = -20, CustomMinimumSize = new(1120, 0)
        };
        _freeCameraGuide.AddThemeStyleboxOverride("panel", StudioTheme.Card(margin: 14, opacity: .92f));
        layer.AddChild(_freeCameraGuide);
        if (OS.HasFeature("ios"))
        {
            _cameraTouchBar = StudioTheme.Row(layer, 14);
            _cameraTouchBar.Visible = false;
            _cameraTouchBar.MouseFilter = Control.MouseFilterEnum.Ignore;
            _cameraTouchBar.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
            _cameraTouchBar.GrowHorizontal = Control.GrowDirection.Both;
            _cameraTouchBar.OffsetTop = 18; _cameraTouchBar.OffsetBottom = 80;
            StudioTheme.Button(_cameraTouchBar, "Back", Back).CustomMinimumSize = new(180, 62);
            _cameraTouchLive = StudioTheme.Button(_cameraTouchBar, "Play match", ToggleCameraLive);
            _cameraTouchLive.CustomMinimumSize = new(220, 62);
        }
        var column = StudioTheme.Column(_freeCameraGuide, 10);
        column.MouseFilter = Control.MouseFilterEnum.Ignore;
        var status = StudioTheme.Row(column, 22);
        status.Alignment = BoxContainer.AlignmentMode.Center;
        status.MouseFilter = Control.MouseFilterEnum.Ignore;
        _freeCameraTitle = StudioTheme.Text(status, "Free camera · Arena", 22, StudioTheme.Butter);
        _cameraMatchBadge = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        status.AddChild(_cameraMatchBadge);
        _cameraMatchState = StudioTheme.Text(_cameraMatchBadge, "", 17, StudioTheme.Ink);
        _cameraSpeedText = StudioTheme.Text(status, "", 18);
        _cameraShotText = StudioTheme.Text(status, "", 18);
        _cameraControls = StudioTheme.Row(column, 44);
        _cameraControls.Alignment = BoxContainer.AlignmentMode.Center;
        _cameraControls.MouseFilter = Control.MouseFilterEnum.Ignore;
    }

    private void RefreshFreeCameraGuide()
    {
        var family = _cameraFamily;
        var status = new CameraStatus(_arena.FreeCameraSubject, _cameraSpeedStep, _arena.HasShotStart, _arena.HasShotEnd,
            _arena.PlayingShot, FreeCameraLive, CanToggleCameraLive, _cameraFrameMode, family,
            family == ControllerFamily.Keyboard && ControllerHub.Current.TouchMode);
        if (_shownCameraStatus == status) return;
        var previous = _shownCameraStatus;
        _shownCameraStatus = status;
        _freeCameraTitle.Text = status.Subject is null ? "Free camera · Arena" : $"Free camera · Following {status.Subject}";
        _cameraMatchState.Text = !status.Live ? "Match frozen" : status.CanToggle ? "Match live" : "Online match live";
        var badge = StudioTheme.Panel(status.Live ? StudioTheme.Sage : StudioTheme.Sand, border: 0, radius: 10, margin: 12);
        badge.ContentMarginTop = badge.ContentMarginBottom = 2;
        _cameraMatchBadge.AddThemeStyleboxOverride("panel", badge);
        _cameraSpeedText.Text = $"Speed {CameraSpeed:0.###}×";
        _cameraShotText.Text = (status.Start, status.End) switch
        {
            (true, true) => $"{(status.Playing ? "Playing" : "Shot ready")} · {ArenaView.ShotSeconds / CameraSpeed:0.#} s",
            (true, false) => "Start saved · Set end",
            (false, true) => "End saved · Set start",
            _ => "Set start and end"
        };
        if (previous is { } last && last.Family == status.Family && last.Touch == status.Touch &&
            last.Playing == status.Playing && last.Live == status.Live && last.CanToggle == status.CanToggle &&
            last.Frame == status.Frame) return;

        string live = status.Live ? "Freeze match" : "Play match";
        if (_cameraTouchLive != null)
        {
            _cameraTouchLive.Text = live;
            _cameraTouchLive.Visible = status.Touch && status.CanToggle;
        }
        foreach (var child in _cameraControls.GetChildren())
        {
            _cameraControls.RemoveChild(child);
            child.QueueFree();
        }
        if (status.Touch)
        {
            CameraControls("Camera", 1, new CameraControl("Orbit", "Drag"));
            StudioTheme.Text(_cameraControls, "Connect a keyboard or controller to pan, zoom and save shots.", 17, StudioTheme.CreamSoft);
            return;
        }
        string play = status.Playing ? "Stop shot" : "Play shot";
        string frame = "Guides: " + status.Frame switch { CameraFrame.Thirds => "Thirds", CameraFrame.Vertical => "9:16", _ => "Off" };
        // Grids fill row by row.
        if (family == ControllerFamily.Keyboard)
        {
            CameraControls("Camera", 2, new("Orbit", "Drag", "Arrows"), new("Next player", "Tab"),
                new("Pan", "WASD"), new("Speed", "−", "+"), new("Zoom", "Scroll", "Q", "E"), new("Reset view", "R"));
            CameraControls("Shot", 1, new("Start angle", "1"), new("End angle", "2"), new(play, "Space"));
            CameraControl[] view = [new(frame, "G"), new("Hide guide", "H"), new("Back", "Esc")];
            CameraControls("View", 2, status.CanToggle ? [new(live, "P"), .. view] : view);
        }
        else
        {
            string Pad(JoyButton button) => ControllerProfile.ButtonName(family, button);
            CameraControls("Camera", 2, new("Orbit", "R stick"), new("Player", "D-pad left", "right"),
                new("Pan", "L stick"), new("Speed", Pad(JoyButton.LeftShoulder), Pad(JoyButton.RightShoulder)),
                new("Zoom", ControllerProfile.TriggerName(family, JoyAxis.TriggerLeft), ControllerProfile.TriggerName(family, JoyAxis.TriggerRight)),
                new("Reset view", "D-pad down"));
            CameraControls("Shot", 1, new("Start angle", Pad(JoyButton.X)), new("End angle", Pad(JoyButton.Y)),
                new(play, family == ControllerFamily.PlayStation ? "R3" : "Click R stick"));
            CameraControl[] view = [new(frame, Pad(JoyButton.Back)), new("Hide guide", "D-pad up"), new("Back", Pad(JoyButton.Start))];
            CameraControls("View", 2, status.CanToggle ? [new(live, Pad(ControllerProfile.ConfirmButton(family))), .. view] : view);
        }
    }

    private void CameraControls(string title, int columns, params CameraControl[] controls)
    {
        var group = StudioTheme.Column(_cameraControls, 5);
        group.MouseFilter = Control.MouseFilterEnum.Ignore;
        StudioTheme.Text(group, title, 16, StudioTheme.Butter).HorizontalAlignment = HorizontalAlignment.Center;
        var grid = new GridContainer { Columns = columns * 2, MouseFilter = Control.MouseFilterEnum.Ignore };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 6);
        group.AddChild(grid);
        foreach (var control in controls)
        {
            var keys = StudioTheme.Row(grid, 5);
            keys.Alignment = BoxContainer.AlignmentMode.End;
            keys.MouseFilter = Control.MouseFilterEnum.Ignore;
            foreach (string key in control.Keys)
            {
                if (keys.GetChildCount() > 0) StudioTheme.Text(keys, "/", 15, StudioTheme.Muted);
                keys.AddChild(PromptBar.Keycap(key, 15, paper: true));
            }
            StudioTheme.Text(grid, control.Verb, 17).CustomMinimumSize = new(64, 0);
        }
    }

    private void DrawCameraFrame()
    {
        var size = _cameraFrame.Size;
        if (_cameraFrameMode == CameraFrame.Thirds)
        {
            for (int i = 1; i < 3; i++)
            {
                Line(new(size.X * i / 3, 0), new(size.X * i / 3, size.Y));
                Line(new(0, size.Y * i / 3), new(size.X, size.Y * i / 3));
            }
        }
        else if (_cameraFrameMode == CameraFrame.Vertical)
        {
            float width = Mathf.Min(size.X, size.Y * 9 / 16), left = (size.X - width) / 2, right = left + width;
            _cameraFrame.DrawRect(new Rect2(0, 0, left, size.Y), FrameShade);
            _cameraFrame.DrawRect(new Rect2(right, 0, size.X - right, size.Y), FrameShade);
            Line(new(left, 0), new(left, size.Y));
            Line(new(right, 0), new(right, size.Y));
        }

        void Line(Vector2 from, Vector2 to)
        {
            _cameraFrame.DrawLine(from, to, FrameShade, 4);
            _cameraFrame.DrawLine(from, to, FrameLine, 1.5f);
        }
    }

    private void SetFreeCameraGuideVisible(bool visible)
    {
        _freeCameraGuide.Visible = visible;
        if (_cameraTouchBar != null) _cameraTouchBar.Visible = visible;
        ShowCameraMarks(visible);
    }

    private void ShowCameraMarks(bool visible)
    {
        _cameraFrame.Visible = visible && _cameraFrameMode != CameraFrame.Off;
        _cameraFrame.QueueRedraw();
    }

    private void OpenFreeCamera()
    {
        if (ScreenName != "Pause" || !CanOpenFreeCamera) return;
        _uiAudio.MenuConfirm();
        _router.ShowOverlay(FreeCameraScreen);
        ScreenName = FreeCameraScreen;
        _menu.Visible = false;
        GetViewport().GuiReleaseFocus();
        _arena.OpenFreeCamera();
        _cameraFamily = ControllerHub.Current.ActiveFamily;
        RefreshFreeCameraGuide();
        SetFreeCameraGuideVisible(true);
    }

    private void CloseFreeCamera()
    {
        _clickedStick = _shotInterruptedByStick = null;
        _waitForCameraNeutral = false;
        _arena.CloseFreeCamera();
        SetFreeCameraGuideVisible(false);
        if (Input.MouseMode == Input.MouseModeEnum.Hidden) Input.MouseMode = Input.MouseModeEnum.Visible;
    }

    private void FreeCameraInput(InputEvent input)
    {
        if (!ControllerHub.Current.HasApplicationFocus) return;
        // Handled camera events stop here before the controller hub can update its prompts.
        if (input is InputEventJoypadButton { Pressed: true } or InputEventJoypadMotion { AxisValue: > .35f or < -.35f })
            _cameraFamily = ControllerHub.Current.Devices.FirstOrDefault(d => d.Device.RuntimeId == input.Device)?.Family
                ?? ControllerFamily.Generic;
        else if (input is InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true })
            _cameraFamily = ControllerFamily.Keyboard;

        var action = input switch
        {
            InputEventScreenTouch { Pressed: true, Canceled: false } when !_freeCameraGuide.Visible => CameraAction.Guide,
            InputEventKey { Pressed: true, Echo: false, AltPressed: false, CtrlPressed: false, MetaPressed: false } key => key.Keycode switch
            {
                Key.Escape => CameraAction.Back,
                Key.Tab => key.ShiftPressed ? CameraAction.Previous : CameraAction.Next,
                Key.R => CameraAction.Reset,
                Key.Minus or Key.KpSubtract => CameraAction.Slower,
                Key.Equal or Key.Plus or Key.KpAdd => CameraAction.Faster,
                Key.Key1 => CameraAction.MarkStart,
                Key.Key2 => CameraAction.MarkEnd,
                Key.Space => CameraAction.Play,
                Key.H => CameraAction.Guide,
                Key.P => CameraAction.Live,
                Key.G => CameraAction.Frame,
                _ => CameraAction.None
            },
            InputEventJoypadButton { Pressed: true } button => button.ButtonIndex switch
            {
                JoyButton.LeftShoulder => CameraAction.Slower,
                JoyButton.RightShoulder => CameraAction.Faster,
                JoyButton.X => CameraAction.MarkStart,
                JoyButton.Y => CameraAction.MarkEnd,
                JoyButton.RightStick => CameraAction.Play,
                JoyButton.Start => CameraAction.Back,
                JoyButton.Back => CameraAction.Frame,
                JoyButton.DpadLeft => CameraAction.Previous,
                JoyButton.DpadRight => CameraAction.Next,
                JoyButton.DpadUp => CameraAction.Guide,
                JoyButton.DpadDown => CameraAction.Reset,
                _ when button.IsActionPressed("ui_cancel") => CameraAction.Back,
                _ when button.IsActionPressed("ui_accept") => CameraAction.Live,
                _ => CameraAction.None
            },
            _ => CameraAction.None
        };
        switch (action)
        {
            case CameraAction.Slower: _cameraSpeedStep = Math.Max(-3, _cameraSpeedStep - 1); break;
            case CameraAction.Faster: _cameraSpeedStep = Math.Min(1, _cameraSpeedStep + 1); break;
            case CameraAction.MarkStart: _arena.MarkFreeCamera(start: true); break;
            case CameraAction.MarkEnd: _arena.MarkFreeCamera(start: false); break;
            case CameraAction.Play:
                if (input is InputEventJoypadButton click)
                {
                    _clickedStick = click.Device;
                    // The tilt just before a stop click may already have stopped playback.
                    if (_shotInterruptedByStick == click.Device) break;
                }
                _shotInterruptedByStick = null;
                _arena.ToggleFreeCameraShot();
                _waitForCameraNeutral = _arena.PlayingShot;
                break;
            case CameraAction.Back: Back(); break;
            case CameraAction.Previous: _arena.CycleFreeCameraSubject(-1); break;
            case CameraAction.Next: _arena.CycleFreeCameraSubject(1); break;
            case CameraAction.Reset: _arena.ResetFreeCamera(); break;
            case CameraAction.Guide: SetFreeCameraGuideVisible(!_freeCameraGuide.Visible); break;
            case CameraAction.Live: ToggleCameraLive(); break;
            case CameraAction.Frame:
                _cameraFrameMode = (CameraFrame)(((int)_cameraFrameMode + 1) % 3);
                ShowCameraMarks(true);
                break;
            default:
                if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
                    _arena.MoveFreeCamera(-motion.ScreenRelative * (.006f * CameraSpeed), Vector2.Zero, 0);
                else if (input is InputEventMouseButton { Pressed: true } wheel &&
                    wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                    _arena.MoveFreeCamera(Vector2.Zero, Vector2.Zero, CameraSpeed * (wheel.ButtonIndex == MouseButton.WheelUp ? -.16f : .16f));
                else return;
                break;
        }
        GetViewport().SetInputAsHandled();
    }

    private enum CameraAction { None, Back, Previous, Next, Reset, Guide, Slower, Faster, MarkStart, MarkEnd, Play, Live, Frame }

    private void UpdateFreeCamera(float delta)
    {
        RefreshFreeCameraGuide();
        if (!ControllerHub.Current.HasApplicationFocus) return;
        var orbit = new Vector2(Keys(Key.Right, Key.Left), Keys(Key.Down, Key.Up));
        var pan = new Vector2(Keys(Key.D, Key.A), Keys(Key.S, Key.W));
        float zoom = Keys(Key.Q, Key.E);
        int? turningStick = null;
        foreach (var device in ControllerHub.Current.Devices)
        {
            if (!device.Mapped) continue;
            int id = device.Device.RuntimeId;
            var turn = Stick(id, JoyAxis.RightX, JoyAxis.RightY);
            if (_clickedStick == id)
            {
                // Ignore thumb movement through the whole click, including release off center.
                if (!Input.IsJoyButtonPressed(id, JoyButton.RightStick) && turn == Vector2.Zero)
                    _clickedStick = null;
                turn = Vector2.Zero;
            }
            if (turn != Vector2.Zero) turningStick = id;
            turn.X = -turn.X;
            // Give fine framing more travel near center while preserving full-speed orbit.
            turn *= .35f + .65f * turn.Length();
            var move = Stick(id, JoyAxis.LeftX, JoyAxis.LeftY);
            float trigger = Trigger(id, JoyAxis.TriggerLeft) - Trigger(id, JoyAxis.TriggerRight);
            if (turn == Vector2.Zero && move == Vector2.Zero && trigger == 0) continue;
            orbit = (orbit + turn).LimitLength();
            pan = (pan + move).LimitLength();
            zoom = Mathf.Clamp(zoom + trigger, -1, 1);
            break;
        }
        delta *= CameraSpeed;
        if (_shotInterruptedByStick != turningStick) _shotInterruptedByStick = null;
        // A shot can start while a pan key or zoom trigger is still down.
        _waitForCameraNeutral = _waitForCameraNeutral && _arena.PlayingShot &&
            (orbit != Vector2.Zero || pan != Vector2.Zero || zoom != 0);
        _arena.AdvanceFreeCameraShot(delta);
        if (_waitForCameraNeutral) return;
        if (_arena.PlayingShot && orbit != Vector2.Zero) _shotInterruptedByStick = turningStick;
        _arena.MoveFreeCamera(orbit * (1.9f * delta), pan * (.65f * delta), zoom * (1.8f * delta));
    }

    private static float Keys(Key positive, Key negative) =>
        (Input.IsKeyPressed(positive) ? 1 : 0) - (Input.IsKeyPressed(negative) ? 1 : 0);

    private static Vector2 Stick(int device, JoyAxis x, JoyAxis y)
    {
        var stick = InputPolicy.AnalogStick(Input.GetJoyAxis(device, x), Input.GetJoyAxis(device, y));
        return new Vector2(stick.X, stick.Y);
    }

    private static float Trigger(int device, JoyAxis axis) =>
        Mathf.Max(0, (Input.GetJoyAxis(device, axis) - .12f) / .88f);
}
