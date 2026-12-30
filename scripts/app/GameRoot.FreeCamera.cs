using Godot;
using BlastCircuit.Arena;
using BlastCircuit.InputDevices;
using BlastCircuit.UI;
using Bomber.Client.Controls;

namespace BlastCircuit.App;

public partial class GameRoot
{
    private const string FreeCameraScreen = "FreeCamera";
    private Button? _cameraBack;
    private PanelContainer _freeCameraGuide = null!;
    private Label _freeCameraTitle = null!;
    private int _cameraSpeedStep;
    private float CameraSpeed => Mathf.Pow(2, _cameraSpeedStep);
    private (string? Subject, int Speed, bool Start, bool End, bool Playing)? _shownCameraStatus;

    private bool CanOpenFreeCamera => _session is not null && _router.Session == "Match" && LatestStage.HasValue && LatestState.HasValue;

    private void BuildFreeCameraGuide(CanvasLayer layer)
    {
        _freeCameraGuide = new PanelContainer
        {
            Name = "FreeCameraGuide", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = 1, AnchorBottom = 1,
            GrowHorizontal = Control.GrowDirection.Both, GrowVertical = Control.GrowDirection.Begin,
            OffsetLeft = -555, OffsetRight = 555, OffsetTop = -147, OffsetBottom = -20
        };
        _freeCameraGuide.AddThemeStyleboxOverride("panel", StudioTheme.Card(margin: 10, opacity: .9f));
        layer.AddChild(_freeCameraGuide);
        if(OS.HasFeature("ios"))
        {
            _cameraBack=StudioTheme.Button(layer,"Back",Back);
            _cameraBack.Visible=false;
            _cameraBack.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
            _cameraBack.OffsetTop=18;_cameraBack.OffsetBottom=80;
            _cameraBack.OffsetLeft=-90;_cameraBack.OffsetRight=90;
        }
        var column = StudioTheme.Column(_freeCameraGuide, 3);
        column.MouseFilter = Control.MouseFilterEnum.Ignore;
        _freeCameraTitle = Line("Free camera · Arena", 20, StudioTheme.Butter);
        Line("Drag / Arrows  Orbit    •    WASD  Pan    •    Scroll / Q E  Zoom    •    Tab  Subject    •    − / +  Speed    •    R  Reset    •    H  Hide    •    Esc  Back", 16, StudioTheme.Cream);
        Line("Right stick  Orbit    •    Left stick  Pan    •    Triggers  Zoom    •    Shoulders  Speed    •    D-pad ← →  Subject    ↓  Reset    ↑  Hide    •    Start  Back", 16, StudioTheme.CreamSoft);
        Line("1 / 2  Set start / end    •    Space  Play / stop    •    Gamepad  Left / top face to set, click right stick to play", 16, StudioTheme.Butter);

        Label Line(string text, int size, Color color)
        {
            var label = StudioTheme.Text(column, text, size, color);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            return label;
        }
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
        _freeCameraGuide.Visible = true;
        if(_cameraBack!=null)_cameraBack.Visible=true;
    }

    private void CloseFreeCamera()
    {
        _arena.CloseFreeCamera();
        _freeCameraGuide.Visible = false;
        if(_cameraBack!=null)_cameraBack.Visible=false;
        if (Input.MouseMode == Input.MouseModeEnum.Hidden) Input.MouseMode = Input.MouseModeEnum.Visible;
        _shownCameraStatus = null;
        _freeCameraTitle.Text = "Free camera · Arena";
    }

    private void FreeCameraInput(InputEvent input)
    {
        if (!ControllerHub.Current.HasApplicationFocus) return;
        var action = input switch
        {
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
                JoyButton.DpadLeft => CameraAction.Previous,
                JoyButton.DpadRight => CameraAction.Next,
                JoyButton.DpadUp => CameraAction.Guide,
                JoyButton.DpadDown => CameraAction.Reset,
                _ when button.IsActionPressed("ui_cancel") => CameraAction.Back,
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
            case CameraAction.Play: _arena.ToggleFreeCameraShot(); break;
            case CameraAction.Back: Back(); break;
            case CameraAction.Previous: _arena.CycleFreeCameraSubject(-1); break;
            case CameraAction.Next: _arena.CycleFreeCameraSubject(1); break;
            case CameraAction.Reset: _arena.ResetFreeCamera(); break;
            case CameraAction.Guide: _freeCameraGuide.Visible = !_freeCameraGuide.Visible; break;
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

    private enum CameraAction { None, Back, Previous, Next, Reset, Guide, Slower, Faster, MarkStart, MarkEnd, Play }

    private void UpdateFreeCamera(float delta)
    {
        var subject = _arena.FreeCameraSubject;
        var status = (subject, _cameraSpeedStep, _arena.HasShotStart, _arena.HasShotEnd, _arena.PlayingShot);
        if (_shownCameraStatus != status)
        {
            _shownCameraStatus = status;
            var framing = subject is null ? "Arena" : $"Following {subject}";
            string shot = (_arena.HasShotStart, _arena.HasShotEnd) switch
            {
                (true, true) => $"{(_arena.PlayingShot ? "Playing" : "Shot ready")} · {ArenaView.ShotSeconds / CameraSpeed:0.#} s",
                (true, false) => "Start saved · Set end",
                (false, true) => "End saved · Set start",
                _ => "Set start and end"
            };
            _freeCameraTitle.Text = $"Free camera · {framing}    •    Speed {CameraSpeed:0.###}×    •    {shot}";
        }
        if (!ControllerHub.Current.HasApplicationFocus) return;
        var orbit = new Vector2(Keys(Key.Right, Key.Left), Keys(Key.Down, Key.Up));
        var pan = new Vector2(Keys(Key.D, Key.A), Keys(Key.S, Key.W));
        float zoom = Keys(Key.Q, Key.E);
        foreach (var device in ControllerHub.Current.Devices)
        {
            if (!device.Mapped) continue;
            int id = device.Device.RuntimeId;
            var turn = Stick(id, JoyAxis.RightX, JoyAxis.RightY);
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
        _arena.AdvanceFreeCameraShot(delta);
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
