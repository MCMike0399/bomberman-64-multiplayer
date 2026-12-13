using Godot;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private StandardMaterial3D? _greedyHouseWindows;
    private bool? _greedyWindowsAtNight;
    private readonly List<(Node3D Float,Vector3 Anchor,float Phase)> _greedyFloats=[];
    private ShaderMaterial? _greedySluicePaint;
    private MeshInstance3D? _greedyHoistLine;
    private Node3D? _greedyHoistLoad;
    private ShaderMaterial? _greedyRacePaint;
    private float _greedyReservoirClock;

    /// <summary>Original Blue Resort-informed scenery outside the authority's arena.
    /// The reservoir, quays and town are decorative, with no collision bodies.</summary>
    private void BuildGreedyExterior()
    {
        _greedyExterior=new Node3D{Name="GreedyExterior"};AddChild(_greedyExterior);
        var quay=_art.Masonry();
        quay.SetShaderParameter("base_color",new Color("b8ad92"));
        quay.SetShaderParameter("mortar_color",new Color("737768"));
        quay.SetShaderParameter("water_height",GreedyMoatHeight);
        var paving=_art.GardenSurface();paving.SetShaderParameter("stone_color",new Color("b6b8a2"));
        var bed=ArtMaterials.HiddenSeabed(new("424c65"),.94f);
        _greedyExteriorMaterials.AddRange([quay,paving]);
        var coping=_art.Color(new("e3d6b8"),.9f);
        var slate=_art.Color(new("435779"),.82f);
        _greedyHouseWindows=new StandardMaterial3D {AlbedoColor=new("354d4b"),Roughness=.64f,EmissionEnabled=true};
        var rail=_art.Color(new("587968"),.78f);
        float cx=Width*.5f,cz=Depth*.5f;

        // A complete broad foot meets the moat instead of leaving a floating arena.
        Box(_greedyExterior,new(cx,-1.5f,cz),new(Width+1.2f,1.8f,Depth+1.2f),_greedyMaterials[1]);
        Box(_greedyExterior,new(cx,-.59f,cz),new(Width+1.45f,.10f,Depth+1.45f),coping,.04f);
        Box(_greedyExterior,new(cx,-2.55f,cz),new(160,.3f,160),bed).Name="GreedyReservoirBed";
        _greedyMoat=new MeshInstance3D{Name="GreedyReservoirWater",
            Mesh=PrimitiveTemplates.Get("PlaneMesh",("size",new Vector2(160,160)),("subdivide_width",160),("subdivide_depth",160)),
            MaterialOverride=new ShaderMaterial{Shader=ArtMaterials.TreasuryWaterShaderFor(GraphicsQuality.Current),
                RenderPriority=-16},Position=new(cx,GreedyMoatHeight,cz),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        _greedyExterior.AddChild(_greedyMoat);

        // The existing water sheet now surrounds the whole fort. Short local
        // brick quays support the houses; no endless pale ground hides the lake.
        // Lower causeways belong to the waterside setting, behind the solid arena
        // wall and well below its court. They add no playable exits.
        foreach(int side in new[]{-1,1})
        {
            float x=side<0?-2.8f:Width+2.8f;
            float pathZ=side<0?Depth*.35f:Depth*.68f;
            Box(_greedyExterior,new(x,-.78f,pathZ),new(4.5f,.28f,1.35f),quay);
            Box(_greedyExterior,new(x,-.61f,pathZ),new(4.6f,.06f,1.40f),paving,.025f);
            foreach(float z in new[]{pathZ-.63f,pathZ+.63f})
            {
                Box(_greedyExterior,new(x,-.13f,z),new(4.5f,.07f,.07f),rail);
                for(int post=0;post<5;post++)
                    Box(_greedyExterior,new(x-2.05f+post*1.025f,-.35f,z),new(.09f,.57f,.09f),rail,.012f);
            }
        }

        var roof=PrimitiveTemplates.Get("CylinderMesh",("top_radius",0),("bottom_radius",1.85f),("height",1.35f),("radial_segments",4));
        foreach(var (x,z) in new[]{(-5.4f,Depth*.35f),(Width+4.5f,Depth*.68f)})
        {
            bool hero=x<0;
            Box(_greedyExterior,new(x,-1.08f,z),new(4.0f,.9f,4.2f),_greedyMaterials[1],.15f).Name="GreedyHouseBrickQuay";
            Box(_greedyExterior,new(x,-.59f,z),new(4.1f,.12f,4.3f),coping,.07f);
            var tower=new Node3D{Name=hero?"GreedyCountingHouse":"GreedyQuayHouseEast",Position=new(x,-.62f,z),Scale=Vector3.One*(hero?1.08f:.88f)};_greedyExterior.AddChild(tower);
            Box(tower,new(0,.12f,0),new(2.55f,.24f,2.55f),coping,.06f);
            Box(tower,new(0,1.1f,0),new(2.25f,1.72f,2.25f),quay,.05f);
            Box(tower,new(0,2.02f,0),new(2.6f,.16f,2.6f),coping,.04f);
            tower.AddChild(new MeshInstance3D{Mesh=roof,MaterialOverride=slate,
                Position=new(0,2.775f,0),Rotation=new(0,Mathf.Pi/4,0)});
            if(hero)
            {
                Sphere(tower,new(0,1.15f,1.16f),new(1.42f,1.42f,.12f),_greedyMaterials[5]);
                Sphere(tower,new(0,1.15f,1.225f),new(1.13f,1.13f,.10f),_greedyHouseWindows).Name="GreedyFloatGaugeWindow";
                Box(tower,new(-.16f,1.15f,1.29f),new(.08f,.74f,.035f),coping,.025f);
                var floatNeedle=Box(tower,new(.1f,1.02f,1.29f),new(.49f,.13f,.035f),coping,.035f);
                _greedyFloats.Add((floatNeedle,floatNeedle.Position,1.7f));
            }
            else foreach(float dx in new[]{-.53f,.53f})
            {
                Box(tower,new(dx,1.1f,1.135f),new(.36f,.59f,.025f),_greedyHouseWindows,.045f).Name="GreedyHouseWindow";
                Box(tower,new(dx,.78f,1.16f),new(.48f,.07f,.09f),coping,.018f);
            }
        }

        // Put the rotating wheel beside the quay, in the water. The fixed mount
        // keeps its XY wheel face toward the battle camera. Its short rear pier
        // and shaft connect back to the fort while paddles sweep only open water.
        var timber=_art.Color(new("786343"),.85f);var rim=_art.Color(new("aa8b54"),.7f);
        float wheelZ=Depth*.66f;
        var mount=new Node3D{Name="GreedyWaterwheelMount",Position=new(-3.9f,.05f,wheelZ)};
        _greedyExterior.AddChild(mount);
        _greedyWaterwheel=new Node3D{Name="GreedyWaterwheel",Scale=new(1.32f,1.32f,1)};mount.AddChild(_greedyWaterwheel);
        // The pedestal sits on the quay; only the stationary shaft crosses its edge.
        Box(_greedyExterior,new(-2.25f,-1.3f,wheelZ-.9f),new(4.3f,1.1f,1.0f),_greedyMaterials[1],.10f).Name="GreedyMachineQuay";
        Box(_greedyExterior,new(-3.9f,-.4f,wheelZ-.9f),new(.5f,1.5f,.7f),quay,.035f).Name="GreedyWheelPedestal";
        var shaft=Cylinder(_greedyExterior,new(-3.9f,.05f,wheelZ-.45f),.12f,1.25f,rim);
        shaft.Name="GreedyWheelShaft";shaft.RotationDegrees=new(90,0,0);
        var wheelRim=PrimitiveTemplates.Get("TorusMesh",("inner_radius",.91f),("outer_radius",1.06f),("rings",32),("ring_segments",8));
        foreach(float zz in new[]{-.22f,.22f})
            _greedyWaterwheel.AddChild(new MeshInstance3D{Mesh=wheelRim,MaterialOverride=rim,Position=new(0,0,zz),RotationDegrees=new(90,0,0)});
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.Tau/8;
            var paddle=Box(_greedyWaterwheel,new(Mathf.Cos(angle)*.95f,Mathf.Sin(angle)*.95f,0),new(.42f,.16f,.55f),timber,.02f);
            paddle.Rotation=new(0,0,angle+Mathf.Pi/2);
            if(i<4)Box(_greedyWaterwheel,Vector3.Zero,new(1.9f,.1f,.12f),timber).Rotation=new(0,0,angle);
        }
        var axle=Cylinder(_greedyWaterwheel,Vector3.Zero,.17f,.7f,rim);axle.RotationDegrees=new(90,0,0);
        BuildGreedySluice(wheelZ,quay,coping);
        if(IncludeScenery)
        {
            BuildTreasuryQuay(coping,timber,rim);
            BuildTreasuryWheelRace(wheelZ);
            BuildTreasuryWatergate(quay,coping,timber,rim);
            BuildTreasuryGarden(coping,paving,timber);
        }
        int floatOrdinal=0;
        foreach(var (x,z,phase) in new[]{(-3.0f,Depth*.51f,.2f),(-3.4f,Depth*.57f,2.0f),(Width+3.2f,Depth*.43f,4.1f)})
        {
            var node=Prop(_greedyExterior,"GreedyReservoirFloat"+floatOrdinal++,new(x,GreedyMoatHeight+.1f,z));
            Sphere(node,Vector3.Zero,new(.36f,.28f,.36f),coping);
            Sphere(node,new(0,.15f,0),new(.19f,.18f,.19f),rim);
            _greedyFloats.Add((node,node.Position,phase));
        }
        foreach(var material in _greedyExteriorMaterials)GraphicsQuality.ApplyShaderDetail(material);
        UpdateGreedyWindowLighting();
    }

    private void BuildGreedySluice(float wheelZ,Material quay,Material coping)
    {
        var root=Prop(_greedyExterior!,"GreedyWheelSluice",new(-3.9f,0,wheelZ-.15f));
        RoundedBox(root,new(3.12f,.83f,-.9f),new(.5f,.85f,1.0f),quay,.18f);
        RoundedBox(root,new(1.5f,1.25f,-.9f),new(3.8f,.22f,.86f),coping,.17f);
        RoundedBox(root,new(0,1.25f,-.65f),new(.64f,.22f,.4f),coping,.10f);
        _greedySluicePaint=new ShaderMaterial{Shader=StageShader(GreedySluiceShader)};
        _greedyExteriorMaterials.Add(_greedySluicePaint);
        Box(root,new(0,0,.02f),new(.32f,2.5f,.64f),_greedySluicePaint,.07f).Name="GreedySluiceWater";
    }

    private void ProcessGreedyReservoir(float delta)
    {
        if(!WeatherActive)return;
        _greedyReservoirClock+=delta;
        foreach(var(node,rest,phase) in _greedyFloats)
            node.Position=rest+Vector3.Up*(PresentationMath.Sin(_greedyReservoirClock*.65f+phase)*.045f);
        _greedySluicePaint?.SetShaderParameter(Uniform.WaterClock,_greedyReservoirClock);
        if(_greedyMoat?.MaterialOverride is ShaderMaterial water)
            water.SetShaderParameter(Uniform.ReservoirClock,_greedyReservoirClock);
        if(GraphicsQuality.Current!=GraphicsPreset.Low)
            _greedyRacePaint?.SetShaderParameter(Uniform.RaceClock,_greedyReservoirClock);
        if(_greedyHoistLine is null||_greedyHoistLoad is null)return;
        float lift=GraphicsQuality.Current==GraphicsPreset.Low?0:.46f*(1-PresentationMath.Sin(_greedyReservoirClock*.67f));
        _greedyHoistLine.Position=new(-2.04f,1.87f-lift*.5f,0);
        _greedyHoistLine.Scale=new(1,1+lift/1.48f,1);
        _greedyHoistLoad.Position=new(-2.04f,.96f-lift,0);
    }

    private const string GreedySluiceShader="""
shader_type spatial;
render_mode diffuse_burley, blend_mix;
uniform float water_clock=0.0;
uniform float quality_detail=1.0;
uniform float quality_premium=0.0;
void fragment(){
    float ribbon=.5+.5*sin(UV.y*11.0+water_clock*2.1);
    ALBEDO=mix(vec3(.12,.25,.53),vec3(.64,.76,.89),smoothstep(.65,.95,ribbon)*.45);
    ROUGHNESS=.32;SPECULAR=.45;ALPHA=.74;
}
""";

    private void BuildTreasuryWheelRace(float wheelZ)
    {
        _greedyRacePaint=new ShaderMaterial{Shader=StageShader(TreasuryRaceShader),RenderPriority=-12};
        _greedyExteriorMaterials.Add(_greedyRacePaint);
        GutterWaterPlane(_greedyExterior!,"TreasuryWheelRace",-5.5f,-2.8f,wheelZ-.3f,wheelZ+4.2f,
            GreedyMoatHeight+.028f,_greedyRacePaint,8);
    }

    private const string TreasuryRaceShader="""
shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;
uniform float race_clock=0.0;
uniform float quality_detail=1.0;
uniform float quality_premium=0.0;
void fragment(){
    float travel=UV.y;
    float center=.60-.25*travel+.07*sin(travel*5.0);
    float crosswind=abs(UV.x-center);
    float width=mix(.12,.30,travel);
    float plume=(1.0-smoothstep(.24,1.0,crosswind/width))*(1.0-smoothstep(.53,1.0,travel));
    float run=0.0;
    if(quality_detail>.5){
        float ridge=fract(travel*3.1-race_clock*.43+crosswind*1.1);
        run=smoothstep(.60,.82,ridge)*(1.0-smoothstep(.88,1.0,ridge));
    }
    float strand=quality_premium>.5?.67+.33*sin(UV.x*39.0-travel*13.0):.67;
    ALBEDO=mix(vec3(.34,.47,.68),vec3(.64,.77,.91),run);
    ALPHA=plume*(.18+.39*run*strand);
}
""";

    private void UpdateGreedyWindowLighting()
    {
        bool night=_lighting?.Label=="Night";
        if(_greedyHouseWindows is null||_greedyWindowsAtNight==night)return;
        _greedyWindowsAtNight=night;
        _greedyHouseWindows.AlbedoColor=new(night?"e8b975":"354d4b");
        _greedyHouseWindows.Emission=new("efb263");
        _greedyHouseWindows.EmissionEnergyMultiplier=night?1.2f:0;
    }

    private void UpdateGreedyExteriorQuality()
    {
        foreach(var material in _greedyExteriorMaterials)GraphicsQuality.ApplyShaderDetail(material);
        if(_greedyMoat?.MaterialOverride is ShaderMaterial water)
        {
            water.Shader=ArtMaterials.TreasuryWaterShaderFor(GraphicsQuality.Current);
            GraphicsQuality.ApplyShaderDetail(water);
            ApplyGreedyWaterLighting();
        }
    }

    private void ApplyGreedyWaterLighting()
    {
        if(_lighting is null||_greedyMoat?.MaterialOverride is not ShaderMaterial water)return;
        _lighting.ApplyWater(water);
        bool night=_lighting.Label=="Night";
        water.SetShaderParameter("surface_color",new Color(night?"536da6":"648bc2").Lerp(_lighting.ShallowWater,.12f));
        water.SetShaderParameter("deep_color",new Color(night?"242c59":"293f7c").Lerp(_lighting.DeepWater,.12f));
        water.SetShaderParameter("foam_color",new Color(night?"a5bee5":"cfdef2"));
        water.SetShaderParameter("wind_strength",.23f);
        water.SetShaderParameter("surface_roughness",.36f);
        water.SetShaderParameter("seabed_height",-2.4f);
    }

    private void BuildTreasuryWatergate(Material stone,Material coping,Material timber,Material brass)
    {
        var gate=Prop(_greedyExterior!,"TreasuryWatergate",new(Width+5.7f,GreedyMoatHeight,Depth*.15f),-.23f);
        var brick=_greedyMaterials[1];
        var roof=_art.Color(new("3b537c"),.84f);
        var iron=_art.Color(new("485361"),.82f);
        foreach(int side in new[]{-1,1})
        {
            float x=side*2.10f;
            RoundedBox(gate,new(x,-.24f,0),new(1.55f,.64f,2.85f),brick,.14f);
            Box(gate,new(x,.5f,0),new(1.28f,1.08f,2.49f),stone,.08f);
            Box(gate,new(x,1.06f,0),new(1.39f,.17f,2.59f),coping,.04f);
            Box(gate,new(x,1.65f,0),new(1.24f,1.16f,1.53f),brick,.06f);
        }
        const int stones=11;
        const float spring=.54f,inner=1.47f,outer=1.79f;
        for(int i=0;i<stones;i++)
        {
            float a=i*Mathf.Pi/stones+.009f,b=(i+1)*Mathf.Pi/stones-.009f;
            Vector2 At(float radius,float angle)
            {
                var (sin, cos) = PresentationMath.SinCos(angle);
                return new(radius * cos, spring + radius * sin);
            }
            var left=At(outer,a);var right=At(outer,b);
            Plate(gate,Vector3.Zero,[At(inner,a),left,right,At(inner,b)],1.58f,i==stones/2?brass:stone);
            left=At(outer-.025f,a-.01f);right=At(outer-.025f,b+.01f);
            Plate(gate,Vector3.Zero,[left,new(left.X,2.39f),new(right.X,2.39f),right],1.50f,brick);
        }
        Box(gate,new(0,2.32f,0),new(5.38f,.18f,1.73f),coping,.042f);
        foreach(float z in new[]{-.74f,.74f})
        {
            Box(gate,new(0,2.68f,z),new(5.25f,.08f,.10f),iron,.025f);
            for(int post=-4;post<=4;post++)Box(gate,new(post*.62f,2.52f,z),new(.075f,.34f,.09f),iron,.016f);
        }
        for(int bar=-4;bar<=4;bar++)
        {
            float x=bar*.30f,top=spring+Mathf.Sqrt(inner*inner-x*x);
            Box(gate,new(x,top*.60f,.30f),new(.065f,top*.80f,.075f),iron);
        }
        Box(gate,new(0,.91f,.31f),new(2.74f,.09f,.10f),iron);

        var landing=Prop(gate,"TreasuryLockkeepersLanding",new(3.7f,0,-.65f));
        RoundedBox(landing,new(.68f,-.22f,-.5f),new(3.41f,.68f,3.23f),brick,.14f);
        Box(landing,new(.68f,.17f,-.5f),new(3.48f,.16f,3.29f),coping,.045f);
        Box(landing,new(.70f,.98f,-.56f),new(1.91f,1.51f,1.69f),stone,.063f);
        Plate(landing,new(.70f,1.72f,-.56f),[new(-1.06f,0),new(1.06f,0),new(.05f,.76f)],1.92f,roof);
        Box(landing,new(.70f,.64f,.30f),new(.43f,.87f,.10f),timber,.025f);
        foreach(float x in new[]{.22f,1.18f})
            Box(landing,new(x,1.25f,.31f),new(.27f,.47f,.087f),_greedyHouseWindows!,.043f);
        foreach(float x in new[]{-.68f,2.02f})
        {
            Box(landing,new(x,.52f,.91f),new(.14f,.69f,.14f),timber,.02f);
            Box(landing,new(x,.90f,.91f),new(.25f,.23f,.25f),_greedyHouseWindows!,.045f);
            Box(landing,new(x,1.04f,.91f),new(.31f,.09f,.31f),brass,.035f);
            NightPool(landing,"LandingLanternLight",new(x,.95f,1.05f),.8f,2.8f);
        }
    }

    private void BuildTreasuryGarden(Material coping,Material paving,Material timber)
    {
        var garden=Prop(_greedyExterior!,"TreasuryGardenQuay",new(-5.8f,GreedyMoatHeight,Depth*.10f));
        var leaves=_art.Color(new("718757"),.88f);
        var tips=_art.Color(new("9baa65"),.87f);
        var soil=_art.Color(new("595149"),.98f);
        Box(garden,new(0,-.20f,0),new(3.5f,.92f,2.78f),_greedyMaterials[1],.12f);
        Box(garden,new(0,.26f,0),new(3.55f,.15f,2.83f),coping,.05f);
        Box(garden,new(0,.34f,0),new(3.28f,.07f,2.55f),paving,.024f);
        Box(garden,new(0,.05f,2.08f),new(1.62f,.42f,1.80f),_greedyMaterials[1],.045f);
        Box(garden,new(0,.28f,2.08f),new(1.68f,.10f,1.80f),coping,.025f);
        foreach(int side in new[]{-1,1})
        {
            float x=side*.88f,z=side*.28f;
            RoundedBox(garden,new(x,.49f,z),new(1.14f,.30f,1.08f),coping,.22f);
            Box(garden,new(x,.65f,z),new(.86f,.05f,.80f),soil,.04f);
            Box(garden,new(x,.84f,z),new(.16f,.43f,.17f),timber,.035f);
            Bead(garden,new(x,1.36f,z),new(1.0f,1.01f,.94f),leaves);
            Bead(garden,new(x-.19f,1.60f,z+.13f),new(.69f,.64f,.69f),tips);
        }
    }

    private void BuildTreasuryQuay(Material coping,Material timber,Material brass)
    {
        var quay=Prop(_greedyExterior!,"TreasuryLoadingQuay",new(-3.0f,-.64f,Depth*.77f));
        Box(quay,new(0,-.44f,0),new(2.5f,.90f,2.1f),_greedyMaterials[1],.13f);
        Box(quay,new(0,.01f,0),new(2.57f,.14f,2.17f),coping,.04f);
        Box(quay,new(-.62f,.19f,0),new(.63f,.32f,.71f),brass,.052f);
        Box(quay,new(-.62f,1.62f,0),new(.23f,2.88f,.28f),timber,.04f);
        var boom=Box(quay,new(-1.26f,2.88f,0),new(1.88f,.22f,.27f),timber,.04f);
        PresentationMath.Orient(boom,new(0,0,-.37f));
        PresentationMath.Orient(Box(quay,new(-.97f,2.19f,0),new(.14f,1.53f,.17f),timber,.018f),new(0,0,-.55f));
        Box(quay,new(-2.04f,2.68f,0),new(.19f,.35f,.32f),brass,.04f);
        Box(quay,new(-.61f,1.52f,-.22f),new(.30f,.46f,.23f),_greedyHouseWindows!,.044f);
        Box(quay,new(-.61f,1.78f,-.22f),new(.40f,.08f,.33f),brass,.025f);
        NightPool(quay,"HoistWorkLight",new(-.61f,1.53f,-.55f),1.02f,3.6f);
        _greedyHoistLine=Box(quay,new(-2.04f,1.87f,0),new(.035f,1.48f,.035f),timber);
        _greedyHoistLoad=Prop(quay,"TreasuryCraneCargo",new(-2.04f,.96f,0));
        Box(_greedyHoistLoad,new(0,.16f,0),new(.15f,.24f,.14f),brass,.026f);
        Box(_greedyHoistLoad,new(0,-.07f,0),new(.55f,.22f,.52f),_greedyMaterials[1],.035f);
        Box(_greedyHoistLoad,new(0,-.01f,0),new(.58f,.08f,.55f),brass,.024f);

        var barge=Prop(_greedyExterior!,"TreasuryCargoBarge",new(Width+4.0f,GreedyMoatHeight,Depth*.49f),.14f);
        Box(barge,new(0,-.10f,0),new(1.3f,.37f,2.8f),timber,.17f);
        Box(barge,new(0,.10f,0),new(1.27f,.07f,2.52f),brass,.045f);
        _greedyFloats.Add((barge,barge.Position,1.4f));
        var canvas=_art.Color(new("edcc91"),.87f);
        var madder=_art.Color(new("9b4346"),.83f);
        var lamp=Prop(barge,"CanopyLamp",new(0,1.04f,.07f));
        Box(lamp,new(0,.24f,0),new(.055f,.39f,.055f),brass);
        Bead(lamp,Vector3.Zero,new(.32f,.43f,.32f),_greedyHouseWindows!);
        Box(lamp,new(0,.19f,0),new(.32f,.07f,.32f),brass,.028f);
        NightPool(lamp,"BargeCargoLight",new(0,.02f,.22f),.78f,2.24f);
        foreach(int side in new[]{-1,1})
        {
            foreach(float z in new[]{-1.03f,-.02f})
                Box(barge,new(side*.54f,.65f,z),new(.055f,1.13f,.055f),timber);
            for(int i=0;i<5;i++)
            {
                var stripe=Box(barge,new(side*.34f,1.24f,-1.10f+i*.282f),new(.75f,.082f,.28f),i%2==0?madder:canvas,.018f);
                PresentationMath.Orient(stripe,new(0,0,-side*.34f));
            }
        }
        foreach(float z in new[]{-.56f,.43f})
        {
            Box(barge,new(0,.38f,z),new(.81f,.47f,.63f),_greedyMaterials[1],.06f);
            Box(barge,new(0,.44f,z),new(.85f,.13f,.67f),brass,.028f);
        }
    }
}
