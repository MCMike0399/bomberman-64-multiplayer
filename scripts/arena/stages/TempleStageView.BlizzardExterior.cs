using Godot;
using BlastCircuit.Arena.Effects;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    /// <summary>A White Glacier-informed snowfield: frosted pine groves, an igloo,
    /// a snowman, penguins by a frozen pond, ice crystals, drifts and far peaks.
    /// The arena's walls, ice and wind remain the only gameplay surfaces.</summary>
    private void BuildBlizzardExterior()
    {
        var scenery=_scenery!;
        const float ground=-.325f;
        var snow=_snowMaterial;var white=_art.Color(new("f4f8fb"),.6f);
        var runner=_art.Color(new("b63d36"),.82f);
        var pack=_art.Color(new("384b61"),.88f);
        var sled=Prop(scenery,"CampSled",SnowfieldShelterSite(Width)+new Vector3(-1.99f,0,2.46f),-.48f);
        var cedar=_art.Color(new("af764c"),.85f);
        foreach(int side in new[]{-1,1})
        {
            float x=side*.36f;
            Box(sled,new(x,.08f,0),new(.11f,.18f,1.94f),runner,.04f);
            PresentationMath.Orient(Box(sled,new(x,.18f,.99f),new(.11f,.15f,.42f),runner,.035f),new(-.72f,0,0));
        }
        for(int i=-2;i<=2;i++)
            Box(sled,new(0,.20f,i*.32f),new(.95f,.11f,.27f),cedar,.03f);
        RoundedBox(sled,new(0,.46f,-.25f),new(.85f,.44f,.9f),pack,.5f);
        Box(sled,new(0,.68f,-.25f),new(.12f,.04f,.74f),runner,.015f);

        var shadowSnow=_art.Color(new("dbe6f0"),.75f);

        // Snow carries the accepted wind across the whole diorama, beyond the court.
        // The original court budget stays intact; this bounded second draw hides on Low.
        _exteriorSnow=new BlizzardWeather{Name="ExteriorSnowfall",Width=Width+20,Depth=Depth+20,Position=new(-10,0,-10)};
        scenery.AddChild(_exteriorSnow);

        // Small groves leave breathing room for ice shelves and bare winter trees.
        var random=new Random(31);
        foreach(var (x0,x1,z0,z1,count) in new[]{(-9f,Width+9f,-7.5f,-2.2f,7),(-8f,-2.2f,-1f,Depth-3f,3),(Width+2.2f,Width+8f,-1f,Depth-5f,3)})
            for(int i=0;i<count;i++)
            {
                float x=Mathf.Lerp(x0,x1,(i+(float)random.NextDouble()*.6f)/count);
                float z=Mathf.Lerp(z0,z1,(float)random.NextDouble());
                if(x0<0&&x1<0)(x,z)=(Mathf.Lerp(x0,x1,(float)random.NextDouble()),Mathf.Lerp(z0,z1,(i+.5f)/count));
                if(x0>Width)(x,z)=(Mathf.Lerp(x0,x1,(float)random.NextDouble()),Mathf.Lerp(z0,z1,(i+.5f)/count));
                // Keep the pond and igloo clear of trees.
                if(x<-.2f&&x>-8.5f&&z<9.5f||new Vector2(x+4.2f,z-11).Length()<3.1f)continue;
                PineTree(scenery,new(x,ground,z),.95f+(float)random.NextDouble()*.75f,true,i*1.7f);
            }
        BuildGlacierLandmarks(ground);

        // Ice crystal clusters and soft drifts hug the outside of the walls.
        var crystal=_crystalMaterial;
        foreach(var (x,z,scale) in new[]{(-1.7f,4f,.55f),(-1.9f,12.5f,.45f),(Width+1.7f,15f,.5f),(Width*.25f,-1.6f,.5f),(Width*.62f,-1.7f,.45f)})
            for(int shard=0;shard<3;shard++)
            {
                var ice=new MeshInstance3D{Name="IceCrystal",Mesh=_iceCones[shard],MaterialOverride=crystal,
                    Position=new(x+(shard-1)*.35f,ground,z+(shard%2)*.3f),Scale=Vector3.One*scale*(1-shard*.22f),Rotation=new(.15f*(shard-1),shard*1.7f,.1f*(shard-1))};
                scenery.AddChild(ice);
            }
        foreach(var (x,z,w) in new[]{(-1.2f,8f,2.4f),(Width+1.2f,4f,2.2f),(Width*.45f,-1.2f,3f),(-1.3f,Depth-4.5f,1.8f),(Width+1.3f,Depth-2.5f,2f)})
            Sphere(scenery,new(x,ground,z),new(w*.55f,.7f,w),snow).Name="Snowdrift";

        // Far glacier peaks above the forest.
        foreach(var (x,z,radius,height) in new[]{(-6f,-26f,9f,13f),(Width*.45f,-34f,13f,18f),(Width+8f,-27f,10f,14f),(Width*.15f,-40f,11f,15f)})
        {
            var peak=Prop(scenery,"GlacierPeak",new(x,ground,z));
            Cone(peak,new(0,height/2,0),radius,height,_art.Color(new("8ea3bd"),.9f),9).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            Cone(peak,new(0,height*.8f,0),radius*.42f,height*.4f+.05f,_art.Color(new("f2f7fb"),.7f),9).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }

    /// <summary>White Ice's shelves and hanging icicles, reinterpreted as an original
    /// miniature glacier arch and a broken frozen crown beyond the battle walls.</summary>
    private void BuildGlacierLandmarks(float ground)
    {
        var scenery=_scenery!;
        WinterTree(scenery,new(-7.8f,ground,12.5f),1.05f,.4f);
        WinterTree(scenery,new(Width+3.1f,ground,3.8f),1.15f,2.1f);
        WinterTree(scenery,new(Width*.22f,ground,-3.3f),.9f,3.4f);
    }

    private static Vector3 SnowfieldShelterSite(int width)=>new(width+3.88f,-.26f,7.55f);

    private void BuildSnowfieldCamp()
    {
        var snow=_art.Color(new("e6edf2"),.94f);
        var ice=_art.Color(new("bed5e1"),.92f);
        var slate=_art.Color(new("384b61"),.88f);
        var scarf=_art.Color(new("a74643"),.96f);
        var shelter=Prop(this,"SnowfieldShelter",SnowfieldShelterSite(Width)+Vector3.Up*.185f,-.25f);
        Sphere(shelter,new(0,.38f,0),new(2.9f,2.65f,2.75f),snow);
        Box(shelter,new(0,.20f,1.40f),new(1.47f,.93f,1.22f),ice,.17f);
        Bead(shelter,new(0,.55f,1.62f),new(1.55f,1.16f,1.17f),ice);
        Bead(shelter,new(0,.41f,2.24f),new(.90f,.77f,.19f),slate).Name="SnowfieldShelterDoor";
        Box(shelter,new(0,-.181f,2.14f),new(1.17f,.17f,.70f),ice,.06f).Name="SnowfieldShelterStep";
        Box(shelter,new(.71f,.68f,2.03f),new(.19f,.35f,.19f),Glow(new("d6a975"),.62f),.032f).Name="SnowfieldCampLantern";
        NightPool(shelter,"SnowfieldCampLanternLight",new(.71f,.70f,2.35f),.8f,3.0f);

        for(int row=0;row<3;row++)
        {
            float radius=1.41f-row*.16f;
            for(int i=0;i<9;i++)
            {
                float a=i*Mathf.Tau/9+row*.32f;
                var (s,c)=PresentationMath.SinCos(a);
                if(row==0&&s>.6f)continue;
                PresentationMath.Orient(Box(shelter,new(c*radius,.38f+row*.37f,s*radius*.95f),new(.27f,.025f,.068f),ice,.008f),
                    new(0,-a-Mathf.Pi/2,0));
            }
        }

        var ranger=Prop(this,"SnowfieldRanger",new(-2.8f,-.31f,Depth-1.8f),-.32f);
        Sphere(ranger,new(0,.47f,0),new(1.18f,1.04f,1.1f),snow);
        Sphere(ranger,new(0,1.13f,0),new(.86f,.81f,.78f),snow);
        Sphere(ranger,new(0,1.61f,0),new(.64f,.59f,.58f),snow);
        Bead(ranger,new(0,1.84f,0),new(.83f,.15f,.77f),slate);
        Bead(ranger,new(0,2.00f,0),new(.49f,.39f,.47f),slate);
        Bead(ranger,new(0,1.38f,0),new(.71f,.16f,.68f),scarf);
        var tail=Box(ranger,new(.34f,1.16f,.30f),new(.17f,.49f,.09f),scarf,.035f);
        PresentationMath.Orient(tail,new(0,0,.31f));
        _sceneryMotion.Add(t=>PresentationMath.Orient(tail,new(0,0,.31f+.11f*_blizzardWind.X*PresentationMath.Sin(t*2.6f))));
        Bead(ranger,new(0,1.57f,.32f),new(.11f,.10f,.26f),_art.Color(new("c89b59"),.87f));
        foreach(int side in new[]{-1,1})
        {
            Bead(ranger,new(side*.13f,1.68f,.255f),Vector3.One*.074f,slate);
            PresentationMath.Orient(Box(ranger,new(side*.53f,1.14f,.01f),new(.46f,.065f,.055f),slate,.018f),new(0,0,side*.38f));
        }
        for(int step=0;step<7;step++)
            Bead(shelter,new(step*.08f+(step%2-.5f)*.32f,-.175f,2.68f+step*.32f),
                new(.16f,.036f,.25f),ice).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }

    private void WinterTree(Node3D parent,Vector3 position,float scale,float phase)
    {
        var tree=Prop(parent,"WinterTree",position,phase,scale);
        var bark=_art.Color(new("8e7b91"),.9f);
        Taper(tree,new(0,.8f,0),.14f,.075f,1.6f,bark,8);
        var branches=Prop(tree,"WinterBranches",new(0,1.2f,0));
        for(int i=0;i<5;i++)
        {
            float a=i*2.39996f;
            var branch=Prop(branches,"FrostBranch",new(0,i*.17f,0),a);
            Taper(branch,new(.35f,.28f,0),.065f,.025f,.9f,bark,7).Rotation=new(0,0,-.9f);
            Sphere(branch,new(.37f,.39f,0),new(.7f,.14f,.22f),_snowMaterial).Rotation=new(0,0,.55f);
            Taper(branch,new(.65f,.66f,0),.035f,.008f,.5f,bark,6).Rotation=new(0,0,-.25f);
            Sphere(branch,new(.69f,.85f,0),new(.18f,.12f,.18f),_snowMaterial);
        }
        _sceneryMotion.Add(t=>branches.Rotation=new(Mathf.Sin(t*.85f+phase)*.025f,0,Mathf.Sin(t*1.1f+phase)*.04f));
    }

    private Node3D Penguin(Node3D parent,Vector3 position,float phase)
    {
        var root=Prop(parent,"Penguin",position,phase*2.2f);
        var body=new Node3D();root.AddChild(body);
        var black=_art.Toy(new("526a82"),.65f);var white=_art.Toy(new("f6f5ef"),.5f);var orange=_art.Toy(new("c58e52"),.65f);
        Sphere(body,new(0,.32f,0),new(.4f,.6f,.36f),black);
        Sphere(body,new(0,.3f,.07f),new(.3f,.48f,.26f),white);
        Sphere(body,new(0,.68f,0),new(.28f,.27f,.27f),black);
        foreach(float x in new[]{-.06f,.06f})Bead(body,new(x,.72f,.12f),Vector3.One*.05f,white);
        Cone(body,new(0,.66f,.17f),.04f,.1f,orange,8).Rotation=new(Mathf.Pi/2,0,0);
        foreach(float x in new[]{-.1f,.1f})Sphere(root,new(x,.02f,.08f),new(.12f,.04f,.18f),orange);
        var flippers=new Node3D[2];
        for(int side=0;side<2;side++)
        {
            float sign=side==0?-1:1;
            flippers[side]=new Node3D{Position=new(sign*.19f,.5f,0)};body.AddChild(flippers[side]);
            Sphere(flippers[side],new(sign*.03f,-.13f,0),new(.06f,.3f,.14f),black);
        }
        _sceneryMotion.Add(t=>
        {
            float waddle=Mathf.Sin(t*5+phase);
            body.Rotation=new(0,0,waddle*.12f);
            float flap=Mathf.Max(0,Mathf.Sin(t*.8f+phase*3))*Mathf.Abs(Mathf.Sin(t*12));
            flippers[0].Rotation=new(0,0,-.15f-flap*.7f);flippers[1].Rotation=new(0,0,.15f+flap*.7f);
        });
        return root;
    }
}
