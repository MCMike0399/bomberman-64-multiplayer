using Godot;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private Node3D? _observationBuoy;
    private void BuildLostAtSeaExterior()
    {
        var wreck=new Node3D{Name="SunkenWreck",Position=new(5.2f,-1.25f,7.9f),Basis=PresentationMath.Rotation(new(0,Mathf.Pi/2,0))};_scenery!.AddChild(wreck);
        var timber=new StandardMaterial3D{AlbedoColor=new("708b98"),Roughness=.87f,
            EmissionEnabled=true,Emission=new("526b82"),EmissionEnergyMultiplier=.12f};
        var ribs=new StandardMaterial3D{AlbedoColor=new("91a8af"),Roughness=.9f,
            EmissionEnabled=true,Emission=new("526e83"),EmissionEnergyMultiplier=.10f};
        BuildObservatoryWreckRibs(wreck,ribs);
        RoundedBox(wreck,new(0,-.14f,0),new(4.9f,.15f,.20f),timber,.35f);
        var plank=RoundedBox(wreck,new(-.8f,-.05f,.55f),new(1.4f,.10f,.25f),timber,.4f);
        plank.Basis=PresentationMath.Rotation(new(0,.3f,0));

        BuildObservatoryStingray();

        var buoy=new Node3D{Name="BellBuoy",Position=new(-3.5f,-.45f,12.2f)};AddChild(buoy);_observationBuoy=buoy;
        var white=_art.Toy(new("dde7df"),.64f);var orange=_art.Toy(new("d8743e"),.65f);var rubber=_art.Toy(new("25354b"),.9f);var brass=_art.Toy(new("d2b36c"),.55f);
        Bead(buoy,Vector3.Zero,new(1.45f,.55f,1.45f),white);
        Bead(buoy,new(0,.08f,0),new(1.48f,.22f,1.48f),rubber);
        RoundedBox(buoy,new(0,.34f,0),new(.72f,.45f,.72f),orange,.75f);
        foreach(float x in new[]{-.24f,.24f})RoundedBox(buoy,new(x,.93f,0),new(.14f,1,.14f),white,.7f);
        RoundedBox(buoy,new(0,1.42f,0),new(.65f,.18f,.35f),white,.7f);
        Bead(buoy,new(0,1.02f,0),new(.42f,.5f,.42f),brass);
        var signal=new StandardMaterial3D{AlbedoColor=new("edba66"),EmissionEnabled=true,Emission=new("ffb959"),
            EmissionEnergyMultiplier=.08f,ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,DisableFog=true};
        _buoyBeaconPaint.Add(signal);
        Bead(buoy,new(0,1.57f,0),new(.24f,.18f,.24f),signal).Name="BellBuoyBeaconLens";
        var buoyLight=new OmniLight3D{Name="BellBuoyWarmLight",Position=new(0,1.6f,0),LightColor=new("ffb45d"),
            LightEnergy=.05f,OmniRange=2.8f,OmniAttenuation=2.0f,ShadowEnabled=false};
        buoy.AddChild(buoyLight);_buoyLights.Add(buoyLight);
        BuildSalvageStation(white,orange,rubber,brass);
        BuildCastawayCove(white,orange,rubber,brass);
    }

    private Node3D? _salvageBell;
    private Node3D? _salvageBoat;

    private void BuildSalvageStation(Material enamel,Material orange,Material rubber,Material brass)
    {
        var bell=Prop(this,"SalvageDivingBell",new(Width+3.0f,-.42f,Depth*.62f),-.30f);
        _salvageBell=bell;
        var cobalt=_art.Toy(new("3f778b"),.68f);
        var port=NightGlass(new("182e4e"),new("78d7cb"),.85f);
        var cabin=NightGlass(new("182e4e"),new("ffda99"),1.12f);
        ShipLathe(bell,Vector3.Zero,[(-.79f,.62f),(-.50f,.80f),(.52f,.80f),(.94f,.55f),(1.20f,.22f)],orange,"salvage-bell");
        ShipLathe(bell,Vector3.Zero,[(-.42f,.83f),(-.18f,.83f)],enamel,"salvage-bell-waterline");
        ShipLathe(bell,Vector3.Zero,[(.24f,.83f),(.36f,.83f)],rubber,"salvage-bell-bumper");
        Bead(bell,new(0,.66f,.61f),new(.67f,.56f,.19f),brass);
        Bead(bell,new(0,.67f,.69f),new(.46f,.36f,.12f),port);
        NightPool(bell,"DivingBellLight",new(0,.62f,1.04f),.52f,2.6f,new Color("76dfdf"));
        Box(bell,new(0,1.27f,0),new(.28f,.25f,.28f),brass,.05f);
        var floatBody=Prop(this,"SalvageTender",new(Width+3.5f,-.54f,Depth*.34f),.18f);
        _salvageBoat=floatBody;
        Bead(floatBody,new(0,-.22f,0),new(2.3f,.97f,3.60f),rubber);
        Bead(floatBody,new(0,.05f,0),new(2.25f,.55f,3.45f),cobalt);
        Box(floatBody,new(0,.23f,-.16f),new(1.53f,.17f,2.20f),enamel,.08f);
        Box(floatBody,new(0,.68f,-.59f),new(1.1f,.75f,1.06f),enamel,.12f);
        Box(floatBody,new(0,.76f,-.052f),new(.88f,.24f,.055f),cabin,.023f);
        Box(floatBody,new(0,.76f,-.017f),new(.055f,.27f,.03f),rubber);
        NightPool(floatBody,"TenderDeckLight",new(0,.76f,.30f),.31f,1.88f);
        Box(floatBody,new(0,1.10f,-.63f),new(1.23f,.16f,1.19f),orange,.08f);
        Box(floatBody,new(.41f,1.40f,-.52f),new(.055f,.57f,.055f),rubber,.009f);
        Bead(floatBody,new(.41f,1.71f,-.52f),Vector3.One*.16f,enamel);
        var diverFlag=Prop(floatBody,"DivingFlag",new(.41f,1.67f,-.52f));
        var red=Cloth(new("c95140"));
        Plate(diverFlag,Vector3.Zero,[new(0,0),new(1.06f,-.04f),new(1.06f,-.64f),new(0,-.60f)],.024f,red);
        Plate(diverFlag,Vector3.Zero,[new(0,0),new(.26f,-.01f),new(1.06f,-.49f),new(1.06f,-.64f),new(.80f,-.63f),new(0,-.15f)],.033f,enamel);
        _sceneryMotion.Add(t=>diverFlag.Basis=PresentationMath.Rotation(new(-.33f,.25f*PresentationMath.Sin(t*1.9f),.07f)));
        Box(floatBody,new(0,.57f,.92f),new(.86f,.52f,.74f),rubber,.09f);
        Box(floatBody,new(0,.65f,1.32f),new(.30f,.26f,.065f),brass,.032f);
        var tether=Prop(this,"SalvageTenderTether",new(Width+3.2f,SceneryWaterHeight+.035f,Depth*.51f));
        for(int segment=0;segment<6;segment++)
        {
            float distance=(segment-2.5f)*.58f;
            Bead(tether,new(-.21f+distance*.096f,.018f+distance*distance*.027f,distance),
                new(.06f,.075f,.66f),rubber).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }

        var reef=Prop(_scenery!,"SalvageReef",new(Width+3.1f,-2.35f,Depth*.78f),-.31f);
        var pale=_art.Color(new("698a92"),.89f);
        var shale=_art.Color(new("415f68"),.93f);
        var kelp=_art.Color(new("4c7c68"),.92f);
        for(int i=0;i<6;i++)
        {
            float x=(i%3-1)*1.02f,z=(i/3-.5f)*2.12f;
            Bead(reef,new(x,-.28f,z),new(1.47f,.64f,2.4f),i%2==0?shale:pale);
        }
        var ribs=Prop(reef,"OuterSalvageWreck",new(.17f,.19f,.31f),.82f,1.14f);
        BuildObservatoryWreckRibs(ribs,pale);
        Box(ribs,new(0,-.18f,0),new(4.8f,.16f,.32f),shale,.038f);
        for(int plant=0;plant<9;plant++)
        {
            float spread=(plant%3-1)*.67f;
            var frond=Bead(reef,new(spread+.60f,.15f+(plant%3)*.12f,(plant/3-1)*1.46f+spread*.4f),
                new(.18f,1.07f+(plant%3)*.19f,.47f),kelp);
            PresentationMath.Orient(frond,new(spread*.55f,plant*.8f,spread*.62f));
        }
        BuildSalvageMarineLife();
    }

    private void BuildSalvageMarineLife()
    {
        var at=new Vector3(Width+3.37f,-1.92f,Depth*.78f);
        var school=Prop(_scenery!,"SalvageReefMinnows",at,.15f);
        var blue=_art.Color(new("628b8a"),.86f);
        var silver=_art.Color(new("9eaba0"),.83f);
        for(int i=0;i<6;i++)
        {
            float offset=i-2.5f;
            var fish=Prop(school,"ReefMinnow",new(offset*.28f,(i%2)*.07f,i%3*.29f),offset*.13f);
            Bead(fish,Vector3.Zero,new(.17f,.13f,.45f),i%2==0?silver:blue);
            Plate(fish,new(0,0,-.25f),[new(-.10f,-.09f),new(.10f,-.09f),new(0,.06f)],.037f,blue);
        }
        _sceneryMotion.Add(t=>
        {
            float phase=t*.52f;
            var (sin,cos)=PresentationMath.SinCos(phase);
            school.Position=at+new Vector3(.57f*sin,.64f+.20f*sin,1.26f*cos);
            school.Basis=PresentationMath.Rotation(new(.10f*sin,Mathf.Atan2(.57f*cos,-1.26f*sin),.10f*cos));
        });
        var bubbles=Prop(_scenery!,"SalvageReefAir",new(Width+3.98f,-1.72f,Depth*.85f));
        var pearl=Glow(new("8eb9bc"),.43f,.44f);
        for(int i=0;i<5;i++)
        {
            var bubble=Bead(bubbles,Vector3.Zero,Vector3.One,pearl);
            bubble.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            float lead=i*.11f;
            _sceneryMotion.Add(t=>
            {
                float age=(t+lead*.83f)%4.2f-lead;
                bubble.Visible=age is >=0 and <1.52f;
                if(!bubble.Visible)return;
                float rise=age/1.52f;
                float radius=(.092f+lead*.06f)*(1-Mathf.SmoothStep(.85f,1.0f,rise));
                bubble.Position=new(PresentationMath.Sin(age*3.1f+lead*7)*.10f+lead*.19f,1.22f*rise,lead*.41f);
                bubble.Scale=new(radius,radius*(1-Mathf.SmoothStep(.70f,1.0f,rise)*.82f),radius);
            });
        }
    }

    private void ProcessObservatoryBuoy()
    {
        if(_observationBuoy is null)return;
        _observationBuoy.Position=new(-3.5f,SceneryWaterHeight+.17f+PresentationMath.Sin(_seaClock*.8f)*.05f+SeaSwellLift(-3.5f,12.2f),12.2f);
        _observationBuoy.Basis=PresentationMath.Rotation(new(0,0,.10f+PresentationMath.Sin(_seaClock*.65f)*.045f));
        if(_salvageBell is not null)
        {
            var baseHeight=SceneryWaterHeight+.13f;
            float bob=GraphicsQuality.Current==GraphicsPreset.Low?0:PresentationMath.Sin(_seaClock*1.09f)*.075f;
            _salvageBell.Position=new(Width+3f,baseHeight+bob+SeaSwellLift(Width+3f,Depth*.62f),Depth*.62f);
            _salvageBell.Basis=PresentationMath.Rotation(new(0,-.30f,bob*.84f));
        }
        if(_salvageBoat is not null)
        {
            float bob=GraphicsQuality.Current==GraphicsPreset.Low?0:PresentationMath.Sin(_seaClock*.81f+1.8f)*.056f;
            _salvageBoat.Position=new(Width+3.5f,SceneryWaterHeight+bob+SeaSwellLift(Width+3.5f,Depth*.34f),Depth*.34f);
            _salvageBoat.Basis=PresentationMath.Rotation(new(bob*.95f,.18f,bob*-.6f));
        }
        ProcessCastawayCove();
    }

    private void BuildObservatoryWreckRibs(Node3D wreck,Material paint)
    {
        var mesh=new SurfaceTool();mesh.Begin(Mesh.PrimitiveType.Triangles);mesh.SetSmoothGroup(0);
        const int sections=16,sides=8;
        foreach(float x in new[]{-2f,-1f,0f,1f,2f})
        {
            Vector3 Center(int row){float t=row/(float)sections*2-1;return new(x,-.18f+.60f*t*t,t*.74f);}
            Vector3 Point(int row,int side)
            {
                float t=row/(float)sections*2-1;var tangent=new Vector3(0,2.4f*t,1.48f).Normalized();
                var up=tangent.Cross(Vector3.Right).Normalized();var(s,c)=PresentationMath.SinCos(side*Mathf.Tau/sides);
                return Center(row)+(Vector3.Right*c+up*s)*.085f;
            }
            for(int row=0;row<sections;row++)for(int side=0;side<sides;side++)
                BuoyQuad(mesh,Point(row,side),Point(row,side+1),Point(row+1,side+1),Point(row+1,side),Point(row,side)-Center(row));
            for(int side=0;side<sides;side++)
            {
                BuoyTriangle(mesh,Center(0),Point(0,side+1),Point(0,side),new(0,1,-1));
                BuoyTriangle(mesh,Center(sections),Point(sections,side),Point(sections,side+1),new(0,1,1));
            }
        }
        mesh.GenerateNormals();mesh.Index();wreck.AddChild(new MeshInstance3D{Name="GlassBuoyWreckRibs",Mesh=mesh.Commit(),MaterialOverride=paint});
    }
}
