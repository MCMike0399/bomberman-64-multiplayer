using Godot;
using Bomber.Client.Controls;
using BlastCircuit.InputDevices;
namespace BlastCircuit.UI.Menu;

/// <summary>Button mapping: pick a profile, choose an action slot, then press the new key or button.</summary>
/// <remarks>
/// The page is either browsing or capturing one slot. Capture starts after the activating press has been
/// released, consumes every input until it ends, and ends on a bindable input (assign), Esc/Start (cancel),
/// Delete/pad Back (clear), a timeout or the page closing. Menu navigation, pause and pad movement are fixed,
/// so a bad mapping can never lock a player out of this page.
/// </remarks>
public partial class BindingsPanel : VBoxContainer
{
    public event Action? BackRequested,BindingsChanged;
    /// <summary>Slot availability changed, so the menu must rebuild focus routes.</summary>
    public event Action? SlotsChanged;
    private static readonly BindingAction[] MoveActions=[BindingAction.Up,BindingAction.Down,BindingAction.Left,BindingAction.Right];
    private static readonly BindingAction[] PlayActions=[BindingAction.Bomb,BindingAction.Carry,BindingAction.Aim,BindingAction.Remote,BindingAction.Stop];
    private const double CaptureSeconds=6;
    private readonly Dictionary<(BindingAction,int),Button> _slots=[];
    private readonly List<Control> _moveRows=[];
    private BindingScheme _scheme=BindingScheme.Keyboard1;
    private (BindingAction Action,int Slot,double Remaining)? _capture;
    private bool _captureArmed;
    private Label _status=null!,_profileHint=null!,_padMoveNote=null!;
    public ArcadeRuleDial Profile {get;private set;}=null!;
    public Button Reset {get;private set;}=null!;
    public Button Back {get;private set;}=null!;
    public BindingScheme Scheme=>_scheme;
    public bool Capturing=>_capture is not null;
    public string StatusText=>_status.Text;
    /// <summary>Focus columns: three move-slot columns, then three action-slot columns.</summary>
    public Control[][] SlotColumns=>
        [..Enumerable.Range(0,ControlBindings.SlotsPerAction).Select(slot=>MoveActions.Select(a=>(Control)_slots[(a,slot)]).ToArray()),
         ..Enumerable.Range(0,ControlBindings.SlotsPerAction).Select(slot=>PlayActions.Select(a=>(Control)_slots[(a,slot)]).ToArray())];
    public Button Slot(BindingAction action,int slot)=>_slots[(action,slot)];

    public override void _Ready()
    {
        AddThemeConstantOverride("separation",12);
        var header=StudioTheme.Row(this,16);StudioTheme.Heading(header,"Button mapping",42).SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var saved=StudioTheme.Hint(header,"Saved on this device",15);saved.AutowrapMode=TextServer.AutowrapMode.Off;saved.SizeFlagsVertical=SizeFlags.ShrinkCenter;
        Profile=new ArcadeRuleDial {Name="BindingProfile",Caption="Controls for",ValueWidth=230,ReadValue=()=>ControlPrompts.SchemeName(_scheme),
            ChangeValue=direction=>SelectScheme((BindingScheme)(((int)_scheme+direction+6)%6))};
        AddChild(Profile);
        _profileHint=StudioTheme.Hint(this,"",15);
        var body=StudioTheme.Row(this,24);body.SizeFlagsVertical=SizeFlags.ExpandFill;
        var move=Well(body,"Movement");
        _padMoveNote=StudioTheme.Hint(move,"Gamepads always move with the left stick or D-pad, and point throws with the right stick.",16);
        foreach(var action in MoveActions)_moveRows.Add(ActionRow(move,action));
        var play=Well(body,"Actions");
        foreach(var action in PlayActions)ActionRow(play,action);
        _status=StudioTheme.Text(this,"",17,StudioTheme.Clay);_status.Name="BindingsStatus";_status.AutowrapMode=TextServer.AutowrapMode.WordSmart;_status.CustomMinimumSize=new(0,48);
        var footer=StudioTheme.Row(this,14);
        Reset=StudioTheme.Button(footer,"Reset to defaults",ResetScheme);Reset.Name="ResetBindings";Reset.CustomMinimumSize=new(240,52);
        footer.AddChild(new Control {SizeFlagsHorizontal=SizeFlags.ExpandFill});
        Back=StudioTheme.Button(footer,"Back",()=>{EndCapture(null);BackRequested?.Invoke();});Back.Name="BindingsBack";Back.CustomMinimumSize=new(220,52);
        VisibilityChanged+=()=>{if(!IsVisibleInTree())EndCapture(null);};
        SelectScheme(_scheme);
    }

    /// <summary>Opens on the device the player last used; keyboard players start on Keyboard 1.</summary>
    public void Open()
    {
        var family=ControllerHub.Current.ActiveFamily;
        SelectScheme(family==ControllerFamily.Keyboard?BindingScheme.Keyboard1:ControlPrompts.Scheme(family));
        _status.Text="Choose a slot, then press the new input.";
    }

    public void SelectScheme(BindingScheme scheme)
    {
        EndCapture(null);_scheme=scheme;
        bool keyboard=ControlBindings.IsKeyboard(scheme);
        foreach(var row in _moveRows)row.Visible=keyboard;
        _padMoveNote.Visible=!keyboard;
        _profileHint.Text=scheme switch
        {
            BindingScheme.Keyboard1=>"Keys and mouse buttons. Menus always use WASD or the arrows, Enter and Esc.",
            BindingScheme.Keyboard2=>"Shares the keyboard with Keyboard 1, so taking a key moves it from the other player.",
            _=>$"Buttons and triggers on {ControlPrompts.SchemeName(scheme)} controllers. {ControllerProfile.ButtonName(ControlPrompts.Family(scheme),JoyButton.Start)} always opens the game menu."
        };
        Refresh();
    }

    private static VBoxContainer Well(Node parent,string title)
    {
        var panel=new PanelContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};panel.AddThemeStyleboxOverride("panel",StudioTheme.Well(16));parent.AddChild(panel);
        var column=StudioTheme.Column(panel,10);StudioTheme.Heading(column,title,22);return column;
    }

    private HBoxContainer ActionRow(Node parent,BindingAction action)
    {
        var row=StudioTheme.Row(parent,8);
        var label=StudioTheme.Text(row,ControlPrompts.ActionName(action),16,StudioTheme.CreamSoft);label.CustomMinimumSize=new(132,0);label.VerticalAlignment=VerticalAlignment.Center;
        for(int slot=0;slot<ControlBindings.SlotsPerAction;slot++)
        {
            int index=slot;
            var button=new Button {Name=$"Bind{action}{slot}",CustomMinimumSize=new(112,48),ClipText=true,
                TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis,MouseDefaultCursorShape=CursorShape.PointingHand};
            button.AddThemeFontSizeOverride("font_size",15);
            button.Pressed+=()=>BeginCapture(action,index);
            row.AddChild(button);_slots[(action,slot)]=button;
        }
        return row;
    }

    private void Refresh()
    {
        var map=ControllerHub.Current.Controls;var family=ControlPrompts.Family(_scheme);
        foreach(var ((action,slot),button) in _slots)
        {
            var bound=map[_scheme,action];
            bool capturing=_capture is {} c&&c.Action==action&&c.Slot==slot;
            // Only the next free slot is offered, so slots stay in order and nothing is skipped.
            button.Disabled=slot>bound.Count;
            button.Text=capturing?"Press...":slot<bound.Count?ControlPrompts.Label(bound[slot],family):slot==bound.Count?"+ Add":"";
            // Slots use narrow key margins so names such as "Right click" fit three to a row. A bound slot is a
            // paper key, the next free slot a quiet linen key, and the capturing slot the clay primary key.
            Color face=capturing?StudioTheme.Clay:slot<bound.Count?StudioTheme.Paper:StudioTheme.Linen;
            Color pressedFace=capturing?StudioTheme.ClayDeep:StudioTheme.Butter;
            button.AddThemeStyleboxOverride("normal",StudioTheme.Key(face,margin:8));
            button.AddThemeStyleboxOverride("hover",StudioTheme.Key(capturing?face:StudioTheme.ButterSoft,margin:8));
            button.AddThemeStyleboxOverride("pressed",StudioTheme.Key(pressedFace,true,margin:8));
            button.AddThemeStyleboxOverride("hover_pressed",StudioTheme.Key(pressedFace,true,margin:8));
            // Slots beyond the next free one are only an outline, so they never read as keys.
            button.AddThemeStyleboxOverride("disabled",StudioTheme.Panel(new Color(StudioTheme.Cream,.03f),new Color(StudioTheme.Edge,.9f),1,14,8));
            Color text=capturing?StudioTheme.Paper:slot<bound.Count?StudioTheme.Ink:StudioTheme.InkSoft;
            foreach(var state in new[]{"font_color","font_hover_color","font_focus_color","font_pressed_color","font_hover_pressed_color"})button.AddThemeColorOverride(state,text);
        }
        Reset.Text=$"Reset {ControlPrompts.SchemeName(_scheme)}";
        Reset.Disabled=map.IsDefault(_scheme);
        if(Reset.Disabled&&Reset.HasFocus())Back.GrabFocus();
        SlotsChanged?.Invoke();
    }

    private void BeginCapture(BindingAction action,int slot)
    {
        _capture=(action,slot,CaptureSeconds);_captureArmed=false;
        _status.Text=Prompt(action);Refresh();
        // The activating press is already complete (buttons fire on release); arm on the next frame.
        Callable.From(()=>_captureArmed=_capture is not null).CallDeferred();
    }

    private string Prompt(BindingAction action)
    {
        string what=ControlPrompts.ActionName(action);
        return _scheme switch
        {
            BindingScheme.Keyboard1=>$"Press a key or mouse button for {what}. Esc cancels, Delete clears the slot.",
            BindingScheme.Keyboard2=>$"Press a key for {what}. Esc cancels, Delete clears the slot.",
            _=>$"Press a button or trigger for {what}. Start cancels, {ControllerProfile.ButtonName(ControlPrompts.Family(_scheme),JoyButton.Back)} clears the slot."
        };
    }

    public override void _Process(double delta)
    {
        if(_capture is not {} capture)return;
        double remaining=capture.Remaining-delta;
        if(remaining<=0){EndCapture("No input received. Nothing changed.");return;}
        _capture=capture with {Remaining=remaining};
    }

    public override void _Notification(int what)
    {
        if(what==NotificationApplicationFocusOut&&_capture is not null)EndCapture("Capture cancelled. Nothing changed.");
    }

    public override void _Input(InputEvent @event)
    {
        if(_capture is not {} capture)return;
        GetViewport().SetInputAsHandled();
        if(!_captureArmed)return;
        bool keyboard=ControlBindings.IsKeyboard(_scheme);
        switch(@event)
        {
            case InputEventKey {Pressed:true,Echo:false} key:
                var code=key.PhysicalKeycode==Key.None?key.Keycode:key.PhysicalKeycode;
                if(code==Key.Escape)EndCapture("Cancelled. Nothing changed.");
                else if(code==Key.Delete)Clear(capture);
                else if(keyboard)Offer(capture,ControlDefaults.Key(code));
                else _status.Text=$"That is a keyboard key. {Prompt(capture.Action)}";
                break;
            case InputEventMouseButton {Pressed:true,ButtonIndex:not (MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft or MouseButton.WheelRight)} mouse:
                if(_scheme==BindingScheme.Keyboard1)Offer(capture,ControlDefaults.Mouse(mouse.ButtonIndex));
                break;
            case InputEventJoypadButton {Pressed:true} pad:
                if(pad.ButtonIndex==JoyButton.Start)EndCapture("Cancelled. Nothing changed.");
                else if(pad.ButtonIndex==JoyButton.Back)Clear(capture);
                else if(!keyboard)Offer(capture,ControlDefaults.Pad(pad.ButtonIndex));
                else _status.Text=$"That is a gamepad button. {Prompt(capture.Action)}";
                break;
            case InputEventJoypadMotion {Axis:JoyAxis.TriggerLeft or JoyAxis.TriggerRight} motion when motion.AxisValue>.6f&&!keyboard:
                Offer(capture,ControlDefaults.Trigger(motion.Axis));
                break;
        }
    }

    private void Offer((BindingAction Action,int Slot,double Remaining) capture,InputBinding binding)
    {
        var map=ControllerHub.Current.Controls;var family=ControlPrompts.Family(_scheme);
        string name=ControlPrompts.Label(binding,family);
        if(!map.CanAssign(_scheme,binding)){_status.Text=$"{name} is reserved. {Prompt(capture.Action)}";return;}
        var displaced=map.Assign(_scheme,capture.Action,capture.Slot,binding);
        string message=$"{ControlPrompts.ActionName(capture.Action)}: {name}.";
        foreach(var (scheme,action) in displaced)
        {
            string owner=scheme==_scheme?ControlPrompts.ActionName(action):$"{ControlPrompts.SchemeName(scheme)} {ControlPrompts.ActionName(action)}";
            message+=$" Moved from {owner}{(map[scheme,action].Count==0?", which now has no input":"")}.";
        }
        EndCapture(message);BindingsChanged?.Invoke();
    }

    private void Clear((BindingAction Action,int Slot,double Remaining) capture)
    {
        var map=ControllerHub.Current.Controls;
        bool had=capture.Slot<map[_scheme,capture.Action].Count;
        map.Clear(_scheme,capture.Action,capture.Slot);
        EndCapture(had?$"Cleared. {ControlPrompts.ActionName(capture.Action)}: {ControlPrompts.Names(_scheme,capture.Action,3)}.":"That slot was already empty.");
        if(had)BindingsChanged?.Invoke();
    }

    private void ResetScheme()
    {
        ControllerHub.Current.Controls.Reset(_scheme);
        _status.Text=$"{ControlPrompts.SchemeName(_scheme)} restored to the default controls.";
        Refresh();BindingsChanged?.Invoke();
    }

    private void EndCapture(string? message)
    {
        var ended=_capture;_capture=null;
        if(message!=null)_status.Text=message;
        if(!IsNodeReady())return;
        Refresh();
        if(ended is not {} capture||!IsVisibleInTree())return;
        // A cleared slot can leave this one disabled; focus the row's next free slot instead.
        var slot=_slots[(capture.Action,capture.Slot)];
        (slot.Disabled?_slots[(capture.Action,ControllerHub.Current.Controls[_scheme,capture.Action].Count)]:slot).GrabFocus();
    }
}
