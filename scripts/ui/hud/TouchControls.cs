using Bomber.Client.Controls;
using BlastCircuit.InputDevices;
using Godot;
using ActionButton = Bomber.Client.Controls.TouchPad.Button;

namespace BlastCircuit.UI.Hud;

public partial class TouchControls : Control
{
    private readonly TouchPad _pad = ControllerHub.Current.Touch;
    private static readonly ActionButton[] Buttons = Enum.GetValues<ActionButton>();
    private Vector2 Center(ActionButton button) => button switch
    {
        ActionButton.Move => new(224,Size.Y-242),
        ActionButton.Bomb => new(Size.X-183,Size.Y-183),
        ActionButton.Carry => new(Size.X-319,Size.Y-191),
        ActionButton.Remote => new(Size.X-190,Size.Y-313),
        _ => new(Size.X-310,Size.Y-310)
    };
    private static float Radius(ActionButton button) => button switch
    {
        ActionButton.Move => 110, ActionButton.Bomb => 68, _ => 54
    };

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized+=Reset;
        VisibilityChanged+=Reset;
    }

    private void Reset()
    {
        _pad.Reset();
        QueueRedraw();
    }

    public override void _Input(InputEvent input)
    {
        if(!IsVisibleInTree() || !ControllerHub.Current.HasApplicationFocus)return;
        if(input is not (InputEventScreenTouch or InputEventScreenDrag))return;
        var local=MakeInputLocal(input);
        System.Numerics.Vector2 Stick(Vector2 position)
        {
            var offset=(position-Center(ActionButton.Move))/90;
            return new(offset.X,offset.Y);
        }
        if(local is InputEventScreenTouch tap)
        {
            if(!tap.Pressed || tap.Canceled)_pad.Release(tap.Index,tap.Canceled);
            else foreach(var button in Buttons)
                if(tap.Position.DistanceTo(Center(button))<=Radius(button))
                {
                    _pad.Press(tap.Index,button,Stick(tap.Position));
                    break;
                }
        }
        else if(local is InputEventScreenDrag drag)_pad.Drag(drag.Index,Stick(drag.Position));
        QueueRedraw();
    }

    public override void _Draw()
    {
        foreach(var button in Buttons)
        {
            var at=Center(button);
            float radius=Radius(button);
            var color=button==ActionButton.Bomb?ArcadeTheme.Gold:Colors.White;
            DrawCircle(at,radius,new Color(ArcadeTheme.Ink,.62f),true,-1,true);
            DrawCircle(at,radius,new Color(color,.8f),false,_pad.Down(button)?7:3,true);
            if(button==ActionButton.Move)
                DrawCircle(at+new Vector2(_pad.Stick.X,_pad.Stick.Y)*73,35,new Color(color,.72f),true,-1,true);
            else DrawString(ArcadeTheme.Display,at+new Vector2(-radius,8),button.ToString(),
                HorizontalAlignment.Center,2*radius,22,color);
        }
    }
}
