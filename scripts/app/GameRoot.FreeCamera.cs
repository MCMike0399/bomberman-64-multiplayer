using Godot;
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
    private string? _shownCameraSubject;

    private bool CanOpenFreeCamera => _session is not null && _router.Session == "Match" && LatestStage.HasValue && LatestState.HasValue;

    private void BuildFreeCameraGuide(CanvasLayer layer)
    {
        _freeCameraGuide = new PanelContainer
        {
            Name = "FreeCameraGuide", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
            AnchorLeft = .5f, AnchorRight = .5f, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -510, OffsetRight = 510, OffsetTop = -106, OffsetBottom = -20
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
        Line("Drag / Arrows  Orbit     •     WASD  Pan     •     Scroll / Q E  Zoom     •     Tab  Subject     •     R  Reset     •     H  Hide     •     Esc  Back", 16, StudioTheme.Cream);
        Line("Right stick  Orbit     •     Left stick  Pan     •     Triggers  Zoom     •     D-pad ← →  Subject    ↓  Reset    ↑  Hide     •     Start  Back", 16, StudioTheme.CreamSoft);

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
        _shownCameraSubject = null;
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
                Key.H => CameraAction.Guide,
                _ => CameraAction.None
            },
            InputEventJoypadButton { Pressed: true } button => button.ButtonIndex switch
            {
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
            case CameraAction.Back: Back(); break;
            case CameraAction.Previous: _arena.CycleFreeCameraSubject(-1); break;
            case CameraAction.Next: _arena.CycleFreeCameraSubject(1); break;
            case CameraAction.Reset: _arena.ResetFreeCamera(); break;
            case CameraAction.Guide: _freeCameraGuide.Visible = !_freeCameraGuide.Visible; break;
            default:
                if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
                    _arena.MoveFreeCamera(-motion.ScreenRelative * .006f, Vector2.Zero, 0);
                else if (input is InputEventMouseButton { Pressed: true } wheel &&
                    wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                    _arena.MoveFreeCamera(Vector2.Zero, Vector2.Zero, wheel.ButtonIndex == MouseButton.WheelUp ? -.16f : .16f);
                else return;
                break;
        }
        GetViewport().SetInputAsHandled();
    }

    private enum CameraAction { None, Back, Previous, Next, Reset, Guide }

    private void UpdateFreeCamera(float delta)
    {
        var subject = _arena.FreeCameraSubject;
        if (_shownCameraSubject != subject)
        {
            _shownCameraSubject = subject;
            _freeCameraTitle.Text = subject is null ? "Free camera · Arena" : $"Free camera · Following {subject}";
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
