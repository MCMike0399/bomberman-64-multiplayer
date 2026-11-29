using Godot;
using Bomber.Client.Controls;
using BlastCircuit.InputDevices;
namespace BlastCircuit.UI.Menu;

/// <summary>Live input diagnostics and plain-language bindings, using the production device registry.</summary>
public partial class ControllerPanel : VBoxContainer
{
    public event Action? BackRequested,BindingsRequested;
    private Label _status=null!,_live=null!;
    private HBoxContainer _cards=null!;
    private double _elapsed;
    public override void _Ready()
    {
        AddThemeConstantOverride("separation",12);
        var header=StudioTheme.Row(this,20);StudioTheme.Heading(header,"Controls",40).SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var remap=StudioTheme.Button(header,"Change bindings",()=>BindingsRequested?.Invoke());remap.Name="OpenBindings";remap.CustomMinimumSize=new(230,50);
        StudioTheme.Quiet(StudioTheme.Button(header,"Back",()=>BackRequested?.Invoke())).Name="ControlsBack";
        StudioTheme.Text(this,"Move a stick or press a face button to test it here. Esc returns. Menu, + or Options focuses Back; confirm to leave.",17,StudioTheme.Muted);
        _status=StudioTheme.Text(this,"",17,StudioTheme.Clay);_status.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        var scroll=new ScrollContainer {CustomMinimumSize=new(0,150),SizeFlagsVertical=SizeFlags.ExpandFill};AddChild(scroll);
        _live=StudioTheme.Text(scroll,"",16);_live.SizeFlagsHorizontal=SizeFlags.ExpandFill;_live.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        _cards=StudioTheme.Row(this,18);
        VisibilityChanged+=()=>{if(IsVisibleInTree())BuildCards();};
        var notes=StudioTheme.Text(this,"Hold carry and tap bomb to ready or pump. On Switch, hold Y and tap B (A also works). While carrying, tilt the right stick or move the mouse to place the landing ring and keep walking. For fine nudges, hold aim and use the stick, D-pad or WASD. Release carry to throw.",16,StudioTheme.Muted);
        notes.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        if(!OperatingSystem.IsMacOS())
        {
            var usb=StudioTheme.Text(this,"Switch 2 Pro (USB): macOS only. Other mapped controllers remain available.",16,StudioTheme.Muted);
            usb.Name="Switch2UsbSupport";usb.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        }
        BuildCards();UpdateStatus();
    }
    /// <summary>The cards list the player's current bindings, so they are rebuilt whenever the page opens.</summary>
    private void BuildCards()
    {
        foreach(var child in _cards.GetChildren()){_cards.RemoveChild(child);child.QueueFree();}
        static string[] Keys(BindingScheme scheme,BindingAction action)
        {
            var family=ControlPrompts.Family(scheme);
            var names=ControllerHub.Current.Controls[scheme,action].Select(b=>ControlPrompts.Label(b,family)).ToArray();
            return names.Length==0?["Unbound"]:names;
        }
        (string,string[])[] Keyboard(BindingScheme scheme)
        {
            var move=new[]{BindingAction.Up,BindingAction.Left,BindingAction.Down,BindingAction.Right};
            string word=ControlPrompts.Move(scheme);
            var rows=new List<(string,string[])>{("Move",word.Length==4&&!word.Contains(' ')?word.Select(c=>c.ToString()).ToArray():[word])};
            foreach(var action in new[]{BindingAction.Bomb,BindingAction.Carry,BindingAction.Aim,BindingAction.Remote,BindingAction.Stop})
            {
                rows.Add((ControlPrompts.ActionName(action),Keys(scheme,action)));
                if(action==BindingAction.Carry&&scheme==BindingScheme.Keyboard1)rows.Add(("Point throw",["Mouse"]));
            }
            return rows.ToArray();
        }
        var pads=new[]{BindingScheme.Xbox,BindingScheme.Nintendo,BindingScheme.PlayStation};
        string Pad(BindingScheme scheme,BindingAction action)=>ControlPrompts.Names(scheme,action,action==BindingAction.Bomb?2:1).Replace(" / ","/");
        var padRows=new List<(string,string[])>{("Move",["Stick","D-pad"])};
        foreach(var action in new[]{BindingAction.Bomb,BindingAction.Carry,BindingAction.Aim,BindingAction.Remote,BindingAction.Stop})
        {
            padRows.Add((ControlPrompts.ActionName(action),pads.Select(p=>Pad(p,action)).ToArray()));
            if(action==BindingAction.Carry)padRows.Add(("Point throw",["Right stick"]));
        }
        Card(_cards,"Keyboard 1",Keyboard(BindingScheme.Keyboard1));
        Card(_cards,"Keyboard 2",Keyboard(BindingScheme.Keyboard2));
        Card(_cards,"Gamepads",padRows.ToArray(),"Xbox, Switch and PlayStation, in that order. Change bindings shows every input for each action.");
    }
    private static void Card(Node parent,string title,(string Action,string[] Keys)[] rows,string? footnote=null)
    {
        var panel=new PanelContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};panel.AddThemeStyleboxOverride("panel",StudioTheme.Well(16));parent.AddChild(panel);
        var column=StudioTheme.Column(panel,9);StudioTheme.Heading(column,title,22);
        foreach(var (action,keys) in rows)
        {
            var row=StudioTheme.Row(column,6);
            var label=StudioTheme.Text(row,action,15);label.CustomMinimumSize=new(118,0);label.VerticalAlignment=VerticalAlignment.Center;
            foreach(var key in keys)row.AddChild(PromptBar.Keycap(key,13,true));
        }
        if(footnote!=null){var note=StudioTheme.Text(column,footnote,13,StudioTheme.Muted);note.AutowrapMode=TextServer.AutowrapMode.WordSmart;note.CustomMinimumSize=new(300,0);}
    }
    public override void _Process(double delta)
    {
        if(!IsVisibleInTree())return;_elapsed+=delta;if(_elapsed<.08)return;_elapsed=0;UpdateStatus();
    }
    private void UpdateStatus()
    {
        var hub=ControllerHub.Current;
        _status.Text=$"{hub.Devices.Count} {(hub.Devices.Count==1?"controller":"controllers")} connected. {hub.BackendStatus}";
        _live.Text=hub.Devices.Count==0?"No mapped gamepads found. Keyboard play is still available.":
            string.Join("\n\n",hub.Devices.Select((d,i)=>
            {
                int id=d.Device.RuntimeId;var scheme=ControlPrompts.Scheme(d.Family);
                var buttons=Enumerable.Range(0,16).Where(b=>Input.IsJoyButtonPressed(id,(JoyButton)b)).Select(b=>ControllerProfile.ButtonName(d.Family,(JoyButton)b));
                return $"Pad {i+1}: {d.Device.Name}, {d.Backend}, {(d.Mapped?"ready":"unmapped")}\n"+
                    $"Stick {Input.GetJoyAxis(id,JoyAxis.LeftX):+0.00;-0.00;0.00}, {Input.GetJoyAxis(id,JoyAxis.LeftY):+0.00;-0.00;0.00}    "+
                    $"Triggers {ControllerProfile.TriggerName(d.Family,JoyAxis.TriggerLeft)} {Input.GetJoyAxis(id,JoyAxis.TriggerLeft):0.00}, {ControllerProfile.TriggerName(d.Family,JoyAxis.TriggerRight)} {Input.GetJoyAxis(id,JoyAxis.TriggerRight):0.00}    Held: {string.Join(", ",buttons).PadRight(1,'—')}    "+
                    $"Bomb {ControlPrompts.Names(scheme,BindingAction.Bomb,3)}, carry {ControlPrompts.Names(scheme,BindingAction.Carry,3)}, aim {ControlPrompts.Names(scheme,BindingAction.Aim,3)}, detonate {ControlPrompts.Names(scheme,BindingAction.Remote,3)}";
            }));
    }
}
