using Godot;
using Bomber.Client.Controls;
using Bomber.Game.Matches;
namespace BlastCircuit.InputDevices;

/// <summary>Engine input adapter. Every device produces the same authority-owned commands.</summary>
public static class PlayerControls
{
    public static PlayerInput Read(int seat,int humanCount=2,bool latchedBombCarry=false)=>ControllerHub.Current.Read(seat,latchedBombCarry);
    /// <summary>Held state for a shared-keyboard seat, sampled from physical keys and (seat one) mouse buttons.</summary>
    internal static PlayerInput Keyboard(int seat)
    {
        if(seat is not (0 or 1))return default;
        var map=ControllerHub.Current.Controls;var scheme=Scheme(seat);
        bool Down(BindingAction action)=>map[scheme,action].Any(IsDown);
        return new((Down(BindingAction.Right)?1:0)-(Down(BindingAction.Left)?1:0),(Down(BindingAction.Down)?1:0)-(Down(BindingAction.Up)?1:0),
            Down(BindingAction.Bomb),Down(BindingAction.Carry),Down(BindingAction.Remote),Stop:Down(BindingAction.Stop));
    }
    /// <summary>Whether a keyboard seat's action uses this key or mouse button; drives sub-frame tap edges.</summary>
    internal static bool Bound(int seat,BindingAction action,InputBinding binding)=>seat is 0 or 1&&ControllerHub.Current.Controls.Contains(Scheme(seat),action,binding);
    private static BindingScheme Scheme(int seat)=>seat==0?BindingScheme.Keyboard1:BindingScheme.Keyboard2;
    private static bool IsDown(InputBinding binding)=>binding.Source switch
    {
        BindingSource.Key=>ControllerHub.Current.GameplayKeyDown((Key)binding.Code),
        BindingSource.Mouse=>!ControllerHub.Current.TouchMode&&Input.IsMouseButtonPressed((MouseButton)binding.Code),
        _=>false
    };
}
