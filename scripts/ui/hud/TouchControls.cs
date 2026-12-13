using Bomber.Client.Controls;
using BlastCircuit.InputDevices;
using Godot;
using ActionButton = Bomber.Client.Controls.TouchPad.Button;

namespace BlastCircuit.UI.Hud;

public partial class TouchControls : Control
{
    private readonly TouchPad _pad = ControllerHub.Current.Touch;
    private static readonly ActionButton[] Buttons = Enum.GetValues<ActionButton>();
    private float _sideInset;
    internal static float SideInset(Control surface)
    {
        var safe=DisplayServer.GetDisplaySafeArea();
        var pixels=surface.GetWindow().Size;
        float scale=surface.GetViewport().GetScreenTransform().X.Length();
        // Keep the clock centered even when only one side has a cutout.
        float inset=safe.HasArea()&&scale>0?Math.Max(safe.Position.X,pixels.X-safe.End.X)/scale:0;
        return Math.Max(24,inset);
    }

    public void SetInset(float inset)
    {
        _sideInset=inset;
        Reset();
    }

    private Vector2 Center(ActionButton button)
    {
        float left=_sideInset+Radius(ActionButton.Move);
        float right=Size.X-_sideInset-Radius(ActionButton.Bomb);
        float pitch=Radius(ActionButton.Bomb)*2;
        return button switch
        {
            ActionButton.Move => new(left,Size.Y-242),
            ActionButton.Bomb => new(right,Size.Y-183),
            ActionButton.Carry => new(right-pitch,Size.Y-191),
            ActionButton.Remote => new(right-7,Size.Y-313),
            _ => new(right-pitch+9,Size.Y-310)
        };
    }
    private static float Radius(ActionButton button) => button switch
    {
        ActionButton.Move => 110, ActionButton.Bomb => 68, _ => 54
    };

    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        ControllerHub.Current.PromptChanged+=QueueRedraw;
        Resized+=Reset;
        VisibilityChanged+=Reset;
    }

    public override void _ExitTree()=>ControllerHub.Current.PromptChanged-=QueueRedraw;

    private void Reset()
    {
        _pad.Reset();
        QueueRedraw();
    }

    public override void _Input(InputEvent input)
    {
        if(!IsVisibleInTree() || !ControllerHub.Current.HasApplicationFocus)return;
        if(input is not (InputEventScreenTouch or InputEventScreenDrag))return;
        if(!ControllerHub.Current.TouchMode)return;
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
                    GetViewport().SetInputAsHandled();
                    break;
                }
        }
        else if(local is InputEventScreenDrag drag)_pad.Drag(drag.Index,Stick(drag.Position));
        QueueRedraw();
    }

    public override void _Draw()
    {
        if(!ControllerHub.Current.TouchMode)return;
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
