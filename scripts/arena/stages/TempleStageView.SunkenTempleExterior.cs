using Godot;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private Node3D? _templeTideFloat;
    private float _templeTideClock;

    private void ProcessTempleTide(float delta)
    {
        if(_templeTideFloat is null||!WeatherActive)return;
        _templeTideClock+=delta;
        _templeTideFloat.Position=_templeTideFloat.Position with
        {
            Y=SceneryWaterHeight+.12f+PresentationMath.Sin(_templeTideClock*1.1f)*.05f
        };
    }

    /// <summary>Green Garden-informed lagoon: palm islets, half-sunken temple ruins,
    /// a moored sailboat and wheeling gulls. Everything sits in open sea beyond the
    /// pyramid's foundation; rising water submerges the ruins and lifts the boats.</summary>
    private void BuildSunkenTempleExterior()
    {
        var scenery=_scenery!;
        var sand=_art.Color(new("e6cf96"),.95f);var wetSand=_art.Color(new("c9ae74"),.95f);
        var turf=_art.Color(new("6fa456"),.95f);
        var sandstone=_art.Color(new("caa66a"),.9f);var pale=_art.Color(new("e7cf93"),.85f);
        var weathered=_art.Color(new("9c7d4a"),.95f);var moss=_art.Color(new("5f8a45"),.95f);
        var rock=_art.Color(new("8f8a7d"),.95f);
        float sea=-.53f;
        const float sideSpacing=1.15f;

        void Islet(Vector3 at,Vector3 size)
        {
            Sphere(scenery,at+new Vector3(0,-.48f,0),new(size.X*1.18f,size.Y,size.Z*1.18f),wetSand).Name="IsletShoal";
            Sphere(scenery,at+new Vector3(0,-.35f,0),size,sand).Name="Islet";
            Sphere(scenery,at+new Vector3(-size.X*.08f,-.18f,-size.Z*.06f),new(size.X*.6f,size.Y*.55f,size.Z*.55f),turf).Name="IsletTurf";
        }

        // Back-left: the larger palm islet.
        var west=new Vector3(-5.2f-sideSpacing,sea,-2.6f);
        Islet(west,new(5.6f,1.2f,4.4f));
        PalmTree(scenery,west+new Vector3(-.4f,.1f,-.3f),2.9f,.22f,.4f,0);
        PalmTree(scenery,west+new Vector3(1.1f,.05f,.6f),2.2f,.3f,2.4f,1.7f);
        Rock(scenery,west+new Vector3(2.2f,-.2f,1.2f),new(.9f,.7f,.8f),rock,1,.5f);
        Rock(scenery,west+new Vector3(-2.3f,-.25f,.9f),new(.7f,.5f,.6f),rock,2,1.4f);

        // One lotus grows through a broken shrine drum on the second islet.
        // The west palms remain the single tree vignette.
        var east=new Vector3(Width+4.8f+sideSpacing,sea,.4f);
        Islet(east,new(4.2f,1.1f,3.6f));
        var lotus=Prop(scenery,"LotusRuin",east+new Vector3(.3f,0,-.1f));
        RoundedBox(lotus,new(0,.17f,0),new(1.65f,.48f,1.5f),sandstone,.25f);
        RoundedBox(lotus,new(-.59f,.39f,.31f),new(.54f,.27f,.63f),weathered,.2f);
        Sphere(lotus,new(0,.49f,0),new(1.72f,.12f,1.53f),moss);
        for(int petal=0;petal<6;petal++)
        {
            float angle=petal*Mathf.Tau/6;var(sin,cos)=PresentationMath.SinCos(angle);
            var leaf=Sphere(lotus,new(cos*.36f,.65f,sin*.36f),Vector3.One,pale);
            leaf.Basis=PresentationMath.Rotation(new(-.15f,Mathf.Pi/2-angle,0),new(.45f,.20f,.83f));
        }
        Sphere(lotus,new(0,.73f,0),new(.4f,.24f,.4f),_art.Toy(new("caa24c"),.65f));

        // Living counterparts to the carved bloom, drifting up with the flood.
        var pad=_art.Color(new("498868"),.81f);
        var blush=NightGlass(new("f18a95"),new("f57099"),.37f);
        var pearl=NightGlass(new("ffe8d2"),new("ffe3b6"),.66f);
        foreach(var (x,z,phase) in new[]{(-6.9f,7.7f,0f),(Width+3.2f,10.9f,2.3f)})
        {
            var pool=Prop(scenery,"LagoonLotus",new(x,sea,z),phase);
            Float(pool,-.04f,phase,.025f);
            Bead(pool,Vector3.Zero,new(1.46f,.10f,1.28f),pad);
            Bead(pool,new(-.96f,0,.72f),new(.93f,.08f,.8f),pad);
            Bead(pool,new(.71f,0,-.63f),new(.64f,.09f,.58f),pad);
            for(int i=0;i<10;i++)
            {
                var petal=Prop(pool,"Petal",Vector3.Zero,i*Mathf.Tau/10);
                bool inner=i%2==0;
                var leaf=Bead(petal,new(0,inner?.30f:.20f,inner?.18f:.31f),new(.31f,.15f,.68f),inner?pearl:blush);
                PresentationMath.Orient(leaf,new(inner?-.86f:-.43f,0,0));
            }
            Bead(pool,new(0,.39f,0),new(.23f,.20f,.23f),_art.Toy(new("ffbc55"),.62f));
            NightPool(pool,"LotusLight",new(0,.60f,0),.22f,1.97f,new Color("ff93ab"));
        }

        // Half-sunken colonnade off the west walkway.
        var colonnade=Prop(scenery,"SunkenColonnade",new(-2.8f-sideSpacing,sea,11.5f));
        foreach(var (z,height) in new[]{(-1.6f,2.3f),(0f,1.25f),(1.6f,.7f)})
        {
            Cylinder(colonnade,new(0,height/2-.4f,z),.34f,height+.8f,sandstone);
            Cylinder(colonnade,new(0,height-.38f,z),.4f,.12f,pale);
            Sphere(colonnade,new(.12f,-.05f,z+.25f),new(.55f,.12f,.4f),moss);
        }
        Box(colonnade,new(0,1.98f,-1.6f),new(.95f,.2f,.95f),pale,.03f);
        var drum=Cylinder(colonnade,new(-1.2f,-.05f,.9f),.34f,1.1f,weathered);drum.Rotation=new(Mathf.Pi/2,.6f,0);
        var relic=Prop(this,"BuriedProcessionalLintel",new(-3.5f-sideSpacing*.5f,sea-.10f,Depth-6.1f),-.52f);
        Box(relic,new(0,-.20f,0),new(3.1f,.86f,1.1f),wetSand,.20f);
        PresentationMath.Orient(Box(relic,new(-.24f,.15f,0),new(2.62f,.65f,.64f),weathered,.13f),new(0,0,-.18f));
        var relief=Prop(relic,"LintelRelief",new(-.24f,.16f,.326f));
        PresentationMath.Orient(relief,new(0,0,-.18f));
        Box(relief,Vector3.Zero,new(2.32f,.33f,.04f),sandstone,.018f);
        for(int i=-2;i<=2;i++)
        {
            var recess=Box(relief,new(i*.42f,0,.026f),new(.16f,.16f,.024f),moss,.012f);
            PresentationMath.Orient(recess,new(0,0,Mathf.Pi/4));
        }
        PresentationMath.Orient(Box(relic,new(1.28f,-.17f,.18f),new(.58f,.41f,.62f),sandstone,.08f),new(.20f,.43f,-.28f));

        // One cheap gateway/islet is core identity on Low. It is still authored
        // only for the full layout, omitted from miniatures and outside play.
        var gate=Prop(this,"SunkenGateCore",new(Width+2.9f+sideSpacing,sea,17.4f),-.25f);
        Sphere(gate,new(0,-.5f,0),new(4.3f,.9f,2.6f),wetSand).Name="TempleGatewayShoal";
        Sphere(gate,new(0,-.23f,0),new(3.9f,.85f,2.3f),sand).Name="TempleGatewaySand";
        foreach(float x in new[]{-.9f,.9f})Box(gate,new(x,.75f,0),new(.5f,2.6f,.55f),sandstone,.04f);
        var lintel=Box(gate,new(.15f,2.12f,0),new(2.5f,.36f,.62f),pale,.04f);lintel.Rotation=new(0,0,-.09f);
        for(int vine=0;vine<4;vine++)Box(gate,new(-.75f+vine*.48f,1.65f-vine%2*.2f,.32f),new(.07f,.75f+vine%2*.3f,.05f),moss);
        Box(gate,new(-1.7f,-.15f,.4f),new(.7f,.5f,.6f),weathered,.06f).Rotation=new(.2f,.4f,.15f);

        var gold=_art.Toy(new("d2ad5e"),.62f);var teal=_art.Toy(new("3c8478"),.76f);
        var disc=Prop(gate,"TempleSunDisc",new(0,2.42f,.43f));
        disc.Basis=PresentationMath.Rotation(new(-.25f,0,0));
        Sphere(disc,Vector3.Zero,new(1.6f,1.6f,.23f),gold);
        Sphere(disc,new(0,0,.14f),new(1.12f,1.12f,.055f),pale);
        for(int ray=0;ray<8;ray++)
        {
            float angle=ray*Mathf.Tau/8;var(sin,cos)=PresentationMath.SinCos(angle);
            var stroke=RoundedBox(disc,new(sin*.91f,cos*.91f,0),new(.24f,.38f,.15f),gold,.45f);
            stroke.Basis=PresentationMath.Rotation(new(0,0,-angle));
        }
        Sphere(disc,new(0,.16f,.185f),new(.25f,.25f,.045f),teal);
        RoundedBox(disc,new(0,-.11f,.185f),new(.56f,.12f,.045f),teal,.45f);

        var gateGlass=NightGlass(new("6d6a55"),new("ffc06a"),1.3f);
        foreach(float x in new[]{-1.55f,1.55f})
        {
            Box(gate,new(x,.18f,.45f),new(.34f,.55f,.34f),sandstone,.05f);
            Box(gate,new(x,.56f,.45f),new(.24f,.26f,.24f),gateGlass,.04f).Name="SunGateLantern";
            Box(gate,new(x,.72f,.45f),new(.32f,.07f,.32f),gold,.02f);
        }
        NightPool(gate,"SunGateLanternLight",new(0,1.1f,1.0f),1.3f,4.4f);

        var copper=_art.Toy(new("aa7548"),.68f);
        _templeTideFloat=Prop(this,"TempleTideFloat",new(Width+1.6f+sideSpacing,sea+.12f,17.7f));
        Sphere(_templeTideFloat,Vector3.Zero,new(.63f,.38f,.63f),copper);
        RoundedBox(_templeTideFloat,new(0,.59f,0),new(.12f,1.1f,.12f),copper,.7f);
        Sphere(_templeTideFloat,new(0,1.13f,0),new(.36f,.30f,.36f),gold);
        RoundedBox(_templeTideFloat,new(0,.62f,0),new(.31f,.15f,.22f),teal,.4f);
        Sphere(_templeTideFloat,new(0,1.34f,0),Vector3.One*.17f,NightGlass(new("7b7c69"),new("ffd27e"),1.5f)).Name="TideFloatLamp";
        NightPool(_templeTideFloat,"TideFloatLampLight",new(0,1.34f,0),.7f,2.8f);

        // Low rocks beside the walkways; the front stays clear of the HUD footer.
        Rock(scenery,new(-2.4f-sideSpacing,sea-.25f,Depth-6),new(.9f,.6f,.8f),rock,3,.2f);
        Rock(scenery,new(Width+2.3f+sideSpacing,sea-.25f,Depth-8),new(.8f,.55f,.8f),rock,0,2.1f);

        Sailboat(scenery,new(Width+5.6f+sideSpacing,sea,8.5f),.35f,new("2f7fb8"),new("f7f1e3"),0);

        Gull(scenery,new(-6.5f,6.2f,3),2.6f,.55f,0);
        Gull(scenery,new(-6.5f,6.9f,3),2.1f,.62f,2.4f);
        Gull(scenery,new(Width+6.5f,7.2f,-1.5f),3,-.5f,1.1f);

        // Distant jungle islands in the haze behind the pyramid.
        float jungleX=Width*.22f-9f;
        const float jungleZ=-30f;
        Hill(scenery,new(jungleX,-1.2f,jungleZ),new(22,4.2f,9),new("d7c48f"));
        Hill(scenery,new(jungleX,-.6f,jungleZ-.5f),new(16,7,7),new("5f8f55"));
        Hill(scenery,new(Width*.95f+5.5f,-.6f,-38),new(24,9,9),new("6b9a63"));
        for(int i=0;i<4;i++)
        {
            var palm=new Vector3(jungleX-4.5f+i*3.1f,1.6f+(i%2)*.5f,jungleZ+1+(i%2)*1.2f);
            PalmTree(scenery,palm,2.8f,i%2==0?.25f:-.25f,i*1.3f,i);
        }
    }
}
