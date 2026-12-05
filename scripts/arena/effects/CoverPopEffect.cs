using Godot;
using BlastCircuit.Arena.Models;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;
namespace BlastCircuit.Arena.Effects;

/// <summary>
/// Returning-cover elimination gag: the stand-in is shoved up on top of the rising cover,
/// teeters there for an "uh-oh" beat, is corked off into the sky spinning and twinkles out
/// as a star. Presentation only; authority already eliminated the real player.
/// </summary>
public partial class CoverPopEffect : Node3D
{
    public const float CrouchAt=.72f,LaunchAt=.84f,TwinkleAt=1.5f,Lifetime=2.05f;
    private const int BurstCount=10,SparkleCount=6;
    private static readonly Color StarColor=new("fff6c8");
    private static StandardMaterial3D? _starMaterial;
    private readonly Node3D _mover=new(),_star=new();
    private readonly BomberModel _puppet;
    private readonly List<(MeshInstance3D Mesh,Vector3 Velocity)> _burst=[],_sparkles=[];
    private readonly Vector3 _start;
    private readonly float _top,_yaw;
    private float _age;
    public float Age=>_age;
    public BomberModel Puppet=>_puppet;
    public Vector3 PuppetOffset=>_mover.Position;
    public bool Twinkling=>_star.Visible;

    /// <param name="start">Accepted death point relative to the returning cover's base.</param>
    /// <param name="top">Full rendered cover height.</param>
    /// <param name="age">Seconds since the cover began to return, so the ride matches its rise.</param>
    public CoverPopEffect(ArtMaterials art,Color suit,float yaw,Vector3 start,float top,float age=0)
    {
        _start=start;_top=top;_yaw=yaw;
        AddChild(_mover);_puppet=new BomberModel(art,suit,"");_mover.AddChild(_puppet);
        var white=art.Color(new Color("fff9ec"),.75f,true);
        for(int i=0;i<BurstCount;i++)
        {
            float angle=i*Mathf.Tau/BurstCount;
            var mote=Sphere(this,Vector3.Zero,Vector3.One,white);
            mote.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;mote.Visible=false;
            _burst.Add((mote,new(Mathf.Cos(angle)*(.9f+i%3*.2f),.35f+i%2*.3f,Mathf.Sin(angle)*(.9f+i%3*.2f))));
        }
        // A four-point glint: two crossed streaks turned to face the camera each frame.
        // Emission past 1 blooms, so the glint still reads against pale sandstone.
        _starMaterial??=new StandardMaterial3D
        {
            AlbedoColor=StarColor,EmissionEnabled=true,Emission=StarColor,EmissionEnergyMultiplier=3,NoDepthTest=true
        };
        AddChild(_star);_star.Visible=false;
        foreach(var shape in new[]{new Vector3(1,.16f,.04f),new Vector3(.16f,1,.04f)})
        {
            var streak=Sphere(_star,Vector3.Zero,shape,_starMaterial);
            streak.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
        for(int i=0;i<SparkleCount;i++)
        {
            float angle=i*Mathf.Tau/SparkleCount;
            var spark=Sphere(this,Vector3.Zero,Vector3.One,_starMaterial);
            spark.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;spark.Visible=false;
            _sparkles.Add((spark,new(Mathf.Cos(angle),Mathf.Sin(angle),0)));
        }
        Advance(age);
    }
    public override void _Process(double delta)=>Advance(_age+(float)delta);

    /// <summary>Puppet offset from the cover base during the flight, <paramref name="flight"/> seconds after launch.</summary>
    private Vector3 Flight(float flight)=>new(Mathf.Sin(flight*5)*.12f,_top+5.2f*flight-1.4f*flight*flight,-flight*(.6f+2.2f*flight));

    private void Advance(float age)
    {
        _age=age;
        if(_age>=Lifetime){QueueFree();return;}
        float rise=Mathf.Clamp(_age/CoverRiseEffect.Duration,0,1);
        float crouch=Mathf.SmoothStep(CrouchAt,LaunchAt,_age)*(_age<LaunchAt?1:0);
        if(_age<LaunchAt)
        {
            // Riding the cover up, sliding onto its middle, then teetering before the spring.
            var center=new Vector3(0,_top*CoverRiseEffect.Lift(_age),0);
            var ride=new Vector3(_start.X,Mathf.Max(_start.Y,center.Y),_start.Z).Lerp(center,Mathf.SmoothStep(0,1,rise));
            float teeter=_age>CoverRiseEffect.Duration?Mathf.Sin((_age-CoverRiseEffect.Duration)*24)*(1-crouch):0;
            _mover.Position=ride;
            _mover.Rotation=new(0,_yaw,teeter*.16f);
            _mover.Scale=new(1+crouch*.18f,1-crouch*.3f,1+crouch*.18f);
        }
        else
        {
            float flight=_age-LaunchAt,shrink=Mathf.SmoothStep(0,TwinkleAt-LaunchAt,flight);
            _mover.Position=Flight(flight);
            _mover.Rotation=new(flight*3.5f,_yaw+flight*16,flight*2);
            // Stretched by the spring, then dwindling into the distance.
            float stretch=Mathf.Exp(-flight*9);
            _mover.Scale=new Vector3(1-stretch*.2f,1+stretch*.35f,1-stretch*.2f)*Mathf.Max(.02f,1-shrink*.95f);
        }
        _mover.Visible=_age<TwinkleAt;
        _puppet.AnimateCoverPop(_age,LaunchAt);
        float pop=_age-LaunchAt;
        foreach(var (mesh,velocity) in _burst)
        {
            mesh.Visible=pop>=0&&pop<.5f;if(!mesh.Visible)continue;
            float spread=1-Mathf.Exp(-pop*8);
            mesh.Position=new Vector3(0,_top+.05f,0)+velocity*spread*.5f;
            mesh.Scale=Vector3.One*(.11f+.07f*spread)*(1-pop/.5f);
        }
        // The star glints where the stand-in vanished, flares and winks out.
        float glint=(_age-TwinkleAt)/(Lifetime-TwinkleAt);
        _star.Visible=glint>=0&&glint<1;
        var apex=Flight(TwinkleAt-LaunchAt);
        if(_star.Visible)
        {
            float flash=glint<.2f?glint/.2f:1-Mathf.SmoothStep(.2f,1,glint);
            _star.Position=apex;
            if(IsInsideTree()&&GetViewport().GetCamera3D() is {} camera)
            {
                _star.LookAt(camera.GlobalPosition,camera.GlobalBasis.Y);
                _star.RotateObjectLocal(Vector3.Back,glint*Mathf.Pi*.5f);
            }
            _star.Scale=Vector3.One*(.2f+.9f*flash);
        }
        foreach(var (mesh,direction) in _sparkles)
        {
            mesh.Visible=_star.Visible&&glint>.1f;if(!mesh.Visible)continue;
            float spread=1-Mathf.Exp(-(glint-.1f)*5);
            mesh.Position=apex+direction*(.25f+.5f*spread);
            mesh.Scale=Vector3.One*.1f*(1-glint);
        }
    }
}
