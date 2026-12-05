using Godot;
using Bomber.Game.Simulation.Rules;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

/// <summary>Lost at Sea's west water: a castaway raft tied to the bell buoy by a
/// line of lantern floats, drifting bottles, a surfacing turtle and a seabed garden.
/// The stingray sweeps this side between y -1.1 and -2.0, so every prop either
/// floats at the surface or stays below y -2.2.</summary>
public partial class TempleStageView
{
    private const int CastawayFloatCount=6;
    private static readonly Vector3 CastawayRaftAt=new(-5.6f,0,5.0f);
    private Node3D? _castawayRaft,_castawayPennant;
    private StandardMaterial3D? _castawayLantern;
    private readonly Node3D?[] _castawayFloats=new Node3D?[CastawayFloatCount];
    private readonly StandardMaterial3D?[] _castawayFloatLamps=new StandardMaterial3D?[CastawayFloatCount];

    private void BuildCastawayCove(Material enamel,Material orange,Material rubber,Material brass)
    {
        BuildCastawayRaft(orange,rubber,brass);
        BuildCastawayLanternLine(enamel,orange,rubber);
        BuildCastawayBottles();
        BuildCastawayTurtle();
        BuildCastawayGarden();
    }

    private void BuildCastawayRaft(Material orange,Material rubber,Material brass)
    {
        var raft=Prop(this,"CastawayRaft",CastawayRaftAt,.35f);
        _castawayRaft=raft;
        var timber=_art.Toy(new("b07f4f"),.86f);
        var endGrain=_art.Toy(new("d9b27a"),.84f);
        var lashing=_art.Toy(new("e2cf98"),.9f);
        var canvas=_art.Toy(new("f0e4c6"),.82f);
        for(int log=0;log<5;log++)
        {
            var roll=Prop(raft,"CastawayLog",new(0,-.04f+(log%2)*.025f,(log-2)*.41f));
            roll.Rotation=new(0,0,Mathf.Pi/2);
            ShipLathe(roll,Vector3.Zero,[(-1.12f,.15f),(-1.08f,.2f),(1.08f,.2f),(1.12f,.15f)],timber,"castaway-log");
            foreach(float end in new[]{-1.13f,1.13f})
                Bead(roll,new(0,end,0),new(.3f,.03f,.3f),endGrain);
        }
        foreach(float x in new[]{-.72f,.72f})
        {
            Box(raft,new(x,.19f,0),new(.24f,.07f,2.2f),timber,.02f);
            foreach(float z in new[]{-.62f,0f,.62f})Box(raft,new(x,.2f,z),new(.3f,.09f,.07f),lashing,.015f);
        }

        // Mast, yard, patched sail and pennant.
        ShipLathe(raft,new(-.25f,.18f,-.1f),[(0,.075f),(2.55f,.05f)],timber,"castaway-mast");
        var yard=Prop(raft,"CastawayYard",new(-.25f,2.2f,-.1f));
        yard.Rotation=new(0,0,Mathf.Pi/2);
        ShipLathe(yard,Vector3.Zero,[(-.62f,.035f),(.62f,.035f)],timber,"castaway-yard");
        var sail=Plate(raft,new(-.25f,1.45f,-.08f),[new(-.58f,.72f),new(.58f,.72f),new(.66f,-.62f),new(-.5f,-.7f)],.035f,canvas);
        sail.Rotation=new(0,.12f,0);
        Plate(raft,new(-.05f,1.25f,-.03f),[new(-.17f,.15f),new(.17f,.16f),new(.15f,-.14f),new(-.18f,-.13f)],.04f,orange)
            .Rotation=new(0,.12f,0);
        _castawayPennant=Prop(raft,"CastawayPennant",new(-.25f,2.62f,-.1f));
        Plate(_castawayPennant,new(.3f,0,0),[new(0,.13f),new(.62f,0),new(0,-.13f)],.025f,orange);

        // The hanging lantern answers west-side surge warnings.
        _castawayLantern=new StandardMaterial3D{AlbedoColor=new("e9ad50"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            DisableFog=true,EmissionEnabled=true,Emission=new("ffb959"),EmissionEnergyMultiplier=.1f};
        var lantern=Prop(raft,"CastawayLantern",new(.32f,1.88f,-.1f));
        Box(lantern,new(0,.25f,0),new(.025f,.22f,.025f),rubber);
        Box(lantern,new(0,.12f,0),new(.2f,.05f,.2f),brass,.012f);
        Bead(lantern,new(0,-.04f,0),new(.19f,.24f,.19f),_castawayLantern).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        Box(lantern,new(0,-.19f,0),new(.18f,.04f,.18f),brass,.012f);

        // Supplies: a lashed crate, a cask and a paddle.
        var crate=Prop(raft,"CastawayCrate",new(.55f,.37f,.45f),.4f);
        Box(crate,Vector3.Zero,new(.5f,.36f,.42f),endGrain,.03f);
        Box(crate,new(0,.0f,.215f),new(.52f,.07f,.02f),timber);
        Box(crate,new(0,.19f,0),new(.53f,.025f,.06f),lashing);
        ShipLathe(raft,new(.6f,.21f,-.5f),[(0,.15f),(.08f,.18f),(.2f,.21f),(.33f,.18f),(.4f,.15f)],timber,"castaway-cask");
        ShipLathe(raft,new(.6f,.21f,-.5f),[(.14f,.215f),(.18f,.215f)],rubber,"castaway-cask-hoop");
        var paddle=Prop(raft,"CastawayPaddle",new(-.75f,.33f,.55f),-.4f);
        paddle.Rotation=new(.15f,-.4f,1.25f);
        Box(paddle,Vector3.Zero,new(.05f,1.25f,.05f),timber);
        Bead(paddle,new(0,.68f,0),new(.2f,.36f,.06f),orange);

        // A gull keeps watch from the masthead.
        var gull=Prop(raft,"CastawayGull",new(-.25f,2.79f,-.1f),.9f);
        var feathers=_art.Toy(new("f2f4f0"),.75f);var grey=_art.Toy(new("8f9ba5"),.8f);var beak=_art.Toy(new("f0a03c"),.6f);
        Bead(gull,Vector3.Zero,new(.2f,.17f,.34f),feathers);
        Bead(gull,new(0,.1f,-.16f),new(.13f,.13f,.13f),feathers);
        Bead(gull,new(0,.09f,-.25f),new(.05f,.04f,.11f),beak);
        foreach(float side in new[]{-1f,1f})
        {
            Bead(gull,new(side*.09f,.03f,.03f),new(.06f,.1f,.3f),grey);
            Bead(gull,new(side*.05f,.13f,-.2f),new(.03f,.03f,.03f),rubber);
        }
    }

    private void BuildCastawayLanternLine(Material enamel,Material orange,Material rubber)
    {
        for(int i=0;i<CastawayFloatCount;i++)
        {
            var at=CastawayFloatPosition(i);
            var node=Prop(this,"CastawayLanternFloat"+i,at);
            Bead(node,Vector3.Zero,new(.42f,.22f,.42f),i%2==0?enamel:orange);
            Bead(node,new(0,.05f,0),new(.45f,.07f,.45f),rubber);
            Box(node,new(0,.17f,0),new(.03f,.18f,.03f),rubber);
            var lamp=new StandardMaterial3D{AlbedoColor=new("5b5f66"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
                DisableFog=true,EmissionEnabled=true,Emission=new("ffb959"),EmissionEnergyMultiplier=0};
            Bead(node,new(0,.31f,0),new(.15f,.16f,.15f),lamp).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            _castawayFloats[i]=node;_castawayFloatLamps[i]=lamp;
            if(i==CastawayFloatCount-1)continue;
            // Rope beads sag between neighbouring floats at the waterline.
            var next=CastawayFloatPosition(i+1);
            for(int bead=1;bead<4;bead++)
            {
                var point=at.Lerp(next,bead/4f)-at;
                Bead(node,new(point.X,-.04f,point.Z),new(.07f,.06f,.2f),rubber).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            }
        }
    }

    /// <summary>A shallow westward bow from the raft toward the bell buoy.</summary>
    private Vector3 CastawayFloatPosition(int index)
    {
        float t=(index+1f)/(CastawayFloatCount+1);
        var start=new Vector2(CastawayRaftAt.X+.7f,CastawayRaftAt.Z+1.1f);var end=new Vector2(-3.6f,11.4f);
        var point=start.Lerp(end,t);
        return new(point.X-.85f*Mathf.Sin(Mathf.Pi*t),SceneryWaterHeight,point.Y);
    }

    private void BuildCastawayBottles()
    {
        var glass=_art.Toy(new("5aa58a"),.3f);var cork=_art.Toy(new("c69a63"),.85f);var note=_art.Toy(new("f4ead0"),.85f);
        foreach(var (at,yaw,phase) in new[]{(new Vector3(-2.7f,0,2.6f),.7f,0f),(new Vector3(-7.2f,0,1.4f),-1.1f,2.3f)})
        {
            var bottle=Prop(_scenery!,"DriftingBottle",at,yaw);
            var body=Prop(bottle,"DriftingBottleBody",Vector3.Zero);
            body.Rotation=new(Mathf.Pi/2-.25f,0,0);
            ShipLathe(body,new(0,-.28f,0),[(0,.1f),(.05f,.13f),(.34f,.13f),(.42f,.07f),(.56f,.045f)],glass,"drift-bottle");
            Bead(body,new(0,.31f,0),new(.08f,.08f,.08f),cork);
            Box(body,new(0,-.07f,0),new(.11f,.24f,.03f),note);
            _sceneryMotion.Add(t=>
            {
                float bob=PresentationMath.Sin(t*1.3f+phase);
                bottle.Position=new(at.X,SceneryWaterHeight+.04f+bob*.04f+SeaSwellLift(at.X,at.Z),at.Z);
                bottle.Rotation=new(bob*.12f,yaw+t*.05f,bob*.09f);
            });
        }
    }

    private void BuildCastawayTurtle()
    {
        var turtle=Prop(_scenery!,"SurfacingSeaTurtle",new(-3.3f,0,16.5f));
        var shell=_art.Color(new("4f7d4c"),.62f);var scute=_art.Color(new("6f9a5c"),.6f);
        var skin=_art.Color(new("9ab47f"),.8f);var belly=_art.Color(new("d8cf9f"),.8f);var eye=_art.Toy(new("172e39"),.31f);
        Bead(turtle,Vector3.Zero,new(.95f,.36f,1.2f),shell);
        Bead(turtle,new(0,-.08f,0),new(.88f,.2f,1.1f),belly);
        for(int i=0;i<5;i++)
        {
            float z=i<3?(i-1)*.34f:0,x=i<3?0:(i==3?-.26f:.26f);
            Bead(turtle,new(x,.15f,z),new(.3f,.08f,.3f),scute);
        }
        Bead(turtle,new(0,.01f,-.72f),new(.3f,.24f,.36f),skin);
        foreach(float side in new[]{-1f,1f})Bead(turtle,new(side*.1f,.07f,-.84f),new(.06f,.06f,.06f),eye);
        var flippers=new Node3D[4];
        for(int i=0;i<4;i++)
        {
            float side=i%2==0?-1:1;bool front=i<2;
            var pivot=Prop(turtle,"TurtleFlipper",new(side*.42f,-.03f,front?-.3f:.42f));
            Bead(pivot,new(side*(front?.3f:.16f),0,front?.08f:.06f),front?new(.62f,.07f,.26f):new(.3f,.06f,.2f),skin);
            flippers[i]=pivot;
        }
        _sceneryMotion.Add(t=>
        {
            float phase=t*.42f;
            var (sin,cos)=PresentationMath.SinCos(phase);
            float x=-3.3f+1.0f*sin,z=16.5f+1.6f*cos;
            turtle.Position=new(x,SceneryWaterHeight-.15f+.04f*PresentationMath.Sin(t*1.1f)+SeaSwellLift(x,z),z);
            // Split the swim heading and bank to keep native atan2/Euler rounding
            // out of the stored basis. Local forward follows the existing orbit.
            var forward=new Vector3(-cos,0,1.6f*sin).Normalized();
            var right=Vector3.Up.Cross(forward);
            var (bankSin,bankCos)=PresentationMath.SinCos(.06f*sin);
            turtle.Basis=new(right*bankCos+Vector3.Up*bankSin,Vector3.Up*bankCos-right*bankSin,forward);
            float stroke=PresentationMath.Sin(t*2.2f);
            for(int i=0;i<4;i++)
            {
                float side=i%2==0?-1:1;
                flippers[i].Rotation=new(0,side*(i<2?.35f*stroke:.2f*-stroke),side*(i<2?.3f*stroke:0));
            }
        });
    }

    private void BuildCastawayGarden()
    {
        var garden=Prop(_scenery!,"CastawaySeabedGarden",new(0,SeabedHeight,0));
        var shale=_art.Color(new("415f68"),.93f);var pale=_art.Color(new("6d8f95"),.89f);
        var kelp=_art.Color(new("5c9a70"),.9f);var lilac=_art.Color(new("b49ad8"),.66f);
        var pearl=Glow(new("f4ecff"),.55f);

        var clam=Prop(garden,"GiantClam",new(-3.2f,.35f,9.2f),.5f);
        foreach(var (x,z) in new[]{(-.5f,.2f),(.45f,-.25f),(.1f,.5f),(-.1f,-.55f)})
            Bead(garden,new(-3.2f+x,.1f,9.2f+z),new(1.0f,.42f,.9f),x<0?shale:pale);
        Bead(clam,Vector3.Zero,new(1.1f,.28f,.85f),lilac);
        var lid=Prop(clam,"GiantClamLid",new(0,.05f,.36f));
        Bead(lid,new(0,0,-.36f),new(1.08f,.26f,.84f),lilac);
        for(int ridge=-2;ridge<=2;ridge++)Bead(lid,new(ridge*.19f,.09f,-.36f),new(.1f,.07f,.76f),pale);
        Bead(clam,new(0,.14f,-.02f),new(.32f,.32f,.32f),pearl).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        _sceneryMotion.Add(t=>lid.Rotation=new(-.18f-.32f*Mathf.SmoothStep(.2f,1,.5f+.5f*PresentationMath.Sin(t*.45f)),0,0));

        // Coral heads and fronds stay below y -2.2 so they clear the stingray's belly.
        Material[] coral=[_art.Color(new("e2876c"),.8f),_art.Color(new("f0b45c"),.78f),_art.Color(new("c77fb5"),.8f)];
        (float X,float Z)[] beds=[(-2.5f,3.4f),(-4.8f,4.2f),(-6.0f,7.4f),(-2.7f,13.0f),(-5.0f,14.6f),(-5.7f,10.4f)];
        int index=0;
        foreach(var (bx,bz) in beds)
        {
            for(int rock=0;rock<3;rock++)
                Bead(garden,new(bx+(rock-1)*.62f,.12f,bz+(rock%2)*.5f-.25f),new(1.15f,.4f,1.0f),rock%2==0?shale:pale);
            for(int head=0;head<3;head++,index++)
            {
                float size=.32f+(index%3)*.08f;
                Bead(garden,new(bx+(head-1)*.55f,.38f,bz+((head+index)%2)*.4f-.2f),new(size,size*.8f,size),coral[index%coral.Length]);
            }
            for(int frond=0;frond<2;frond++)
            {
                float height=.5f+((index+frond)%2)*.1f;
                var stem=Prop(garden,"KelpFrond",new(bx+(frond==0?-.75f:.8f),.2f,bz+.3f));
                Bead(stem,new(0,height/2,0),new(.2f,height,.42f),kelp);
                float seed=(index+frond)*.9f;
                _sceneryMotion.Add(t=>stem.Basis=PresentationMath.Rotation(new(.12f*PresentationMath.Sin(t*.8f+seed),seed,.1f*PresentationMath.Sin(t*.63f+seed))));
            }
        }
    }

    private void ProcessCastawayCove()
    {
        if(_castawayRaft is null)return;
        float water=SceneryWaterHeight;
        bool low=GraphicsQuality.Current==GraphicsPreset.Low;
        float bob=low?0:PresentationMath.Sin(_seaClock*.9f+.6f)*.05f;
        float lift=SeaSwellLift(CastawayRaftAt.X,CastawayRaftAt.Z);
        _castawayRaft.Position=new(CastawayRaftAt.X,water+.06f+bob+lift,CastawayRaftAt.Z);
        _castawayRaft.Rotation=new(bob*.9f+lift*.18f,.35f,PresentationMath.Sin(_seaClock*.7f)*.035f-lift*.22f);
        if(_castawayPennant is not null)_castawayPennant.Rotation=new(0,.35f*PresentationMath.Sin(_seaClock*2.6f),0);
        for(int i=0;i<CastawayFloatCount;i++)
        {
            if(_castawayFloats[i] is not {} node)continue;
            var at=CastawayFloatPosition(i);
            float wave=low?0:PresentationMath.Sin(_seaClock*1.2f+i*.8f)*.04f;
            node.Position=new(at.X,water+.05f+wave+SeaSwellLift(at.X,at.Z),at.Z);
        }

        // West-side warnings run the float lamps from the raft toward the observatory.
        bool night=_lighting?.Label=="Night";
        bool west=false;
        for(int index=0;index<LostAtSeaRules.BeaconCount;index++)
            west|=SeaSectorStruck(index)&&LostAtSeaRules.Beacons[index].X<Width/2;
        float progress=Mathf.Clamp(_seaVisualAge/LostAtSeaRules.WarningSeconds,0,1);
        for(int i=0;i<CastawayFloatCount;i++)
        {
            if(_castawayFloatLamps[i] is not {} lamp)continue;
            bool lit=west&&(_seaImpactAccepted||progress*(CastawayFloatCount+1)>i+1);
            lamp.AlbedoColor=lit?SeaSignalColor:new Color(night?"e7c48c":"5b5f66");
            lamp.Emission=lit?SeaSignalEmission:new Color("ffb959");
            lamp.EmissionEnergyMultiplier=lit?2.1f:night?.7f:0;
        }
        if(_castawayLantern is not null)
        {
            _castawayLantern.AlbedoColor=new Color(west?"ffbf4a":night?"f2c992":"dbad72");
            _castawayLantern.EmissionEnergyMultiplier=west?2.2f+.8f*PresentationMath.Sin(_seaVisualAge*12f):night?1.1f:.1f;
        }
    }
}
