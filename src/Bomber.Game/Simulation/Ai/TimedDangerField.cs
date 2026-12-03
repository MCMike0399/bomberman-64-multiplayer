using System.Numerics;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

namespace Bomber.Game.Simulation.Ai;

/// <summary>Conservative time intervals from visible fuses, chain reactions and existing blast zones.
/// Multiple intervals in one cell are merged; this can reject a safe timing gap but cannot invent one.</summary>
internal sealed class TimedDangerField
{
    private readonly NavigationGraph _graph;
    private readonly StageLayout _stage;
    public float[] Begins {get;}
    public float[] Ends {get;}
    public string?[] BombOwners {get;}
    // Commandable remotes form a separate layer: only their owner decides when they
    // fire, so the owner does not flee its own waiting remote. Chained, meteor-struck
    // and forced remotes are ordinary timed threats in the main layer.
    private readonly float[] _remoteEnds;
    private readonly string?[] _remoteOwners;
    private const string SharedRemote="\0shared";
    private float[] _times=new float[64];
    /// <summary>Visible weather forecast: wind displacement speed after the given number of seconds.</summary>
    public Func<float,Vector2>? Wind {get;set;}
    public TimedDangerField(NavigationGraph graph,StageLayout stage)
    { _graph=graph;_stage=stage;Begins=new float[graph.Count];Ends=new float[graph.Count];BombOwners=new string?[graph.Count];_remoteEnds=new float[graph.Count];_remoteOwners=new string?[graph.Count];Clear(); }
    private void Clear(){Array.Fill(Begins,float.PositiveInfinity);Array.Fill(Ends,float.NegativeInfinity);Array.Clear(BombOwners);Array.Fill(_remoteEnds,float.NegativeInfinity);Array.Clear(_remoteOwners);}
    /// <summary>Safety for any observer: every visible threat, including all waiting remotes.</summary>
    public bool Safe(int cell,float enter,float leave) => Safe(cell,enter,leave,null);
    /// <summary>Safety for <paramref name="viewer"/>, who controls its own waiting remotes.</summary>
    public bool Safe(int cell,float enter,float leave,string? viewer)
    {
        if(!(leave<Begins[cell]||enter>Ends[cell]))return false;
        return !RemoteApplies(cell,viewer)||leave<RemoteBegin||enter>_remoteEnds[cell];
    }
    private const float RemoteBegin=.65f;
    private const float BlastClearance=.45f;
    private const float MovementPerTick=BlastSession.OrdinaryPlayerSpeed/30;
    /// <summary>Earliest visible threat to <paramref name="viewer"/> in a cell.</summary>
    public float Begin(int cell,string? viewer) => RemoteApplies(cell,viewer)?Math.Min(Begins[cell],RemoteBegin):Begins[cell];
    /// <summary>Latest visible threat to <paramref name="viewer"/> in a cell.</summary>
    public float End(int cell,string? viewer) => RemoteApplies(cell,viewer)?Math.Max(Ends[cell],_remoteEnds[cell]):Ends[cell];
    private bool RemoteApplies(int cell,string? viewer) => _remoteOwners[cell] is {} owner&&(viewer is null||owner!=viewer);

    public void AddClosingCell(int cell, float begins)
    {
        Begins[cell] = Math.Min(Begins[cell], begins);
        Ends[cell] = float.PositiveInfinity;
    }

    public void Build(SoftBlockGrid soft,IReadOnlyList<BlastBomb> bombs,IReadOnlyList<BlastHazard> hazards,IReadOnlyList<BlastMeteor>? meteors=null,BlastBomb? detonate=null)
    {
        Clear();
        if(_times.Length<bombs.Count){Array.Resize(ref _times,Math.Max(bombs.Count,_times.Length*2));Array.Resize(ref _exclusive,_times.Length);}
        // First pass: a waiting remote fires only when its owner commands it, so seed it as
        // never. Anything that still reaches it (a visible fuse, a meteor) is an external
        // trigger, and then it is an ordinary timed threat to its owner as well.
        for(int i=0;i<bombs.Count;i++)
        {
            var b=bombs[i];bool live=!b.Exploded&&b.State!=BombState.Carried;
            _exclusive[i]=live&&b.IsRemote&&b.State==BombState.Resting&&!ReferenceEquals(b,detonate);
            _times[i]=!live||_exclusive[i]?float.PositiveInfinity:b.IsRemote?RemoteBegin:Math.Max(0,b.FuseTimer);
            if(ReferenceEquals(b,detonate)&&live)_times[i]=0;
            int cell=_graph.Cell(b.X,b.Z,Height(b));
            if(!b.Exploded&&b.State==BombState.Resting&&cell>=0)BombOwners[cell]=b.OwnerId??"unknown";
        }
        // Published impacts can ignite ordinary or remote bombs before their own fuse.
        if(meteors is not null)foreach(var meteor in meteors)
            for(int i=0;i<bombs.Count;i++)
            {
                var bomb=bombs[i];if(bomb.Exploded||bomb.State==BombState.Carried)continue;
                if(BlastGeometry.Contains(_stage,soft,meteor.X,_stage.SurfaceAt(meteor.X,meteor.Z),meteor.Z,BlastStages.MeteorBlastRadius+.5f,bomb.X,Height(bomb),bomb.Z,true))
                    _times[i]=Math.Min(_times[i],Math.Max(0,meteor.Remaining-.15f));
            }
        Propagate(soft,bombs);
        // A remote another owner's waiting remote can ignite fires whenever that rival
        // chooses; only remotes nothing else can set off stay exclusive to their owner.
        for(int i=0;i<bombs.Count;i++)if(_exclusive[i])
        {
            if(float.IsFinite(_times[i])){_exclusive[i]=false;continue;}
            for(int j=0;j<bombs.Count&&_exclusive[i];j++)
                if(j!=i&&bombs[j].IsRemote&&!bombs[j].Exploded&&bombs[j].State==BombState.Resting&&bombs[j].OwnerId!=bombs[i].OwnerId&&
                    BlastGeometry.Contains(_stage,soft,bombs[j].X,Height(bombs[j]),bombs[j].Z,bombs[j].BlastRadius+.5f,bombs[i].X,Height(bombs[i]),bombs[i].Z,true))
                    _exclusive[i]=false;
        }
        // Second pass: every waiting remote may fire from .65 s for observers in general,
        // conservatively igniting what it reaches, as before.
        for(int i=0;i<bombs.Count;i++)if(bombs[i].IsRemote&&!bombs[i].Exploded&&bombs[i].State==BombState.Resting)_times[i]=Math.Min(_times[i],RemoteBegin);
        Propagate(soft,bombs);
        for(int i=0;i<bombs.Count;i++)if(float.IsFinite(_times[i]))
        {
            var b=bombs[i];float time=_times[i];
            // A proposed remote command destroys cover before recursive chains
            // and lingering hazards. Its time-zero forecast cannot rely on that
            // cover as a shield; permanent terrain still blocks every sphere.
            bool ignoreSoftCover=b.IsRed||detonate is not null;
            if(_exclusive[i]&&time>=RemoteBegin)
            {
                _remoteOwner=b.OwnerId??"unknown";
                AddSphere(soft,b.X,Height(b),b.Z,b.BlastRadius,ignoreSoftCover,time,4,remote:true);
                _remoteOwner=null;
            }
            else AddSphere(soft,b.X,Height(b),b.Z,b.BlastRadius,ignoreSoftCover,time,b.IsRemote?4:time+.55f);
            // Gusts push resting bombs across the snow. Cover the forecast drift
            // path until detonation; players or bombs can stop it anywhere along it.
            if(Wind is not null&&b.State is BombState.Resting or BombState.Rolling)AddDrift(soft,b,time);
            // A thrown bomb's arc is visible: forecast its touchdown over static scenery.
            if(b.State==BombState.Flying&&!b.IsBouncy)AddLanding(soft,b,time);
            // Moving bombs are uncertain. Cover both their visible position and short velocity projection.
            if(b.State is BombState.Rolling or BombState.Flying)
            {
                // A kicked bomb keeps rolling until something stops it; fleeing along
                // its line gets the bot knocked down beside its own blast.
                bool rolling=b.State==BombState.Rolling;
                if(rolling)AddRollImpact(soft,b);
                float horizon=Math.Min(time,rolling&&!b.IsBouncy?2f:.6f);float vx=b.State==BombState.Flying?b.FlyVX:b.VX,vz=b.State==BombState.Flying?b.FlyVZ:b.VZ;
                for(float t=.2f;t<=horizon+.01f;t+=.2f)
                {
                    float x=b.X+vx*t,z=b.Z+vz*t;
                    int along=_graph.Cell(x,z,Height(b));
                    if(along<0)break;
                    if(rolling&&!b.IsBouncy&&(!_graph.Walkable[along]||soft.IsAlive((int)MathF.Floor(x),(int)MathF.Floor(z))))break;

                    // Ricochets can reverse direction at stone; cover the reflected side as well.
                    if(b.IsBouncy)AddSphere(soft,b.X-vx*t,b.State==BombState.Flying?b.FlyY:_stage.SurfaceAt(b.X-vx*t,b.Z-vz*t,Height(b)),b.Z-vz*t,b.BlastRadius,b.IsRed,Math.Max(0,time-.15f),time+.65f);
                    if(b.State==BombState.Flying)AddSphere(soft,x,b.FlyY,z,b.BlastRadius,b.IsRed,Math.Max(0,time-.15f),time+.65f);
                    AddSphere(soft,x,_stage.SurfaceAt(x,z,Height(b)),z,b.BlastRadius,b.IsRed,Math.Max(0,time-.15f),time+.65f);
                }
            }
        }
        if(meteors is not null)foreach(var m in meteors)AddSphere(soft,m.X,_stage.SurfaceAt(m.X,m.Z),m.Z,BlastStages.MeteorBlastRadius,false,Math.Max(0,m.Remaining-.15f),m.Remaining+.55f);
        // Leave room to steer from off-center while damage is already active.
        foreach(var h in hazards)AddSphere(soft,h.X,h.Y,h.Z,h.Radius,h.IsRed,0,h.LifeTimer+.1f,
            clearance:BlastGeometry.PlayerRadius+MovementPerTick);
    }
    /// <summary>A visible short fuse can trigger a longer fuse; propagate until the earliest chain time stabilizes.
    /// Soft cover may disappear before another detonation: future threats conservatively retain stone cover only.</summary>
    private void Propagate(SoftBlockGrid soft,IReadOnlyList<BlastBomb> bombs)
    {
        for(int pass=0;pass<bombs.Count;pass++)
        {
            bool changed=false;
            for(int i=0;i<bombs.Count;i++)if(float.IsFinite(_times[i]))
                for(int j=0;j<bombs.Count;j++)if(_times[j]>_times[i]&&bombs[j].State!=BombState.Carried&&!bombs[j].Exploded)
                {
                    var a=bombs[i];var b=bombs[j];
                    if(BlastGeometry.Contains(_stage,soft,a.X,Height(a),a.Z,a.BlastRadius+.5f,b.X,Height(b),b.Z,true))
                    {_times[j]=_times[i];changed=true;}
                }
            if(!changed)break;
        }
    }
    private bool[] _exclusive=new bool[64];
    /// <summary>Lobbed bombs land on heads (a two-second knockdown) and burst where they land.
    /// Depending on the release's carried-fuse rules a late throw may wait until shortly
    /// after touchdown, so cover both the fuse and touchdown-plus-.4-second readings.</summary>
    private void AddLanding(SoftBlockGrid soft,BlastBomb b,float time)
    {
        // Delegates are created once and read the flight height and cover from fields.
        _flightSoft=soft;
        _flightSurface??=(x,z)=>_stage.SurfaceAt(x,z,_flightY);
        _flightKind??=(x,z)=>_stage.AtHeight(x,z,_flightY).Kind;
        _flightCover??=(x,z)=>_flightSoft!.IsAlive(x,z);
        _flightObstacle??=(x,z)=>_stage.At(x,z).ObstacleHeight??BombThrowRules.PillarHeight;
        var position=new Vector3(b.X,b.FlyY,b.Z);var velocity=new Vector3(b.FlyVX,b.FlyVY,b.FlyVZ);
        for(int tick=1;tick<150;tick++)
        {
            float t=tick*BombThrowRules.SimulationStep;
            var wind=_stage.Id==BlastStages.BlizzardBattle&&Wind is not null?Wind(t):Vector2.Zero;
            _flightY=position.Y;
            var flight=BlizzardRules.AdvanceFlight(position,velocity,BombThrowRules.SimulationStep,wind,_flightSurface,_flightKind,_flightCover,false,b.GravityScale,_stage);
            position=flight.Position;velocity=flight.Velocity;
            float floor=BombThrowRules.LandingHeight(position.X,position.Z,_flightSurface,_flightKind,_flightCover,_flightObstacle,_stage.SoftBlockHeight);
            if(position.Y>floor)continue;
            if(position.X<0||position.Z<0||position.X>=_stage.Width||position.Z>=_stage.Height)return;
            AddSphere(soft,position.X,floor,position.Z,.95f,true,Math.Max(0,t-.25f),t+.15f,impact:true);
            float burst=t+ThrownLandingFuse;
            AddSphere(soft,position.X,floor,position.Z,b.BlastRadius,b.IsRed,Math.Max(0,Math.Min(time,burst)-.15f),Math.Max(time,burst)+.55f);
            return;
        }
    }
    private float _flightY;
    private SoftBlockGrid? _flightSoft;
    private Func<float,float,float>? _flightSurface;
    private Func<int,int,CellKind>? _flightKind;
    private Func<int,int,bool>? _flightCover;
    private Func<int,int,float>? _flightObstacle;
    private const float ThrownLandingFuse=.4f;
    /// <summary>Impact knocks a body down for over a second. A kick covers more than two
    /// cells in a fifth of a second, so sample its path at sub-cell spacing from now.</summary>
    private void AddRollImpact(SoftBlockGrid soft,BlastBomb b)
    {
        float speed=MathF.Sqrt(b.VX*b.VX+b.VZ*b.VZ);
        if(speed<.01f)return;
        float y=Height(b),step=.4f/speed;
        for(float t=0;t<=1.2f;t+=step)
        {
            float x=b.X+b.VX*t,z=b.Z+b.VZ*t;
            int cell=_graph.Cell(x,z,y);
            if(cell<0||!b.IsBouncy&&(!_graph.Walkable[cell]||soft.IsAlive((int)MathF.Floor(x),(int)MathF.Floor(z))))break;
            AddSphere(soft,x,_stage.SurfaceAt(x,z,y),z,.95f,true,Math.Max(0,t-.3f),t+.2f,impact:true);
        }
    }
    /// <summary>Immediate impact threat along the lane a kicked bomb would roll.</summary>
    public void AddKickLane(SoftBlockGrid soft,BlastBomb bomb,float dx,float dz)
    {
        float y=Height(bomb);
        for(float along=.5f;along<=KickLaneCells;along+=.5f)
        {
            float x=bomb.X+dx*along,z=bomb.Z+dz*along;
            int cell=_graph.Cell(x,z,y);
            if(cell<0||!_graph.Walkable[cell]||soft.IsAlive((int)MathF.Floor(x),(int)MathF.Floor(z)))break;
            // The kick can arrive while the player's last movement input is still held.
            AddSphere(soft,x,y,z,.95f+MovementPerTick,true,0,KickWindow,impact:true);
        }
    }
    private const float KickLaneCells=7,KickWindow=.8f;
    public void AddHypothetical(SoftBlockGrid soft,BlastBomb bomb,float reactionMargin)
    {AddSphere(soft,bomb.X,Height(bomb),bomb.Z,bomb.BlastRadius,bomb.IsRed,Math.Max(0,bomb.FuseTimer-reactionMargin),bomb.FuseTimer+.55f);}
    private void AddDrift(SoftBlockGrid soft,BlastBomb b,float time)
    {
        float x=b.X,z=b.Z,y=Height(b),horizon=Math.Min(b.IsRemote?2:time,4),covered=0;
        if(_stage.Id==BlastStages.InTheGutter&&y>.05f)return;
        const float step=.1f;
        for(float t=0;t<horizon;t+=step)
        {
            var wind=Wind!(t);
            if(wind==Vector2.Zero)continue;
            float nx=x+wind.X*step,nz=z+wind.Y*step;
            int cell=_graph.Cell(nx,nz,y);
            if(cell<0||!_graph.Walkable[cell]||Math.Abs(_graph.Height[cell]-y)>.3f||soft.IsAlive((int)MathF.Floor(nx),(int)MathF.Floor(nz)))break;
            covered+=MathF.Abs(nx-x)+MathF.Abs(nz-z);x=nx;z=nz;
            if(covered<.3f)continue;
            covered=0;AddSphere(soft,x,y,z,b.BlastRadius,b.IsRed,Math.Max(0,time-.15f),b.IsRemote?4:time+.55f);
        }
        AddSphere(soft,x,y,z,b.BlastRadius,b.IsRed,Math.Max(0,time-.15f),b.IsRemote?4:time+.55f);
    }
    private float Height(BlastBomb b)=>b.State==BombState.Flying?b.FlyY:b.State==BombState.Resting?b.LandingY??_stage.SurfaceAt(b.X,b.Z,b.Tier):_stage.SurfaceAt(b.X,b.Z,b.Tier);
    private string? _remoteOwner;
    private void AddSphere(SoftBlockGrid soft,float x,float y,float z,float radius,bool red,float begin,float end,
        bool remote=false,bool impact=false,float clearance=BlastClearance)
    {
        float reach = impact ? radius : radius + clearance;
        int minX=Math.Max(0,(int)MathF.Ceiling(x-reach-.5f)),maxX=Math.Min(_stage.Width-1,(int)MathF.Floor(x+reach-.5f));
        int minZ=Math.Max(0,(int)MathF.Ceiling(z-reach-.5f)),maxZ=Math.Min(_stage.Height-1,(int)MathF.Floor(z+reach-.5f));
        for(int cz=minZ;cz<=maxZ;cz++)for(int cx=minX;cx<=maxX;cx++)
        {
            for(int cell=cz*_graph.Width+cx;cell<_graph.Count;cell+=_stage.Width*_stage.Height)
            {
                if(!_graph.Walkable[cell])continue;
                float floor = _graph.Height[cell];
                bool threatened = impact
                    ? BlastGeometry.IncludesPlayerCenterline(_stage,soft,x,y,z,radius,cx+.5f,floor,cz+.5f,true)
                    : BlastGeometry.ThreatensPlayer(_stage,soft,x,y,z,radius,cx+.5f,floor,cz+.5f,clearance,red||begin>0);
                if(threatened)
                {
                    if(remote)
                    {
                        _remoteOwners[cell]=_remoteOwners[cell] is null||_remoteOwners[cell]==_remoteOwner?_remoteOwner:SharedRemote;
                        _remoteEnds[cell]=Math.Max(_remoteEnds[cell],end);
                    }
                    else {Begins[cell]=Math.Min(Begins[cell],begin);Ends[cell]=Math.Max(Ends[cell],end);}
                }
            }
        }
    }
}
