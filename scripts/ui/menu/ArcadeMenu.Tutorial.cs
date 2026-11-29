using Godot;
using Bomber.Game.Tutorial;
using BlastCircuit.UI.Hud;
namespace BlastCircuit.UI.Menu;

/// <summary>Replayable how-to lessons, grouped by mechanic, with device-aware instructions.</summary>
public partial class ArcadeMenu
{
    private void BuildTutorial()
    {
        var screen=Screen("Tutorial");
        var title=StudioTheme.Heading(screen,"How to play",48);title.Position=new(80,54);
        _lessonProgress=StudioTheme.Text(screen,"Circuit Garden · your training ground",18,StudioTheme.Muted);
        _lessonProgress.Position=new(84,122);
        var back=StudioTheme.Quiet(StudioTheme.Button(screen,"Back",()=>BackRequested?.Invoke()));
        back.Name="TutorialBack";back.Position=new(1195,73);back.Size=new(140,48);
        var list=Card(screen,new(64,166),new(538,620));
        var scroll=new ScrollContainer {Name="TutorialLessons",CustomMinimumSize=new(490,548),SizeFlagsVertical=SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};list.AddChild(scroll);
        var choices=StudioTheme.Column(scroll,7);choices.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        string chapter="";
        foreach(var lesson in TutorialCourse.Lessons)
        {
            if(chapter!=lesson.Chapter)
            {chapter=lesson.Chapter;var label=StudioTheme.Text(choices,chapter,16,StudioTheme.Clay);label.CustomMinimumSize=new(0,34);label.VerticalAlignment=VerticalAlignment.Bottom;}
            var button=StudioTheme.Button(choices,lesson.Title,()=>TutorialRequested?.Invoke(lesson.Id));
            button.Name="Lesson_"+lesson.Id;button.CustomMinimumSize=new(460,46);button.AddThemeFontSizeOverride("font_size",17);
            ListRow(button);
            button.FocusEntered+=()=>SelectLesson(lesson);_lessonButtons[lesson.Id]=button;
        }
        var detail=Card(screen,new(630,166),new(706,620));
        StudioTheme.Text(detail,"Circuit Garden",16,StudioTheme.Clay);
        _lessonTitle=StudioTheme.Heading(detail,"",32);
        _lessonCopy=Copy(detail,"",21);_lessonCopy.CustomMinimumSize=new(630,120);
        _lessonObjectives=Copy(detail,"",19);_lessonObjectives.CustomMinimumSize=new(0,92);
        _lessonTip=Hint(detail,"",18);_lessonTip.SizeFlagsVertical=SizeFlags.ExpandFill;
        _lessonStart=StudioTheme.Button(detail,"Try it!",()=>TutorialRequested?.Invoke(_selectedLesson.Id),true);
        _lessonStart.Name="StartLesson";_lessonStart.CustomMinimumSize=new(0,64);
        var practice=StudioTheme.Quiet(StudioTheme.Button(detail,"Free practice in Circuit Garden",()=>TutorialRequested?.Invoke("free")));
        practice.Name="TutorialFreePractice";practice.CustomMinimumSize=new(0,48);practice.AddThemeFontSizeOverride("font_size",17);
        RegisterNavigation("Tutorial",[back],[],_lessonButtons.Values.Cast<Control>().ToArray(),new Control[]{_lessonStart,practice});
        SelectLesson(_selectedLesson);
    }

    /// <summary>Lessons are quiet list rows; only the focused one lifts onto a key.</summary>
    private static void ListRow(Button button)
    {
        button.Alignment=HorizontalAlignment.Left;
        var row=StudioTheme.Panel(StudioTheme.Dusk,new Color(StudioTheme.Edge,.8f),1,14,18);row.ContentMarginTop=row.ContentMarginBottom=8;
        var hover=StudioTheme.Panel(StudioTheme.Dusk.Lightened(.08f),StudioTheme.Edge,1,14,18);hover.ContentMarginTop=hover.ContentMarginBottom=8;
        foreach(var state in new[]{"normal","disabled"})button.AddThemeStyleboxOverride(state,row);
        foreach(var state in new[]{"hover","pressed","hover_pressed"})button.AddThemeStyleboxOverride(state,hover);
        foreach(var state in new[]{"font_color","font_pressed_color"})button.AddThemeColorOverride(state,StudioTheme.CreamSoft);
        foreach(var state in new[]{"font_hover_color","font_hover_pressed_color"})button.AddThemeColorOverride(state,StudioTheme.Cream);
        // Focus keeps the shared butter ring; its tint over the dark row reads as a lit row.
        button.AddThemeColorOverride("font_focus_color",StudioTheme.Cream);
    }

    private void SelectLesson(TutorialLesson lesson)
    {
        _selectedLesson=lesson;_lessonTitle.Text=lesson.Title;
        _lessonCopy.Text=TutorialHud.Instructions(lesson.Description);
        _lessonObjectives.Text=string.Join('\n',lesson.Objectives.Select((text,index)=>$"{index+1}. {text}"));
        _lessonTip.Text=lesson.Tip;
        _lessonStart.Text=_completedLessons.Contains(lesson.Id)?"Play again":"Try it!";
    }
    public void RememberLesson(string id)
    {
        SelectLesson(TutorialCourse.Get(id));
        _savedFocus["Tutorial"]=_lessonButtons[id];
        _columnFocus[("Tutorial",0)]=_lessonButtons[id];
    }
    public void TutorialProgress(IEnumerable<string> completed)
    {
        _completedLessons.Clear();_completedLessons.UnionWith(completed.Where(TutorialCourse.Contains));
        foreach(var lesson in TutorialCourse.Lessons)_lessonButtons[lesson.Id].Text=(_completedLessons.Contains(lesson.Id)?"★  ":"")+lesson.Title;
        _lessonProgress.Text=$"Circuit Garden · {_completedLessons.Count} / {TutorialCourse.Lessons.Count} lessons cleared";
        SelectLesson(_selectedLesson);
    }
    private void RefreshTutorialPrompts(){if(_lessonCopy!=null)SelectLesson(_selectedLesson);}
}
