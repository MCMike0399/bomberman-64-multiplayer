using Godot;
using Bomber.Client.Controls;
using System.Text.Json;
using Bomber.Game.Tutorial;
using BlastCircuit.InputDevices;
namespace BlastCircuit.UI.Hud;

/// <summary>A quiet how-to overlay; authority reports progress and the player chooses when to continue.</summary>
public partial class TutorialHud : Control
{
    public event Action? RetryRequested,NextRequested,LessonsRequested;
    private Label _title=null!,_objective=null!,_live=null!,_instructions=null!,_tip=null!;
    private HBoxContainer _actions=null!;
    private Button _next=null!,_retry=null!;
    private TutorialLesson? _lesson;
    private TouchControls? _touch;
    private bool _finished;
    public bool Finished=>_finished;
    public override void _Ready()
    {
        Theme=StudioTheme.Create();SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);MouseFilter=MouseFilterEnum.Ignore;
        var top=new PanelContainer {Name="TutorialHeader",AnchorLeft=.5f,AnchorRight=.5f,OffsetLeft=-580,OffsetRight=580,OffsetTop=16,OffsetBottom=114,MouseFilter=MouseFilterEnum.Ignore};
        top.AddThemeStyleboxOverride("panel",StudioTheme.Card(14,.92f));AddChild(top);
        var heading=StudioTheme.Column(top,3);
        _title=StudioTheme.Heading(heading,"",27);_title.HorizontalAlignment=HorizontalAlignment.Center;
        _objective=StudioTheme.Text(heading,"",20,StudioTheme.Butter);_objective.HorizontalAlignment=HorizontalAlignment.Center;
        _live=StudioTheme.Text(heading,"",16,StudioTheme.Muted);_live.HorizontalAlignment=HorizontalAlignment.Center;
        var bottom=new PanelContainer {Name="TutorialInstructions",AnchorLeft=.5f,AnchorRight=.5f,AnchorTop=1,AnchorBottom=1,OffsetLeft=-620,OffsetRight=620,OffsetTop=-190,OffsetBottom=-20,GrowVertical=GrowDirection.Begin};
        bottom.AddThemeStyleboxOverride("panel",StudioTheme.Card(18,.92f));AddChild(bottom);
        if(OS.HasFeature("ios"))
        {
            _touch=new TouchControls();AddChild(_touch);
            void LayoutLesson()
            {
                float inset=TouchControls.SideInset(this);
                _touch.SetInset(inset);
                float halfWidth=Math.Min(620,Size.X/2-inset-300);
                bottom.OffsetLeft=-halfWidth;bottom.OffsetRight=halfWidth;
            }
            Resized+=LayoutLesson;
            LayoutLesson();
        }
        var body=StudioTheme.Column(bottom,8);
        _instructions=StudioTheme.Text(body,"",21);_instructions.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        _tip=StudioTheme.Text(body,"",16,StudioTheme.Muted);_tip.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        _actions=StudioTheme.Row(body,18);
        _retry=StudioTheme.Button(_actions,"Retry",()=>RetryRequested?.Invoke());_retry.Name="TutorialRetry";
        var lessons=StudioTheme.Button(_actions,"Lessons",()=>LessonsRequested?.Invoke());lessons.Name="TutorialLessonsBack";
        _actions.AddChild(new Control {SizeFlagsHorizontal=SizeFlags.ExpandFill});
        _next=StudioTheme.Button(_actions,"Next lesson",()=>NextRequested?.Invoke());_next.Name="TutorialNext";
        foreach(var b in new[]{_retry,lessons,_next}){b.CustomMinimumSize=new(190,42);b.AddThemeFontSizeOverride("font_size",17);}
        ControllerHub.Current.PromptChanged+=Refresh;
    }
    public override void _ExitTree()=>ControllerHub.Current.PromptChanged-=Refresh;
    public void Start(TutorialLesson lesson)
    {
        _lesson=lesson;_finished=false;_next.Visible=false;
        _title.Text=lesson.Chapter+"  /  "+lesson.Title;_objective.Text="Get ready...";
        foreach(var button in _actions.GetChildren().OfType<Button>())button.FocusMode=FocusModeEnum.None;
        Refresh();
    }
    public void State(JsonElement state)
    {
        if(_lesson is null || !state.TryGetProperty("tutorial",out var data) || data.ValueKind!=JsonValueKind.Object)return;
        bool complete=data.GetProperty("complete").GetBoolean(),failed=data.GetProperty("failed").GetBoolean();
        var player=state.GetProperty("players").EnumerateArray().First(p=>p.GetProperty("slot").GetInt32()==0);
        var parts=new List<string> {$"Blast {player.GetProperty("fire")}/{player.GetProperty("maxFire")}",$"Bombs {player.GetProperty("bombs")}/{player.GetProperty("maxBombs")}",player.GetProperty("bombType").GetString()!};
        string ability=player.GetProperty("ability").GetString()!;if(ability!="none")parts.Add(ability);
        string effect=player.GetProperty("statusEffect").GetString()!;
        if(effect!="none")parts.Add(char.ToUpperInvariant(effect[0])+effect[1..]+$" {Math.Ceiling(player.GetProperty("statusRemaining").GetSingle())}s");
        var carried=state.GetProperty("bombs").EnumerateArray().FirstOrDefault(b=>b.GetProperty("carrierId").GetString()==player.GetProperty("id").GetString());
        if(carried.ValueKind!=JsonValueKind.Undefined)parts.Add($"Charge {carried.GetProperty("pumps")}/3"+(carried.GetProperty("charging").GetBoolean()?$" · {carried.GetProperty("charge").GetSingle():P0}":""));
        _live.Text=string.Join("   /   ",parts);
        int step=data.GetProperty("step").GetInt32();
        _objective.Text=complete?"Lesson clear!":failed?"Give it another try":state.GetProperty("phase").GetInt32()==0?"Get ready...":$"{step+1} / {_lesson.Objectives.Length}   {_lesson.Objectives[Math.Min(step,_lesson.Objectives.Length-1)]}";
        if(complete||failed)
        {
            _instructions.Text=data.GetProperty("feedback").GetString();
            _next.Visible=complete;_next.Text=_lesson==TutorialCourse.Lessons[^1]?"Back to lessons":"Next lesson";
            foreach(var button in _actions.GetChildren().OfType<Button>())button.FocusMode=FocusModeEnum.All;
            if(!_finished){_finished=true;Refresh();(complete?_next:_retry).CallDeferred(Control.MethodName.GrabFocus);}
        }
    }
    public void FocusAction(){if(_finished)(_next.Visible?_next:_retry).GrabFocus();}
    private void Refresh()
    {
        if(_lesson is null)return;
        if(_touch!=null)_touch.Visible=!_finished;
        if(!_finished)_instructions.Text=Instructions(_lesson.Description);
        var family=ControllerHub.Current.ActiveFamily;
        if(ControllerHub.Current.TouchMode){_tip.Text=_lesson.Tip;return;}
        string key=family==ControllerFamily.Keyboard?"Esc":ControllerProfile.ButtonName(family,_finished?ControllerProfile.CancelButton(family):JoyButton.Start);
        _tip.Text=_lesson.Tip+"  ·  "+key+(_finished?": lessons":": pause");
    }
    public static string Instructions(string text)
    {
        if(ControllerHub.Current.TouchMode)
            return text.Replace("{move}","the stick").Replace("{bomb}","Bomb").Replace("{carry}","Carry")
                .Replace("{point}","tap the arena").Replace("{remote}","Remote").Replace("{stop}","Stop");
        var f=ControllerHub.Current.ActiveFamily;
        bool keys=f==ControllerFamily.Keyboard;
        // Lessons are solo play on the first keyboard seat.
        var scheme=ControlPrompts.Scheme(f);
        string Name(BindingAction action,int max=1)=>ControlPrompts.Names(scheme,action,max);
        return text.Replace("{move}",ControlPrompts.Move(scheme))
            .Replace("{bomb}",Name(BindingAction.Bomb,keys?1:2))
            .Replace("{carry}",Name(BindingAction.Carry))
            .Replace("{point}",keys?"point with the mouse or trackpad":"tilt the right stick")
            .Replace("{remote}",Name(BindingAction.Remote))
            .Replace("{stop}",Name(BindingAction.Stop));
    }
}
