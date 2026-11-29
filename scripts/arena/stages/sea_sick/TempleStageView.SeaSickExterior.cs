using BlastCircuit.Rendering;
using Godot;
using static BlastCircuit.Rendering.ArtGeometry;
namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private void BuildSeaSickExterior()
    {
        var scenery=_scenery!;scenery.TopLevel=true;
        Gull(scenery,new(-6.25f,1.10f,-.6f),1.8f,.14f,0);
        Gull(scenery,new(Width+6,2.8f,Depth-1),2.0f,-.12f,2);
        var surf=new ShaderMaterial{Shader=StageShader(CutterSurfShader),RenderPriority=-12};
        GutterWaterPlane(scenery,"SignalShoalSurf",-9.3f,-3.9f,-2.2f,5.4f,-2.055f,surf,10);
        _sceneryMotion.Add(t=>surf.SetShaderParameter("swell_clock",t));

        var drift=Prop(scenery,"CutterPorpoise",new(Width+3.3f,-2.23f,Depth-2.5f));
        var slate=_art.Color(new("547b88"),.60f);
        Bead(drift,Vector3.Zero,new(.61f,.41f,1.62f),slate);
        Bead(drift,new(0,-.028f,.63f),new(.37f,.28f,.73f),slate);
        PresentationMath.Orient(Plate(drift,new(0,.22f,0),[new(-.05f,-.09f),new(.05f,.31f),new(.24f,-.09f)],.065f,slate),
            new(0,Mathf.Pi/2,0));
        Bead(drift,new(0,-.071f,-.72f),new(.71f,.17f,.45f),slate);
        _sceneryMotion.Add(t=>
        {
            float age=(t+1.35f)%18.7f;
            float u=Mathf.Clamp(age/4.2f,0,1);
            drift.Visible=u<1;
            if(!drift.Visible)return;
            float arc=PresentationMath.Sin(u*Mathf.Pi);
            drift.Position=new(Width+3.75f+u*.65f,-2.43f+.49f*arc,Depth-5.2f+u*3.3f);
            drift.Basis=PresentationMath.Rotation(new(-.26f+u*.61f,.18f,arc*.12f));
        });
    }

    private const string CutterSurfShader="""
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform float swell_clock=0.0;
void fragment(){
    vec2 p=UV-vec2(.74,.47);
    float radius=length(p*vec2(1.0,1.35));
    float coast=smoothstep(.04,.19,radius)*(1.0-smoothstep(.24,.58,radius));
    float facing=smoothstep(-.03,.18,-p.x)*(1.0-smoothstep(.20,.45,abs(p.y)));
    float phase=fract(radius*4.1+swell_clock*.29+p.y*.35);
    float crest=smoothstep(.70,.92,phase)*(1.0-smoothstep(.92,1.0,phase));
    ALBEDO=vec3(.62,.77,.75);
    ALPHA=crest*coast*facing*.48;
}
""";

    private void BuildShipSignalCoast()
    {
        var shoal=Prop(this,"CutterSignalShoal",new(-5.2f,-2.07f,1.1f));
        shoal.TopLevel=true;
        var slate=_art.Color(new("3d5365"),.91f);
        var strata=_art.Color(new("648078"),.91f);
        var lime=_art.Color(new("cecbb3"),.84f);
        var tile=_art.Color(new("a35649"),.84f);
        var dark=_art.Color(new("526766"),.84f);
        foreach(var (x,z,height) in new[]{(-.75f,0f,1.32f),(.13f,-.61f,1.81f),(-1.48f,1.40f,.72f),(.82f,1.54f,.39f)})
        {
            var rock=ShipLathe(shoal,new(x,0,z),
                [(-.65f,1.02f),(.10f,1.01f),(height*.55f,.87f),(height,.70f)],slate,$"signal-basalt:{height}");
            rock.Scale=new(1.08f,1,1.28f);
            ShipLathe(shoal,new(x,0,z),[(height-.23f,.75f),(height+.03f,.68f)],strata,$"signal-cap:{height}");
        }
        var lighthouse=Prop(shoal,"CutterSignalLighthouse",new(.12f,1.73f,-.62f));
        ShipLathe(lighthouse,Vector3.Zero,[(0,.60f),(.21f,.60f),(.21f,.49f),(1.63f,.34f)],lime,"signal-tower");
        ShipLathe(lighthouse,Vector3.Zero,[(.64f,.459f),(.92f,.437f)],tile,"signal-stripe");
        ShipLathe(lighthouse,Vector3.Zero,[(1.58f,.43f),(1.72f,.48f),(1.78f,.48f)],dark,"signal-gallery");
        Bead(lighthouse,new(0,1.96f,0),new(.53f,.53f,.53f),Glow(new("e0be88"),.75f));
        ShipLathe(lighthouse,Vector3.Zero,[(2.12f,.44f),(2.23f,.42f),(2.57f,.06f)],tile,"signal-roof");
        foreach(int side in new[]{-1,1})
            Box(lighthouse,new(side*.18f,1.97f,.17f),new(.045f,.42f,.045f),dark);
        Box(lighthouse,new(0,.37f,.45f),new(.25f,.51f,.075f),dark,.04f);
        foreach(var (x,z,size) in new[]{(-1.4f,2.1f,.90f),(2.2f,1.0f,.68f),(-1.1f,-2.2f,1.06f)})
            Bead(shoal,new(x,.07f,z),new(size,.16f,size*.67f),strata);

        var breakers=Prop(this,"CutterBreakerReef",new(Width+4.7f,-2.05f,Depth-.1f));
        breakers.TopLevel=true;
        var foam=_art.Color(new("afc8bf"),.90f);
        for(int i=0;i<4;i++)
        {
            float x=i*.64f,z=i*.72f;
            Bead(breakers,new(x,-.15f,z),new(1.37f,.58f-i*.09f,1.17f),i<2?slate:strata);
            var crest=Bead(breakers,new(x-.41f,.013f,z+.19f),new(.65f,.029f,.38f),foam);
            crest.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }
}
