using Godot;
using Bomber.Game.Simulation;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Effects;

public partial class CoverRespawnWarning : Node3D
{
    private readonly MeshInstance3D[] _particles = new MeshInstance3D[7];
    private float _remaining;

    public CoverRespawnWarning(ArtMaterials art)
    {
        var white = art.Color(new Color("fff9ec"), .75f, true);
        for (int i = 0; i < _particles.Length; i++)
        {
            var particle = Sphere(this, Vector3.Zero, Vector3.One, white);
            particle.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            _particles[i] = particle;
        }
    }

    public void SetRemaining(float seconds)
    {
        _remaining = Mathf.Clamp(seconds, 0, BlastSession.CoverWarningSeconds);
        Pose();
    }

    public override void _Process(double delta) => SetRemaining(_remaining - (float)delta);

    private void Pose()
    {
        float age = BlastSession.CoverWarningSeconds - _remaining;
        float intensity = age / BlastSession.CoverWarningSeconds;
        for (int i = 0; i < _particles.Length; i++)
        {
            float rise = (age * (1.1f + intensity * .65f) + i * .37f) % 1;
            float angle = i * 2.4f + rise * .7f;
            float radius = .14f + (i % 3) * .11f + rise * .09f;
            _particles[i].Position = new(Mathf.Cos(angle) * radius, .12f + rise * (.48f + intensity * .3f), Mathf.Sin(angle) * radius);
            _particles[i].Scale = Vector3.One * Mathf.Sin(rise * Mathf.Pi) * (.105f + intensity * .075f);
        }
    }
}
