using Godot;
using BlastCircuit.Rendering;
namespace BlastCircuit.UI.Menu;

/// <summary>The paper countryside at dusk: layered cut-paper hills, moon and stars, lit cottages and bomb balloons.</summary>
/// <remarks>
/// Everything here is decoration behind the menus. It casts no shadows, takes no input and moves
/// slowly enough that it never competes with focus. Layers are flat silhouettes with a lit top bevel,
/// like card stock stood on a table; the horizon fog softens the farther sheets.
/// </remarks>
public partial class ArcadeBackdrop
{
    private readonly record struct Wave(float Amplitude,float Frequency,float Phase);

    private void BuildLandscape()
    {
        Box(_landscape,new(0,-.35f,-34),new(170,.1f,120),Surface("201c27",.95f)).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        BuildSky();
        // Far to near: a violet range, plum downs, a dark meadow and blue-black foreground hills.
        Ridge(-44,5.6f,72,"4a3f63",[new(2.1f,.07f,.4f),new(1.0f,.19f,1.9f),new(.45f,.41f,.2f)]);
        Ridge(-33,3.5f,62,"3b2f4c",[new(1.5f,.09f,2.6f),new(.7f,.23f,.7f),new(.3f,.52f,1.3f)]);
        var meadow=Ridge(-23,2.0f,52,"2c3340",[new(1.25f,.11f,4.1f),new(.55f,.27f,2.2f),new(.22f,.61f,.5f)]);
        var near=Ridge(-13.5f,.75f,40,"1f2630",[new(1.0f,.14f,1.1f),new(.45f,.33f,3.3f),new(.18f,.7f,2.0f)]);
        var leaf=Surface("2c4a47",.9f);var deep=Surface("233c3c",.9f);var bark=Surface("4a3630",.9f);
        foreach(float x in new[]{-31f,-27.5f,-19f,-12.5f,-6f,7.5f,13f,21f,26.5f,33f})Tree(-13.5f,x,near(x),x%2==0?leaf:deep,bark,1);
        foreach(float x in new[]{-36f,-30f,-9f,16f,29f,40f})Tree(-23,x,meadow(x),deep,bark,.8f);
        Windmill(new(-24,meadow(-24)-.1f,-23.2f));
        foreach(float x in new[]{-15f,11f,23f})Cottage(new(x,meadow(x)-.15f,-23.1f),x<0?1.1f:.9f);
        for(int i=0;i<5;i++)Cloud(new(-34+i*16f+(i%2)*3,10.2f+(i%3)*1.5f,-33-(i%3)*4),.8f+(i%3)*.2f,.12f+(i%4)*.04f);
        Balloon(new(-1f,7.9f,-8),.8f);
        Fireflies();
    }

    private static Mesh Speck()=>PrimitiveTemplates.Get("SphereMesh",("radius",.5f),("height",1),("radial_segments",8),("rings",4));

    /// <summary>A pale paper moon with a soft halo, and a slowly wheeling field of stars.</summary>
    private void BuildSky()
    {
        var at=new Vector3(18f,16.5f,-54);
        var halo=Unshaded("c9a6b8");halo.Transparency=BaseMaterial3D.TransparencyEnum.Alpha;halo.AlbedoColor=new Color("c9a6b8",.14f);
        Disc(_landscape,at-new Vector3(0,0,.3f),3.8f,.1f,halo).RotationDegrees=new(90,0,0);
        Disc(_landscape,at,2.6f,.1f,Unshaded("f6ecd2")).RotationDegrees=new(90,0,0);
        // A cut-paper crescent: a second, sky-tinted disc laid over one side of the full moon.
        Disc(_landscape,at+new Vector3(1.05f,.6f,.08f),2.25f,.1f,Unshaded("2a2244")).RotationDegrees=new(90,0,0);
        _starfield=new Node3D {Position=new(0,4,-58)};_landscape.AddChild(_starfield);
        var stars=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=Speck(),InstanceCount=90};
        var random=new RandomNumberGenerator {Seed=1164};
        for(int i=0;i<stars.InstanceCount;i++)
        {
            float x=random.RandfRange(-70,70),y=random.RandfRange(4,34),size=random.RandfRange(.08f,.22f)*(random.Randf()<.12f?1.8f:1);
            stars.SetInstanceTransform(i,new Transform3D(Basis.Identity.Scaled(Vector3.One*size),new Vector3(x,y,random.RandfRange(-2,2))));
        }
        _starfield.AddChild(new MultiMeshInstance3D {Multimesh=stars,MaterialOverride=Unshaded("fff2d6"),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

    /// <summary>Little paper cottages whose windows glow; the warm squares are the scene's practical lights.</summary>
    private void Cottage(Vector3 at,float scale)
    {
        var house=new Node3D {Position=at,Scale=Vector3.One*scale};_landscape.AddChild(house);
        Box(house,new(0,.55f,0),new(1.5f,1.1f,1),Surface("3b3442",.9f)).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        Shaped(house,Peak,new(0,1.42f,0),new(1.15f,.85f,.85f),Surface("7a3b32",.85f)).RotationDegrees=new(0,45,0);
        var glow=Unshaded("ffc46b");
        foreach(float x in new[]{-.38f,.38f})Box(house,new(x,.6f,.51f),new(.32f,.34f,.02f),glow).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        house.AddChild(new OmniLight3D {Position=new(0,.7f,1.1f),LightColor=new Color("ffb45e"),LightEnergy=.9f,OmniRange=3.2f});
    }

    /// <summary>A handful of slow warm motes in front of the hills, like fireflies or drifting fuse sparks.</summary>
    private void Fireflies()
    {
        var random=new RandomNumberGenerator {Seed=64};var glow=Unshaded("ffd27a");
        for(int i=0;i<16;i++)
        {
            var home=new Vector3(random.RandfRange(-16,16),random.RandfRange(.6f,6.5f),random.RandfRange(-9,-2));
            var mote=Shaped(_landscape,Speck,home,Vector3.One*.09f,glow);
            _bobbers.Add((mote,home,random.RandfRange(0,Mathf.Tau)));_sparks.Add((mote,home.X*3));
        }
    }

    // New radii reuse captured template surfaces scaled per axis, so no new primitive requests are authored.
    private static Mesh Round()=>PrimitiveTemplates.Get("CylinderMesh",("top_radius",4.7f),("bottom_radius",4.7f),("height",.3f),("radial_segments",48));
    private static Mesh Peak()=>PrimitiveTemplates.Get("CylinderMesh",("bottom_radius",.9f),("top_radius",0f),("height",.75f),("radial_segments",20),("rings",1));
    private static Mesh Tower()=>PrimitiveTemplates.Get("CylinderMesh",("bottom_radius",.95f),("top_radius",.68f),("height",2.6f),("radial_segments",20),("rings",1));
    private static MeshInstance3D Shaped(Node parent,Func<Mesh> mesh,Vector3 position,Vector3 scale,Material material)
    {
        var instance=new MeshInstance3D {Mesh=mesh(),Position=position,Scale=scale,MaterialOverride=material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(instance);return instance;
    }
    /// <summary>A flat-topped round of any size, cast-shadow free (decor) unless the caller re-enables it.</summary>
    internal static MeshInstance3D Disc(Node parent,Vector3 position,float radius,float height,Material material)=>Shaped(parent,Round,position,new(radius/4.7f,height/.3f,radius/4.7f),material);
    private static MeshInstance3D Cone(Node parent,Vector3 position,float radius,float height,Material material)=>Shaped(parent,Peak,position,new(radius/.9f,height/.75f,radius/.9f),material);

    private static StandardMaterial3D Unshaded(string color)=>new() {AlbedoColor=new Color(color),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,DisableFog=true};

    /// <summary>A cut-paper ridge: a flat front sheet plus a lit top bevel. Returns its height profile.</summary>
    private Func<float,float> Ridge(float z,float baseY,float halfWidth,string color,Wave[] waves)
    {
        float Height(float x)=>baseY+waves.Sum(w=>w.Amplitude*Mathf.Sin(x*w.Frequency+w.Phase));
        var builder=new SurfaceTool();builder.Begin(Mesh.PrimitiveType.Triangles);
        const float bottom=-.6f,depth=.5f,step=.5f;
        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector3 normal)
        {
            // Godot front faces are clockwise as seen from the camera: a-b-c-d runs bottom-left, top-left, top-right, bottom-right.
            foreach(var v in new[]{a,b,c,a,c,d}){builder.SetNormal(normal);builder.AddVertex(v);}
        }
        for(float x=-halfWidth;x<halfWidth;x+=step)
        {
            float x2=x+step,y=Height(x),y2=Height(x2);
            Quad(new(x,bottom,z),new(x,y,z),new(x2,y2,z),new(x2,bottom,z),Vector3.Back);
            var edge=new Vector3(step,y2-y,0);var normal=edge.Cross(Vector3.Forward).Normalized();
            if(normal.Y<0)normal=-normal;
            Quad(new(x,y,z),new(x,y,z-depth),new(x2,y2,z-depth),new(x2,y2,z),normal);
        }
        var mesh=new MeshInstance3D {Mesh=builder.Commit(),MaterialOverride=Surface(color,.95f),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        _landscape.AddChild(mesh);
        return Height;
    }

    private void Tree(float z,float x,float ground,Material leaf,Material bark,float scale)
    {
        var tree=new Node3D {Position=new(x,ground-.15f,z+.35f),Scale=Vector3.One*scale};_landscape.AddChild(tree);
        Disc(tree,new(0,.35f,0),.09f,.7f,bark);
        foreach(var (y,r) in new[]{(.95f,.62f),(1.45f,.48f),(1.85f,.32f)})Cone(tree,new(0,y,0),r,.75f,leaf);
    }

    /// <summary>A toy windmill on the meadow whose sails turn slowly.</summary>
    private void Windmill(Vector3 at)
    {
        var mill=new Node3D {Position=at};_landscape.AddChild(mill);
        var timber=Surface("4a4250",.8f);
        Shaped(mill,Tower,new(0,1.6f,0),new(.85f/.95f,3.2f/2.6f,.85f/.95f),timber);
        Cone(mill,new(0,3.6f,0),.72f,.9f,Surface("d96f4b",.7f));
        // The rotor spins entirely in front of the roof and the raised window.
        Disc(mill,new(0,3.05f,.75f),.11f,.36f,timber).RotationDegrees=new(90,0,0);
        var hub=new Node3D {Position=new(0,3.05f,.93f)};mill.AddChild(hub);
        var sail=Surface("cfc2b0",.85f);
        for(int i=0;i<4;i++)
        {
            var arm=new Node3D {Rotation=new(0,0,i*Mathf.Pi/2)};hub.AddChild(arm);
            Box(arm,new(0,1,0),new(.42f,1.8f,.04f),sail).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        Sphere(hub,Vector3.Zero,Vector3.One*.22f,Surface("f2c158",.4f));
        Box(mill,new(0,2.1f,.8f),new(.3f,.42f,.02f),Unshaded("ffc46b")).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        _drifters.Add((hub,-.55f,0));
    }

    private void Cloud(Vector3 at,float scale,float speed)
    {
        var cloud=new Node3D {Position=at,Scale=Vector3.One*scale};_landscape.AddChild(cloud);
        var puff=Surface("4f4466",1);puff.DisableReceiveShadows=true;
        foreach(var (x,y,r) in new[]{(-1.7f,-.2f,1.1f),(-.5f,.35f,1.55f),(.9f,.15f,1.3f),(2.0f,-.25f,.95f),(.2f,-.45f,1.2f)})
        {
            var ball=Sphere(cloud,new(x,y,0),new(r*2,r*1.6f,r*.6f),puff);ball.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        _drifters.Add((cloud,speed,78));
    }

    /// <summary>A bomb-shaped hot-air balloon: lit fuse on top, a little clay basket below.</summary>
    private void Balloon(Vector3 at,float scale)
    {
        var balloon=new Node3D {Position=at,Scale=Vector3.One*scale};_landscape.AddChild(balloon);
        Sphere(balloon,Vector3.Zero,Vector3.One*2.1f,Surface("34303f",.35f,.15f)).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        Sphere(balloon,new(-.45f,.45f,.75f),new(.42f,.3f,.2f),Surface("fffaf2",.4f)).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        var cap=Box(balloon,new(.32f,.98f,0),new(.42f,.28f,.42f),Surface("f2c158",.35f,.3f));cap.RotationDegrees=new(0,0,-18);
        var fuse=Disc(balloon,new(.48f,1.28f,0),.05f,.42f,Surface("9b6b4a",.8f));fuse.RotationDegrees=new(0,0,-24);
        var spark=Shaped(balloon,()=>PrimitiveTemplates.Get("SphereMesh",("radius",.5f),("height",1),("radial_segments",12),("rings",6)),new(.6f,1.5f,0),Vector3.One*.24f,Unshaded("ffcf63"));_sparks.Add((spark,at.X));
        var rope=Surface("7d5b45",.9f);
        foreach(float x in new[]{-.38f,.38f})
        {
            Disc(balloon,new(x*.85f,-1.45f,0),.018f,.9f,rope).RotationDegrees=new(0,0,x<0?-9:9);
        }
        Disc(balloon,new(0,-2.0f,0),.36f,.36f,Surface("d96f4b",.7f));
        _bobbers.Add((balloon,at,at.X*.37f));
    }

    private void AnimateLandscape(float dt)
    {
        float time=(float)_clock;
        _starfield.Rotation=new(0,0,time*.004f);
        foreach(var (node,speed,span) in _drifters)
        {
            if(span<=0){node.Rotation=new(0,0,node.Rotation.Z+speed*dt);continue;}
            float x=node.Position.X+speed*dt;
            if(x>span/2)x-=span;
            node.Position=node.Position with {X=x};
        }
        foreach(var (node,home,phase) in _bobbers)
        {
            node.Position=home+new Vector3(Mathf.Sin(time*.21f+phase)*.5f,Mathf.Sin(time*.7f+phase)*.28f,0);
            node.Rotation=new(0,0,Mathf.Sin(time*.55f+phase)*.05f);
        }
        // Fuse sparks flicker fast; firefly motes (the small ones) breathe slowly.
        foreach(var (spark,phase) in _sparks)
        {
            bool fuse=spark.Scale.X>.15f;float size=fuse?.22f:.09f;
            spark.Scale=Vector3.One*size*(1+.22f*Mathf.Sin(time*(fuse?17:2.3f)+phase)+(fuse?.12f*Mathf.Sin(time*29):0));
        }
    }
}
