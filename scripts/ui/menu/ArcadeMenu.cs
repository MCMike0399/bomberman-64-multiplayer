using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Tutorial;
using System.Text.Json;
using BlastCircuit.Arena;
using BlastCircuit.Forge;
using BlastCircuit.InputDevices;
using BlastCircuit.Rendering;
namespace BlastCircuit.UI.Menu;

/// <summary>Mode, setup, connection, lobby and result screens; emits intent to the composition root.</summary>
public partial class ArcadeMenu : Control
{
    public event Action<string>? Navigation;
    public event Action<string>? TutorialRequested;
    private readonly Dictionary<string,Button> _lessonButtons=[];
    private readonly HashSet<string> _completedLessons=[];
    private TutorialLesson _selectedLesson=TutorialCourse.Lessons[0];
    private Label _lessonTitle=null!,_lessonCopy=null!,_lessonTip=null!,_lessonObjectives=null!,_lessonProgress=null!;
    private Button _lessonStart=null!;
    public event Action<int>? AppearanceChanged;
    private readonly Dictionary<string,int> _lobbyAppearances=[];
    private sealed record LobbyRow(PanelContainer Panel,CharacterPreview Preview,Label Seat,Label Name,Label Team,Label State);
    private readonly Dictionary<string,LobbyRow> _lobbyRows=[];
    public event Action? RoomSettingsChanged;
    /// <summary>Pause → Leave ends the session; the composition root decides which page it returns to.</summary>
    public event Action? LeaveRequested, QuitRequested;
    public event Action? LocalRequested, ReplayRequested, BackRequested, StartRoomRequested, ResumeRequested, SettingsChanged, TestVibrationRequested, CheckUpdatesRequested, InstallUpdateRequested;
    public event Action? FreeCameraRequested;
    private Button _retryLesson=null!,_pauseLeave=null!,_pauseFreeCamera=null!;
    private string? _pausedTutorial;
    private Button _startRoom=null!,_copyCode=null!,_roomRules=null!;
    private string? _roomCode;
    public event Action? IdentityChanged;
    /// <summary>A page showing the arena dial and its miniature was presented; true restores saved focus.</summary>
    public event Action<bool>? ArenaDialShown;
    private ArcadeModeButton _replay=null!;
    private Label _partyHint=null!,_settingsNotice=null!,_volumeLabel=null!;
    private CheckButton _vibration=null!;
    private HSlider _volume=null!,_frameCap=null!;
    private Label _frameCapLabel=null!;
    private CheckButton _automaticUpdates=null!;
    private CheckButton _performanceMetrics=null!;
    public bool PerformanceMetricsEnabled=>_performanceMetrics.ButtonPressed;
    private Control _updateBadge=null!;
    private UpdateControls _settingsUpdates=null!,_menuUpdates=null!;
    public bool AutomaticUpdates=>_automaticUpdates.ButtonPressed;
    private JsonElement? _party;
    private string? _localPlayer;
    public bool VibrationEnabled=>_vibration.ButtonPressed;
    public float SoundVolume=>(float)_volume.Value/100;
    public int FrameCap=>BlastCircuit.App.PlayerPreferences.FrameCaps[(int)_frameCap.Value];
    public StageTime LocalStageTime {get;private set;}=StageTime.Midday;
    public event Action<NetworkMode>? OnlineRequested;
    private Control _content=null!;
    private ArcadeBackdrop _background=null!;
    private Label _notice=null!,_lobbyStatus=null!,_joinCode=null!;
    private GridContainer _roster=null!;
    private OptionButton _stage=null!,_difficulty=null!;
    private Button _launch=null!;
    private Label _setupTitle=null!,_stageDescription=null!,_setupHint=null!;
    private ArcadeRuleDial _cpuLevel=null!;
    private Control _cpuGroup=null!;
    private readonly List<ArcadeRuleDial> _ruleDials=[];
    private ArcadeRuleDial _stageDial=null!;
    private SpinBox _bots=null!,_wins=null!,_rounds=null!;
    private RosterSelection _localPlayers=null!;
    private Label _rosterSummary=null!;
    private Control _hostBotBox=null!;
    private Button _editPlayers=null!;
    private ArcadeRuleDial _onlineAppearanceButton=null!;
    private int _hostingPreference;
    private StagePreview? _onlineStage;
    private VBoxContainer _standingsBoard=null!;
    private float _standingsRowHeight;
    private CharacterPreview _onlinePreview=null!;
    private CharacterPreview _winnerPreview=null!;
    private VBoxContainer _resultRows=null!;
    private Label _resultTitle=null!;
    private int _onlineAppearance;
    private CheckButton _sudden=null!,_ghosts=null!;
    private LineEdit _server=null!,_name=null!,_code=null!;
    private readonly Dictionary<string,Control> _screens=[];
    private bool _practice;
    private AdvancedRules _advanced=new();
    private TeamRules _teams = new();
    private string _teamReturn = "Setup";
    private Button _teamSettings = null!;
    private ArcadeRuleDial _teamAttack = null!;
    private readonly ArcadeRuleDial[] _teamSeats = new ArcadeRuleDial[8];
    private Dictionary<int, BattleTeam> _teamPreview = [];
    private Label _teamStatus = null!, _teamHint = null!;
    private Label _advancedHint=null!,_itemCount=null!;
    /// <summary>One-line help per control, shown in its page's hint line on focus or pointer hover.</summary>
    private readonly Dictionary<Control,(Label Line,Func<string> Text)> _hints=[];
    private readonly Dictionary<Label,Func<string>> _hintFallbacks=[];
    private Control? _hovered;
    private string _advancedReturn="Setup";
    private string _screen="Modes";
    private BindingsPanel _bindings=null!;
    private readonly Dictionary<string,FocusLayout> _focusLayouts=[];
    private readonly Dictionary<string,Control> _savedFocus=[];
    private readonly Dictionary<string,int> _activeColumn=[];
    private readonly Dictionary<(string,int),Control> _columnFocus=[];
    private string _page="Modes";
    private Control? _connectionFocus;
    private Control? _modeShortcut;
    private int _focusRevision;

    private DateTimeOffset? _countdown;
    private readonly List<Button> _onlineButtons=[];
    private PromptBar _inputFooter=null!;
    private Control _menuFooter=null!;
    internal ForgeEditor Forge {get;private set;}=null!;
    public int HumanCount => _practice?1:_localPlayers.Roster.Humans;
    public int[] PlayerAppearances => _practice?new[]{_localPlayers.Roster.AuthorityAppearances().FirstOrDefault()}:_localPlayers.Roster.AuthorityAppearances();
    public object ArenaPreparationDiagnostics=>_background.PreparationDiagnostics;
    public Task PrepareArenas(PreparationDrawBatch batch)=>_background.PrepareArenas(StageIds,batch);
    public object RosterState=>_localPlayers.DiagnosticState;
    public int OnlineAppearance=>_onlineAppearance;
    public string ServerUrl=>_server.Text.Trim();
    public string PlayerName=>_name.Text.Trim();
    public string Code=>_code.Text.Trim();
    public bool Practice=>_practice;
    public SessionSettings Settings => BuildSettings(_practice?0:_localPlayers.Roster.CpuPlayers);
    public SessionSettings OnlineSettings=>BuildSettings((int)_bots.Value);
    private SessionSettings BuildSettings(int bots)=>new(StageIds[_stage.Selected],bots,(int)_wins.Value,(int)_rounds.Value,_sudden.ButtonPressed,_ghosts.ButtonPressed,new[]{"easy","normal","hard"}[_difficulty.Selected]){Advanced=_advanced,Teams=_practice?new():_teams,Hosting=new[]{"auto","server","peer"}[_hostingPreference]};
    private static readonly string[] StageIds=["sunken-temple","rock-garden","up-and-down","top-rules","blizzard-battle","greedy-trap","field-of-grass","in-the-gutter","sea-sick","lost-at-sea"];
    internal static IReadOnlyList<string> BattleStageIds=>StageIds;
    public override void _Ready()
    {
        Theme=StudioTheme.Create();SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _background=new ArcadeBackdrop();AddChild(_background);_background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _content=new Control();AddChild(_content);_content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        BuildModes();BuildTutorial();BuildControls();BuildRoster();BuildSetup();BuildTeams();BuildAdvanced();BuildOnline();BuildLobby();BuildResults();BuildSettings();BuildUpdates();BuildBindings();BuildPause();BuildQuit();
        var forge=Screen("Forge");
        Forge=new ForgeEditor {Name="ForgeEditor"};forge.AddChild(Forge);Forge.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var footer=new HBoxContainer {AnchorTop=1,AnchorBottom=1,AnchorRight=1,OffsetTop=-58,OffsetBottom=-14,OffsetLeft=58,OffsetRight=-58,Alignment=BoxContainer.AlignmentMode.Center};AddChild(footer);
        _menuFooter=footer;
        // Prompts sit on a soft charcoal pill so they read over any part of the diorama.
        var prompts=new PanelContainer {MouseFilter=MouseFilterEnum.Ignore,SizeFlagsVertical=SizeFlags.ShrinkCenter};
        var pill=StudioTheme.Panel(new Color(StudioTheme.Night,.72f),new Color(StudioTheme.Edge,.8f),1,22,0);pill.ContentMarginLeft=pill.ContentMarginRight=16;pill.ContentMarginTop=6;pill.ContentMarginBottom=8;
        prompts.AddThemeStyleboxOverride("panel",pill);footer.AddChild(prompts);
        _inputFooter=new PromptBar {Studio=true};prompts.AddChild(_inputFooter);UpdateInputFooter();ControllerHub.Current.PromptChanged+=UpdateInputFooter;
        var spacer=new Control {SizeFlagsHorizontal=SizeFlags.ExpandFill};footer.AddChild(spacer);
        StudioTheme.Text(footer,"Burbuja",15,StudioTheme.Muted).VerticalAlignment=VerticalAlignment.Center;
        ShowScreen("Modes");
    }
    private void UpdateInputFooter()
    {
        UpdateNavigationPrompt(GetViewport().GuiGetFocusOwner());
        RefreshTutorialPrompts();
    }

    private void UpdateNavigationPrompt(Control? focus)
    {
        bool columns=_focusLayouts.TryGetValue(_screen,out var layout)&&layout.Columns.Length>1;
        var action=focus switch
        {
            Slider=>MenuAction.Slide,
            ArcadeRuleDial=>MenuAction.Dial,
            _=>MenuAction.Select
        };
        _inputFooter.SetPrompt(ControllerProfile.Menu(ControllerHub.Current.ActiveFamily,columns,action));
    }
    public override void _ExitTree(){ControllerHub.Current.PromptChanged-=UpdateInputFooter;}
    private Control Screen(string name)
    {var control=new Control();_content.AddChild(control);control.AnchorLeft=control.AnchorRight=.5f;control.AnchorTop=control.AnchorBottom=.5f;control.OffsetLeft=-720;control.OffsetRight=720;control.OffsetTop=-450;control.OffsetBottom=450;_screens[name]=control;return control;}
    private static VBoxContainer Card(Node parent,Vector2 position,Vector2 size)
    {
        var panel=new PanelContainer {Position=position,Size=size};panel.AddThemeStyleboxOverride("panel",StudioTheme.Card());parent.AddChild(panel);return StudioTheme.Column(panel,14);
    }
    private static Label Section(Node parent,string text)=>StudioTheme.Heading(parent,text,22);
    private static Label Copy(Node parent,string text,int size=16)
    {var label=StudioTheme.Text(parent,text,size,StudioTheme.CreamSoft);label.AutowrapMode=TextServer.AutowrapMode.WordSmart;return label;}
    /// <summary>Secondary explanatory copy: wrapped, smaller and muted so it never competes with controls.</summary>
    private static Label Hint(Node parent,string text,int size=16)
    {var label=Copy(parent,text,size);label.AddThemeColorOverride("font_color",StudioTheme.Muted);return label;}
    private static MarginContainer Inset(Node parent,int left,int top=0)
    {
        var margin=new MarginContainer();margin.AddThemeConstantOverride("margin_left",left);margin.AddThemeConstantOverride("margin_top",top);
        parent.AddChild(margin);return margin;
    }
    private VBoxContainer _results=null!;
    public override void _Process(double delta)
    {
        if (Visible) _menuFooter.Visible = _screen != "Forge" && !ExternalTextFocused && !ControllerHub.Current.TouchMode;
        if(_screen=="Results"&&_standingsBoard.IsVisibleInTree())FitStandings();
        if(_screen is "Setup" or "Teams" or "Advanced" or "Pause" or "Results")UpdateHints();
    }
    /// <summary>Attach help to a control: keyboard/controller focus and mouse hover both reveal it.</summary>
    private void Explain(Label line,Control control,Func<string> text)
    {
        _hints[control]=(line,text);
        control.FocusEntered+=()=>_hovered=null;
        control.MouseEntered+=()=>_hovered=control;
        control.MouseExited+=()=>{if(_hovered==control)_hovered=null;};
    }
    private void Explain(Label line,Control control,string text)=>Explain(line,control,()=>text);
    /// <summary>A hint line shows the hovered control, else the focused one, else the page's default.</summary>
    private Label HintLine(Node parent,Func<string> fallback,int lines=2)
    {
        var line=StudioTheme.Hint(parent,"",16);line.AddThemeColorOverride("font_color",StudioTheme.CreamSoft);
        line.CustomMinimumSize=new(0,24*lines);line.VerticalAlignment=VerticalAlignment.Top;line.MouseFilter=MouseFilterEnum.Ignore;
        _hintFallbacks[line]=fallback;return line;
    }
    private void UpdateHints()
    {
        var focus=GetViewport().GuiGetFocusOwner();
        foreach(var (line,fallback) in _hintFallbacks)
        {
            if(!line.IsVisibleInTree())continue;
            string? text=null;
            if(_hovered is {} hover&&hover.IsVisibleInTree()&&hover is not BaseButton {Disabled:true}&&_hints.TryGetValue(hover,out var h)&&h.Line==line)text=h.Text();
            else if(focus is not null&&_hints.TryGetValue(focus,out var f)&&f.Line==line)text=f.Text();
            line.Text=text??fallback();
        }
    }
    public void ShowScreen(string screen,bool restoreFocus=false)
    {
        _background.Visible=screen!="Forge"&&(screen is not ("Pause" or "Settings" or "Updates" or "Bindings" or "Quit") || !_overlayBackground);
        if(screen=="Bindings"&&_screen!="Bindings")_bindings.Open();
        // Compact overlays keep the diorama framing of the page beneath them.
        if(screen is not ("Quit" or "Updates"))_background.Page=screen=="RematchSetup"?"HostSetup":screen;_background.Quiet=screen=="Roster";_background.Results=screen=="Results";_background.QueueRedraw();
        _page=screen;
        _screen=screen is "Practice" or "HostSetup" or "RematchSetup"?"Setup":screen;
        if(screen is not ("Advanced" or "Teams"))_practice=screen=="Practice";
        ((Button)_screens["Setup"].FindChild("SetupBack",true,false)).Text=screen=="RematchSetup"?"Leave room":"Back";
        _setupTitle.Text=screen=="RematchSetup"?"Choose the next arena":_practice?"Practice Setup":screen=="HostSetup"?"Private Room Settings":"Match Setup";
        _launch.Disabled=false;_stageDial.Disabled=false;
        _teamSettings.Disabled=false;
        _teamSettings.Visible=!_practice;
        _teamSettings.Text = _teams.Enabled ? "Teams · On" : "Teams · Off";
        _stageDial.ConfirmValue=screen=="Setup"?()=>LocalRequested?.Invoke():null;
        ((Button)_screens["Setup"].FindChild("AdvancedSettings",true,false)).Disabled=false;
        _launch.Text=screen=="RematchSetup"?"Start Battle":screen=="HostSetup"?"Save Room Settings":_practice?"Start Practice":"Start Battle";
        foreach(var dial in _ruleDials)dial.Disabled=_practice;
        _difficulty.Disabled=_practice;_bots.Editable=!_practice;_wins.Editable=!_practice;_rounds.Editable=!_practice;_sudden.Disabled=_practice;_ghosts.Disabled=_practice;
        _hostBotBox.Visible=screen is "HostSetup" or "RematchSetup";_editPlayers.Visible=screen=="Setup";
        if(_screen=="Setup"){RefreshCpuLevel();UpdateStageDescription();}
        int humans=_localPlayers.Roster.Humans,cpu=_localPlayers.Roster.CpuPlayers;
        _rosterSummary.Text=_practice?"Solo training":screen is "HostSetup" or "RematchSetup"?"Online room":$"{_localPlayers.Roster.Participants} bombers  ·  {humans} {(humans==1?"human":"humans")}  ·  {cpu} CPU";
        if(_practice)_notice.Text="Collect training power-ups. No timer, no win target.";
        else if(screen=="Setup")_notice.Text="";
        else if(screen=="HostSetup")_notice.Text="Changes apply when you save.";
        if(screen=="Roster")_localPlayers.Refresh();
        foreach(var pair in _screens)pair.Value.Visible=pair.Key==_screen;
        int focusRevision=++_focusRevision;
        Callable.From(()=>
        {
            if(!IsVisibleInTree()||_focusRevision!=focusRevision)return;
            if(screen=="Forge")Forge.ShowWorkshop(restoreFocus);else FocusScreen(restoreFocus);
        }).CallDeferred();
        UpdateInputFooter();
        if(screen is "Setup" or "Practice" or "HostSetup" or "RematchSetup")ArenaDialShown?.Invoke(restoreFocus);
    }
    /// <summary>Screens whose first button in tree order is Back/Leave start on their first real choice instead.</summary>
    private Control? DefaultFocus(string screen)=>screen switch
    {
        "Tutorial"=>_lessonButtons[_selectedLesson.Id],
        "Roster"=>_screens["Roster"].FindChild("Slot0Role",true,false) as Control,
        "Setup"=>_stageDial,
        "Teams"=>_screens["Teams"].FindChild("BattleFormat",true,false) as Control,
        "Results"=>_replay,
        "Settings"=>_volume,
        "Updates"=>_screens["Updates"].FindChild("UpdatesBack",true,false) as Control,
        "Quit"=>_screens["Quit"].FindChild("QuitCancel",true,false) as Control,
        "Bindings"=>_bindings.Profile,
        // Controls keeps Back as its first focus (and Start target) though Change bindings sits before it.
        "Controls"=>_screens["Controls"].FindChild("ControlsBack",true,false) as Control,
        "Online"=>_screens["Online"].FindChild("CancelConnect",true,false) is Control cancel&&CanFocus(cancel)?cancel:_onlineAppearanceButton,
        "Lobby"=>_startRoom.Visible&&!_startRoom.Disabled?_startRoom:!_copyCode.Disabled?_copyCode:_screens["Lobby"].FindChild("LobbySettings",true,false) as Control,
        _=>null
    };
    public void Notice(string message)
    {
        _notice.Text=message;
        var node=_screens["Online"].FindChild("OnlineNotice",true,false) as Label;if(node!=null)node.Text=message;
    }
    public void SetBusy(bool busy,string? status=null)
    {
        if(busy&&_screen=="Online")_connectionFocus=GetViewport().GuiGetFocusOwner();
        foreach(var button in _onlineButtons)button.Disabled=busy;
        var cancel=_screens["Online"].FindChild("CancelConnect",true,false) as Button;if(cancel!=null)cancel.Visible=busy;
        RefreshNavigation();
        if(busy&&_screen=="Online")FocusStart();
        else if(_screen=="Online"&&CanFocus(_connectionFocus))_connectionFocus!.GrabFocus();
        if(status is not null)Notice(status);
        else if(!busy&&_screens["Online"].FindChild("OnlineNotice",true,false) is Label notice&&
            (notice.Text.StartsWith("Connecting",StringComparison.Ordinal)||notice.Text.StartsWith("Searching for players",StringComparison.Ordinal)))
            Notice("Choose a room or find other players.");
    }
    private bool _overlayBackground;
    public GraphicsPreset Graphics {get;private set;}=GraphicsPreset.Medium;
    private Label _graphicsDescription=null!;
    private Label _resolutionHint=null!;
    public void SetOverlay(bool overlay)=>_overlayBackground=overlay;
}
