using Godot;
using BlastCircuit.Rendering;

namespace BlastCircuit.Arena.Stages;

/// <summary>Exterior lights and fireflies follow the stage lighting. On Low,
/// core windows still glow, while pools of light and insects stay off.</summary>
public partial class TempleStageView
{
    private sealed record NightLampGlass(StandardMaterial3D Material,Color Day,Color Night,float Energy);
    private readonly List<NightLampGlass> _nightGlass=[];
    private readonly List<(OmniLight3D Light,float Energy)> _nightPools=[];

    private MultiMeshInstance3D? _fireflies;

    // One draw per meadow. The most a fly can drift toward the court is .31 units.
    private void BuildFireflies(Vector3 west,Vector3 east)
    {
        const int perBank=9;
        var swarm=new MultiMesh
        {
            TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,
            Mesh=PrimitiveTemplates.Get("QuadMesh",("size",Vector2.One)),
            InstanceCount=2*perBank
        };
        var buffer=new float[swarm.InstanceCount*MultiMeshPacking.Stride];
        for(int i=0;i<swarm.InstanceCount;i++)
        {
            var (sin,cos)=PresentationMath.SinCos(i*2.4f);
            var center=i<perBank?west:east;
            var at=center+new Vector3(.61f*sin,.36f*cos,(i%perBank-(perBank-1)*.5f)*.68f+.31f*cos);
            MultiMeshPacking.Write(buffer,i,new Transform3D(Basis.Identity,at),new Color(.87f+.12f*cos,.96f,.28f,1));
        }
        swarm.Buffer=buffer;
        var paint=new ShaderMaterial{Shader=StageShader(FireflyShader)};
        _ambientMaterials.Add(paint);
        _fireflies=new MultiMeshInstance3D{Name="BankFireflies",Multimesh=swarm,MaterialOverride=paint,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=1,Visible=false};
        _scenery!.AddChild(_fireflies);
    }

    private const string FireflyShader="""
shader_type spatial;
render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled, fog_disabled;
uniform float ambient_clock=0.0;
varying float gleam;
void vertex(){
    float phase=float(INSTANCE_ID)*2.40;
    float t=ambient_clock*(.65+.12*cos(phase));
    vec3 drift=vec3(.31*sin(t+phase),.25*cos(t*1.7+phase),.49*sin(t*.83-phase));
    vec3 eye=(MODELVIEW_MATRIX*vec4(drift,1.0)).xyz;
    POSITION=PROJECTION_MATRIX*vec4(eye+VERTEX,1.0);
    gleam=.14+.86*smoothstep(-.43,.94,sin(t*2.0+phase));
}
void fragment(){
    float r=length(UV-.5);
    float core=1.0-smoothstep(.022,.083,r);
    float glow=1.0-smoothstep(0.0,.46,r);
    ALBEDO=COLOR.rgb;
    ALPHA=(core+.20*glow*glow)*gleam;
}
""";

    /// <summary>Glass for a night lamp. Share one material across panes of the same lamp style.</summary>
    private StandardMaterial3D NightGlass(Color day,Color night,float energy=1.2f)
    {
        var material=new StandardMaterial3D{AlbedoColor=day,Roughness=.6f,EmissionEnabled=true,Emission=night,EmissionEnergyMultiplier=0};
        _nightGlass.Add(new(material,day,night,energy));
        return material;
    }

    /// <summary>A small unshadowed light that only shines at Night on Medium/High.
    /// Omitted from scenery-free miniatures.</summary>
    private void NightPool(Node3D parent,string name,Vector3 position,float energy,float range,Color? color=null)
    {
        if(!IncludeScenery)return;
        var light=new OmniLight3D{Name=name,Position=position,LightColor=color??new Color("ffb860"),LightEnergy=0,
            OmniRange=range,OmniAttenuation=1.4f,ShadowEnabled=false};
        parent.AddChild(light);
        _nightPools.Add((light,energy));
    }

    private void ApplyNightLamps()
    {
        bool night=_lighting?.Label=="Night";
        if(_fireflies!=null)_fireflies.Visible=night;
        foreach(var glass in _nightGlass)
        {
            glass.Material.AlbedoColor=night?glass.Night:glass.Day;
            glass.Material.EmissionEnergyMultiplier=night?glass.Energy:0;
        }
        bool pools=night&&GraphicsQuality.Current!=GraphicsPreset.Low;
        foreach(var (light,energy) in _nightPools){light.LightEnergy=pools?energy:0;light.Visible=pools;}
    }
}
