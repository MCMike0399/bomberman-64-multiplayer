using Godot;
using Bomber.Client.Navigation;
using Bomber.Client.Startup;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Online;
using System.Text.Json;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Effects;
using BlastCircuit.InputDevices;
using BlastCircuit.Rendering;
using BlastCircuit.UI;
using BlastCircuit.UI.Hud;
using BlastCircuit.UI.Menu;
namespace BlastCircuit.App;

/// <summary>Composition root for screen navigation, session lifetime, controls and snapshot presentation.</summary>
public partial class GameRoot : Node3D
{
    private ArenaView _arena=null!;
    private ArcadeMenu _menu=null!;
    private BattleHud _hud=null!;
    private PanelContainer _roomMessages=null!;
    private Label _roomMessageText=null!;
    private PerformanceBar _performanceBar=null!;
    private TutorialHud _tutorialHud=null!;
    private string? _tutorialLessonId;
    private bool _trainingSession;
    private BlastCircuit.Audio.BattleAudio _uiAudio=null!;
    private ISession? _session;
    private CancellationTokenSource? _connectCancel;
    private readonly Dictionary<int,Func<PlayerInput>> _injected=[];
    private readonly BlastCircuit.Testing.FixtureInputPublication _fixtureInputPublication=new();
    private bool _connecting,_practice,_setupForHost,_smoke,_editingRoom;
    private string _capture="gameplay";
    private string? _smokeOutput;
    private double _elapsed,_smokeDuration=8;
    private ulong _sampleStart;
    private int _sampleFrames;
    private bool _smokeMoved,_smokeBomb,_smokeHover,_smokeAim;
    private SessionSettings _lastSettings=new();
    private int _lastHumans=1;
    private int[]? _lastAppearances;
    private int _lastOnlineAppearance;
    private NetworkMode _lastMode;
    private Uri? _lastServer;
    private string _lastName="Player",_lastCode="";
    private JsonElement? _lobby;
    private JsonElement? _result;
    private string _screenName="Modes";
    // One trail owns every Back, Leave and Quit destination: pages, then a session, then overlays.
    private readonly MenuRouter _router=new("Modes","Quit");
    internal MenuRouter Router=>_router;
    /// <summary>Playtest-only: observes a confirmed quit instead of ending the QA process.</summary>
    internal Func<bool>? QuitInterceptForPlaytest;
    private int _partyMatch=-1;
    private bool _postMatchSetup;
    private SessionSettings? _startAfterSettings;
    private int _networkGeneration;
    private PlayerPreferences _preferences=new();
    private GraphicsPreset? _appliedGraphics;
    // The project sets no cap, so a launch-time value came from --max-fps (QA timing) and outranks the saved cap.
    private readonly int _launchMaxFps=Engine.MaxFps;
    private bool _preparingGraphics,_skipGraphicsPreparation;
    public bool GraphicsPreparing=>_preparingGraphics;
    private BlastCircuit.Updates.GameUpdater _updater=null!;
    public string PreferencesPath {get;private set;}="user://preferences.cfg";
    public PlayerPreferences Preferences=>_preferences;
    internal string AppliedGraphicsPreset=>_appliedGraphics is {} preset?GraphicsQuality.ToWire(preset):"none";
    public double GraphicsWarmupMilliseconds {get;private set;}
    public object? GraphicsWarmupPhases {get;private set;}
    public bool ArenaPreviewsDeferredAtStartup {get;private set;}
    public string ScreenName
    {
        get=>_screenName;
        private set
        {
            if(_screenName==FreeCameraScreen&&value!=FreeCameraScreen)
            {
                _localCameraLive=false;
                CloseFreeCamera();
            }
            _screenName=value;_touchTarget=null;
            GraphicsQuality.SetGameplayActive(value=="Match");
            if (EditingChat && !ChatAvailable) CloseChat(restore: false);
            if(_tutorialHud!=null)_tutorialHud.Visible=_tutorialLessonId is not null && value=="Match";
            _arena?.SetBattleActive(value=="Match",FreeCameraLive);
            if(_performanceBar!=null)_performanceBar.Visible=_preferences.PerformanceMetrics&&value!=FreeCameraScreen;
            // Input role follows the visible screen; lobby/results retain match bindings.
            if(ControllerHub.Current is {} hub)hub.MenuNavigationEnabled=!_preparingGraphics&&value is not ("Match" or "Controls" or FreeCameraScreen);
        }
    }
    public int SnapshotCount { get; private set; }
    public JsonElement? LatestState { get; private set; }
    public JsonElement? LatestParty { get; private set; }
    public long? FirstNetworkStateServerTime { get; private set; }
    public JsonElement? LatestStage { get; private set; }
    private bool SupportsLatchedBombCarry=>LatestStage is {} stage
        &&stage.TryGetProperty("latchedBombCarry",out var value)&&value.ValueKind==JsonValueKind.True;
    public ISession? ActiveSession=>_session;
    public IReadOnlyList<BlastCircuit.Arena.Effects.ThrowPreviewState> ThrowPreviews=>_arena.ThrowPreviews;
    public Vector2 ArenaScreenPoint(System.Numerics.Vector3 arena)=>_arena.ScreenPoint(arena);
    public IReadOnlyList<BlastCircuit.Arena.BombRenderPose> BombRenderPoses=>_arena.BombRenderPoses;
    public object VisualState=>new {waterHeight=_arena.WaterHeight,largestBombScale=_arena.LargestBombScale,pumpAnimations=_arena.PumpAnimationCount,pumpIntensity=_arena.PumpIntensity,carriedBombs=_arena.CarriedBombs,powerups=_arena.VisiblePowerups};
    public JsonElement? LatestLobby=>_lobby;
    public object RosterState=>_menu.RosterState;
    public object PresentationState=>_arena.PresentationState;
    public BlastCircuit.Audio.BattleAudio BattleAudio=>_arena.Audio;
    public int SelectedAppearance=>_menu.OnlineAppearance;
    public void ConfigureRosterSlot(int slot,string role,int appearance)=>_menu.ConfigureRosterSlot(slot,role.ToLowerInvariant() switch {"human"=>RosterRole.Human,"cpu"=>RosterRole.Cpu,"off"=>RosterRole.Off,_=>throw new ArgumentException("Role must be human, cpu or off.")},appearance);
    public void SetOnlineAppearance(int appearance)=>_menu.SetOnlineAppearance(appearance);

    internal bool PreviewOnlineMovement { get; set; }
    internal Vector3? RenderedPlayerPosition(string id) => _arena.RenderedPlayerPosition(id);
    public override async void _Ready()
    {
        var args=OS.GetCmdlineUserArgs();
        PreviewOnlineMovement = args.Contains("--preview-online-movement");
        _crashVulkanFirstFrame=OperatingSystem.IsWindows()&&args.Contains("--qa-vulkan-first-frame-crash");
        if(args.Contains("--generate-bomber-meshes"))
        {
            SetProcess(false);SetPhysicsProcess(false);SetProcessInput(false);SetProcessUnhandledInput(false);
            try {BlastCircuit.Arena.Models.BomberMeshLibrary.Generate();RequestQuit();}
            catch(Exception error){GD.PushError(error.ToString());RequestQuit(1);}
            return;
        }
        _uiAudio=new BlastCircuit.Audio.BattleAudio();AddChild(_uiAudio);
        _arena=new ArenaView();AddChild(_arena);_arena.Visible=false;
        var layer=new CanvasLayer();AddChild(layer);
        _menu=new ArcadeMenu();layer.AddChild(_menu);
        _hud=new BattleHud {Visible=false};layer.AddChild(_hud);
        BuildTutorialHud(layer);
        BuildFreeCameraGuide(layer);
        BuildRoomMessages();
        var metricsLayer=new CanvasLayer {Layer=90};AddChild(metricsLayer);
        _performanceBar=new PerformanceBar {Name="PerformanceBar",Visible=false};metricsLayer.AddChild(_performanceBar);
        _menu.AppearanceChanged+=index=>{if(_session is NetworkSession network)network.SetAppearance(index);};
        _menu.Navigation+=Navigate;_menu.BackRequested+=Back;_menu.ReplayRequested+=ContinueAfterResults;
        _menu.LeaveRequested+=LeaveSession;_menu.QuitRequested+=()=>{if(QuitInterceptForPlaytest?.Invoke()!=true)RequestQuit();};
        _menu.RoomSettingsChanged+=()=>
        {
            if(_postMatchSetup&&_session is NetworkSession {IsLeader:true,Party.Phase:"lobby"} room&&!room.Party.PublicRoom)room.SetRoomSettings(_menu.OnlineSettings);
        };
        _menu.LocalRequested+=StartConfigured;_menu.OnlineRequested+=StartConfiguredOnline;
        _hud.LeaveRequested+=OpenGameMenu;_hud.RestartRequested+=Replay;
        _menu.StartRoomRequested+=()=>{if(_session is NetworkSession network)network.RequestStart();};
        _menu.ResumeRequested+=ResumeGame;
        _menu.FreeCameraRequested+=OpenFreeCamera;
        _menu.SettingsChanged+=SavePreferences;
        _menu.TestVibrationRequested+=()=>_menu.SettingsNotice(ControllerHub.Current.TestVibration()?"Vibration sent to your controller.":_preferences.Vibration?"Connect a controller that supports vibration.":"Enable controller vibration first.");
        if(args.Any(a=>a.StartsWith("--playtest=")))
        {
            // Never key this by PID: a rebooted QA guest reuses PIDs, and a killed
            // run leaves its file behind, so a new process would inherit stale choices.
            PreferencesPath=$"user://qa-preferences-{Guid.NewGuid():N}.cfg";
            // A fresh QA process may reopen a fixture without touching personal settings.
            var id=args.FirstOrDefault(a=>a.StartsWith("--playtest-preferences="))?.Split('=',2)[1];
            if(Guid.TryParseExact(id,"N",out var fixture))PreferencesPath=$"user://qa-preferences-{fixture:N}.cfg";
        }
        if(args.Any(a=>a is "--smoke" or "--smoke-menu"))
        {
            string? fixture=args.FirstOrDefault(a=>a.StartsWith("--smoke-preferences="))?.Split('=',2)[1];
            string? output=args.FirstOrDefault(a=>a.StartsWith("--smoke-output="))?.Split('=',2)[1];
            if(fixture is not null&&Path.IsPathFullyQualified(fixture))PreferencesPath=fixture;
            if(output is not null&&Path.IsPathFullyQualified(output))_smokeOutput=output;
        }
        ConfigureForge(args);
        _preferences=PlayerPreferences.Load(PreferencesPath);ControllerHub.Current.Controls=_preferences.Controls;_menu.ConfigurePreferences(_preferences);_menu.TutorialProgress(_preferences.CompletedTutorials);ApplyPreferences();
        var savedPreferences=_preferences;string savedPath=PreferencesPath;
        ApplicationShutdown.Current.ConfigureSave(()=>
        {
            if(savedPreferences.Save(savedPath)!=Error.Ok)return false;
            using var file=new FileStream(ProjectSettings.GlobalizePath(savedPath),FileMode.Open,System.IO.FileAccess.Write,FileShare.Read);
            file.Flush(true);return true;
        },PreferencesPath.StartsWith("user://qa-")?ProjectSettings.GlobalizePath(PreferencesPath):null);
        DisplayModeController.Current.Configure(_preferences.Fullscreen,_preferences.Resolution,startup:true);
        DisplayModeController.Current.Changed+=SaveDisplayShortcut;
        _menu.IdentityChanged+=SavePreferences;
        _menu.ArenaDialShown+=PrepareDeferredArenaPreviews;
        _arena.PlayerFeedback+=PlayerFeedback;
        _updater=new BlastCircuit.Updates.GameUpdater();AddChild(_updater);
        _menu.CheckUpdatesRequested+=()=>{_ = _updater.Check();};
        _menu.InstallUpdateRequested+=async ()=>{if(_session==null&&!_connecting&&await _updater.Install())RequestQuit();};
        bool coldEffects=args.Any(a=>a.StartsWith("--playtest="))&&args.Contains("--playtest-cold-effects");
        _skipGraphicsPreparation=DisplayServer.GetName()=="headless"||coldEffects;
        if(!_skipGraphicsPreparation&&_updater.LegacyMacHandoff)
        {
            // Reach the rendered menu within the installed helper's deadline.
            // Arena previews and battle effects are only needed after Mode Select.
            _deferredEffects=_arenaPreviewsDeferred=ArenaPreviewsDeferredAtStartup=true;
            _arena.PrimeFirstUseGeometry=true;
        }
        else if(!_skipGraphicsPreparation)
        {
            var warmupClock=System.Diagnostics.Stopwatch.StartNew();
            _preparingGraphics=true;
            ScreenName="Loading";_menu.Visible=false;ControllerHub.Current.MenuNavigationEnabled=false;
            using var drawBatch=new PreparationDrawBatch();
            var loading=PreparationOverlay("Getting ready...");
            try
            {
                await EffectWarmup.Draw(this,drawBatch);
                double overlayMs=warmupClock.Elapsed.TotalMilliseconds;var overlayPipelines=GraphicsQuality.PipelineCompilations();
                await _arena.PrepareEffects(drawBatch);
                double effectsMs=warmupClock.Elapsed.TotalMilliseconds-overlayMs;var effectPipelines=GraphicsQuality.PipelineCompilations();
                // The first screen shows no arena miniature. On a software rasterizer their
                // pipeline compilation dominates startup, so the first arena-dial page
                // prepares them instead (PrepareDeferredArenaPreviews).
                _arenaPreviewsDeferred=ArenaPreviewsDeferredAtStartup=RendererBackend.SoftwareRasterizer;
                _arena.PrimeFirstUseGeometry=ArenaPreviewsDeferredAtStartup;
                if(!_arenaPreviewsDeferred)await _menu.PrepareArenas(drawBatch);
                GraphicsWarmupPhases=new{overlayMs,effectsMs,miniaturesMs=warmupClock.Elapsed.TotalMilliseconds-overlayMs-effectsMs,
                    miniaturesDeferred=_arenaPreviewsDeferred,
                    pipelines=new{afterOverlay=overlayPipelines,afterEffects=effectPipelines,afterMiniatures=GraphicsQuality.PipelineCompilations()},
                    adapter=RenderingServer.GetVideoAdapterName(),adapterType=RenderingServer.GetVideoAdapterType().ToString(),
                    preparation=_menu.ArenaPreparationDiagnostics};
            }
            catch(OperationCanceledException)when(EffectWarmup.Stopping){return;}
            finally
            {
                GraphicsWarmupMilliseconds=warmupClock.Elapsed.TotalMilliseconds;
                _warmupEndFrame=Engine.GetFramesDrawn();
                _preparingGraphics=false;
                if(GodotObject.IsInstanceValid(loading))loading.QueueFree();
                if(GodotObject.IsInstanceValid(this)&&IsInsideTree()){ScreenName="Modes";_menu.Visible=true;_menu.ShowScreen("Modes");}
            }
        }
        _smoke=args.Any(a=>a.StartsWith("--smoke"));
        var duration=args.FirstOrDefault(a=>a.StartsWith("--smoke-seconds="));
        if(duration!=null&&double.TryParse(duration.Split('=')[1],out var seconds))_smokeDuration=Math.Clamp(seconds,1,120);
        if(args.Contains("--smoke-lesson"))StartTutorial("move");
        else if(args.Contains("--smoke-roster")){_capture="roster";Navigate("Roster");}
        else if(args.Contains("--smoke-menu"))_capture="menu";
        else if(args.Contains("--smoke-online")){_capture="online";_ = StartOnlineAsync(new Uri("http://127.0.0.1:18496"),"Player",new SessionSettings(Bots:7),NetworkMode.CreatePrivate);}
        else if(_smoke)
        {
            var settings=new SessionSettings(Bots:args.Contains("--smoke-eight")?7:3);
            if(args.Contains("--smoke-tier")){settings=settings with { Stage="up-and-down"};_capture="tiers";}
            StartLocal(settings);
        }
        string? nativeQuit=args.FirstOrDefault(a=>a.StartsWith("--qa-mac-native-quit="))?.Split('=',2)[1];
        if(nativeQuit is not null)
        {
            try
            {
                await ToSignal(GetTree().CreateTimer(2),SceneTreeTimer.SignalName.Timeout);
                if(_smokeOutput is null)throw new InvalidOperationException("Native quit control requires an owned smoke output");
                using var image=GetViewport().GetTexture().GetImage();
                if(image.SavePng(Path.Combine(_smokeOutput,"before-native-quit.png"))!=Error.Ok)throw new IOException("Native quit capture failed");
                BlastCircuit.Testing.MacQuitControl.Invoke(nativeQuit);
            }
            catch(Exception error){GD.PushError(error.ToString());RequestQuit(1);}
            return;
        }
        BlastCircuit.Testing.PlaytestDriver.TryAttach(this);
    }

    // Release startup gates compare these with the saved preferences they launched.
    private string SmokeSettings()=>$"graphics={(_appliedGraphics is {} preset?GraphicsQuality.ToWire(preset):"none")} window={GetWindow().Mode.ToString().ToLowerInvariant()} size={GetWindow().Size.X}x{GetWindow().Size.Y} adapter={RenderingServer.GetVideoAdapterName()}";

    public void Navigate(string screen)=>Navigate(screen,restoreFocus:false);

    private static bool SessionScreen(string screen)=>screen is "Lobby" or "Match" or "Results";

    /// <summary>Forward navigation: records the move in the router, then presents it.</summary>
    private void Navigate(string screen,bool restoreFocus)
    {
        switch(screen)
        {
            case "Teams":
                if(ScreenName!="Setup" || _menu.Practice || _editingRoom && _session is not NetworkSession {IsLeader:true,Party.Phase:"lobby",Party.PublicRoom:false})return;
                _router.ShowOverlay("Teams");ScreenName="Teams";_menu.ShowTeams();return;
            case "Advanced":
                if(ScreenName!="Setup")return;
                _router.ShowOverlay("Advanced");ScreenName="Advanced";_menu.ShowAdvanced();return;
            case "HostSetup" when _session is NetworkSession room:
                if(!room.IsLeader||room.Party?.Phase!="lobby"){_menu.Notice("Only the room leader can change waiting-room rules.");return;}
                _router.ShowOverlay("HostSetup");ShowRoomEditor(restoreFocus);return;
            case "Settings":
            case "Updates":_router.ShowOverlay(screen);ShowOverlay(screen,restoreFocus);return;
            case "Quit":_uiAudio.MenuConfirm();_router.ShowOverlay("Quit");ShowOverlay("Quit",restoreFocus);return;
            // Opened from Controls or Settings (including the in-game menu); Back returns there.
            case "Bindings":ControllerHub.Current.TesterActive=false;_router.ShowOverlay("Bindings");ShowOverlay("Bindings",restoreFocus);return;
        }
        if(screen is not ("Modes" or "Tutorial" or "Controls" or "Roster" or "Setup" or "Practice" or "HostSetup" or "Online" or "Lobby" or "Match" or "Results" or ForgeScreen))throw new ArgumentException("Unknown screen.",nameof(screen));
        // Session screens shown without a session (QA page audits) are ordinary pages.
        if(SessionScreen(screen)&&_session!=null)_router.EnterSession(screen);else _router.Open(screen);
        ShowPage(screen,restoreFocus,back:false);
    }

    /// <summary>Presents a menu page. Pages other than lobby/match/results end any session first.</summary>
    private void ShowPage(string screen,bool restoreFocus,bool back)
    {
        _editingRoom=false;
        _menu.SetOverlay(false);
        if(!SessionScreen(screen))
        {
            CancelConnection();
            if(_session!=null)ReleaseSession();
        }
        if(screen!=ScreenName){if(back||screen=="Modes")_uiAudio.MenuBack();else _uiAudio.MenuConfirm();}
        _setupForHost=screen=="HostSetup";
        ControllerHub.Current.TesterActive=screen=="Controls";
        ScreenName=screen=="Practice"||screen=="HostSetup"?"Setup":screen;
        _arena.Visible=ScreenName is "Match" or "Results";
        _hud.Visible=ScreenName=="Match";
        _menu.Visible=ScreenName!="Match";
        if(_menu.Visible)_menu.ShowScreen(screen,restoreFocus);
    }

    /// <summary>Settings and the quit prompt float over the arena while a session has drawn a frame.</summary>
    private void ShowOverlay(string screen,bool restoreFocus)
    {
        ScreenName=screen;_hud.Visible=false;_menu.SetOverlay(_session!=null&&LatestState!=null);_menu.Visible=true;
        if(screen=="Quit")_menu.ShowQuit(_session!=null,restoreFocus,_menu.Forge.HasUnsavedChanges);else _menu.ShowScreen(screen,restoreFocus);
    }

    private void ShowRoomEditor(bool restoreFocus)
    {
        _editingRoom=true;_setupForHost=true;
        if(!restoreFocus&&_session is NetworkSession {Party.Settings:{} rules})_menu.Configure(SessionSettings.FromWire(rules));
        ScreenName="Setup";_arena.Visible=false;_hud.Visible=false;_menu.SetOverlay(false);_menu.Visible=true;_menu.ShowScreen("HostSetup",restoreFocus);
    }

    /// <summary>One Back press: closes the top overlay, leaves a session for its origin, or steps back a page.</summary>
    public void Back()
    {
        if(OS.HasFeature("ios")&&ScreenName=="Modes")return;
        if(ScreenName==ForgeScreen){_menu.Forge.RequestBack();return;}
        if(_connecting&&_router.Top.Layer!=RouteLayer.Overlay)
        {CancelConnection();_menu.SetBusy(false,"Connection cancelled.");ScreenName="Online";_menu.ShowScreen("Online",restoreFocus:true);return;}
        if(_session is LocalSession&&_router.Top==new MenuRoute("Results",RouteLayer.Session)){ContinueAfterResults();return;}
        var step=_router.Back();
        if(step.From.Screen=="Teams"){ScreenName="Setup";_menu.CloseTeams();if(_postMatchSetup)RefreshMapSelection();return;}
        if(step.From.Screen=="Advanced"){ScreenName="Setup";_menu.CloseAdvanced();if(_postMatchSetup)RefreshMapSelection();return;}
        if(step.From.Screen=="Pause")_session?.ReleaseInputs();
        if(step.To.Screen=="Quit"){_uiAudio.MenuConfirm();ShowOverlay("Quit",restoreFocus:false);return;}
        Present(step.To,back:true);
    }

    /// <summary>Pause → Leave: ends the session and returns to the page that started it.</summary>
    private void LeaveSession()
    {
        if(!_router.InSession){Back();return;}
        ShowPage(_router.LeaveSession().Screen,restoreFocus:true,back:true);
    }

    /// <summary>Shows a frame the router revealed, restoring the focus it had.</summary>
    private void Present(MenuRoute route,bool back=false)
    {
        switch(route.Layer)
        {
            case RouteLayer.Overlay when route.Screen=="Pause":ShowPauseMenu(restoreFocus:true);return;
            case RouteLayer.Overlay when route.Screen=="HostSetup":ShowRoomEditor(restoreFocus:true);return;
            case RouteLayer.Overlay when route.Screen=="Teams":ScreenName="Teams";_menu.ShowTeams();return;
            case RouteLayer.Overlay when route.Screen=="Advanced":ScreenName="Advanced";_menu.ShowAdvanced();return;
            // The quit prompt always opens on Keep playing, never on a remembered Quit to desktop.
            case RouteLayer.Overlay:ShowOverlay(route.Screen,restoreFocus:route.Screen!="Quit");return;
            case RouteLayer.Session when _session==null:ShowPage(_router.LeaveSession().Screen,restoreFocus:true,back);return;
            case RouteLayer.Session:
                switch(route.Screen)
                {
                    case "Match":ControllerHub.Current.RearmControls();EnterMatch();return;
                    case "Lobby":ShowPartyLobby(restoreFocus:true);return;
                    case "Results" when _session is NetworkSession {Party:not null}:ShowPartyResults();return;
                    case "RematchSetup":_editingRoom=true;_setupForHost=true;ScreenName="Setup";_menu.SetOverlay(false);_menu.Visible=true;_menu.ShowScreen("RematchSetup",restoreFocus:true);RefreshMapSelection();return;
                    default:ScreenName=route.Screen;_hud.Visible=false;_arena.Visible=true;_menu.SetOverlay(false);_menu.Visible=true;_menu.ShowScreen(route.Screen,restoreFocus:true);return;
                }
            default:ShowPage(route.Screen,restoreFocus:true,back);return;
        }
    }
    public override void _Input(InputEvent @event)
    {
        if (_preparingGraphics && EditingChat) { GetViewport().SetInputAsHandled(); return; }
        if (ChatInput(@event)) { GetViewport().SetInputAsHandled(); return; }
        if (EditingChat) return;
        if(@event is InputEventKey {Pressed:true,Echo:false,Keycode:Key.F3,AltPressed:false,CtrlPressed:false,MetaPressed:false,ShiftPressed:false})
        {
            _menu.ConfigurePerformanceMetrics(!_preferences.PerformanceMetrics);SavePreferences();
            GetViewport().SetInputAsHandled();return;
        }
        if(ScreenName==FreeCameraScreen){FreeCameraInput(@event);return;}
        // LineEdit consumes Escape itself. Back still leaves one menu in a single press.
        if(!_preparingGraphics&&!_menu.HasOpenPopup&&GetViewport().GuiGetFocusOwner() is LineEdit
            &&@event.IsActionPressed("ui_cancel"))
        {Back();GetViewport().SetInputAsHandled();}
        // The GUI spends a key press on dismissing a visible tooltip, so a pointer resting on a
        // control with a tooltip needed two Esc presses (Windows GPU run 41214884627, where real
        // fullscreen left the pointer over the frame-rate cap). Let Godot dismiss the tooltip
        // through its own path, then act on the next frame: navigating under a live tooltip tore
        // it down twice and logged disconnect errors (Linux GPU run 41240998617).
        else if(!_preparingGraphics&&!_menu.HasOpenPopup&&!_tooltipEscapePending&&TooltipShowing()
            &&@event is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Escape})
        {
            _tooltipEscapePending=true;_tooltipEscapeEvent=@event.GetInstanceId();TooltipEscapesArmed++;
            _tooltipEscapeFrame=Engine.GetProcessFrames();
            GetTree().Connect(SceneTree.SignalName.ProcessFrame,Callable.From(FinishTooltipEscape),(uint)ConnectFlags.OneShot);
        }
    }
    private bool _tooltipEscapePending;
    private ulong _tooltipEscapeEvent,_tooltipEscapeFrame;
    internal bool TooltipEscapePending=>_tooltipEscapePending;
    internal int TooltipEscapesArmed{get;private set;}
    private void FinishTooltipEscape()
    {
        // _UnhandledInput already acted if the GUI did not spend this press.
        if(!_tooltipEscapePending)return;
        // Input flushes early in a frame, so this can still be the arming frame; the dismissed
        // tooltip is only freed at its end. Act on a later frame.
        if(Engine.GetProcessFrames()==_tooltipEscapeFrame)
        {GetTree().Connect(SceneTree.SignalName.ProcessFrame,Callable.From(FinishTooltipEscape),(uint)ConnectFlags.OneShot);return;}
        _tooltipEscapePending=false;
        if(!_preparingGraphics&&!_menu.HasOpenPopup)Cancel();
    }
    /// <summary>Playtest-only: reproduces a tooltip that vanished before GUI input (ordering b).</summary>
    internal Func<bool>? TooltipShowingForPlaytest;
    private bool TooltipShowing()=>TooltipShowingForPlaytest?.Invoke()??(GetViewport().GuiGetHoveredControl() is {} hovered
        &&hovered.GetChildren(true).OfType<PopupPanel>().Any(panel=>panel.Visible));
    private void Cancel()
    {
        if(ScreenName=="Match"&&_tutorialHud.Finished&&_tutorialLessonId is not null)Navigate("Tutorial",restoreFocus:true);
        else if(ScreenName=="Match")OpenGameMenu();else Back();
    }
    private Vector2? _touchTarget;
    public override void _UnhandledInput(InputEvent @event)
    {
        if(EditingChat||_preparingGraphics||ScreenName==FreeCameraScreen||_menu.HasOpenPopup)return;
        if(ScreenName=="Match"&&ControllerHub.Current.TouchMode&&@event is InputEventScreenTouch {Pressed:true,Canceled:false} tap)
            _touchTarget=tap.Position;
        bool start=@event is InputEventJoypadButton {Pressed:true,ButtonIndex:JoyButton.Start};
        bool cancel=@event is InputEventKey {Pressed:true,Echo:false,Keycode:Key.Escape}
            || (ScreenName!="Controls"&&(ScreenName!="Match"||_tutorialLessonId is not null&&_tutorialHud.Finished)&&@event.IsActionPressed("ui_cancel"));
        if(@event is InputEventJoypadButton {Pressed:true,ButtonIndex:JoyButton.LeftShoulder or JoyButton.RightShoulder} shoulder
            &&ScreenName is not ("Match" or "Controls")&&_menu.SwitchColumn(shoulder.ButtonIndex==JoyButton.LeftShoulder?-1:1))
        {GetViewport().SetInputAsHandled();return;}
        if(start)
        {
            if(ScreenName=="Match"&&_tutorialHud.Finished&&_tutorialLessonId is not null)_tutorialHud.FocusAction();
            else if(ScreenName=="Match")OpenGameMenu();
            else {if(ScreenName=="Controls")ControllerHub.Current.TesterActive=false;_menu.FocusStart();}
            GetViewport().SetInputAsHandled();return;
        }
        if(cancel)
        {
            // The press that armed a tooltip Esc reached here, so the GUI did not spend it:
            // act now and retire the deferred action. Any other press acts normally.
            if(_tooltipEscapePending&&@event.GetInstanceId()==_tooltipEscapeEvent)_tooltipEscapePending=false;
            Cancel();GetViewport().SetInputAsHandled();
        }
    }
    private void OpenGameMenu()
    {
        if(_session==null)return;
        _session.ReleaseInputs();_injected.Clear();ControllerHub.Current.RearmControls();ControllerHub.Current.StopVibration();
        _router.ShowOverlay("Pause");ShowPauseMenu(restoreFocus:false);
    }
    private bool _localCameraLive;
    private bool CanToggleCameraLive => ScreenName == FreeCameraScreen && _session is LocalSession { IsEnded: false };
    private bool FreeCameraLive => ScreenName == FreeCameraScreen && (_session is NetworkSession || _localCameraLive);

    private void ToggleCameraLive()
    {
        if (!CanToggleCameraLive) return;
        _localCameraLive = !_localCameraLive;
        _arena.SetBattleActive(active: false, watchingLive: FreeCameraLive);
    }

    private void ShowPauseMenu(bool restoreFocus)
    {
        ScreenName="Pause";_hud.Visible=false;_menu.SetOverlay(LatestState!=null);_menu.Visible=true;
        _menu.ShowPause(_session is NetworkSession,_trainingSession,CanOpenFreeCamera,_router.Origin,_tutorialLessonId,restoreFocus,InForgePlaytest);
    }
    private void ResumeGame(){_session?.ReleaseInputs();ControllerHub.Current.RearmControls();Present(_router.Dismiss("Pause"));}
    private void ShowPartyResults()
    {
        ScreenName="Results";_hud.Visible=false;_menu.SetOverlay(false);_menu.Visible=true;
        _menu.ShowResults(LatestState,_result,true);
    }
    private void ShowPartyLobby(bool restoreFocus=false)
    {
        if(_partyMatch>=0&&_session is NetworkSession {Party.Phase:"lobby"}){ShowMapSelection();return;}
        _router.EnterSession("Lobby");_editingRoom=false;
        _session?.ReleaseInputs();ControllerHub.Current.StopVibration();ControllerHub.Current.RearmControls();
        ScreenName="Lobby";_arena.Visible=false;_hud.Visible=false;_menu.SetOverlay(false);_menu.Visible=true;_menu.ShowScreen("Lobby",restoreFocus);
    }
    /// <summary>Adds a right-stick offset or mouse/trackpad point for a seat's carried bomb.</summary>
    private PlayerInput WithPointer(PlayerInput input,int seat,string? playerId,float delta)
    {
        var hub=ControllerHub.Current;
        bool carrying=playerId!=null&&_arena.LocalCarrier(playerId,out _);
        var offset=hub.AimStickOffset(seat,carrying,delta);
        bool mouse=hub.MouseAimActive(seat,carrying,stickAiming:offset.HasValue);
        // The session samples at 30 Hz. Keep a tap through intervening render frames.
        if(seat==0&&(!carrying||!hub.TouchMode||offset.HasValue))_touchTarget=null;
        if(offset is {} stick)return input with {AimTarget=stick,AimRelative=true};
        if(seat==0&&_touchTarget is {} target)return input with {AimTarget=_arena.ArenaPoint(target)};
        return mouse?input with {AimTarget=_arena.ArenaPoint(hub.HoverPosition??GetViewport().GetMousePosition())}:input;
    }
    private int _warmupEndFrame;
    private bool _launcherHealthyReported,_crashVulkanFirstFrame;
    private bool _matchCursor;
    /// <summary>In matches the pointer is a crosshair while the mouse is in use and hides when idle,
    /// so keyboard and controller players are not left with an arrow over the arena.</summary>
    private void UpdateMatchCursor()
    {
        bool match=ScreenName=="Match"&&_session!=null;
        if(match!=_matchCursor){_matchCursor=match;Input.SetDefaultCursorShape(match?Input.CursorShape.Cross:Input.CursorShape.Arrow);}
        bool hidePointer=ScreenName==FreeCameraScreen&&!_freeCameraGuide.Visible
            || match&&ControllerHub.Current.MouseIdleSeconds>2;
        var mode=hidePointer&&ControllerHub.Current.HasApplicationFocus?Input.MouseModeEnum.Hidden:Input.MouseModeEnum.Visible;
        if(Input.MouseMode!=mode)Input.MouseMode=mode;
    }
    private void PlayerFeedback(string kind,string? player)
    {
        if(ScreenName!="Match"||_session==null||player==null)return;
        for(int seat=0;seat<_session.LocalPlayerCount;seat++)
        {
            var id=_session is NetworkSession network?network.PlayerId:$"local-{seat}";
            if(id!=player)continue;
            var pulse=kind switch {"death"=>(.7f,.9f,.25f),"knockdown"=>(.5f,.7f,.18f),"kick"=>(.3f,.2f,.1f),"pump"=>(.25f,.15f,.08f),"bomb-drop"=>(.15f,0f,.05f),_=>(0f,0f,0f)};
            if(pulse.Item3>0)ControllerHub.Current.VibrateSeat(seat,pulse.Item1,pulse.Item2,pulse.Item3);
        }
    }
    public override void _Process(double delta)
    {
        if(_crashVulkanFirstFrame&&RendererBackend.EngineRequestedDriver()=="vulkan")
        {
            Console.WriteLine("BLAST_QA_FIRST_FRAME_CRASH");Console.Out.Flush();
            System.Diagnostics.Process.GetCurrentProcess().Kill();return;
        }
        if(!_launcherHealthyReported&&!_preparingGraphics&&ScreenName!="Loading"&&Engine.GetFramesDrawn()-_warmupEndFrame>2)
        {
            var backend=RendererBackend.Observe();
            _launcherHealthyReported=WindowsLaunchGuard.ReportHealthy(OS.GetCmdlineUserArgs(),backend.Driver,backend.FallbackReason);
        }
        _updater.Tick(delta,_preferences.AutomaticUpdates,_session==null&&!_connecting,startupReady:_launcherHealthyReported);
        _menu.UpdateStatus(_updater.Version,_updater.Status,_updater.Busy,_updater.UpdateReady,_session==null&&!_connecting);
        if(_smoke)
        {
            _elapsed+=delta;
            if(_sampleStart==0&&_elapsed>=5&&SnapshotCount>0&&ScreenName=="Match")
            {
                _sampleStart=Time.GetTicksUsec();
                _sampleFrames=Engine.GetFramesDrawn();
            }
            if(_elapsed>_smokeDuration)
            {
                if(_sampleStart!=0&&ScreenName=="Match")
                {
                    double seconds=(Time.GetTicksUsec()-_sampleStart)/1_000_000d;
                    int frames=Engine.GetFramesDrawn()-_sampleFrames;
                    if(OS.HasFeature("ios"))GD.Print($"MOBILE_INPUT keyboard={DisplayServer.HasHardwareKeyboard()} touch={ControllerHub.Current.TouchMode} movedWithoutTouch={_smokeMoved} bombWithoutTouch={_smokeBomb} hover={_smokeHover} aim={_smokeAim}");
                    GD.Print($"BATTLE_SAMPLE frames={frames} seconds={seconds:F3} cap={Engine.MaxFps} render={DisplayModeController.Current.RenderSize} {SmokeSettings()}");
                }
                bool captured=true;
                if(DisplayServer.GetName()!="headless")
                {
                    string folder=_smokeOutput??ProjectSettings.GlobalizePath(OS.HasFeature("editor")?"res://artifacts":"user://captures");
                    captured=DirAccess.MakeDirRecursiveAbsolute(folder)==Error.Ok
                        &&GetViewport().GetTexture().GetImage().SavePng(System.IO.Path.Combine(folder,_capture+".png"))==Error.Ok;
                }
                if(_smokeOutput is not null)
                {
                    Directory.CreateDirectory(_smokeOutput);
                    var backend=RendererBackend.Observe();
                    File.WriteAllText(Path.Combine(_smokeOutput,"renderer-selection.json"),JsonSerializer.Serialize(new {
                        driver=backend.Driver,requestedDriver=backend.RequestedDriver,fallbackReason=backend.FallbackReason,
                        method=RenderingServer.GetCurrentRenderingMethod(),rendererState=RendererBackend.State,adapter=RenderingServer.GetVideoAdapterName(),
                        sourceRevision=Bomber.Game.Online.OnlineProtocol.SourceRevision,
                        graphicsWarmupMilliseconds=GraphicsWarmupMilliseconds,graphicsWarmupPhases=GraphicsWarmupPhases}));
                }
                bool passed=captured&&(_capture is "menu" or "roster"||SnapshotCount>0);
                GD.Print($"{(passed?"GODOT_SMOKE_OK":"GODOT_SMOKE_FAILED")} {_capture} snapshots={SnapshotCount} {SmokeSettings()}");
                // iOS owns process lifetime. Quit would stop rendering but keep sampling the same frame.
                if(OS.HasFeature("ios"))
                {
                    _smoke=false;
                    if(_session!=null)LeaveSession();
                }
                else RequestQuit(passed?0:1);
                return;
            }
        }
        if(!OS.HasFeature("ios"))UpdateMatchCursor();
        var session=_session;if(session==null)return;
        if(session is NetworkSession reconnecting&&reconnecting.ConnectionGeneration!=_networkGeneration)
        {_networkGeneration=reconnecting.ConnectionGeneration;_fixtureInputPublication.Invalidate();session.ReleaseInputs();ControllerHub.Current.RearmControls();}
        bool takesInput = ScreenName=="Match" && !EditingChat && !_preparingStageForPlay && !(_tutorialLessonId is not null && _tutorialHud.Finished);
        var previewSession = PreviewOnlineMovement && takesInput &&
            session is NetworkSession { Party: { Hosting: "cluster", Phase: "playing" }, Status: "Connected", ConnectionNotice: null } dedicated
            ? dedicated : null;
        if (previewSession is null) _arena.ObserveMovementPreview(null, 0, default, null);
        if(takesInput)for(int i=0;i<session.LocalPlayerCount;i++)
        {
            var playerId=session is NetworkSession network?network.PlayerId:$"local-{i}";
            var publication=_fixtureInputPublication.Capture(session,i);
            if (session is NetworkSession && publication.Generation != _networkGeneration) continue;
            var input=_injected.TryGetValue(i,out var injected)?injected():WithPointer(PlayerControls.Read(i,session.LocalPlayerCount,SupportsLatchedBombCarry),i,playerId,(float)delta);
            if(_smoke&&i==0&&OS.HasFeature("ios")&&!ControllerHub.Current.TouchMode)
            {
                _smokeMoved|=input.X!=0||input.Z!=0;
                _smokeBomb|=input.A;
                _smokeHover|=ControllerHub.Current.HoverPosition.HasValue;
                _smokeAim|=input.AimTarget.HasValue;
            }
            _fixtureInputPublication.PublishFrame(publication,input);
            if(playerId!=null)_arena.SetLocalInput(playerId,input);
            if (previewSession is not null)
                _arena.ObserveMovementPreview(playerId, previewSession.ConnectionGeneration, input, previewSession.LatestInputSend);
        }
        if(session is not LocalSession || ScreenName=="Match" || FreeCameraLive)session.Advance(delta);
        foreach(var envelope in session.DrainMessages())
        {
            if(!envelope.TryGetProperty("d",out var data))continue;
            switch(envelope.GetProperty("t").GetString())
            {
                case "stage":
                    LatestStage=data.Clone();_arena.Stage(data);_hud.Stage(data,SupportsLatchedBombCarry);
                    if(session is NetworkSession&&ScreenName=="Match")HoldMatchInputUntilStageWarm(data.GetProperty("id").GetString()!);
                    break;
                case "state":
                    if(session is NetworkSession&&FirstNetworkStateServerTime is null&&data.TryGetProperty("serverTime",out var firstTime))
                        FirstNetworkStateServerTime=firstTime.GetInt64();
                    LatestState=data.Clone();SnapshotCount++;ApplyStageLighting();_arena.State(data,envelope.TryGetProperty("k",out var stateTick)&&stateTick.ValueKind==JsonValueKind.Number?stateTick.GetInt64():-1);_hud.State(data,(session as NetworkSession)?.PlayerId);TutorialState(data);
                    if(ScreenName=="Lobby")EnterMatch();
                    break;
                case "room.chat": ReceiveChat(data); break;
                case "party.status":
                    LatestParty=data.Clone();
                    var party=PartyStatus.Parse(data);_menu.ShowParty(data,(session as NetworkSession)?.PlayerId);
                    string? partyStage=party.Settings is {} partyRules&&partyRules.TryGetValue("stage",out var rulesStage)?rulesStage:null;
                    // The lobby already knows the arena; warm it while players wait (software rasterizers).
                    if(partyStage is not null&&party.Phase is "lobby" or "starting")_=WarmStage(partyStage);
                    if(party.Phase=="playing"&&party.Match!=_partyMatch)
                    {
                        _partyMatch=party.Match;_arena.ResetMatch();_hud.Reset();LatestState=null;LatestStage=null;ControllerHub.Current.RearmControls();
                        EnterMatch();
                        if(partyStage is not null)HoldMatchInputUntilStageWarm(partyStage);
                    }
                    else if(party.Phase=="lobby"&&ScreenName is "Match" or "Results" or FreeCameraScreen)ShowMapSelection();
                    else if(_postMatchSetup)RefreshMapSelection();
                    else if(party.Phase=="lobby"&&_router.Top.Layer==RouteLayer.Overlay&&_router.Session is "Match" or "Results")
                        _router.RetargetSession("Lobby");
                    if(_startAfterSettings is {} pending&&party.Phase=="lobby"&&party.Settings is {} accepted&&SessionSettings.FromWire(accepted)==pending)
                    {_startAfterSettings=null;(session as NetworkSession)?.RequestStart();}
                    break;
                case "party.error":_startAfterSettings=null;_menu.Notice(data.GetProperty("message").GetString()??"Room settings rejected.");break;
                case "party.result":
                    _result=data.Clone();session.ReleaseInputs();ControllerHub.Current.StopVibration();
                    if(_router.HasOverlay("Pause")&&ScreenName!=FreeCameraScreen)
                        _router.RetargetSession("Results");
                    else
                    {
                        _router.EnterSession("Results");
                        ShowPartyResults();
                    }
                    break;
                case "appearance":
                    if(data.TryGetProperty("playerId",out var owner)&&data.TryGetProperty("index",out var suit))_menu.SetLobbyAppearance(owner.GetString()!,suit.GetInt32());
                    break;
                case "sys.welcome":
                    if(LatestState!=null)_arena.ResetPresentationBaseline();
                    if(data.TryGetProperty("lobby",out var welcomeLobby)){_lobby=welcomeLobby.Clone();_menu.ShowLobby(_lobby,session.JoinCode,session.Status);}
                    break;
                case "sys.lobby":_lobby=data.Clone();_menu.ShowLobby(_lobby,session.JoinCode,session.Status);break;
                case "sys.ended":
                    _result=data.Clone();_router.EnterSession("Results");ScreenName="Results";_hud.Visible=false;_menu.Visible=true;_menu.ShowResults(LatestState,_result,forgePlaytest:InForgePlaytest);break;
                case "sys.closed":
                    if(ScreenName!="Results"){_router.EnterSession("Results");ScreenName="Results";_hud.Visible=false;_menu.Visible=true;_menu.ShowResults(LatestState,data,forgePlaytest:InForgePlaytest);}break;
                case "sys.error":
                    if(data.TryGetProperty("message",out var message))_menu.Notice(message.GetString()??"Connection error.");break;
            }
        }
        string connection=session is NetworkSession {Party.Hosting:"peer"} peerSession && session.Status=="Connected" ? peerSession.PeerTransport : session.Status;
        if(session is NetworkSession networkHealth&&networkHealth.ConnectionNotice is {} notice)connection=notice;
        var roomMessage = (session as NetworkSession)?.LatestRoomMessage;
        UpdateRoomMessages(!session.IsEnded || roomMessage?.Code == RoomAlerts.Restarting ? roomMessage : null);
        UpdateChat();
        _hud.Connection(connection,session.JoinCode,_practice);_menu.UpdateConnection(session.Status);
        if(session.IsEnded&&session.Status.StartsWith("Error",StringComparison.Ordinal)&&ScreenName!="Results")
        {_router.EnterSession("Results");ScreenName="Results";_hud.Visible=false;_menu.Visible=true;_menu.ShowResults(LatestState,JsonSerializer.SerializeToElement(new {reason=session.Status}));}
        if(ScreenName==FreeCameraScreen)UpdateFreeCamera((float)delta);
        if(ScreenName=="Pause")_menu.PauseFreeCameraAvailable=CanOpenFreeCamera;
    }
    private void BuildRoomMessages()
    {
        var layer = new CanvasLayer { Layer = 20 };
        AddChild(layer);
        _roomMessages = new PanelContainer
        {
            Name = "RoomMessages", AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = 24, OffsetRight = 448,
            Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _roomMessages.AddThemeStyleboxOverride("panel", ArcadeTheme.Panel(ArcadeTheme.Night, ArcadeTheme.Gold, 2, 12, 10));
        layer.AddChild(_roomMessages);
        BuildChat(layer);
        var lines = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _roomMessages.AddChild(lines);
        ArcadeTheme.Text(lines, "Server", 15, ArcadeTheme.Gold).MouseFilter = Control.MouseFilterEnum.Ignore;
        _roomMessageText = ArcadeTheme.Text(lines, "", 17, ArcadeTheme.Cream);
        _roomMessageText.Name = "RoomMessageText";
        _roomMessageText.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _roomMessageText.MouseFilter = Control.MouseFilterEnum.Ignore;
    }

    private void UpdateRoomMessages(RoomMessage? message)
    {
        if (_roomMessages is null) return;
        string? text = message?.Code switch
        {
            RoomAlerts.ServerRestart => message.SecondsRemaining > 0
                ? $"Server restart scheduled. This room closes in {message.SecondsRemaining / 60}:{message.SecondsRemaining % 60:00}."
                : "Server restarting. This room is closing.",
            RoomAlerts.RestartCancelled when message.AgeSeconds < 8 => "Server restart cancelled.",
            RoomAlerts.Restarting => "Server restarting. Return to Online after the update.",
            _ => null,
        };
        _roomMessages.Visible = text is not null;
        if (text is null) return;
        int bottom = _hud.Visible ? -124 : -72;
        _roomMessages.OffsetTop = bottom - 86;
        _roomMessages.OffsetBottom = bottom;
        _roomMessageText.Text = text;
    }

    public void RequestQuit(int exitCode=0)=>ApplicationShutdown.Current.RequestQuit(exitCode);
    public override void _ExitTree(){ApplicationShutdown.Current.ConfigureWindowCloseGuard(null);DisplayModeController.Current.Changed-=SaveDisplayShortcut;CancelConnection();ReleaseSession();}
}
