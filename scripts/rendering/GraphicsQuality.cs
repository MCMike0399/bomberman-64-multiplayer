using Godot;
namespace BlastCircuit.Rendering;

public enum GraphicsPreset { Low, Medium, High }

/// <summary>Device-local rendering policy. Never changes simulation or shared stage lighting.</summary>
public static class GraphicsQuality
{
    public static GraphicsPreset Current {get;private set;}=GraphicsPreset.Medium;
    internal static bool SupportsSsao=>RenderingServer.GetCurrentRenderingMethod()!="mobile";
    public static int Revision {get;private set;}
    public static Viewport.Msaa Antialiasing=>Current==GraphicsPreset.Low?Viewport.Msaa.Disabled:Viewport.Msaa.Msaa2X;
    /// <summary>Battle 3D scale relative to the chosen resolution. The HUD and menu surfaces keep native pixels.</summary>
    public static float RenderScale=>Current switch {GraphicsPreset.Low=>.75f,GraphicsPreset.Medium=>.9f,_=>1};
    /// <summary>Seconds between animated menu-world renders: Low keeps 30 Hz, other presets follow the display.</summary>
    public static double MenuFrameInterval=>Current==GraphicsPreset.Low?1d/30:0;
    /// <summary>Stage shader microdetail (grain, ripples, flowers): off on Low.</summary>
    public static float ShaderDetail=>Current==GraphicsPreset.Low?0:1;
    /// <summary>
    /// High-only stage embellishments: layered ice, carved snow and glitter, lawn wind and
    /// lichen, joints with depth, mica flecks and glazed tiles.
    /// </summary>
    public static float ShaderPremium=>Current==GraphicsPreset.High?1:0;
    /// <summary>Upload both detail tiers to a stage material that declares them.</summary>
    public static void ApplyShaderDetail(ShaderMaterial material)
    {
        material.SetShaderParameter("quality_detail",ShaderDetail);
        material.SetShaderParameter("quality_premium",ShaderPremium);
    }
    public static GraphicsPreset FromWire(string? value)=>value switch
    { "low"=>GraphicsPreset.Low,"high"=>GraphicsPreset.High,_=>GraphicsPreset.Medium };
    public static string ToWire(GraphicsPreset value)=>value switch
    { GraphicsPreset.Low=>"low",GraphicsPreset.High=>"high",_=>"medium" };
    public static string Description(GraphicsPreset value)=>value switch
    {
        GraphicsPreset.Low=>"Fastest: 75% 3D resolution, simpler scenery and no dynamic sun shadows.",
        GraphicsPreset.High when OS.HasFeature("ios")=>"Detailed water, stone, snow and lawn with sun shadows and 2× antialiasing.",
        GraphicsPreset.High=>"Mirror-like water and ice, bounce light, diorama blur and richer stone, snow and lawn detail.",
        _=>"Balanced: 90% 3D resolution with scenery, clear water and softer contact shading."
    };

    internal static Viewport.Scaling3DModeEnum ScalingMode(float scale)=>
        scale<1&&RenderingServer.GetCurrentRenderingMethod()=="forward_plus"&&!OS.HasFeature("ios")
            ?Viewport.Scaling3DModeEnum.Fsr:Viewport.Scaling3DModeEnum.Bilinear;

    public static void Apply(GraphicsPreset preset,Viewport viewport)
    {
        Current=Enum.IsDefined(preset)?preset:GraphicsPreset.Medium;
        Revision++;
        ApplyViewport(viewport);
        viewport.Scaling3DScale=RenderScale;
        viewport.Scaling3DMode=ScalingMode(RenderScale);
        RenderingServer.DirectionalShadowAtlasSetSize(OS.HasFeature("ios")&&Current==GraphicsPreset.High?2048:Current switch {GraphicsPreset.Low=>1024,GraphicsPreset.High=>4096,_=>2048},true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(Current switch
        {GraphicsPreset.Low=>RenderingServer.ShadowQuality.SoftVeryLow,GraphicsPreset.High=>RenderingServer.ShadowQuality.SoftMedium,_=>RenderingServer.ShadowQuality.SoftLow});
        ApplyLightingFilters();
        RenderingServer.ScreenSpaceRoughnessLimiterSetActive(true,.25f,.18f);
        // Low bokeh quality everywhere: the blur only touches scenery outside the arena and
        // medium quality cost 0.36 ms more per frame without a visible difference.
        RenderingServer.CameraAttributesSetDofBlurQuality(RenderingServer.DofBlurQuality.Low,true);
        RenderingServer.CameraAttributesSetDofBlurBokehShape(RenderingServer.DofBokehShape.Circle);
    }

    // These filters are renderer-wide. Only the main screen transition selects
    // gameplay filtering so menus and secondary viewports cannot enable it.
    private static bool _gameplayActive;
    internal static void SetGameplayActive(bool active)
    {
        if(_gameplayActive==active)return;
        _gameplayActive=active;
        if(Current==GraphicsPreset.High)ApplyLightingFilters();
    }

    private static void ApplyLightingFilters()
    {
        bool highGameplay=Current==GraphicsPreset.High&&_gameplayActive;
        RenderingServer.EnvironmentSetSsaoQuality(Current==GraphicsPreset.High&&!_gameplayActive
            ?RenderingServer.EnvironmentSsaoQuality.Medium:RenderingServer.EnvironmentSsaoQuality.Low,true,.5f,2,50,300);
        RenderingServer.EnvironmentSetSsilQuality(highGameplay
            ?RenderingServer.EnvironmentSsilQuality.VeryLow:RenderingServer.EnvironmentSsilQuality.Low,true,.5f,2,50,300);
        RenderingServer.EnvironmentGlowSetUseBicubicUpscale(!highGameplay&&
            ProjectSettings.GetSettingWithOverride("rendering/environment/glow/upscale_mode").AsInt32()!=0);
    }

    /// <summary>Canvas, mesh, surface, draw and background-specialization pipeline compilations so far.</summary>
    public static long[] PipelineCompilations()=>new[]{RenderingServer.RenderingInfo.PipelineCompilationsCanvas,
        RenderingServer.RenderingInfo.PipelineCompilationsMesh,RenderingServer.RenderingInfo.PipelineCompilationsSurface,
        RenderingServer.RenderingInfo.PipelineCompilationsDraw,RenderingServer.RenderingInfo.PipelineCompilationsSpecialization}
        .Select(info=>(long)RenderingServer.GetRenderingInfo(info)).ToArray();
    public static void ApplyViewport(Viewport viewport)
    {
        viewport.Msaa3D=Antialiasing;
        viewport.ScreenSpaceAA=Current==GraphicsPreset.Low?Viewport.ScreenSpaceAAEnum.Fxaa:Viewport.ScreenSpaceAAEnum.Disabled;
        viewport.UseTaa=false;
        viewport.UseDebanding=true;
    }
    public static void ApplyArena(Godot.Environment environment,CameraAttributesPractical? camera=null)
    {
        environment.SsaoEnabled=Current!=GraphicsPreset.Low&&SupportsSsao;
        environment.GlowEnabled=Current!=GraphicsPreset.Low;
        bool highEffects=Current==GraphicsPreset.High&&RenderingServer.GetCurrentRenderingMethod()=="forward_plus";
        environment.SsilEnabled=highEffects;
        // Opaque screen-space reflections stay off on every preset: on the polished ice
        // they produced no visible mirror at the 37° battle camera, even with a metallic
        // term, for about 2 ms per frame at panel resolution (2026-10-27). Water mirrors
        // the scene through its own transparent-pass shader instead.
        if(camera==null)return;
        // Diorama depth of field only touches scenery outside the fitted arena; High only.
        camera.DofBlurFarEnabled=highEffects;
        camera.DofBlurNearEnabled=highEffects;
    }
}
