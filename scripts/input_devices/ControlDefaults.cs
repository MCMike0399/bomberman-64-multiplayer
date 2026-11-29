using Godot;
using Bomber.Client.Controls;
namespace BlastCircuit.InputDevices;

/// <summary>Factory bindings and the inputs no gameplay action may take.</summary>
/// <remarks>
/// Defaults reproduce the documented control table exactly. Reserved inputs keep a way out of every
/// screen: Esc and pad Start/Back/Guide pause or leave, F3/F11 are global shortcuts, Delete and pad
/// Back clear a slot while capturing, and Cmd/Win belongs to the OS. The D-pad always moves on pads.
/// </remarks>
public static class ControlDefaults
{
    public static ControlBindings Create()=>new(Defaults,IsReserved);

    public static IReadOnlyList<InputBinding> Defaults(BindingScheme scheme,BindingAction action)=>scheme switch
    {
        BindingScheme.Keyboard1=>action switch
        {
            BindingAction.Up=>[Key(Godot.Key.W)],BindingAction.Down=>[Key(Godot.Key.S)],
            BindingAction.Left=>[Key(Godot.Key.A)],BindingAction.Right=>[Key(Godot.Key.D)],
            BindingAction.Bomb=>[Key(Godot.Key.J),Mouse(MouseButton.Left)],
            BindingAction.Carry=>[Key(Godot.Key.K),Mouse(MouseButton.Right)],
            BindingAction.Aim=>[Key(Godot.Key.L),Key(Godot.Key.Shift)],
            BindingAction.Remote=>[Key(Godot.Key.I),Key(Godot.Key.R)],
            _=>[Key(Godot.Key.O)]
        },
        BindingScheme.Keyboard2=>action switch
        {
            BindingAction.Up=>[Key(Godot.Key.Up)],BindingAction.Down=>[Key(Godot.Key.Down)],
            BindingAction.Left=>[Key(Godot.Key.Left)],BindingAction.Right=>[Key(Godot.Key.Right)],
            BindingAction.Bomb=>[Key(Godot.Key.N),Key(Godot.Key.Enter),Key(Godot.Key.Kp0)],
            BindingAction.Carry=>[Key(Godot.Key.M),Key(Godot.Key.Kp1)],
            BindingAction.Aim=>[Key(Godot.Key.Ctrl)],
            BindingAction.Remote=>[Key(Godot.Key.Comma),Key(Godot.Key.Backspace),Key(Godot.Key.Kp2)],
            _=>[Key(Godot.Key.Period),Key(Godot.Key.Kp3)]
        },
        _=>PadDefaults(ControlPrompts.Family(scheme),action)
    };

    private static IReadOnlyList<InputBinding> PadDefaults(ControllerFamily family,BindingAction action)=>action switch
    {
        BindingAction.Bomb=>ControllerProfile.AlternateBombButton(family) is {} alternate
            ?[Pad(ControllerProfile.BombButton(family)),Pad(alternate)]:[Pad(ControllerProfile.BombButton(family))],
        BindingAction.Carry=>[Pad(JoyButton.LeftShoulder),Pad(ControllerProfile.CarryButton(family))],
        BindingAction.Aim=>[Trigger(JoyAxis.TriggerRight)],
        BindingAction.Remote=>[Pad(ControllerProfile.RemoteButton(family))],
        BindingAction.Stop=>[Pad(JoyButton.RightShoulder)],
        _=>[]
    };

    public static bool IsReserved(BindingScheme scheme,InputBinding binding)=>binding.Source switch
    {
        BindingSource.Key=>(Godot.Key)binding.Code is Godot.Key.Escape or Godot.Key.F3 or Godot.Key.F11 or Godot.Key.Delete or Godot.Key.Meta,
        BindingSource.Mouse=>(MouseButton)binding.Code is not (MouseButton.Left or MouseButton.Right or MouseButton.Middle or MouseButton.Xbutton1 or MouseButton.Xbutton2),
        BindingSource.PadButton=>binding.Code is < 0 or > (long)JoyButton.Touchpad||(JoyButton)binding.Code is JoyButton.Back or JoyButton.Guide or JoyButton.Start
            or JoyButton.DpadUp or JoyButton.DpadDown or JoyButton.DpadLeft or JoyButton.DpadRight,
        _=>(JoyAxis)binding.Code is not (JoyAxis.TriggerLeft or JoyAxis.TriggerRight)
    };

    public static InputBinding Key(Key key)=>new(BindingSource.Key,(long)key);
    public static InputBinding Mouse(MouseButton button)=>new(BindingSource.Mouse,(long)button);
    public static InputBinding Pad(JoyButton button)=>new(BindingSource.PadButton,(long)button);
    public static InputBinding Trigger(JoyAxis axis)=>new(BindingSource.PadTrigger,(long)axis);
}
