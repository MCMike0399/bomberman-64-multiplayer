using Godot;
using BlastCircuit.UI.Menu;
using BlastCircuit.Rendering;
namespace BlastCircuit.UI;

/// <summary>A real raised, lit menu plaque, with a native Button retaining focus and input semantics.</summary>
public partial class ArcadeModeButton : Button
{
    private SubViewport _viewport=null!;
    private Node3D _plaque=null!;
    private StandardMaterial3D _face=null!;
    private float _lift;
    private bool? _lastFocused;
    private bool _lastPressed;
    private bool _lastHover;
    private Node3D? _pointer;
    private string _lastText="";
    private float _settleTime;
    public int RenderRequests {get;private set;}
    private Label3D _title=null!;
    public Color FaceColor {get;set;}=StudioTheme.Clay;
    /// <summary>An optional small line under the title, such as who the mode is for.</summary>
    public string Subtitle {get;set;}="";
    /// <summary>A little lit 3D badge at the plaque's left end.</summary>
    public PlaqueEmblem Emblem {get;set;}
    private Label3D? _subtitle;
    public override void _Ready()
    {
        MouseDefaultCursorShape=CursorShape.PointingHand;
        foreach(var state in new[]{"normal","hover","pressed","focus","disabled"})AddThemeStyleboxOverride(state,new StyleBoxEmpty());
        foreach(var state in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color","font_hover_pressed_color","font_disabled_color"})AddThemeColorOverride(state,new Color(0,0,0,0));
        var container=new RenderSurface();AddChild(container);container.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _viewport=new SubViewport {OwnWorld3D=true,Size=new(680,150),TransparentBg=true,RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};container.SetViewport(_viewport);
        var world=new Node3D();_viewport.AddChild(world);
        world.AddChild(new WorldEnvironment {Environment=new Godot.Environment {AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new Color("f4e5cf"),AmbientLightEnergy=.55f,TonemapMode=Godot.Environment.ToneMapper.Filmic}});
        world.AddChild(new DirectionalLight3D {RotationDegrees=new(-42,-30,0),LightColor=new Color("fff0d8"),LightEnergy=1.6f,ShadowEnabled=true});
        world.AddChild(new DirectionalLight3D {RotationDegrees=new(-20,150,0),LightColor=new Color("c4d3f2"),LightEnergy=.55f});
        var camera=new Camera3D {Position=new(.3f,1.25f,9),Projection=Camera3D.ProjectionType.Orthogonal,Size=Subtitle.Length>0?1.58f:1.8f,Current=true};world.AddChild(camera);camera.LookAt(Vector3.Zero);
        _plaque=new Node3D {RotationDegrees=new(0,-2,0)};world.AddChild(_plaque);
        // An ink backing, a paper rim and a coloured inset face: three separate card layers.
        ArcadeBackdrop.ChamferBox(_plaque,new(0,-.10f,-.18f),new(7.25f,1.20f,.32f),ArcadeBackdrop.Surface("2d2723",.5f));
        ArcadeBackdrop.ChamferBox(_plaque,new(0,0,0),new(7.25f,1.19f,.30f),ArcadeBackdrop.Surface("fbf4e6",.6f),.14f);
        _face=ArcadeBackdrop.Surface("344e88",.45f,.02f);_face.AlbedoColor=FaceColor;_face.EmissionEnabled=true;_face.Emission=Colors.Black;
        ArcadeBackdrop.ChamferBox(_plaque,new(0,.01f,.18f),new(7.0f,.99f,.17f),_face,.12f);
        bool twoLines=Subtitle.Length>0;
        if(Emblem!=PlaqueEmblem.None)BuildEmblem(new(-2.9f,.01f,.4f));
        _title=new Label3D {Text=Text,Font=ArcadeTheme.Display,Position=twoLines?new(-2.28f,.19f,.32f):new(.08f,0,.30f),HorizontalAlignment=twoLines?HorizontalAlignment.Left:HorizontalAlignment.Center,FontSize=twoLines?46:52,PixelSize=.008f,OutlineSize=12,OutlineModulate=StudioTheme.Ink,Modulate=StudioTheme.Paper,NoDepthTest=false,Shaded=false};_plaque.AddChild(_title);
        if(twoLines)
        {
            _subtitle=new Label3D {Text=Subtitle,Font=ArcadeTheme.Body,Position=new(-2.26f,-.18f,.32f),HorizontalAlignment=HorizontalAlignment.Left,FontSize=27,PixelSize=.008f,OutlineSize=4,OutlineModulate=new Color(StudioTheme.Ink,.65f),Modulate=StudioTheme.Paper,NoDepthTest=false,Shaded=false};
            _plaque.AddChild(_subtitle);
            _pointer=new Node3D {Position=new(3.07f,.04f,.35f)};
            _plaque.AddChild(_pointer);
            var ink=ArcadeBackdrop.Surface("422634");
            foreach(int side in new[]{-1,1})
                ArcadeBackdrop.ChamferBox(_pointer,new(0,side*.087f,0),new(.29f,.105f,.075f),ink,.024f)
                    .RotationDegrees=new(0,0,-side*42);
        }
    }
    /// <summary>Each mode has its own enamel badge on the end of the key.</summary>
    private void BuildEmblem(Vector3 at)
    {
        var badge=new Node3D {Position=at,Scale=Vector3.One*.58f};_plaque.AddChild(badge);
        ArcadeBackdrop.Cylinder(badge,new(0,0,-.1f),.65f,.25f,ArcadeBackdrop.Surface("fbf4e6",.6f)).RotationDegrees=new(90,0,0);
        switch(Emblem)
        {
            case PlaqueEmblem.Bomb:
                ArcadeBackdrop.Sphere(badge,new(0,-.04f,.25f),Vector3.One*.78f,ArcadeBackdrop.Surface("34303f",.3f,.15f));
                ArcadeBackdrop.Sphere(badge,new(-.15f,.12f,.58f),new(.16f,.12f,.08f),ArcadeBackdrop.Surface("fffaf2",.4f));
                ArcadeBackdrop.Box(badge,new(.2f,.36f,.25f),new(.2f,.14f,.2f),ArcadeBackdrop.Surface("f2c158",.35f,.3f)).RotationDegrees=new(0,0,-30);
                ArcadeBackdrop.Sphere(badge,new(.34f,.52f,.3f),Vector3.One*.17f,new StandardMaterial3D {AlbedoColor=new Color("ffcf63"),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded});
                break;
            case PlaqueEmblem.Globe:
                ArcadeBackdrop.Sphere(badge,new(0,0,.25f),Vector3.One*.8f,ArcadeBackdrop.Surface("5294b8",.5f));
                foreach(var (x,y,s) in new[]{(-.14f,.12f,.3f),(.17f,-.12f,.24f),(.05f,.24f,.16f)})
                    ArcadeBackdrop.Sphere(badge,new(x,y,.5f),new(s,s*.7f,.12f),ArcadeBackdrop.Surface("8ac971",.6f));
                var ring=new MeshInstance3D {Mesh=PrimitiveTemplates.Get("TorusMesh",("inner_radius",.32f),("outer_radius",.42f),("rings",24),("ring_segments",8)),MaterialOverride=ArcadeBackdrop.Surface("f2c158",.35f,.3f),
                    Position=new(0,0,.25f),Scale=new(1.45f,1.45f,1.45f),RotationDegrees=new(70,0,-24)};
                badge.AddChild(ring);
                break;
            case PlaqueEmblem.Mallet:
                var mallet=new Node3D {RotationDegrees=new(0,0,-36)};
                badge.AddChild(mallet);
                ArcadeBackdrop.ChamferBox(mallet,new(0,-.11f,.24f),new(.16f,.79f,.17f),ArcadeBackdrop.Surface("a45235"),.04f);
                ArcadeBackdrop.ChamferBox(mallet,new(0,.23f,.28f),new(.81f,.34f,.29f),ArcadeBackdrop.Surface("39364e"),.055f);
                ArcadeBackdrop.ChamferBox(mallet,new(-.29f,.23f,.28f),new(.095f,.37f,.31f),ArcadeBackdrop.Surface("f6b64c"),.022f);
                break;
            case PlaqueEmblem.Star:
                badge.AddChild(new MeshInstance3D {Mesh=StarMesh(.5f,.22f,.16f),MaterialOverride=ArcadeBackdrop.Surface("f2c158",.35f,.3f),Position=new(0,-.02f,.22f)});
                break;
        }
    }
    private static ArrayMesh StarMesh(float outer,float inner,float depth)
    {
        var builder=new SurfaceTool();builder.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Point(int i,float z){float a=Mathf.Pi/2+i*Mathf.Pi/5,r=i%2==0?outer:inner;return new(Mathf.Cos(a)*r,Mathf.Sin(a)*r,z);}
        for(int i=0;i<10;i++)
        {
            var a=Point(i,depth);var b=Point(i+1,depth);var front=new Vector3(0,0,depth+.08f);
            // Godot front faces are clockwise from the viewer: centre, next point, this point.
            var n=(b-front).Cross(a-front).Normalized();
            foreach(var v in new[]{front,b,a}){builder.SetNormal(n);builder.AddVertex(v);}
            var a0=Point(i,0);var b0=Point(i+1,0);var side=(b-a).Cross(a0-a).Normalized();
            foreach(var v in new[]{a,b,b0,a,b0,a0}){builder.SetNormal(side);builder.AddVertex(v);}
        }
        return builder.Commit();
    }
    public override void _Process(double delta)
    {
        if(!IsVisibleInTree()||_plaque==null)return;
        bool focused=HasFocus()&&!Disabled;
        bool hover=IsHovered()&&!Disabled;
        if(_lastFocused!=focused||_lastHover!=hover||_lastPressed!=ButtonPressed||_lastText!=Text)
        {_lastFocused=focused;_lastHover=hover;_lastPressed=ButtonPressed;_lastText=Text;_settleTime=0;}
        else if(_settleTime>=1)return;
        _settleTime+=(float)delta;
        _title.Text=Text;
        float target=ButtonPressed?-.08f:focused?.085f:hover?.045f:0;
        _lift=Mathf.Lerp(_lift,target,1-Mathf.Exp(-(float)delta*14));
        _plaque.Position=new(0,_lift,_lift*1.8f);_plaque.RotationDegrees=new(focused?-2:0,focused?-4:-2,0);
        var face=Disabled?StudioTheme.Line:focused?StudioTheme.Butter:hover?FaceColor.Lightened(.13f):FaceColor;
        _face.AlbedoColor=_face.AlbedoColor.Lerp(face,1-Mathf.Exp(-(float)delta*12));
        // A little warm emission keeps the lit face butter instead of olive under the cool rim light.
        _face.Emission=_face.Emission.Lerp(focused?new Color("8a5a14"):Colors.Black,1-Mathf.Exp(-(float)delta*12));
        // Focus lights the face butter and flips the lettering to ink, matching the 2D keys.
        _title.OutlineSize=focused?0:12;
        _title.Modulate=focused?StudioTheme.Ink:StudioTheme.Paper;
        if(_subtitle!=null)
        {
            _subtitle.Modulate=focused?StudioTheme.Ink:StudioTheme.Paper;
            _subtitle.OutlineSize=focused?0:4;
            _pointer!.Visible=focused;
        }
        _viewport.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
        RenderRequests++;
    }
}

public enum PlaqueEmblem {None,Bomb,Globe,Star,Mallet}
