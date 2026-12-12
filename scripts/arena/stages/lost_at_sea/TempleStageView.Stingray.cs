using Godot;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private Node3D? _stingray;
    private Curve3D? _stingrayRoute;
    private ShaderMaterial? _stingraySkin;

    private void BuildObservatoryStingray()
    {
        _stingray = Prop(this, "ObservatoryStingray", Vector3.Zero);
        _stingraySkin = new ShaderMaterial { Shader = StageShader(StingraySkinShader) };
        if (!SceneryMeshes.TryGetValue("observatory-stingray", out var mesh))
            SceneryMeshes["observatory-stingray"] = mesh = BuildStingrayMesh();
        _stingray.AddChild(new MeshInstance3D
        {
            Name = "StingrayBody", Mesh = mesh, MaterialOverride = _stingraySkin, ExtraCullMargin = .65f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        var eye = _art.Toy(new("172e39"), .31f);
        var eyelid = _art.Toy(new("61969a"), .66f);
        foreach (float side in new[] { -1f, 1f })
        {
            Bead(_stingray, new(side * .52f, .22f, -.84f), new(.34f, .22f, .43f), eyelid)
                .CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            Bead(_stingray, new(side * .57f, .29f, -.94f), new(.18f, .15f, .24f), eye)
                .CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }

        // Leave under the east pontoon, circle all four sides, then return
        // through the south keel to close the crossing beneath the glass.
        Vector3[] course =
        [
            new(9.6f, -1.04f, 13.4f), new(12.2f, -.98f, 12.9f), new(14.65f, -1.49f, 11.1f),
            new(16.9f, -2.22f, 10.05f), new(23.0f, -2.21f, 9.5f), new(25.55f, -1.74f, 9.2f),
            new(25.7f, -1.47f, 3.3f), new(22.5f, -1.48f, -3.9f), new(16.2f, -1.37f, -4.35f),
            new(8.2f, -1.37f, -4.62f), new(.2f, -1.63f, -4.35f), new(-4.2f, -1.64f, -.3f),
            new(-4.65f, -1.47f, 7.7f), new(-4.55f, -1.48f, 15.7f), new(-3.6f, -1.91f, 21.6f),
            new(2.3f, -2.16f, 24.0f), new(7.7f, -2.25f, 24.1f), new(12.3f, -2.24f, 24.5f),
            new(12.8f, -1.79f, 22.15f),
            new(13.0f, -2.25f, 20.65f),
            new(13.0f, -2.23f, 18.0f), new(11.2f, -2.16f, 14.5f), new(8.0f, -2.28f, 11.1f),
            new(8.1f, -2.33f, 9.5f), new(10.0f, -2.07f, 10.5f),
        ];
        _stingrayRoute = new Curve3D { BakeInterval = .12f };
        for (int i = 0; i < course.Length; i++)
        {
            Vector3 tangent = (course[(i + 1) % course.Length] - course[(i + course.Length - 1) % course.Length]) / 6;
            tangent.Y = 0;
            _stingrayRoute.AddPoint(course[i], -tangent, tangent);
        }
        _stingrayRoute.AddPoint(course[0], _stingrayRoute.GetPointIn(0));
        ProcessObservatoryStingray();
    }

    private void ProcessObservatoryStingray()
    {
        if (_stingray is null || _stingrayRoute is null || _stingraySkin is null) return;

        const float speed = 3.05f;
        const float turnLookAhead = .65f;
        float length = _stingrayRoute.GetBakedLength();
        float distance = Mathf.PosMod(_seaClock * speed, length);
        Vector3 position = _stingrayRoute.SampleBaked(distance, cubic: true);
        Vector3 ahead = _stingrayRoute.SampleBaked(Mathf.PosMod(distance + turnLookAhead, length), cubic: true);
        Vector3 behind = _stingrayRoute.SampleBaked(Mathf.PosMod(distance - turnLookAhead, length), cubic: true);
        Vector3 entering = position - behind;
        Vector3 leaving = ahead - position;
        entering.Y = leaving.Y = 0;
        float bank = Mathf.Clamp(entering.SignedAngleTo(leaving, Vector3.Up) * -.64f, -.05f, .05f);
        Vector3 heading = ahead - behind;
        heading.Y *= .12f;
        _stingray.Position = position;
        _stingray.Basis = Basis.LookingAt(heading, Vector3.Up).Rotated(heading.Normalized(), bank);
        _stingraySkin.SetShaderParameter(Uniform.SwimPhase, Mathf.PosMod(_seaClock * 3.35f, Mathf.Tau));
    }

    private static Mesh BuildStingrayMesh()
    {
        // Rounded disc cross sections from the spine to one wingtip. Each ring
        // carries the thin leading edge, thicker shoulders and swept trailing edge.
        (float Span, float Nose, float Rear, float Thickness, float Lift)[] halfDisc =
        [
            (0, -1.56f, 1.42f, .34f, 0), (.55f, -1.49f, 1.37f, .29f, -.02f),
            (1.05f, -1.32f, 1.19f, .19f, -.04f), (1.65f, -1.06f, 1.01f, .13f, -.045f),
            (2.25f, -.69f, .92f, .095f, -.025f), (2.85f, -.23f, .85f, .065f, .01f),
            (3.35f, .18f, .81f, .046f, .06f), (3.63f, .43f, .72f, .027f, .11f),
            (3.75f, .60f, .60f, 0, .15f),
        ];
        var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        surface.SetSmoothGroup(0);
        const int discSides = 20;
        Vector3 DiscPoint(int ring, int side)
        {
            var (span, nose, rear, thickness, lift) = halfDisc[Math.Abs(ring)];
            var (sin, cos) = PresentationMath.SinCos(side % discSides * Mathf.Tau / discSides);
            return new(span * Math.Sign(ring), lift + sin * thickness * (sin < 0 ? .62f : 1),
                Mathf.Lerp(nose, rear, (1 + cos) * .5f));
        }
        int lastRing = halfDisc.Length - 1;
        for (int ring = -lastRing; ring < lastRing; ring++)
        for (int side = 0; side < discSides; side++)
        {
            var (sin, cos) = PresentationMath.SinCos((side + .5f) * Mathf.Tau / discSides);
            BuoyQuad(surface, DiscPoint(ring, side), DiscPoint(ring + 1, side),
                DiscPoint(ring + 1, side + 1), DiscPoint(ring, side + 1), new(0, sin, cos));
        }

        const int tailRings = 18, tailSides = 8;
        Vector3 TailPoint(int ring, int side)
        {
            float t = ring / (float)tailRings;
            var (sin, cos) = PresentationMath.SinCos(side % tailSides * Mathf.Tau / tailSides);
            float radius = .14f * (1 - t) * (1 - .54f * t);
            return new(t * t * .34f + cos * radius, -.28f * t + sin * radius, 1.08f + 4.05f * t);
        }
        for (int ring = 0; ring < tailRings; ring++)
        for (int side = 0; side < tailSides; side++)
        {
            var (sin, cos) = PresentationMath.SinCos((side + .5f) * Mathf.Tau / tailSides);
            BuoyQuad(surface, TailPoint(ring, side), TailPoint(ring + 1, side),
                TailPoint(ring + 1, side + 1), TailPoint(ring, side + 1), new(cos, sin, 0));
        }
        surface.GenerateNormals();
        surface.Index();
        return surface.Commit();
    }

    private const string StingraySkinShader = """
shader_type spatial;
render_mode diffuse_burley;
uniform float swim_phase = 0.0;
uniform vec4 back_color : source_color = vec4(.22,.47,.54,1.0);
uniform vec4 fin_color : source_color = vec4(.32,.64,.66,1.0);
uniform vec4 belly_color : source_color = vec4(.57,.71,.67,1.0);
uniform vec4 fleck_color : source_color = vec4(.61,.84,.78,1.0);
varying vec2 skin_position;
varying float dorsal;

void vertex(){
    skin_position=VERTEX.xz;
    dorsal=NORMAL.y;
    float span=abs(VERTEX.x);
    float flex=max(0.0,span-.62)/3.13;
    float wave=swim_phase-1.55*span-1.3*VERTEX.z;
    float bend=.31*flex*flex;
    VERTEX.y+=bend*sin(wave);
    float slope_x=sign(VERTEX.x)*(.62*flex/3.13*sin(wave)-1.55*bend*cos(wave));
    NORMAL=normalize(NORMAL-vec3(slope_x,0.0,-1.3*bend*cos(wave))*NORMAL.y);
    float tail=clamp((VERTEX.z-1.42)/3.71,0.0,1.0);
    VERTEX.x+=.49*tail*tail*sin(swim_phase-5.0*tail);
}

void fragment(){
    float span=abs(skin_position.x);
    vec3 top=mix(back_color.rgb,fin_color.rgb,smoothstep(.7,3.75,span)*.79);
    vec2 grid=skin_position*2.8;
    vec2 cell=floor(grid);
    float noise=fract(sin(dot(cell,vec2(37.3,13.7)))*7341.3);
    vec2 offset=vec2(noise-.5,fract(noise*5.93)-.5)*.47;
    float spot=1.0-smoothstep(.11,.21,length(fract(grid)-.5-offset));
    spot*=step(.37,noise)*smoothstep(.46,1.35,span);
    top=mix(top,fleck_color.rgb,spot*.73);
    ALBEDO=mix(belly_color.rgb,top,smoothstep(-.45,.22,dorsal));
    // Quiet pigment lift survives the Night glass tint without looking lit.
    EMISSION=top*.11;
    ROUGHNESS=.74;
    SPECULAR=.26;
}
""";
}
