using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Simulation.Stages;
using System.Text.Json;
using BlastCircuit.Arena;
using BlastCircuit.Arena.Effects;
using BlastCircuit.InputDevices;
using BlastCircuit.Rendering;
using BlastCircuit.UI;
namespace BlastCircuit.App;

/// <summary>Device-local preferences, graphics preparation and menu lighting; never authority state.</summary>
public partial class GameRoot
{
    private string _graphicsPreparationPhase="idle";
    private int _graphicsPreparationSerial,_activeGraphicsPreparations;
    private bool _deferredEffects,_arenaPreviewsDeferred,_preparingArenaPreviews,_preparingStageForPlay;
    /// <summary>Deferred graphics preparation (arena previews, or an arena before
    /// play) is holding input behind the overlay.</summary>
    public bool DeferredGraphicsPreparing=>_preparingArenaPreviews||_preparingStageForPlay;
    // Software rasterizers: arenas whose gameplay pipelines are warm in the current format.
    private readonly HashSet<string> _warmedStages=[];
    private readonly Dictionary<string,Task> _stageWarms=[];
    private Task _stageWarmTail=Task.CompletedTask;
    public IReadOnlyCollection<string> WarmedStages=>_warmedStages;
    public object GraphicsPreparationDiagnostics=>new{phase=_graphicsPreparationPhase,serial=_graphicsPreparationSerial,
        active=_activeGraphicsPreparations,preparing=_preparingGraphics,screen=ScreenName,
        effects=EffectWarmup.DrawDiagnostics,miniatures=_menu.ArenaPreparationDiagnostics};
    private void ApplyPreferences()
    {
        _uiAudio.Volume=_preferences.Volume;_arena.Audio.Volume=_preferences.Volume;
        ControllerHub.Current.VibrationEnabled=_preferences.Vibration;
        if(_launchMaxFps==0)Engine.MaxFps=_preferences.FrameCap;
        _performanceBar.Visible=_preferences.PerformanceMetrics&&ScreenName!=FreeCameraScreen;
        _hud.OffsetTop=_preferences.PerformanceMetrics?BlastCircuit.UI.Hud.PerformanceBar.BarHeight:0;
        _tutorialHud.OffsetTop=_hud.OffsetTop;
        if(_appliedGraphics!=_preferences.Graphics)
        {
            GraphicsQuality.Apply(_preferences.Graphics,GetViewport());
            _arena.ApplyGraphicsQuality();
            _appliedGraphics=_preferences.Graphics;
            DisplayModeController.Current.ApplyRenderResolution();
        }
        ApplyStageLighting();
    }

    private void ApplyStageLighting()
    {
        var time=_preferences.StageLighting;
        if(_session is NetworkSession)
            time=LatestState is {} state&&state.TryGetProperty("stageLighting",out var lighting)&&lighting.ValueKind==JsonValueKind.String
                ?StageLighting.FromWire(lighting.GetString()):StageTime.Midday;
        if(_arena.TimeOfDay==time)return;
        _arena.SetTimeOfDay(time);
        UpdateLightingFilters();
    }

    private void UpdateLightingFilters() =>
        GraphicsQuality.SetNightTemple(ScreenName=="Match" && LatestStage.HasValue &&
            _arena.StageId==BlastStages.SunkenTemple && _arena.TimeOfDay==StageTime.Night);

    private CanvasLayer PreparationOverlay(string message)
    {
        var layer=new CanvasLayer {Layer=100};AddChild(layer);
        // The same warm charcoal and clay wordmark as the menus, so preparation never flashes the old navy.
        var backdrop=new ColorRect {Color=StudioTheme.Night,FocusMode=Control.FocusModeEnum.All};layer.AddChild(backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        if (!EditingChat) backdrop.GrabFocus();
        var center=new CenterContainer();backdrop.AddChild(center);center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var column=StudioTheme.Column(center,28);
        StudioTheme.Sticker(column,"Blast Circuit",58).HorizontalAlignment=HorizontalAlignment.Center;
        StudioTheme.Text(column,message,22,StudioTheme.CreamSoft).HorizontalAlignment=HorizontalAlignment.Center;
        return layer;
    }

    private void SaveDisplayShortcut()
    {
        _preferences.Fullscreen=DisplayModeController.Current.Fullscreen;
        _menu.ConfigureDisplay(_preferences.Fullscreen,_preferences.Resolution);
        if(_preferences.Save(PreferencesPath)!=Error.Ok)_menu.SettingsNotice("Could not save settings on this device.");
    }

    private async void SavePreferences()
    {
        DisplayModeController.Current.Configure(_menu.Fullscreen,_menu.Resolution);
        _preferences.Fullscreen=_menu.Fullscreen;_preferences.Resolution=_menu.Resolution;
        bool graphicsChanged=_preferences.Graphics!=_menu.Graphics;
        _preferences.PlayerName=_menu.PlayerName;_preferences.ServerUrl=_menu.ServerUrl;
        _preferences.AutomaticUpdates=_menu.AutomaticUpdates;
        _preferences.StageLighting=_menu.LocalStageTime;
        _preferences.Graphics=_menu.Graphics;
        _preferences.PerformanceMetrics=_menu.PerformanceMetricsEnabled;
        _preferences.FrameCap=_menu.FrameCap;
        _preferences.Vibration=_menu.VibrationEnabled;_preferences.Volume=_menu.SoundVolume;ApplyPreferences();
        if(_preferences.Save(PreferencesPath)!=Error.Ok)_menu.SettingsNotice("Could not save settings on this device.");
        if(graphicsChanged&&!_skipGraphicsPreparation)
            await RunGraphicsPreparation("Applying graphics...",async batch=>
            {
                _graphicsPreparationPhase="overlay-draw";await EffectWarmup.Draw(this,batch);
                _graphicsPreparationPhase="effect-warmup";await _arena.PrepareEffects(batch);_deferredEffects=false;
                _graphicsPreparationPhase="miniature-warmup";await _menu.PrepareArenas(batch);
                _arenaPreviewsDeferred=false;
                // Arena warmups used the previous format; the next play warms again.
                _warmedStages.Clear();
            },restoreFocus:null);
    }

    private bool WarmsStagesBeforePlay=>ArenaPreviewsDeferredAtStartup&&!_skipGraphicsPreparation;
    private bool StageNeedsWarm(string stage)=>WarmsStagesBeforePlay&&!_warmedStages.Contains(stage);

    /// <summary>Warm one arena's deferred gameplay pipelines once per format.
    /// Warmups run one at a time; a request for a pending arena shares its task.</summary>
    private Task WarmStage(string stage)
    {
        if(!StageNeedsWarm(stage))return Task.CompletedTask;
        if(_stageWarms.TryGetValue(stage,out var pending))return pending;
        var task=WarmStageAfter(_stageWarmTail,stage);
        _stageWarms[stage]=task;_stageWarmTail=task;
        return task;
    }
    private async Task WarmStageAfter(Task previous,string stage)
    {
        try {await previous;}
        catch(Exception error)when(error is not OperationCanceledException){GD.PushWarning("Arena warmup failed: "+error.Message);}
        try
        {
            if(!StageNeedsWarm(stage))return;
            int revision=GraphicsQuality.Revision;var clock=System.Diagnostics.Stopwatch.StartNew();
            using(var batch=new PreparationDrawBatch())
            {
                await PrepareDeferredEffects(batch);
                await _arena.PrepareStage(stage,batch);
            }
            if(revision==GraphicsQuality.Revision)_warmedStages.Add(stage);
            _stageWarmTimings.Add(new{stage,milliseconds=clock.Elapsed.TotalMilliseconds,current=revision==GraphicsQuality.Revision});
        }
        catch(OperationCanceledException)when(EffectWarmup.Stopping){}
        finally {_stageWarms.Remove(stage);}
    }
    private readonly List<object> _stageWarmTimings=[];
    public IReadOnlyList<object> StageWarmTimings=>_stageWarmTimings;

    private async Task PrepareDeferredEffects(PreparationDrawBatch batch)
    {
        if(!_deferredEffects)return;
        await _arena.PrepareEffects(batch);
        _deferredEffects=false;
    }

    /// <summary>A local match takes input only on the Match screen, so warm its arena behind
    /// the overlay first.</summary>
    private async void EnterMatchAfterStageWarm(ISession session,string? stage)
    {
        _preparingStageForPlay=true;
        try
        {
            await RunGraphicsPreparation("Getting ready...",async batch=>
            {
                _graphicsPreparationPhase="overlay-draw";await EffectWarmup.Draw(this,batch);
                if(stage is null)
                {
                    _graphicsPreparationPhase="effect-warmup";
                    await _stageWarmTail;
                    await PrepareDeferredEffects(batch);
                }
                else {_graphicsPreparationPhase="stage-warmup";await WarmStage(stage);}
            },restoreFocus:null);
            if(!EffectWarmup.Stopping&&ReferenceEquals(_session,session)&&GodotObject.IsInstanceValid(this)&&IsInsideTree())EnterMatch();
        }
        finally {_preparingStageForPlay=false;}
    }

    /// <summary>Fallback when an online round starts before its arena finished warming in the
    /// lobby: hold local input behind the overlay at the match intro until it is warm.</summary>
    private async void HoldMatchInputUntilStageWarm(string stage)
    {
        if(!StageNeedsWarm(stage)||_preparingGraphics)return;
        _preparingStageForPlay=true;
        try
        {
            await RunGraphicsPreparation("Getting ready...",async batch=>
            {
                _graphicsPreparationPhase="overlay-draw";await EffectWarmup.Draw(this,batch);
                _graphicsPreparationPhase="stage-warmup";await WarmStage(stage);
            },restoreFocus:null);
        }
        finally {_preparingStageForPlay=false;}
    }

    /// <summary>Software rasterizers and legacy Mac updates defer the arena miniatures. The first page
    /// with the arena dial prepares all of them before it accepts input, so choosing a
    /// map never compiles pipelines on any renderer.</summary>
    private async void PrepareDeferredArenaPreviews(bool restoreFocus)
    {
        if(!_arenaPreviewsDeferred||_preparingGraphics||_skipGraphicsPreparation)return;
        _preparingArenaPreviews=true;
        try
        {
            await RunGraphicsPreparation("Getting ready...",async batch=>
            {
                _graphicsPreparationPhase="overlay-draw";await EffectWarmup.Draw(this,batch);
                _graphicsPreparationPhase="miniature-warmup";await _menu.PrepareArenas(batch);
                _arenaPreviewsDeferred=false;
            },restoreFocus);
        }
        finally {_preparingArenaPreviews=false;}
    }

    /// <summary>Hide the menu behind a preparation overlay, then restore the screen and focus.
    /// A null restoreFocus returns focus to the control that had it before.</summary>
    private async Task RunGraphicsPreparation(string message,Func<PreparationDrawBatch,Task> steps,bool? restoreFocus)
    {
        string screen=ScreenName;bool menuVisible=_menu.Visible;var focus=GetViewport().GuiGetFocusOwner();
        _preparingGraphics=true;_menu.Visible=false;ControllerHub.Current.MenuNavigationEnabled=false;
        _graphicsPreparationSerial++;_activeGraphicsPreparations++;
        using var drawBatch=new PreparationDrawBatch();
        var loading=PreparationOverlay(message);
        try {await steps(drawBatch);}
        catch(OperationCanceledException)when(EffectWarmup.Stopping){}
        finally
        {
            _activeGraphicsPreparations--;_graphicsPreparationPhase="idle";
            if(GodotObject.IsInstanceValid(loading))loading.QueueFree();_preparingGraphics=false;
            if(!EffectWarmup.Stopping&&GodotObject.IsInstanceValid(this)&&IsInsideTree())
            {
                if(ScreenName==screen)_menu.Visible=menuVisible;
                ControllerHub.Current.MenuNavigationEnabled=ScreenName is not ("Match" or "Controls");
                if(_menu.Visible)
                {
                    if(restoreFocus is {} restore)_menu.FocusPresentedScreen(restore);
                    else if(GodotObject.IsInstanceValid(focus)&&focus.IsVisibleInTree())focus.GrabFocus();
                    else _menu.FocusStart();
                }
            }
        }
    }
}
