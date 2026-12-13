using Godot;
using Bomber.Client.Controls;
namespace BlastCircuit.InputDevices;

/// <summary>Player-facing names for the current bindings, so every prompt follows a remap.</summary>
public static class ControlPrompts
{
    private static ControlBindings Map=>ControllerHub.Current.Controls;

    public static BindingScheme Scheme(ControllerFamily family,int keyboardSeat=0)=>family switch
    {
        ControllerFamily.Keyboard=>keyboardSeat==1?BindingScheme.Keyboard2:BindingScheme.Keyboard1,
        ControllerFamily.Xbox=>BindingScheme.Xbox,ControllerFamily.Nintendo=>BindingScheme.Nintendo,
        ControllerFamily.PlayStation=>BindingScheme.PlayStation,_=>BindingScheme.Generic
    };

    public static ControllerFamily Family(BindingScheme scheme)=>scheme switch
    {
        BindingScheme.Keyboard1 or BindingScheme.Keyboard2=>ControllerFamily.Keyboard,
        BindingScheme.Xbox=>ControllerFamily.Xbox,BindingScheme.Nintendo=>ControllerFamily.Nintendo,
        BindingScheme.PlayStation=>ControllerFamily.PlayStation,_=>ControllerFamily.Generic
    };

    public static string SchemeName(BindingScheme scheme)=>scheme switch
    {
        BindingScheme.Keyboard1=>"Keyboard 1",BindingScheme.Keyboard2=>"Keyboard 2",BindingScheme.Xbox=>"Xbox",
        BindingScheme.Nintendo=>"Switch",BindingScheme.PlayStation=>"PlayStation",_=>"Other gamepad"
    };

    public static string ActionName(BindingAction action)=>action switch
    {
        BindingAction.Up=>"Move up",BindingAction.Down=>"Move down",BindingAction.Left=>"Move left",BindingAction.Right=>"Move right",
        BindingAction.Bomb=>"Bomb / throw",BindingAction.Carry=>"Carry / pump",
        BindingAction.Remote=>"Detonate",_=>"Stop kick"
    };

    /// <summary>Up to <paramref name="max"/> bound inputs, joined as " / " for <see cref="UI.PromptBar"/>; "Unbound" when empty.</summary>
    public static string Names(BindingScheme scheme,BindingAction action,int max=1)
    {
        if(ControllerHub.Current.TouchMode&&scheme==BindingScheme.Keyboard1)return action.ToString();
        var names=Map[scheme,action].Where(binding=>binding.Source!=BindingSource.Mouse||!OS.HasFeature("ios")||(!ControllerHub.Current.TouchMode&&binding.Code==(long)MouseButton.Left)).Take(max).Select(binding=>Label(binding,Family(scheme))).ToArray();
        return names.Length==0?"Unbound":string.Join(" / ",names);
    }

    /// <summary>Keyboard movement as one word when possible ("WASD", "Arrows"); pads always use the stick and D-pad.</summary>
    public static string Move(BindingScheme scheme)
    {
        if(ControllerHub.Current.TouchMode&&scheme==BindingScheme.Keyboard1)return "the stick";
        if(!ControlBindings.IsKeyboard(scheme))return "the stick / D-pad";
        var keys=new[]{BindingAction.Up,BindingAction.Left,BindingAction.Down,BindingAction.Right}.Select(a=>Map[scheme,a].FirstOrDefault()).ToArray();
        if(keys.SequenceEqual(new[]{Godot.Key.Up,Godot.Key.Left,Godot.Key.Down,Godot.Key.Right}.Select(ControlDefaults.Key)))return "Arrows";
        var labels=keys.Select(k=>k==default?"?":Label(k,ControllerFamily.Keyboard)).ToArray();
        return labels.All(l=>l.Length==1)?string.Concat(labels):string.Join(" ",labels);
    }

    public static string Pointer(BindingScheme scheme)=>scheme switch
    {
        BindingScheme.Keyboard1=>OS.HasFeature("ios")?(ControllerHub.Current.TouchMode?"":"trackpad"):"mouse / trackpad",
        BindingScheme.Keyboard2=>"",
        _=>"right stick"
    };

    /// <summary>The battle footer uses up to two bindings per action.</summary>
    public static string Actions(ControllerFamily family,int keyboardSeat=0,bool latchedBombCarry=true)
    {
        var scheme=Scheme(family,keyboardSeat);int max=scheme==BindingScheme.Keyboard2?1:2;
        string Part(BindingAction action,string word)=>$"{Names(scheme,action,max).ToUpperInvariant()}  {word}";
        var parts=new List<string> {Part(BindingAction.Bomb,latchedBombCarry?"BOMB / THROW":"BOMB"),
            Part(BindingAction.Carry,latchedBombCarry?"CARRY / PUMP":"CARRY")};
        if(Pointer(scheme) is {Length:>0} pointer)parts.Add(pointer.ToUpperInvariant()+"  AIM");
        parts.Add(Part(BindingAction.Remote,"REMOTE"));parts.Add(Part(BindingAction.Stop,"STOP"));
        return string.Join("   ",parts);
    }

    public static string Label(InputBinding binding,ControllerFamily family)=>binding.Source switch
    {
        BindingSource.Key=>KeyLabel((Key)binding.Code),
        BindingSource.Mouse=>(MouseButton)binding.Code switch
        {MouseButton.Left=>"Left click",MouseButton.Right=>"Right click",MouseButton.Middle=>"Middle click",MouseButton.Xbutton1=>"Mouse 4",MouseButton.Xbutton2=>"Mouse 5",var b=>"Mouse "+(long)b},
        BindingSource.PadButton=>ControllerProfile.ButtonName(family,(JoyButton)binding.Code),
        _=>ControllerProfile.TriggerName(family,(JoyAxis)binding.Code)
    };

    private static string KeyLabel(Key key)
    {
        string? named=key switch
        {
            Godot.Key.Shift=>"Shift",Godot.Key.Ctrl=>"Ctrl",Godot.Key.Alt=>OperatingSystem.IsMacOS()?"Option":"Alt",Godot.Key.Enter=>"Enter",
            Godot.Key.KpEnter=>"Num Enter",Godot.Key.Backspace=>"Backspace",Godot.Key.Space=>"Space",Godot.Key.Tab=>"Tab",Godot.Key.Capslock=>"Caps Lock",
            Godot.Key.Up=>"Up",Godot.Key.Down=>"Down",Godot.Key.Left=>"Left",Godot.Key.Right=>"Right",Godot.Key.Comma=>",",Godot.Key.Period=>".",
            >= Godot.Key.Kp0 and <= Godot.Key.Kp9=>"Num "+(key-Godot.Key.Kp0),_=>null
        };
        if(named!=null)return named;
        // Physical codes are stable across layouts; show the key cap the player's layout prints there.
        var printed=OS.HasFeature("ios")||DisplayServer.GetName()=="headless"?key:DisplayServer.KeyboardGetLabelFromPhysical(key);
        string text=OS.GetKeycodeString(printed==Godot.Key.None?key:printed);
        return text.Length==0?OS.GetKeycodeString(key):text;
    }
}
