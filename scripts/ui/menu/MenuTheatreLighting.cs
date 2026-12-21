using Godot;
using BlastCircuit.Rendering;
namespace BlastCircuit.UI.Menu;

internal static class MenuTheatreLighting
{
    internal const float AmbientEnergy = .55f;

    internal static Godot.Environment AddTo(Node3D world)
    {
        var environment = new Godot.Environment
        {
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("57507e"),
            AmbientLightEnergy = AmbientEnergy,
            ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            TonemapExposure = 1.05f,
            GlowEnabled = true,
            GlowIntensity = .6f,
            GlowBloom = .04f,
            GlowHdrThreshold = 1.1f,
            SsaoRadius = .4f,
            SsaoIntensity = .8f,
            SsaoPower = 1.2f
        };
        world.AddChild(new WorldEnvironment { Environment = environment });
        world.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new(-34, -30, 0),
            LightColor = new Color("ffd3a6"),
            LightEnergy = 1.05f,
            ShadowEnabled = true,
            ShadowOpacity = .7f,
            ShadowBlur = 1.4f,
            DirectionalShadowMaxDistance = 32,
            DirectionalShadowMode = DirectionalLight3D.ShadowMode.Parallel4Splits,
            ShadowBias = .08f
        });
        world.AddChild(new DirectionalLight3D
        {
            RotationDegrees = new(-30, 160, 0),
            LightColor = new Color("9fb2ff"),
            LightEnergy = .75f
        });
        return environment;
    }

    internal static void ApplyGraphics(Godot.Environment environment) =>
        environment.SsaoEnabled = GraphicsQuality.SupportsSsao && GraphicsQuality.Current == GraphicsPreset.High;
}
