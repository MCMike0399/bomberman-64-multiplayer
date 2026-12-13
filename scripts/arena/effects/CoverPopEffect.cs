using Godot;
using BlastCircuit.Arena.Models;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;
namespace BlastCircuit.Arena.Effects;

/// <summary>The returning block presses its occupant flat against its upper face.</summary>
public partial class CoverPopEffect : Node3D
{
    private const float Impact=.16f,PuffAt=.82f,Lifetime=1.3f;
    private readonly Node3D _press=new();
    private readonly List<(MeshInstance3D Mesh,Vector3 Direction)> _dust=[];
    private readonly Vector3 _start;
    private readonly float _top,_yaw,_riseAge;
    public float Age {get;private set;}
    public BomberModel Puppet {get;}

    public CoverPopEffect(ArtMaterials art,Color suit,float yaw,Vector3 start,float top,float riseAge)
    {
        _start=start;_top=top;_yaw=yaw;_riseAge=riseAge;
        AddChild(_press);Puppet=new BomberModel(art,suit,"");_press.AddChild(Puppet);
        var white=art.Color(new Color("fff9ec"),.75f,true);
        for(int i=0;i<10;i++)
        {
            float angle=i*Mathf.Tau/10;
            var mote=Sphere(this,Vector3.Zero,Vector3.One,white);
            mote.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            _dust.Add((mote,new(Mathf.Cos(angle),.25f+i%3*.18f,Mathf.Sin(angle))));
        }
        Pose();
    }

    public override void _Process(double delta)
    {
        Age+=(float)delta;
        if(Age>=Lifetime){QueueFree();return;}
        Pose();
    }

    private void Pose()
    {
        // A late death event still gets the full impact, even if the block has settled.
        float top=_top*CoverRiseEffect.Lift(_riseAge+Age);
        float turn=Mathf.SmoothStep(0,Impact,Age);
        float press=Mathf.SmoothStep(.06f,Impact,Age);
        float elapsed=Mathf.Max(0,Age-Impact);
        float recoil=Mathf.Sin(elapsed*27)*Mathf.Exp(-elapsed*9);
        float fade=Mathf.SmoothStep(PuffAt,PuffAt+.13f,Age);
        float width=1+press*.32f-recoil*.18f;
        _press.Scale=new Vector3(width,1-press*.88f+recoil*.1f,1+press*.12f)*(1-.95f*fade);
        var offset=_start.Lerp(Vector3.Zero,turn);
        _press.Position=new(offset.X,Mathf.Max(offset.Y,top)+.055f*turn,offset.Z);
        // Tip the toy onto its back about its middle before compressing along world Y.
        Puppet.Rotation=new(-Mathf.Pi*.5f*turn,Mathf.LerpAngle(_yaw,0,turn),0);
        Puppet.Position=(Vector3.Up*(1-turn)-Puppet.Basis.Y)*.82f;
        Puppet.AnimateCrush(Age);
        Puppet.Visible=fade<1;
        float puff=(Age-PuffAt)/(Lifetime-PuffAt);
        foreach(var (mesh,direction) in _dust)
        {
            mesh.Visible=puff>=0;
            if(!mesh.Visible)continue;
            float spread=1-Mathf.Exp(-puff*5);
            mesh.Position=Vector3.Up*top+direction*(.16f+.66f*spread);
            mesh.Scale=Vector3.One*(.17f+.32f*spread)*(1-puff*puff);
        }
    }
}
