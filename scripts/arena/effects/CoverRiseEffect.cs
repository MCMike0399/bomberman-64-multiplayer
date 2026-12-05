using Godot;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;
namespace BlastCircuit.Arena.Effects;

/// <summary>
/// Returning cover grows out of its cell instead of popping in: it shoots up past its height,
/// squashes back and settles while the white warning motes scatter from its base.
/// Presentation only; authority made the cell solid on the first frame.
/// </summary>
public partial class CoverRiseEffect : Node3D
{
    public const float Duration=.5f;
    private const float Shoot=.26f,Overshoot=.14f;
    private readonly Node3D _cover;
    private readonly List<(MeshInstance3D Mesh,Vector3 Direction)> _motes=[];
    private float _age;
    public float Age=>_age;
    public Node3D Cover=>_cover;

    /// <summary>Cover height as a fraction of its full height <paramref name="age"/> seconds after it returns.</summary>
    public static float Lift(float age)
    {
        if(age>=Duration)return 1;
        if(age<Shoot){float t=age/Shoot;return (1+Overshoot)*(1-(1-t)*(1-t));}
        float settle=(age-Shoot)/(Duration-Shoot);
        return 1+Overshoot*Mathf.Cos(settle*Mathf.Pi*1.5f)*(1-settle);
    }
    private static float Width(float age)=>age<Shoot?Mathf.Lerp(.7f,1/Mathf.Sqrt(1+Overshoot),age/Shoot):1/Mathf.Sqrt(Lift(age));

    public CoverRiseEffect(ArtMaterials art,Node3D cover)
    {
        _cover=cover;
        var white=art.Color(new Color("fff9ec"),.75f,true);
        for(int i=0;i<8;i++)
        {
            float angle=i*Mathf.Tau/8+.3f;
            var mote=Sphere(this,Vector3.Zero,Vector3.One,white);
            mote.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            _motes.Add((mote,new(Mathf.Cos(angle),0,Mathf.Sin(angle))));
        }
        Advance(0);
    }
    public override void _Process(double delta)=>Advance(_age+(float)delta);
    private void Advance(float age)
    {
        _age=age;
        bool coverAlive=IsInstanceValid(_cover);
        if(_age>=Duration+.12f){if(coverAlive)_cover.Scale=Vector3.One;QueueFree();return;}
        if(coverAlive){float width=Width(_age);_cover.Scale=new(width,Mathf.Max(.02f,Lift(_age)),width);}
        // The motes that warned of the cover are shoved out from under it as it rises.
        float spread=1-Mathf.Exp(-_age*9);
        for(int i=0;i<_motes.Count;i++)
        {
            var (mesh,direction)=_motes[i];
            mesh.Position=direction*(.34f+spread*.36f)+Vector3.Up*(.06f+(i%3)*.05f+spread*.12f);
            mesh.Scale=Vector3.One*(.1f+(i%2)*.03f)*(1-Mathf.SmoothStep(.12f,Duration+.12f,_age));
        }
    }
}
