using Godot;
namespace BlastCircuit.InputDevices;

public enum MenuAction { Select, Dial, Slide }
public enum ControllerFamily { Keyboard, Xbox, Nintendo, PlayStation, Generic }

/// <summary>Canonical positions provide device labels; action choices follow each controller family.</summary>
public static class ControllerProfile
{
    public static ControllerFamily Family(string name,int vendor=0)
    {
        var n=name.ToLowerInvariant();
        if(vendor==0x057e||n.Contains("switch")||n.Contains("nintendo"))return ControllerFamily.Nintendo;
        if(vendor==0x054c||n.Contains("dualsense")||n.Contains("dualshock")||n.Contains("ps5")||n.Contains("playstation"))return ControllerFamily.PlayStation;
        if(vendor==0x045e||n.Contains("xbox")||n.Contains("xinput"))return ControllerFamily.Xbox;
        return ControllerFamily.Generic;
    }
    public static (string South,string West,string East,string Shoulder,string Start) Labels(ControllerFamily family)=>family switch
    {
        ControllerFamily.Nintendo=>("B","Y","A","L","+"),
        ControllerFamily.PlayStation=>("Cross","Square","Circle","L1","Options"),
        ControllerFamily.Xbox=>("A","X","B","LB","Menu"),
        _=>("South","West","East","L shoulder","Start")
    };
    public static JoyButton BombButton(ControllerFamily family)=>family==ControllerFamily.Nintendo?JoyButton.B:JoyButton.A;
    public static JoyButton? AlternateBombButton(ControllerFamily family)=>family==ControllerFamily.Nintendo?JoyButton.A:null;
    public static bool IsBombButton(ControllerFamily family,JoyButton button)=>button==BombButton(family)||button==AlternateBombButton(family);
    public static JoyButton CarryButton(ControllerFamily family)=>JoyButton.X;
    public static JoyButton RemoteButton(ControllerFamily family)=>family==ControllerFamily.Nintendo?JoyButton.Y:JoyButton.B;
    public static JoyButton ConfirmButton(ControllerFamily family)=>BombButton(family);
    public static JoyButton CancelButton(ControllerFamily family)=>family==ControllerFamily.Nintendo?JoyButton.A:JoyButton.B;
    public static string TriggerName(ControllerFamily family,JoyAxis axis)
    {
        bool left=axis==JoyAxis.TriggerLeft;
        return family switch
        {
            ControllerFamily.Nintendo=>left?"ZL":"ZR",ControllerFamily.PlayStation=>left?"L2":"R2",
            ControllerFamily.Xbox=>left?"LT":"RT",_=>left?"L trigger":"R trigger"
        };
    }
    public static string Menu(ControllerFamily family,bool columns=false,MenuAction action=MenuAction.Select)
    {
        bool keyboard=family==ControllerFamily.Keyboard;
        string move=keyboard?"WASD / ARROWS":"STICK / D-PAD";
        string adjust=action==MenuAction.Select?"":keyboard?"   A / D  ADJUST":"   Left / Right  ADJUST";
        string next=keyboard?"   TAB  NEXT":"";
        string confirm=action==MenuAction.Slide?"":keyboard?"   ENTER  CONFIRM":$"   {ButtonName(family,ConfirmButton(family))}  CONFIRM";
        string back=keyboard?"ESC":ButtonName(family,CancelButton(family));
        string panels=columns&&!keyboard?$"   {ButtonName(family,JoyButton.LeftShoulder)} / {ButtonName(family,JoyButton.RightShoulder)}  PANEL":"";
        string primary=keyboard?"":$"   {ButtonName(family,JoyButton.Start)}  PRIMARY";
        return $"{move}  SELECT{adjust}{next}{confirm}   {back}  BACK{panels}{primary}";
    }
    public static string ButtonName(ControllerFamily family,JoyButton button)
    {
        var p=Labels(family);
        return button switch
        {
            JoyButton.A=>p.South,JoyButton.B=>p.East,JoyButton.X=>p.West,
            JoyButton.Y=>family==ControllerFamily.PlayStation?"Triangle":family==ControllerFamily.Nintendo?"X":"Y",
            JoyButton.LeftShoulder=>p.Shoulder,JoyButton.RightShoulder=>family==ControllerFamily.PlayStation?"R1":family==ControllerFamily.Nintendo?"R":"RB",
            JoyButton.Start=>p.Start,
            JoyButton.LeftStick=>family==ControllerFamily.PlayStation?"L3":"L stick",JoyButton.RightStick=>family==ControllerFamily.PlayStation?"R3":"R stick",
            JoyButton.Back=>family switch {ControllerFamily.Nintendo=>"-",ControllerFamily.PlayStation=>"Create",ControllerFamily.Xbox=>"View",_=>"Back"},
            JoyButton.Misc1=>family switch {ControllerFamily.Nintendo=>"Capture",ControllerFamily.PlayStation=>"Mic",ControllerFamily.Xbox=>"Share",_=>"Misc"},
            >= JoyButton.Paddle1 and <= JoyButton.Paddle4=>"Paddle "+(button-JoyButton.Paddle1+1),
            JoyButton.Touchpad=>"Touchpad",_=>button.ToString()
        };
    }
}
