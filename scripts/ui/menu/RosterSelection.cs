using Godot;
using Bomber.Client.Sessions;
using BlastCircuit.InputDevices;
namespace BlastCircuit.UI.Menu;

/// <summary>Eight editable places, explicit runtime control bindings, and live shared-model character previews.</summary>
public partial class RosterSelection : VBoxContainer
{
    public LocalRoster Roster {get;}=new();
    public event Action? ContinueRequested;
    public event Action? BackRequested;
    public event Action<int>? LineupChanged;
    private readonly List<(PanelContainer Panel,OptionButton Role,Button Appearance,Label Title,Label Binding,Control Preview)> _cards=[];
    private Label _summary=null!,_devices=null!,_notice=null!;
    private int _selected;
    /// <summary>Validation stays on the hint line until the roster or devices change.</summary>
    private string? _error;
    private readonly Dictionary<Control,string> _hints=[];
    private Control? _hovered;
    private const string RoleHint="MAN · Human     COM · Computer     OFF · Empty";
    private bool _updating;
    public static readonly string[] AppearanceNames=["WHITE","BLACK","RED","BLUE","GREEN","GOLD","PURPLE","CYAN"];
    public Func<int,LineupPose>? LivePose {get;set;}
    public object DiagnosticState=>new {sharedStage=true,humans=Roster.Humans,cpu=Roster.CpuPlayers,selected=_selected,slots=Roster.Slots.Select((s,i)=>new {slot=i,role=s.Role.ToString().ToLowerInvariant(),appearance=s.Appearance,binding=Binding(i),selected=i==_selected,animationTime=Pose(i).Clock,walkPose=Pose(i).WalkPose,previewBob=Pose(i).Bob,previewAppearance=Pose(i).Appearance,previewVisible=Pose(i).Visible}).ToArray()};
    private LineupPose Pose(int slot)=>LivePose?.Invoke(slot)??default;
    private string Binding(int slot)=>Roster.Slots[slot].Role==RosterRole.Human
        ?ControllerHub.Current.BindingLabel(Roster.Slots.Take(slot).Count(s=>s.Role==RosterRole.Human),Roster.Humans)
        :Roster.Binding(slot,ControllerHub.Current.PlayableCount);
    public override void _Ready()
    {
        AddThemeConstantOverride("separation",10);
        // Title and the live head count lead; the device count sits apart as status, not instruction.
        var header=StudioTheme.Row(this,20);
        var titles=StudioTheme.Column(header,0);titles.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        StudioTheme.Heading(titles,"Player Select",40);
        _summary=StudioTheme.Text(titles,"",18,StudioTheme.CreamSoft);
        _devices=StudioTheme.Text(header,"",15,StudioTheme.Muted);_devices.VerticalAlignment=VerticalAlignment.Center;
        var back=StudioTheme.Quiet(StudioTheme.Button(header,"Back",()=>BackRequested?.Invoke()));back.Name="RosterBack";back.SizeFlagsVertical=SizeFlags.ShrinkBegin;
        var grid=new GridContainer {Columns=8,SizeFlagsVertical=SizeFlags.ExpandFill};grid.AddThemeConstantOverride("h_separation",3);grid.AddThemeConstantOverride("v_separation",12);AddChild(grid);
        for(int i=0;i<8;i++)
        {
            int slot=i;var panel=new RosterSeatPanel {CustomMinimumSize=new(145,460),SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill};grid.AddChild(panel);
            var column=StudioTheme.Column(panel,8);
            var title=StudioTheme.Text(column,"",24,StudioTheme.Clay,true);title.HorizontalAlignment=HorizontalAlignment.Center;
            // The 3D bomber shows through this gap; it is the seat's largest element.
            var preview=new Control {MouseFilter=MouseFilterEnum.Ignore,CustomMinimumSize=new(130,270),SizeFlagsVertical=SizeFlags.ExpandFill,SizeFlagsHorizontal=SizeFlags.ExpandFill};column.AddChild(preview);
            var row=StudioTheme.Column(column,4);
            var role=new OptionButton {Name=$"Slot{slot}Role",CustomMinimumSize=new(0,58),SizeFlagsHorizontal=SizeFlags.ExpandFill};role.AddItem("OFF");role.AddItem("MAN");role.AddItem("COM");role.AddThemeFontSizeOverride("font_size",26);role.Alignment=HorizontalAlignment.Center;
            role.AddThemeIconOverride("arrow",new ImageTexture());row.AddChild(role);
            // Opening after pointer/gamepad navigation must still establish a usable item focus.
            var popup=role.GetPopup();
            // Embedded on every OS: a native Linux popup window created and destroyed a
            // Vulkan surface per open and crashed NVIDIA's driver (GPU runs 41285894565,
            // 41304300722). The 4.7.2 embedded teardown leaves root-Window connections
            // behind; release them after each close.
            popup.PopupHide+=()=>Callable.From(()=>ReleaseStaleRootConnections(popup)).CallDeferred();
            popup.AboutToPopup+=()=>popup.CallDeferred(PopupMenu.MethodName.SetFocusedItem,role.Selected);
            var appearance=new Button {Name=$"Slot{slot}Appearance",CustomMinimumSize=new(0,38),SizeFlagsHorizontal=SizeFlags.ExpandFill,Alignment=HorizontalAlignment.Center};
            StudioTheme.Quiet(appearance);appearance.AddThemeFontOverride("font",ArcadeTheme.Body);appearance.AddThemeFontSizeOverride("font_size",15);appearance.AddThemeConstantOverride("outline_size",4);appearance.AddThemeConstantOverride("h_separation",7);row.AddChild(appearance);
            var binding=StudioTheme.Text(column,"",13,StudioTheme.Muted);binding.HorizontalAlignment=HorizontalAlignment.Center;
            Explain(role,RoleHint);Explain(appearance,"Change this bomber's suit colour.");
            _cards.Add((panel,role,appearance,title,binding,preview));
            role.ItemSelected+=value=>{if(!_updating){var current=Roster.Slots[slot];Roster.Set(slot,(RosterRole)value,current.Appearance);Select(slot);Refresh();}};
            appearance.Pressed+=()=>{var current=Roster.Slots[slot];Roster.Set(slot,current.Role,(current.Appearance+1)%8);Select(slot);Refresh();};
            role.FocusEntered+=()=>Select(slot);appearance.FocusEntered+=()=>Select(slot);panel.MouseEntered+=()=>Select(slot);
        }
        var footer=StudioTheme.Row(this,20);_notice=StudioTheme.Text(footer,"",16,StudioTheme.CreamSoft);_notice.SizeFlagsHorizontal=SizeFlags.ExpandFill;_notice.AutowrapMode=TextServer.AutowrapMode.WordSmart;_notice.CustomMinimumSize=new(760,44);_notice.VerticalAlignment=VerticalAlignment.Center;
        var next=StudioTheme.Button(footer,"Continue to rules",()=>
        {
            ControllerHub.Current.RefreshDevices();
            _error=Roster.ValidationError(ControllerHub.Current.PlayableCount,ControllerHub.Current.TouchMode);
            if(_error!=null){UpdateHint();return;}
            ContinueRequested?.Invoke();
        },true);next.Name="RosterContinue";next.CustomMinimumSize=new(280,56);
        Explain(back,"Return to mode select.");Explain(next,"Choose the arena and match rules.");
        ControllerHub.Current.DevicesChanged+=Refresh;Refresh();Select(0);
    }
    public override void _ExitTree(){ControllerHub.Current.DevicesChanged-=Refresh;}
    public override void _Process(double delta){if(IsVisibleInTree())UpdateHint();}
    /// <summary>Focus (keyboard/controller) and pointer hover both reveal a control's one-line help.</summary>
    private void Explain(Control control,string text)
    {
        _hints[control]=text;
        control.FocusEntered+=()=>_hovered=null;
        control.MouseEntered+=()=>_hovered=control;
        control.MouseExited+=()=>{if(_hovered==control)_hovered=null;};
    }
    private void UpdateHint()
    {
        var focus=GetViewport().GuiGetFocusOwner();
        string text=_error??(_hovered is not null&&_hints.TryGetValue(_hovered,out var hover)?hover:
            focus is not null&&_hints.TryGetValue(focus,out var focused)?focused:RoleHint);
        if(_notice.Text==text)return;
        _notice.Text=text;_notice.AddThemeColorOverride("font_color",_error!=null?StudioTheme.Clay:StudioTheme.CreamSoft);
    }
    public void Configure(int slot,RosterRole role,int appearance){Roster.Set(slot,role,appearance);Select(slot);Refresh();}
    public void ConfigureCounts(int humans,int bots)
    {
        for(int i=0;i<8;i++)Roster.Set(i,i<humans?RosterRole.Human:i<humans+bots?RosterRole.Cpu:RosterRole.Off,Roster.Slots[i].Appearance);
        Refresh();
    }
    private void Select(int slot)
    {
        _selected=slot;LineupChanged?.Invoke(slot);
        for(int i=0;i<_cards.Count;i++)
        {
            var card=_cards[i];((RosterSeatPanel)card.Panel).Selected=i==slot;card.Panel.QueueRedraw();
            // The chosen seat gets a gold frame; the others stay open so the 3D lineup shows through.
            var style=StudioTheme.Panel(i==slot?new Color(StudioTheme.Night,.55f):new Color(0,0,0,0),i==slot?StudioTheme.Butter:new Color(0,0,0,0),i==slot?3:0,18,6);
            card.Panel.AddThemeStyleboxOverride("panel",style);
            bool off=Roster.Slots[i].Role==RosterRole.Off;
            card.Title.AddThemeColorOverride("font_color",i==slot?StudioTheme.Butter:off?StudioTheme.Muted:StudioTheme.Cream);
        }
    }
    public void Refresh()
    {
        if(_cards.Count!=8)return;
        _updating=true;int human=0,cpu=0,pads=ControllerHub.Current.PlayableCount;
        for(int i=0;i<8;i++)
        {
            var slot=Roster.Slots[i];var card=_cards[i];card.Role.Select((int)slot.Role);
            card.Title.Text=slot.Role switch {RosterRole.Human=>$"P{++human}",RosterRole.Cpu=>$"CPU {++cpu}",_=>""};
            StyleRole(card.Role,slot.Role);
            card.Appearance.AccessibilityName=$"Seat {i+1} suit: {ArcadeTheme.Word(AppearanceNames[slot.Appearance])}";
            card.Appearance.Text=slot.Role==RosterRole.Off?"":ArcadeTheme.Word(AppearanceNames[slot.Appearance]);card.Appearance.Icon=ArcadeIcons.Swatch(ArcadeTheme.Players[slot.Appearance],18);
            card.Binding.Text=slot.Role==RosterRole.Human?SeatHint(ControllerHub.Current.BindingLabel(human-1,Roster.Humans)):"";
            card.Binding.ClipText=true;card.Binding.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            card.Binding.TooltipText=card.Binding.Text;
            card.Appearance.Modulate=slot.Role==RosterRole.Off?new Color(.65f,.65f,.65f):Colors.White;
        }
        _summary.Text=$"{Roster.Participants} bombers  ·  {Roster.Humans} {(Roster.Humans==1?"human":"humans")}  ·  {Roster.CpuPlayers} CPU";
        _devices.Text=pads==0?"No gamepads connected":$"{pads} {(pads==1?"gamepad":"gamepads")} connected";
        _error=null;UpdateHint();
        _updating=false;Select(_selected);
    }
    /// <summary>MAN is a coral key, COM an indigo key and OFF an empty outline, so seats read at a glance.</summary>
    private static void StyleRole(OptionButton role,RosterRole value)
    {
        var face=value switch {RosterRole.Human=>new Color("d9534a"),RosterRole.Cpu=>StudioTheme.Slate,_=>new Color(0,0,0,0)};
        if(value==RosterRole.Off)
        {
            var hollow=StudioTheme.Panel(new Color(StudioTheme.Night,.45f),new Color(StudioTheme.Cream,.3f),2,12,6);
            foreach(var state in new[]{"normal","pressed","hover_pressed"})role.AddThemeStyleboxOverride(state,hollow);
            role.AddThemeStyleboxOverride("hover",StudioTheme.Panel(new Color(StudioTheme.Night,.7f),new Color(StudioTheme.Cream,.55f),2,12,6));
        }
        else
        {
            role.AddThemeStyleboxOverride("normal",StudioTheme.Key(face,false,false,12,6));role.AddThemeStyleboxOverride("hover",StudioTheme.Key(face.Lightened(.15f),false,false,12,6));
            role.AddThemeStyleboxOverride("pressed",StudioTheme.Key(face,true,false,12,6));role.AddThemeStyleboxOverride("hover_pressed",StudioTheme.Key(face,true,false,12,6));
        }
        role.AddThemeStyleboxOverride("focus",StudioTheme.FocusRing());
        var text=value==RosterRole.Off?StudioTheme.Muted:StudioTheme.Cream;
        foreach(var state in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color","font_hover_pressed_color"})role.AddThemeColorOverride(state,text);
        role.AddThemeConstantOverride("outline_size",value==RosterRole.Off?0:6);
    }
    /// <summary>Device bindings come from shared code in capitals; seats show them as plain hints.</summary>
    private static string SeatHint(string binding)=>binding switch
    {
        "CONNECT GAMEPAD"=>"Connect a gamepad",
        _=>binding.Replace(" • CONNECT PAD",", connect a pad").Replace("GAMEPAD","Gamepad").Replace("  •  ",", ").Replace(" • ",", ")
    };
    public bool HasOpenPopup=>_cards.Any(c=>c.Role.GetPopup().Visible);
    /// <summary>Root-Window connections removed after role-popup closes in this process (0 where Godot cleans up).</summary>
    internal static int StaleRootConnectionsRemoved {get;private set;}
    // Godot 4.7.2 release template on Linux X11: Popup::_deinitialize_visible_parents fails to disconnect
    // the root Window's focus_entered/tree_exited ("Attempt to disconnect a nonexistent connection",
    // callable ''), so a persistent popup keeps one stale connection per signal and its next open logs
    // "already connected". Upstream draft (not filed): artifacts/qa/godot-popup-teardown-upstream-draft.md.
    // These are callable_mp callables, which C# cannot identify or pass back intact, so a GDScript helper
    // disconnects the exact stored callables whose target is this popup. Elsewhere it finds nothing.
    private static GDScript? _teardownHelper;
    private static void ReleaseStaleRootConnections(PopupMenu popup)
    {
        if(!GodotObject.IsInstanceValid(popup)||popup.Visible||!popup.IsInsideTree())return;
        if(_teardownHelper is null)
        {
            _teardownHelper=new GDScript {SourceCode=
                "static func release(root: Window, popup: Object) -> int:\n"+
                "\tvar removed := 0\n"+
                "\tfor signal_name in [&\"focus_entered\", &\"tree_exited\"]:\n"+
                "\t\tfor connection in root.get_signal_connection_list(signal_name):\n"+
                "\t\t\tvar callable: Callable = connection[\"callable\"]\n"+
                "\t\t\tif callable.get_object_id() == popup.get_instance_id():\n"+
                "\t\t\t\troot.disconnect(signal_name, callable)\n"+
                "\t\t\t\tremoved += 1\n"+
                "\treturn removed\n"};
            _teardownHelper.Reload();
        }
        StaleRootConnectionsRemoved+=_teardownHelper.Call("release",popup.GetTree().Root,popup).AsInt32();
    }
    public Control[][] FocusColumns=>_cards.Select(c=>new Control[]{c.Role,c.Appearance}).ToArray();
}


public readonly record struct LineupPose(double Clock,float WalkPose,float Bob,int Appearance,bool Visible);
