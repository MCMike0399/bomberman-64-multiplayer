using Godot;
namespace BlastCircuit.Rendering;

/// <summary>One model or effect owns its faded paints. ArtMaterials shares the originals across actors.</summary>
internal sealed class MeshFade
{
    private static readonly bool InstanceFade = RenderingServer.GetCurrentRenderingMethod() == "forward_plus";
    private readonly Dictionary<MeshInstance3D, (StandardMaterial3D Original, StandardMaterial3D Faded)> _paints = [];

    public void Apply(MeshInstance3D mesh, float transparency)
    {
        if (InstanceFade)
        {
            mesh.Transparency = transparency;
            return;
        }

        // Mobile and Compatibility ignore GeometryInstance3D.Transparency.
        var current = (StandardMaterial3D)mesh.MaterialOverride;
        bool active = _paints.TryGetValue(mesh, out var paint) && current == paint.Faded;
        if (transparency <= 0)
        {
            if (active) mesh.MaterialOverride = paint.Original;
            return;
        }
        if (!active)
        {
            if (current != paint.Original)
            {
                var faded = (StandardMaterial3D)current.Duplicate();
                faded.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
                _paints[mesh] = paint = (current, faded);
            }
            mesh.MaterialOverride = paint.Faded;
        }
        var color = paint.Original.AlbedoColor;
        paint.Faded.AlbedoColor = new Color(color, color.A * (1 - transparency));
    }
}
