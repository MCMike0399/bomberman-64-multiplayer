using Godot;
using Bomber.Client.Startup;
using BlastCircuit.App;
using BlastCircuit.Arena;
using BlastCircuit.Rendering;
namespace BlastCircuit.UI.Menu;

/// <summary>Settings and pause screens, local preferences and update status.</summary>
public partial class ArcadeMenu
{
    /// <summary>
    /// The Windows-only renderer rows. A playtest may force them on macOS/Linux
    /// (--qa-windows-settings-rows) so the Windows layout is audited at the minimum
    /// window on every lane; without --playtest= it is ignored.
    /// </summary>
    internal static bool WindowsRendererRows=>OperatingSystem.IsWindows()||
        OS.GetCmdlineUserArgs() is var args&&args.Contains("--qa-windows-settings-rows")&&args.Any(a=>a.StartsWith("--playtest="));

    private void BuildSettings()
    {
        bool rendererRows=WindowsRendererRows;
        var screen=Screen("Settings");var box=Card(screen,new(140,52),new(1160,rendererRows?776:748));
        box.AddThemeConstantOverride("separation",10);
        var header=StudioTheme.Row(box,16);StudioTheme.Heading(header,"Settings",42);
        var saved=StudioTheme.Hint(header,"Saved on this device",15);saved.AutowrapMode=TextServer.AutowrapMode.Off;saved.SizeFlagsVertical=SizeFlags.ShrinkCenter;
        var scroll=new ScrollContainer {Name="SettingsScroll",SizeFlagsVertical=SizeFlags.ExpandFill,
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};box.AddChild(scroll);
        var columns=StudioTheme.Row(scroll,26);columns.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var player=StudioTheme.Column(columns,8);player.CustomMinimumSize=new(516,440);
        columns.AddChild(new ColorRect {Color=StudioTheme.Edge,CustomMinimumSize=new(2,0),MouseFilter=MouseFilterEnum.Ignore});
        var updates=StudioTheme.Column(columns,4);updates.CustomMinimumSize=new(516,440);
        SettingsHeading(player,"Sound & controls",(icon,at)=>
        {
            for(int i=-1;i<=1;i++)
            {
                var center=at+Vector2.Right*i*7;
                icon.DrawLine(center+Vector2.Up*9,center+Vector2.Down*9,StudioTheme.Butter,2,true);
                icon.DrawCircle(center+Vector2.Down*(i==0?-4:3),3,StudioTheme.Butter,true,-1,true);
            }
        });
        SettingsHeading(updates,"Display",(icon,at)=>
        {
            icon.DrawRect(new Rect2(at-new Vector2(10,8),new Vector2(20,14)),StudioTheme.Butter,false,2.5f,true);
            icon.DrawLine(at+new Vector2(-6,10),at+new Vector2(6,10),StudioTheme.Butter,2.5f,true);
        });
        _volumeLabel=StudioTheme.Text(player,"Sound volume: 80%",18,StudioTheme.CreamSoft);
        _volume=new HSlider {Name="SoundVolume",MinValue=0,MaxValue=100,Step=5,Value=80,CustomMinimumSize=new(460,38)};player.AddChild(_volume);
        HighlightSlider(_volume,_volumeLabel);
        _volume.FocusEntered+=()=>scroll.ScrollVertical=0;
        _volume.ValueChanged+=value=>{_volumeLabel.Text=$"Sound volume: {value:0}%";SettingsChanged?.Invoke();};
        _vibration=new ArcadeToggle {Name="Vibration",Text="Controller vibration",CustomMinimumSize=new(460,56)};player.AddChild(_vibration);
        _vibration.Toggled+=_=>SettingsChanged?.Invoke();
        var rumble=StudioTheme.Row(player,14);
        var test=StudioTheme.Button(rumble,"Test vibration",()=>TestVibrationRequested?.Invoke());test.Name="TestVibration";test.CustomMinimumSize=new(190,46);test.AddThemeFontSizeOverride("font_size",16);
        var rumbleHint=StudioTheme.Hint(rumble,"Feel explosions and impacts on supported controllers.",14);rumbleHint.SizeFlagsHorizontal=SizeFlags.ExpandFill;rumbleHint.VerticalAlignment=VerticalAlignment.Center;
        _settingsNotice=StudioTheme.Hint(player,"",15);
        SettingsHeading(player,"Battle",(icon,at)=>ArcadeIcons.Bomb(icon,at+Vector2.Down*2,9,StudioTheme.Butter));
        const float settingWidth=274;
        var lighting=new ArcadeRuleDial {Name="StageLighting",Caption="Local lighting",ValueWidth=settingWidth,
            ReadValue=()=>StageLighting.For(LocalStageTime).Label,
            ChangeValue=direction=>{LocalStageTime=(StageTime)(((int)LocalStageTime+direction+4)%4);SettingsChanged?.Invoke();}};
        player.AddChild(lighting);
        Hint(player,"Online rounds use the server's lighting.",14);
        _performanceMetrics=new ArcadeToggle {Name="PerformanceMetrics",Text="Performance metrics · F3",CustomMinimumSize=new(460,56),
            TooltipText="FPS, timing, VRAM, draw calls and local CPU/GPU temperatures. N/A means no readable sensor."};player.AddChild(_performanceMetrics);
        _performanceMetrics.Toggled+=_=>SettingsChanged?.Invoke();
        var mapping=StudioTheme.Button(player,"Button mapping",()=>Navigation?.Invoke("Bindings"));mapping.Name="SettingsBindings";
        mapping.CustomMinimumSize=new(460,52);mapping.TooltipText="Choose the keys and buttons for each action.";
        var graphics=new ArcadeRuleDial {Name="GraphicsPreset",Caption="Graphics",ValueWidth=settingWidth,
            ReadValue=()=>Graphics.ToString(),ChangeValue=direction=>
            {Graphics=(GraphicsPreset)(((int)Graphics+direction+3)%3);_graphicsDescription.Text=GraphicsQuality.Description(Graphics);SettingsChanged?.Invoke();}};
        updates.AddChild(graphics);
        _graphicsDescription=Hint(updates,GraphicsQuality.Description(Graphics),14);
        if(rendererRows)
        {
            string folder=WindowsLaunchGuard.Argument(OS.GetCmdlineUserArgs(),"--launcher-state-dir")??Path.Combine(OS.GetUserDataDir(),"startup");
            var launch=new WindowsLaunchGuard(folder);string[] choices=["auto","vulkan","d3d12"],labels=["Auto","Vulkan","DirectX 12"];
            string selected="auto";
            // The launcher can finish committing update recovery while Settings is open.
            var refresh=new Godot.Timer {WaitTime=.25};
            screen.AddChild(refresh);
            void ReadSelection()=>selected=launch.ReadPreference().Renderer;
            refresh.Timeout+=ReadSelection;
            screen.VisibilityChanged+=()=>
            {
                if(screen.IsVisibleInTree()){ReadSelection();refresh.Start();}
                else refresh.Stop();
            };
            // The save result lives in the dial's own row, so this column keeps one fixed
            // height and "Check now" stays inside the minimum 1024x640 window.
            ArcadeRuleDial renderer=null!;
            void Status(string caption,string detail){renderer.Caption=caption;renderer.TooltipText=detail;}
            renderer=new ArcadeRuleDial {Name="RendererChoice",Caption="Renderer",ValueWidth=190,
                TooltipText="Renderer changes apply the next time you open the game.",
                ReadValue=()=>labels[Array.IndexOf(choices,selected)],ChangeValue=direction=>
                {
                    ReadSelection();
                    string next=choices[(Array.IndexOf(choices,selected)+direction+choices.Length)%choices.Length];
                    const string unsaved="Could not save the renderer choice. Check this folder's write permissions.";
                    try {launch.SelectRenderer(next);selected=next;Status("Renderer · on restart","Saved. Reopen the game to use this renderer.");}
                    catch(IOException){Status("Renderer · not saved",unsaved);}
                    catch(UnauthorizedAccessException){Status("Renderer · not saved",unsaved);}
                }};
            updates.AddChild(renderer);
        }
        var mode=new ArcadeRuleDial {Name="DisplayMode",Caption="Display mode",ValueWidth=settingWidth,
            ReadValue=()=>Fullscreen?"Fullscreen":"Windowed",
            ChangeValue=_=>{Fullscreen=!Fullscreen;SettingsChanged?.Invoke();}};
        updates.AddChild(mode);
        var resolution=new ArcadeRuleDial {Name="DisplayResolution",Caption="Resolution",ValueWidth=settingWidth,
            ReadValue=()=>DisplayModeController.ResolutionLabel(Resolution,DisplayModeController.Current.ScreenPixels),ChangeValue=direction=>
            {
                var sizes=DisplayModeController.Current.AvailableResolutions();
                Resolution=sizes[(Array.IndexOf(sizes,Resolution)+direction+sizes.Length)%sizes.Length];SettingsChanged?.Invoke();
            }};
        updates.AddChild(resolution);
        if(OS.HasFeature("ios"))mode.Visible=resolution.Visible=false;
        if(rendererRows)
        {
            // Leave room for the Windows renderer choice without scrolling
            // the volume label off the top of the other column.
            foreach(var dial in updates.GetChildren().OfType<ArcadeRuleDial>())
                dial.CustomMinimumSize=new(0,48);
        }
        _resolutionHint=Hint(updates,ResolutionHint(),14);
        DisplayModeController.Current.RenderSizeChanged+=()=>{if(IsInstanceValid(_resolutionHint))_resolutionHint.Text=ResolutionHint();};
        _frameCapLabel=StudioTheme.Text(updates,FrameCapText(0),18,StudioTheme.CreamSoft);
        _frameCap=new HSlider {Name="FrameCap",MinValue=0,MaxValue=PlayerPreferences.FrameCaps.Length-1,Step=1,
            Value=PlayerPreferences.FrameCaps.Length-1,CustomMinimumSize=new(460,36),
            TooltipText="Limits rendered frames to save power and heat. Unlimited still follows display sync."};updates.AddChild(_frameCap);
        HighlightSlider(_frameCap,_frameCapLabel);
        _frameCap.ValueChanged+=_=>{_frameCapLabel.Text=FrameCapText(FrameCap);SettingsChanged?.Invoke();};
        updates.AddChild(new Control {CustomMinimumSize=new(0,4)});
        var updater=updates;
        if(OS.HasFeature("ios")){updater=StudioTheme.Column(updates,4);updater.Visible=false;}
        SettingsHeading(updater,"Game updates",(icon,at)=>
        {
            icon.DrawArc(at,9,-1.5f*Mathf.Pi,.15f,28,StudioTheme.Butter,2.5f,true);
            icon.DrawPolyline([at+new Vector2(4,-2),at+new Vector2(9,3),at+new Vector2(13,-3)],StudioTheme.Butter,2.5f,true);
        });
        _automaticUpdates=new ArcadeToggle {Name="AutomaticUpdates",Text="Check automatically",CustomMinimumSize=new(0,56),ButtonPressed=true};updater.AddChild(_automaticUpdates);
        _automaticUpdates.Toggled+=_=>SettingsChanged?.Invoke();
        _settingsUpdates=BuildUpdateControls(updater,"");
        var back=StudioTheme.Button(box,"Back",()=>BackRequested?.Invoke());back.Name="SettingsBack";back.CustomMinimumSize=new(220,52);back.SizeFlagsHorizontal=SizeFlags.ShrinkEnd;
        RegisterNavigation("Settings",[],[back],Choices(player),Choices(updates));
    }

    private static void SettingsHeading(Node parent,string title,Action<Control,Vector2> paint)
    {
        var row=StudioTheme.Row(parent,10);
        var icon=new Control {CustomMinimumSize=new(26,26),MouseFilter=MouseFilterEnum.Ignore};
        row.AddChild(icon);
        icon.Draw+=()=>paint(icon,icon.Size*.5f);
        Section(row,title);
    }

    private static void HighlightSlider(HSlider slider,Label label)
    {
        void Highlight()=>label.AddThemeColorOverride("font_color",slider.HasFocus()?StudioTheme.Butter:StudioTheme.CreamSoft);
        slider.FocusEntered+=Highlight;
        slider.FocusExited+=Highlight;
    }

    private sealed record UpdateControls(Label Status,Button Check,Button Install);

    private UpdateControls BuildUpdateControls(Node parent,string prefix)
    {
        var status=Hint(parent,"",15);status.Name=prefix+"UpdateStatus";
        var actions=StudioTheme.Row(parent,10);
        var check=StudioTheme.Button(actions,"Check now",()=>CheckUpdatesRequested?.Invoke());check.Name=prefix+"CheckUpdates";
        var install=StudioTheme.Button(actions,"Restart to update",()=>InstallUpdateRequested?.Invoke(),true);
        install.Name=prefix+"InstallUpdate";install.Visible=false;
        return new(status,check,install);
    }

    private void BuildUpdates()
    {
        var screen=Screen("Updates");var box=Card(screen,new(420,300),new(600,0));
        StudioTheme.Heading(box,"Game updates",42);
        _menuUpdates=BuildUpdateControls(box,"Menu");
        var back=StudioTheme.Button(box,"Back",()=>BackRequested?.Invoke());
        back.Name="UpdatesBack";back.SizeFlagsHorizontal=SizeFlags.ShrinkEnd;
        RegisterNavigation("Updates",[],[back],[_menuUpdates.Check,_menuUpdates.Install]);
    }

    private Label _pauseTitle=null!;
    private PanelContainer _pauseLive=null!;
    private bool _pauseOnline;
    private string _pauseLeaveHelp="";

    private void BuildPause()
    {
        var screen=Screen("Pause");var box=Card(screen,new(440,150),new(560,0));
        _pauseTitle=StudioTheme.Heading(box,"Paused",42);
        // Online authority keeps running: this warning stays visible whichever action is focused.
        _pauseLive=StatusChip(box,"Live · the match keeps running",StudioTheme.Butter);_pauseLive.Name="PauseLive";_pauseLive.SizeFlagsHorizontal=SizeFlags.ShrinkBegin;
        var resume=StudioTheme.Button(box,"Resume",()=>ResumeRequested?.Invoke(),true);resume.Name="ResumeGame";resume.CustomMinimumSize=new(0,62);
        var tools=StudioTheme.Column(box,10);
        _pauseFreeCamera=StudioTheme.Button(tools,"Free camera",()=>FreeCameraRequested?.Invoke());_pauseFreeCamera.Name="OpenFreeCamera";
        _retryLesson=StudioTheme.Button(tools,"Retry lesson",()=>{if(_pausedTutorial is {} id)TutorialRequested?.Invoke(id);});_retryLesson.Name="PauseRetryLesson";_retryLesson.Visible=false;
        var settings=StudioTheme.Button(tools,"Settings",()=>Navigation?.Invoke("Settings"));settings.Name="PauseSettings";
        box.AddChild(new ColorRect {Color=new Color(StudioTheme.Edge,.9f),CustomMinimumSize=new(0,2),MouseFilter=MouseFilterEnum.Ignore});
        var exits=StudioTheme.Row(box,12);
        _pauseLeave=StudioTheme.Button(exits,"Leave game",()=>LeaveRequested?.Invoke());_pauseLeave.Name="LeaveGame";_pauseLeave.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var quit=StudioTheme.Quiet(StudioTheme.Button(exits,"Quit to desktop",()=>Navigation?.Invoke("Quit")));quit.Name="PauseQuit";quit.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        quit.Visible=!OS.HasFeature("ios");
        var help=HintLine(box,()=>"");help.Name="PauseHelp";
        Control[] column=[resume,_pauseFreeCamera,_retryLesson,settings];
        RegisterNavigation("Pause",[],[_pauseLeave,quit],column);
        Explain(help,resume,"Return to the arena.");
        Explain(help,_pauseFreeCamera,()=>_pauseOnline?"Look around while your bomber stands still.":"Look around the arena. Play or freeze the match.");
        Explain(help,_retryLesson,"Restart this lesson.");
        Explain(help,settings,"Sound, display and controls.");
        Explain(help,_pauseLeave,()=>_pauseLeaveHelp);
        Explain(help,quit,"Quit after confirmation.");
    }

    /// <summary>A small rounded label for status that must stay visible, such as a live online match.</summary>
    private static PanelContainer StatusChip(Node parent,string text,Color tone)
    {
        var chip=new PanelContainer {SizeFlagsVertical=SizeFlags.ShrinkCenter,MouseFilter=MouseFilterEnum.Ignore};
        var style=StudioTheme.Panel(new Color(tone,.16f),new Color(tone,.85f),2,16,0);
        style.ContentMarginLeft=style.ContentMarginRight=14;style.ContentMarginTop=4;style.ContentMarginBottom=6;
        chip.AddThemeStyleboxOverride("panel",style);parent.AddChild(chip);
        StudioTheme.Text(chip,text,15,tone).Name="ChipText";
        return chip;
    }

    private Label _quitHint=null!;
    /// <summary>A confirmation card, so one stray Back or B press at Mode Select never closes the game.</summary>
    private void BuildQuit()
    {
        var screen=Screen("Quit");var box=Card(screen,new(420,300),new(600,0));
        StudioTheme.Heading(box,"Quit Blast Circuit?",42);
        _quitHint=Copy(box,"",18);_quitHint.Name="QuitHint";
        var row=StudioTheme.Row(box,14);
        var stay=StudioTheme.Button(row,"Keep playing",()=>BackRequested?.Invoke(),true);stay.Name="QuitCancel";stay.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var quit=StudioTheme.Button(row,"Quit to desktop",()=>QuitRequested?.Invoke());quit.Name="QuitConfirm";quit.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        RegisterNavigation("Quit",[],[stay,quit]);
    }

    public void ShowQuit(bool inSession,bool restoreFocus=false,bool forgeDraft=false)
    {
        _quitHint.Text=forgeDraft?"Your Forge draft has unsaved changes. Return to Forge to save them before quitting.":inSession?"Your current game ends and the app closes.":"Your settings are already saved.";
        ShowScreen("Quit",restoreFocus);
    }

    public void ConfigurePreferences(PlayerPreferences preferences)
    {
        _name.Text=preferences.PlayerName;_server.Text=preferences.ServerUrl;
        _automaticUpdates.SetPressedNoSignal(preferences.AutomaticUpdates);
        _vibration.SetPressedNoSignal(preferences.Vibration);_volume.SetValueNoSignal(preferences.Volume*100);
        _volumeLabel.Text=$"Sound volume: {preferences.Volume*100:0}%";
        LocalStageTime=preferences.StageLighting;
        ConfigurePerformanceMetrics(preferences.PerformanceMetrics);
        _frameCap.SetValueNoSignal(Array.IndexOf(PlayerPreferences.FrameCaps,PlayerPreferences.ValidFrameCap(preferences.FrameCap)));
        _frameCapLabel.Text=FrameCapText(FrameCap);
        ConfigureDisplay(preferences.Fullscreen,preferences.Resolution);
        Graphics=preferences.Graphics;_graphicsDescription.Text=GraphicsQuality.Description(Graphics);
    }

    /// <summary>Resolution applies immediately; state the real 3D output so every choice is observable.</summary>
    private static string ResolutionHint()
    {
        var render=DisplayModeController.Current.RenderSize;
        if(render==Vector2I.Zero)return "Window size, or fullscreen 3D resolution. Fits your display; menus stay sharp.";
        return $"3D renders at {render.X} x {render.Y}. Applies instantly; menus stay sharp.";
    }

    private static string FrameCapText(int cap)=>cap==0?"Frame rate cap: Unlimited":$"Frame rate cap: {cap} FPS";

    public bool Fullscreen {get;private set;}=true;
    public void ConfigurePerformanceMetrics(bool enabled)=>_performanceMetrics.SetPressedNoSignal(enabled);
    public Vector2I Resolution {get;private set;}
    public void ConfigureDisplay(bool fullscreen,Vector2I resolution){Fullscreen=fullscreen;Resolution=resolution;}

    public void UpdateStatus(string version,string status,bool busy,bool ready,bool canInstall)
    {
        _updateBadge.Visible=ready;
        string message=$"{version} · {status}";
        bool settingsChanged=ShowUpdateStatus(_settingsUpdates,message,busy,ready,canInstall);
        bool menuChanged=ShowUpdateStatus(_menuUpdates,message,busy,ready,canInstall);
        if((_screen=="Settings"&&settingsChanged)||(_screen=="Updates"&&menuChanged))
        {
            RefreshNavigation();
            if(!CanFocus(GetViewport().GuiGetFocusOwner()))FocusScreen(restore:true);
        }
    }

    private static bool ShowUpdateStatus(UpdateControls controls,string message,bool busy,bool ready,bool canInstall)
    {
        controls.Status.Text=message;
        bool checkDisabled=busy||ready,installDisabled=busy||!canInstall;
        bool changed=controls.Check.Disabled!=checkDisabled||controls.Install.Visible!=ready||controls.Install.Disabled!=installDisabled;
        controls.Check.Disabled=checkDisabled;
        controls.Install.Visible=ready;
        controls.Install.Disabled=installDisabled;
        controls.Install.TooltipText=canInstall?"Restart to install the verified update.":"Leave your current room before updating.";
        return changed;
    }

    public void SettingsNotice(string text)=>_settingsNotice.Text=text;

    public bool PauseFreeCameraAvailable
    {
        set
        {
            if(_pauseFreeCamera.Visible==value)return;
            _pauseFreeCamera.Visible=value;
            if(_screen=="Pause")RefreshNavigation();
        }
    }

    public void ShowPause(bool online,bool training,bool allowFreeCamera,string? origin,string? lesson=null,bool restoreFocus=false,bool forgePlaytest=false)
    {
        PauseFreeCameraAvailable=allowFreeCamera;
        _pausedTutorial=training?lesson??"free":null;_retryLesson.Visible=training;
        _pauseLeave.Text=forgePlaytest?"Back to Forge":training?"Back to lessons":online?"Leave room":"Leave game";
        _pauseTitle.Text=online?"Game menu":"Paused";
        _pauseLive.Visible=online;
        _pauseOnline=online;
        _pauseLeaveHelp=forgePlaytest?"Your draft stays in Forge.":training?"Return to lesson select.":online?"Leave this room and return to Online.":origin switch
        {
            "Practice"=>"Return to practice setup.",
            "Setup"=>"End this battle and return to setup.",
            _=>"End this session and return to mode select.",
        };
        ShowScreen("Pause",restoreFocus);
    }
}
