using Godot;
using Bomber.Client.Sessions;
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
    public object GraphicsPreparationDiagnostics=>new{phase=_graphicsPreparationPhase,serial=_graphicsPreparationSerial,
        active=_activeGraphicsPreparations,preparing=_preparingGraphics,screen=ScreenName,
        effects=EffectWarmup.DrawDiagnostics,miniatures=_menu.ArenaPreparationDiagnostics};
    private void ApplyPreferences()
    {
        _uiAudio.Volume=_preferences.Volume;_arena.Audio.Volume=_preferences.Volume;
        ControllerHub.Current.VibrationEnabled=_preferences.Vibration;
        if(_launchMaxFps==0)Engine.MaxFps=_preferences.FrameCap;
        _performanceBar.Visible=_preferences.PerformanceMetrics;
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
        if(_arena.TimeOfDay!=time)_arena.SetTimeOfDay(time);
    }

    private CanvasLayer PreparationOverlay(string message)
    {
        var layer=new CanvasLayer {Layer=100};AddChild(layer);
        // The same warm charcoal and clay wordmark as the menus, so preparation never flashes the old navy.
        var backdrop=new ColorRect {Color=StudioTheme.Night,FocusMode=Control.FocusModeEnum.All};layer.AddChild(backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);backdrop.GrabFocus();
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
        {
            string screen=ScreenName;bool menuVisible=_menu.Visible;var focus=GetViewport().GuiGetFocusOwner();
            _preparingGraphics=true;_menu.Visible=false;ControllerHub.Current.MenuNavigationEnabled=false;
            _graphicsPreparationSerial++;_activeGraphicsPreparations++;
            using var drawBatch=new PreparationDrawBatch();
            var loading=PreparationOverlay("Applying graphics...");
            try
            {
                _graphicsPreparationPhase="overlay-draw";await EffectWarmup.Draw(this,drawBatch);
                _graphicsPreparationPhase="effect-warmup";await _arena.PrepareEffects(drawBatch);
                _graphicsPreparationPhase="miniature-warmup";await _menu.PrepareArenas(drawBatch);
            }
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
                        if(GodotObject.IsInstanceValid(focus)&&focus.IsVisibleInTree())focus.GrabFocus();
                        else _menu.FocusStart();
                    }
                }
            }
        }
    }
}
