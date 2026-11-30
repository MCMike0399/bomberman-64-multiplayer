using Godot;
namespace BlastCircuit.Rendering;

public enum GraphicsPreset { Low, Medium, High }

/// <summary>Device-local rendering policy. Never changes simulation or shared stage lighting.</summary>
public static class GraphicsQuality
{
    public static GraphicsPreset Current {get;private set;}=GraphicsPreset.Medium;
    public static int Revision {get;private set;}
    // 2× MSAA on every preset: at native panel density the user judged 4× indistinguishable
    // on all six arenas while it cost about 1.6 ms per High frame.
    public static Viewport.Msaa Antialiasing=>Viewport.Msaa.Msaa2X;
    /// <summary>Gameplay 3D resolution scale: Low renders 75% and upscales with spatial FSR; UI stays native.</summary>
    public static float RenderScale=>Current==GraphicsPreset.Low?.75f:1;
    /// <summary>Seconds between animated menu-world renders: Low keeps 30 Hz, other presets follow the display.</summary>
    public static double MenuFrameInterval=>Current==GraphicsPreset.Low?1d/30:0;
    /// <summary>Stage shader microdetail (grain, ripples, flowers): off on Low.</summary>
    public static float ShaderDetail=>Current==GraphicsPreset.Low?0:1;
    /// <summary>
    /// High-only stage embellishments: layered ice, carved snow and glitter, lawn wind and
    /// lichen, joints with depth, mica flecks and glazed tiles. Medium keeps its exact look.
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
        GraphicsPreset.Low=>"Lightest rendering: 75% 3D resolution, no decorations, effects or fine detail.",
        GraphicsPreset.High=>"Mirror-like water and ice, bounce light, diorama blur and richer stone, snow and lawn detail.",
        _=>"Balanced look for everyday play: clear calm water, glow and contact shading at native resolution."
    };

    public static void Apply(GraphicsPreset preset,Viewport viewport)
    {
        Current=Enum.IsDefined(preset)?preset:GraphicsPreset.Medium;
        Revision++;
        ApplyViewport(viewport);
        viewport.Scaling3DScale=RenderScale;
        // Spatial upscaling is portable across Metal/Vulkan; UI always stays native.
        viewport.Scaling3DMode=Current==GraphicsPreset.Low?Viewport.Scaling3DModeEnum.Fsr:Viewport.Scaling3DModeEnum.Bilinear;
        RenderingServer.DirectionalShadowAtlasSetSize(Current switch {GraphicsPreset.Low=>1024,GraphicsPreset.High=>4096,_=>2048},true);
        RenderingServer.DirectionalSoftShadowFilterSetQuality(Current switch
        {GraphicsPreset.Low=>RenderingServer.ShadowQuality.SoftVeryLow,GraphicsPreset.High=>RenderingServer.ShadowQuality.SoftMedium,_=>RenderingServer.ShadowQuality.SoftLow});
        // Half-resolution, medium-quality SSAO on every preset: at native panel density the
        // bilateral upsample measured within 10/255 of full resolution (about 1.8 ms per High
        // frame), and High's extra samples changed static blocks by under 0.2/255 on average
        // for 0.1-0.5 ms (2026-10-27 native A/B, graphics-benchmark --benchmark-tweak).
        // Medium, the budget preset, takes low quality: its static blocks moved under 0.1/255
        // in the same A/B for about 0.2 ms, and its contact shading reads the same.
        RenderingServer.EnvironmentSetSsaoQuality(Current==GraphicsPreset.High?RenderingServer.EnvironmentSsaoQuality.Medium:RenderingServer.EnvironmentSsaoQuality.Low,
            true,.5f,2,50,300);
        RenderingServer.ScreenSpaceRoughnessLimiterSetActive(true,.25f,.18f);
        // Indirect bounce exists only on High; it is half-resolution and fades with distance.
        // Low quality: the same native A/B put its static-block change under 0.5/255 while it
        // saved 0.5-1.3 ms per frame, the largest single saving toward 70 FPS at panel size.
        RenderingServer.EnvironmentSetSsilQuality(RenderingServer.EnvironmentSsilQuality.Low,true,.5f,2,50,300);
        // Low bokeh quality everywhere: the blur only touches scenery outside the arena and
        // medium quality cost 0.36 ms more per frame without a visible difference.
        RenderingServer.CameraAttributesSetDofBlurQuality(RenderingServer.DofBlurQuality.Low,true);
        RenderingServer.CameraAttributesSetDofBlurBokehShape(RenderingServer.DofBokehShape.Circle);
    }

    /// <summary>Canvas, mesh, surface, draw and background-specialization pipeline compilations so far.</summary>
    public static long[] PipelineCompilations()=>new[]{RenderingServer.RenderingInfo.PipelineCompilationsCanvas,
        RenderingServer.RenderingInfo.PipelineCompilationsMesh,RenderingServer.RenderingInfo.PipelineCompilationsSurface,
        RenderingServer.RenderingInfo.PipelineCompilationsDraw,RenderingServer.RenderingInfo.PipelineCompilationsSpecialization}
        .Select(info=>(long)RenderingServer.GetRenderingInfo(info)).ToArray();
    public static void ApplyViewport(Viewport viewport)
    {
        viewport.Msaa3D=Antialiasing;
        viewport.ScreenSpaceAA=Viewport.ScreenSpaceAAEnum.Disabled;
        viewport.UseTaa=false;
        viewport.UseDebanding=true;
    }
    public static void ApplyArena(Godot.Environment environment,CameraAttributesPractical? camera=null)
    {
        environment.SsaoEnabled=Current!=GraphicsPreset.Low;
        environment.GlowEnabled=Current!=GraphicsPreset.Low;
        environment.SsilEnabled=Current==GraphicsPreset.High;
        // Opaque screen-space reflections stay off on every preset: on the polished ice
        // they produced no visible mirror at the 37° battle camera, even with a metallic
        // term, for about 2 ms per frame at panel resolution (2026-10-27). Water mirrors
        // the scene through its own transparent-pass shader instead.
        if(camera==null)return;
        // Diorama depth of field only touches scenery outside the fitted arena; High only.
        camera.DofBlurFarEnabled=Current==GraphicsPreset.High;
        camera.DofBlurNearEnabled=Current==GraphicsPreset.High;
    }
}
