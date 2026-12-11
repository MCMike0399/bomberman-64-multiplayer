using Godot;
using Bomber.Game.Simulation.State;
using static BlastCircuit.Rendering.ArtGeometry;
using BlastCircuit.Rendering;
namespace BlastCircuit.Arena.Models;

/// <summary>Charge, fuse and release animation driven by accepted authoritative bomb state.</summary>
public partial class BombModel : Node3D
{
    // Retain the warm shader variant after the temporary warmup models are freed.
    private static readonly StandardMaterial3D StreakMaterial=new()
    {AlbedoColor=new Color(1,.94f,.75f,.5f),ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,Transparency=BaseMaterial3D.TransparencyEnum.Alpha};
    public const float BaseVisualScale=1.22f;
    private readonly Node3D _shape=new(),_fuseAssembly=new();
    private readonly MeshInstance3D _shell,_spark;
    private readonly ArtMaterials _art;
    private readonly Dictionary<Color,StandardMaterial3D> _nightShells=[];
    private bool _night;
    private Color _shellColor=new("222536");
    private int _pumps=-1;
    private float _size=BaseVisualScale,_targetSize=BaseVisualScale,_pulse,_fuse=2.5f,_clock;
    private bool _remote;
    private float _charge;
    private readonly Node3D _remoteIndicators=new();
    private bool _shot;
    private Vector3 _previous,_shotDirection=Vector3.Forward;
    private readonly Node3D _trail=new();
    public string? CarrierId {get;private set;}
    public int Charge=>Math.Max(0,_pumps);
    public float VisualScale=>_size;
    public BombModel(ArtMaterials art)
    {
        _art=art;AddChild(_shape);
        _shell=Sphere(_shape,new(0,.35f,0),Vector3.One*.7f,art.Toy(new("222536"),.32f));
        _shell.Name="BombShell";
        _shape.AddChild(_fuseAssembly);
        Cylinder(_fuseAssembly,new(0,.69f,0),.09f,.12f,art.Toy(new("ac8b3a"),.35f));
        var fuse=Cylinder(_fuseAssembly,new(.035f,.81f,0),.027f,.2f,art.Toy(new("e7c989")));fuse.RotationDegrees=new(0,0,-24);
        _spark=Sphere(_fuseAssembly,new(.076f,.91f,0),Vector3.One*.1f,art.Toy(new("ffcf51"),.3f,true));
        _shape.AddChild(_remoteIndicators);_remoteIndicators.Visible=false;
        var indicator=art.Toy(new("a9ed69"),.35f,true);
        for(int i=0;i<4;i++)
        {
            float angle=i*Mathf.Pi*.5f;
            Sphere(_remoteIndicators,new(Mathf.Sin(angle)*.342f,.38f,Mathf.Cos(angle)*.342f),Vector3.One*.085f,indicator);
        }
        AddChild(_trail);_trail.Visible=false;
        for(int i=0;i<3;i++)
        {
            var streak=Box(_trail,new((i-1)*.16f,.18f,-.75f-i*.1f),new(.035f,.025f,.45f+i*.15f),StreakMaterial);
            streak.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        }
    }
    private float _releaseLift,_releaseAge;
    private Vector3? _earlyReleaseFront;
    internal void FollowHands(Vector3 socket,float launchY)
    {
        Position=socket;
        _releaseLift=Mathf.Max(0,socket.Y-launchY);
        _releaseAge=0;
    }

    internal void BeginQuickThrow(Vector3 front)
    {
        _earlyReleaseFront=front;
        _releaseAge=0;
        _releaseLift=0;
    }

    // Blend the visual clearance out of the flight target as the throw rises.
    internal Vector3 FlightTarget(Vector3 target,float dt)
    {
        if(_earlyReleaseFront is {} front)
        {
            // Finish scooping outward before turning toward the flight path.
            float rise=Mathf.SmoothStep(.01f,.115f,_releaseAge+dt*.5f);
            float turn=Mathf.SmoothStep(.08f,.16f,_releaseAge);
            var aim=front.Lerp(target,turn);
            aim.Y=Mathf.Lerp(Position.Y,target.Y,rise);
            _releaseAge+=dt;
            if(_releaseAge>=.16f)_earlyReleaseFront=null;
            return aim;
        }
        if(_releaseLift==0)return target;
        float lift=_releaseLift*(1-Mathf.SmoothStep(0,.22f,_releaseAge));
        _releaseAge+=dt;
        if(_releaseAge>=.22f)_releaseLift=0;
        return target+Vector3.Up*lift;
    }

    public bool UpdateState(int pumps,int level,bool red,bool remote,float fuse,string? carrier,int motion=0,string mode="normal",float charge=0)
    {
        if(motion!=(int)BombState.Flying){_releaseLift=0;_earlyReleaseFront=null;}
        bool pumped=_pumps>=0&&pumps>_pumps;
        if(pumped)_pulse=1;
        _pumps=pumps;_remote=remote;_fuse=fuse;CarrierId=carrier;
        _charge=charge;_fuseAssembly.Visible=!remote;
        _shot=motion==1&&carrier is null;_remoteIndicators.Visible=remote;
        _targetSize=Math.Min(2.3f,BaseVisualScale+Math.Max(0,level-1)*.04f+pumps*.32f);
        _shellColor=remote?new("2478e8"):red?new("d82e43"):mode=="bounce"?new("a365ea"):new("222536");
        ApplyShell();
        return pumped;
    }
    public void SetNight(bool night)
    {
        if(_night==night)return;
        _night=night;ApplyShell();
    }
    private void ApplyShell()
    {
        if(!_night){_shell.MaterialOverride=_art.Toy(_shellColor,.32f);return;}
        if(!_nightShells.TryGetValue(_shellColor,out var material))
        {
            // A pale light-driven lacquer rim keeps dark bombs readable on navy
            // water. Duplicate only the bomb material; shared toys retain their finish.
            material=(StandardMaterial3D)_art.Toy(_shellColor,.32f).Duplicate();
            material.Rim=.65f;material.RimTint=.08f;
            _nightShells[_shellColor]=material;
        }
        _shell.MaterialOverride=material;
    }
    public override void _Process(double delta)
    {
        float dt=(float)delta;_clock+=dt;_pulse=Mathf.MoveToward(_pulse,0,dt*3.8f);
        var travel=Position-_previous;travel.Y=0;_previous=Position;
        if(travel.LengthSquared()>.0001f)_shotDirection=travel.Normalized();
        _trail.Visible=_shot;
        _trail.Rotation=new(0,Mathf.Atan2(_shotDirection.X,_shotDirection.Z),0);
        _size=Mathf.Lerp(_size,_targetSize,1-Mathf.Exp(-13*dt));
        float spring=Mathf.Sin(_pulse*Mathf.Pi)*.16f;
        // Carried timed bombs keep burning (remotes wait), so overhead bombs show fuse urgency too.
        float urgency=_remote?0:Mathf.Clamp(1-_fuse/2.5f,0,1);
        float tension=CarrierId!=null?Mathf.Max(.018f+_charge*.06f,urgency*.035f):urgency*.035f;
        float breathing=1+Mathf.Sin(_clock*(CarrierId==null||urgency>.5f?16:5))*tension;
        _shape.Scale=new Vector3(1+spring,1-spring*.65f,1+spring)*_size*breathing;
        _spark.Visible=!_remote;
        _spark.Scale=Vector3.One*.1f*(.8f+Mathf.Sin(_clock*30)*.22f);
    }
}
