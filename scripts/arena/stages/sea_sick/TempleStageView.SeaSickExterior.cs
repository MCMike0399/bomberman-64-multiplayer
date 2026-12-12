using BlastCircuit.Rendering;
using Godot;
using static BlastCircuit.Rendering.ArtGeometry;
namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private const float SceneryPassSeconds=48f;
    private const float ShoalStart=-7f,ShoalLane=-8f;
    private Node3D? _shipTraffic;

    private void BuildSeaSickExterior()
    {
        var scenery=_scenery!;scenery.TopLevel=true;
        Gull(scenery,new(-6.25f,1.10f,-.6f),1.8f,.14f,0);
        Gull(scenery,new(Width+6,2.8f,Depth-1),2.0f,-.12f,2);
        var surf=new ShaderMaterial{Shader=StageShader(CutterSurfShader),RenderPriority=-12};
        var breakers=GutterWaterPlane(scenery,"SignalShoalSurf",ShoalStart-4.1f,ShoalStart+1.3f,
            ShoalLane-3.3f,ShoalLane+4.3f,ShipWaterline+.045f,surf,10);
        var surfRest=breakers.Position;
        _shipLife.Add(t=>
        {
            breakers.Position=surfRest+ShoalTravel(t);
            if(scenery.Visible)surf.SetShaderParameter(Uniform.SwellClock,t);
        });
    }

    private void BuildShipTraffic()
    {
        var lanes=new Node3D{Name="CutterShippingLanes",TopLevel=true,Visible=GraphicsQuality.Current!=GraphicsPreset.Low};
        AddChild(lanes);_shipTraffic=lanes;
        var wake=new ShaderMaterial{Shader=StageShader(TrafficWakeShader),RenderPriority=-11};

        // Offset the passes so the vessels and coast take turns crossing the frame.
        var steamer=BuildPassingVessel(lanes,wake,"CutterMailSteamer",lane:Depth+1.25f,start:12f,fore:46f,aft:-34f,phase:1.1f,steam:true);
        var sloop=BuildPassingVessel(lanes,wake,"CutterDispatchSloop",lane:-2.9f,start:34f,fore:50f,aft:-40f,phase:3.2f,steam:false);
        _shipLife.Add(t=>
        {
            if(!lanes.Visible)return;
            wake.SetShaderParameter(Uniform.WakeClock,t);
            steamer(t);sloop(t);
        });
    }

    private Action<float> BuildPassingVessel(Node3D lanes,Material wake,string name,float lane,float start,float fore,float aft,float phase,bool steam)
    {
        var route=Prop(lanes,name,new(start,ShipWaterline,lane),Mathf.Pi);
        var boat=Prop(route,"FloatingHull",Vector3.Zero);
        var paint=_art.Color(new(steam?"973f36":"3e635f"),.70f);
        var trim=_art.Color(new("dfc99f"),.78f);
        var wood=_art.Color(new("735741"),.84f);
        var iron=_art.Color(new("384652"),.85f);
        var sail=Cloth(new("d9ddd4"));
        var flag=Cloth(new(steam?"c5864f":"a65544"));

        var hull=Bead(boat,new(0,.02f,0),new(steam?4.25f:3.55f,.68f,steam?1.46f:1.20f),paint);
        var gunwale=Bead(boat,new(0,.24f,0),new(steam?4.18f:3.51f,.21f,steam?1.45f:1.19f),trim);
        hull.Name="PaintedHull";gunwale.Name="CreamGunwale";
        if(steam)
        {
            var glass=NightGlass(new("405569"),new("ffc67b"),.93f);
            Box(boat,new(.33f,.48f,0),new(1.49f,.47f,1.03f),trim,.07f);
            Box(boat,new(.33f,.74f,0),new(1.58f,.14f,1.12f),paint,.055f);
            for(int i=-1;i<=1;i++)foreach(int side in new[]{-1,1})
                Box(boat,new(.33f+i*.37f,.55f,side*.516f),new(.24f,.22f,.03f),glass,.035f);
            ShipLathe(boat,new(-.47f,.32f,0),[(0,.18f),(1.15f,.18f)],iron,"steamer-stack");
            ShipLathe(boat,new(-.47f,1.39f,0),[(0,.22f),(.12f,.22f)],trim,"steamer-stack-rim");
            Box(boat,new(-1.22f,.40f,0),new(.56f,.21f,.78f),wood,.055f);
        }
        else
        {
            ShipLathe(boat,new(.12f,.23f,0),[(0,.062f),(2.64f,.051f)],wood,"sloop-mast");
            Plate(boat,new(.12f,.48f,0),[new(0,0),new(0,2.18f),new(-1.42f,.16f)],.06f,sail);
            Plate(boat,new(.17f,.42f,0),[new(.18f,1.46f),new(.18f,.10f),new(1.41f,.10f)],.04f,sail);
            Box(boat,new(-.59f,.45f,0),new(.86f,.09f,.10f),wood,.018f);
        }
        var pennant=Plate(boat,new(steam?1.27f:.12f,steam?1.17f:2.80f,0),
            [Vector2.Zero,new(-.47f,-.11f),new(0,-.22f)],.024f,flag);
        if(steam)ShipLathe(boat,new(1.27f,.29f,0),[(0,.04f),(.94f,.035f)],wood,"steamer-flagstaff");
        GutterWaterPlane(route,"PassingVesselWash",-8.2f,-1.05f,-1.8f,1.8f,.11f,wake,1);

        return t=>
        {
            route.Position=new(PassingSceneryX(t,start,fore,aft),ShipWaterline,lane);
            boat.Position=new(0,PresentationMath.Sin(t*1.32f+phase)*.075f,0);
            PresentationMath.Orient(boat,new(PresentationMath.Sin(t*1.15f+phase)*.08f,0,PresentationMath.Sin(t*1.65f+phase)*.06f));
            PresentationMath.Orient(pennant,new(0,PresentationMath.Sin(t*3.7f+phase)*.29f,0));
        };
    }

    private const string TrafficWakeShader="""
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform float wake_clock=0.0;
void fragment(){
    float trail=1.0-UV.x;
    float width=mix(.08,.43,trail);
    float edge=abs(abs(UV.y-.5)-width);
    float spread=1.0-smoothstep(.007,.065,edge);
    float run=sin(trail*38.0-wake_clock*2.5)*.5+.5;
    ALBEDO=vec3(.51,.68,.76);
    ALPHA=spread*mix(.34,1.0,run)*smoothstep(0.0,.13,trail)*(1.0-smoothstep(.33,1.0,trail))*.58;
}
""";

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
        var shoal=Prop(this,"CutterSignalShoal",new(ShoalStart,ShipWaterline+.03f,ShoalLane));
        shoal.TopLevel=true;
        var shoalRest=shoal.Position;
        _shipLife.Add(t=>shoal.Position=shoalRest+ShoalTravel(t));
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
    }

    private static Vector3 ShoalTravel(float seconds)=>new(PassingSceneryX(seconds,ShoalStart,56f,-43f)-ShoalStart,0,0);

    private static float PassingSceneryX(float seconds,float start,float fore,float aft)
    {
        // Each lane includes the extra distance its hull, wake or surf needs to clear the camera.
        float length=fore-aft;
        return fore-Mathf.PosMod(fore-start+seconds*(length/SceneryPassSeconds),length);
    }
}
