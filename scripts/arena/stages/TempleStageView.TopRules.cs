using Godot;
using Bomber.Game.Simulation.Stages;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private float _castleDeckHeight;

    /// <summary>Original procedural castle art. Thin bridge slabs leave the lower floor visible.</summary>
    private void BuildTopRules()
    {
        ShaderMaterial CastleStone(bool coping, bool cutaway = false)
        {
            var material = coping ? _art.Stone(courtCutaway: cutaway) : _art.Masonry(courtCutaway: cutaway);
            material.SetShaderParameter("base_color", new Color(coping ? "bdc4c5" : "828b96"));
            material.SetShaderParameter("mortar_color", new Color(coping ? "616b78" : "343b48"));
            material.SetShaderParameter("water_height", -100f);
            GraphicsQuality.ApplyShaderDetail(material);
            _castleStone.Add(material);
            return material;
        }

        var stone = CastleStone(coping: false);
        var cap = CastleStone(coping: true);
        _castleWallMaterial = stone;
        var nearWallStone = IncludeScenery ? CastleStone(coping: false, cutaway: true) : stone;
        var nearWallCap = IncludeScenery ? CastleStone(coping: true, cutaway: true) : cap;
        if (IncludeScenery) _cutawayMaterials.AddRange([nearWallStone, nearWallCap]);
        var slate = _art.Color(new("414651"));
        var inset = _art.Color(new("6b6654"));
        var gold = _art.Color(new("a47e33"), .45f);
        var ivory = _art.Color(new("e6e4cd"));
        var carpet = _art.Color(new("215f54"));
        var carpetLight = _art.Color(new("3c8b76"));
        var crimson = _art.Color(new("691d35"));
        var ember = _art.Color(new("e69731"), .65f, true);
        _castleDeckHeight = Layout.At(Width / 2, Depth - 2).Tier * HeightScale;
        float upperRise = _castleDeckHeight - 2 * HeightScale;
        Box(this, new(Width / 2f, -.49f, Depth / 2f), new(Width, .9f, Depth), stone).Name = "CastleFoundation";
        if (IncludeScenery)
        {
            BuildOrreryCore();
            BuildTopRulesObservatory();
        }
        BuildTopRulesCoreTurrets(upperRise);
        BuildOrreryWallLamps(upperRise);
        BuildOrreryFacade(cap);
        BuildTopRulesObservatoryWindows(upperRise);
        // The red court is solid flooring. Its restrained checker pattern is drawn in world space.
        Box(this, new(Width / 2f, -.055f, Depth / 2f), new(Width - 2, .11f, Depth - 2),
            new ShaderMaterial { Shader = _castleFloorShader ??= new Shader { Code = CastleFloorShader } }).Name = "CastleCourt";
        for (int z = 0; z < Depth; z++) for (int x = 0; x < Width; x++)
        {
            var cell = _cells[z * Width + x];
            int kind = cell.GetProperty("k").GetInt32();
            float tier = cell.GetProperty("t").GetSingle();
            bool nearRim = z >= Depth - 2;
            var wallStone = nearRim ? nearWallStone : stone;
            var wallCap = nearRim ? nearWallCap : cap;
            if (kind == (int)CellKind.Pillar)
            {
                // Rear and side battlements frame the castle; the near wall stays low for visibility.
                float top = cell.GetProperty("oh").GetSingle() * HeightScale - .11f;
                Box(this, new(x + .5f, (top - .08f) / 2, z + .5f), new(1, top + .08f, 1), wallStone);
                Box(this, new(x + .5f, top + .04f, z + .5f), new(1.06f, .14f, 1.06f), wallCap, .035f);
                continue;
            }
            if (kind == (int)CellKind.Ramp)
            {
                float from = cell.GetProperty("rf").GetSingle() * HeightScale;
                float to = cell.GetProperty("rt").GetSingle() * HeightScale;
                int direction = cell.GetProperty("rz").GetInt32();
                for (int step = 0; step < 6; step++)
                {
                    float top = Mathf.Lerp(from, to, (step + 1) / 6f);
                    float zz = z + .5f + direction * ((step + .5f) / 6 - .5f);
                    Box(this, new(x + .5f, top / 2, zz), new(.998f, top, 1f / 6), stone);
                    Box(this, new(x + .5f, top - .012f, zz), new(.76f, .035f, 1f / 6), step % 2 == 0 ? carpet : carpetLight);
                    Box(this, new(x + .5f, top + .009f, zz + direction * .064f), new(.82f, .025f, .026f), ivory);
                    foreach (float side in new[] { .06f, .94f })
                        Box(this, new(x + side, top + .025f, zz), new(.105f, .08f, 1f / 6), cap);
                }
                continue;
            }
            if (tier <= 0) continue;
            float deck = tier * HeightScale;
            bool bridge = _underpasses.Contains(z * Width + x);
            float thickness = bridge ? StageLayout.DeckThickness * HeightScale : deck;
            Box(this, new(x + .5f, deck - (thickness + .08f) / 2, z + .5f), new(.999f, thickness - .08f, .999f), bridge ? slate : wallStone);
            bool junction = bridge && z == Depth/2 && _underpasses.Contains((z-1)*Width+x);
            Box(this, new(x + .5f, deck - .045f, z + .5f), new(.97f, .07f, .97f), bridge ? gold : wallCap, .018f);
            Box(this, new(x + .5f, deck - .015f, z + .5f), new(.87f, .03f, .87f), junction ? ivory : bridge ? inset : wallCap, .02f);
            if (bridge && !junction)
            {
                // Subtle paving joints, brass perimeter and visible underside preserve the narrow lanes.
                Box(this, new(x + .5f, deck + .004f, z + .5f), new(.012f, .008f, .82f), slate);
                Box(this, new(x + .5f, deck + .004f, z + .5f), new(.82f, .008f, .012f), slate);
            }
        }
        // Amber edging echoes the reference's warm strips without turning the red court into lava.
        foreach (float x in new[] { 2.015f, Width - 2.015f })
            Box(this, new(x, .018f, Depth / 2f), new(.055f, .03f, Depth - 8), ember);
        foreach (float z in new[] { 2.015f, Depth - 2.015f })
            Box(this, new(Width / 2f, .018f, z), new(Width - 6, .03f, .055f), ember);
        // Recessed columns live on the perimeter's solid riser, clear of the lower walkable floor.
        for (int x=3; x<Width-2; x+=4)
        {
            Cylinder(this, new(x + .5f, 1.12f + upperRise / 2, 1.94f), .13f, 1.65f, cap)
                .Scale = new(1, 1 + upperRise / 1.65f, 1);
            Box(this, new(x + .5f, .24f, 1.94f), new(.38f, .16f, .25f), cap);
            Box(this, new(x + .5f, 2.02f + upperRise, 1.94f), new(.38f, .16f, .25f), cap);
        }
        foreach(int side in new[]{-1,1})
        {
            float x=side<0?1.015f:Width-1.015f;
            Box(this,new(x,4.15f+upperRise,6.4f),new(.055f,2.65f,2.25f),gold,.015f);
            Box(this,new(x-side*.04f,4.15f+upperRise,6.4f),new(.025f,2.42f,2.02f),crimson);
            // Original heraldic strokes, on the solid wall rather than in a playable lane.
            for(int mark=0;mark<3;mark++)
            {
                var stripe=Box(this,new(x-side*.06f,4.15f+upperRise+(mark-1)*.42f,6.4f),new(.018f,.16f,1.1f),gold,.008f);
                stripe.RotationDegrees=new(mark%2==0?35:-35,0,0);
            }
        }
    }

    private Node3D CreateCastleCover(int x, int z)
    {
        var root = new Node3D { Position = new(x + .5f, Surface(x + .5f, z + .5f), z + .5f) };
        if(_castleCoverMaterial is null)
        {
            _castleCoverMaterial=_art.Masonry();
            _castleCoverMaterial.SetShaderParameter("base_color",new Color("a5abb3"));
            _castleCoverMaterial.SetShaderParameter("mortar_color",new Color("505966"));
            GraphicsQuality.ApplyShaderDetail(_castleCoverMaterial);
            _castleCoverMaterial.SetShaderParameter("water_height",-100f);
            _castleStone.Add(_castleCoverMaterial);
        }
        var stone=_castleCoverMaterial;
        Box(root, new(0, .4f, 0), new(.81f, .8f, .81f), stone, .035f);
        Box(root, new(0, .79f, 0), new(.84f, .06f, .84f), _art.Color(new("c9ccca")), .018f);
        return root;
    }

    private const string CastleFloorShader = """
shader_type spatial;
varying vec3 world;
void vertex(){world=(MODEL_MATRIX*vec4(VERTEX,1.0)).xyz;}
void fragment(){
    vec2 p=world.xz*3.0;
    float pattern=mod(floor(p.x)+floor(p.y),2.0);
    vec2 edge=min(fract(p),1.0-fract(p));
    float seam=smoothstep(.015,.045,min(edge.x,edge.y));
    vec3 red=mix(vec3(.19,.014,.029),vec3(.24,.020,.039),pattern);
    ALBEDO=mix(vec3(.115,.014,.024),red,seam);
    ROUGHNESS=.86; SPECULAR=.18;
}
""";
}
