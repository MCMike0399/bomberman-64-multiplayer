using Godot;
using System.Text.Json;
using BlastCircuit.Arena.Stages;
using Bomber.Game.Simulation.Stages;
using BlastCircuit.Rendering;
namespace BlastCircuit.Arena;

/// <summary>Fits playable terrain and standing characters into the space between the HUD and footer.</summary>
public sealed partial class BattleCameraRig(Camera3D camera)
{
    private readonly List<Vector3> _bounds=[],_compositionBounds=[],_shipFitBounds=[],_shipCompositionBounds=[];
    private Vector3 _center=new(10.5f,2,11.5f);
    private Vector2 _offset;
    private bool _training, _castle, _blizzard, _pyramid, _portableFit, _ship, _buoy, _hollow;
    /// <summary>Presentation-only map transform, used when measuring the rocking ship.</summary>
    public Transform3D MapTransform {get;set;}=Transform3D.Identity;
    /// <summary>View depth of the closest/farthest playable point; depth cues stay outside this range.</summary>
    public Vector2 PlayableDepth {get;private set;}=new(20,40);
    /// <summary>Radial camera distance for depth fog, which uses length(view position), not axial depth.</summary>
    public float PlayableDistance {get;private set;}=40;
    public void SetStage(JsonElement stage)
    {
        _bounds.Clear();_compositionBounds.Clear();_shipFitBounds.Clear();_shipCompositionBounds.Clear();
        _buoy=stage.GetProperty("id").GetString()=="lost-at-sea";
        _hollow=stage.GetProperty("id").GetString()=="field-of-grass";
        _portableFit=stage.GetProperty("id").GetString() is BlastStages.RockGarden or BlastStages.UpAndDown or BlastStages.SunkenTemple;
        _ship=stage.GetProperty("id").GetString()==BlastStages.SeaSick;
        _blizzard=stage.GetProperty("id").GetString()=="blizzard-battle";
        _castle=stage.GetProperty("id").GetString() is "top-rules" or "greedy-trap" or "field-of-grass" or "in-the-gutter" or "lost-at-sea";
        _training=stage.GetProperty("id").GetString()=="circuit-garden";
        _pyramid=stage.GetProperty("id").GetString()=="sunken-temple";
        // The shallow top rays need more depth to reach Pyramid's lagoon.
        // Keep the normal far clip for every other arena.
        camera.Far=_pyramid?512:180;
        int width=stage.GetProperty("width").GetInt32(),depth=stage.GetProperty("height").GetInt32();
        _center=new(width*.5f,2,depth*.5f);
        int i=0;
        foreach(var cell in stage.GetProperty("cells").EnumerateArray())
        {
            int x=i%width,z=i++/width;
            AddCell(cell,x,z);
        }
        if(stage.GetProperty("id").GetString()=="in-the-gutter")
        {
            // Copper Lock's core machines and channel arms are part of its
            // silhouette, including on Low. Fit their actual authored envelope
            // so far towers clear the eight-player HUD and gears stay in frame.
            foreach(float x in new[]{-.75f,width+.75f})_bounds.Add(new(x,5.8f,.95f));
            foreach(float x in new[]{-4.8f,width+4.8f})foreach(float y in new[]{-.3f,3.8f})
                _bounds.Add(new(x,y,depth*.5f));
            _bounds.Add(new(width*.5f,-1.35f,depth+.5f));
        }
        if(stage.GetProperty("id").GetString()=="top-rules")
        {
            _bounds.Add(new(width*.5f,-5.8f,depth*.5f));
            _bounds.Add(new(-1.9f,-.94f,depth+1.7f));
            _bounds.Add(new(width+1.9f,-.94f,depth+1.7f));
        }

        // Adjacent cells share corners. The fit and depth cues use extrema,
        // so each position only needs to be projected once per camera pose.
        var uniqueBounds=new HashSet<Vector3>();
        _bounds.RemoveAll(point=>!uniqueBounds.Add(point));
        if(_ship)
        {
            _compositionBounds.AddRange([new(-1.65f,3.3f,1.2f),new(-1.65f,3.3f,depth-1.2f),new(-1.9f,-2.1f,depth*.5f),new(25.5f,5.1f,depth*.5f),new(9.5f,-2.1f,depth+.1f)]);
            // Fit the whole slow motion envelope once. Fitting only the level
            // deck let a real roll cross the HUD band after a 16:9 resize.
            // The camera remains fixed while the parent subsequently rocks.
            var pivot=new Vector3(width*.5f,0,depth*.5f);
            _shipFitBounds.AddRange(_bounds);_shipCompositionBounds.AddRange(_compositionBounds);
            foreach(float roll in new[]{-ArenaView.ShipRollAmplitude,ArenaView.ShipRollAmplitude})
            foreach(float pitch in new[]{-ArenaView.ShipPitchAmplitude,ArenaView.ShipPitchAmplitude})
            {
                var basis=PresentationMath.Rotation(new(roll,0,pitch));var pose=new Transform3D(basis,pivot-basis*pivot);
                _shipFitBounds.AddRange(_bounds.Select(p=>pose*p));
                _shipCompositionBounds.AddRange(_compositionBounds.Select(p=>pose*p));
            }
        }
        Fit();
        void AddCell(JsonElement cell,int x,int z)
        {
            if(cell.TryGetProperty("below",out var lower)&&lower.ValueKind==JsonValueKind.Object)AddCell(lower,x,z);
            int kind=cell.GetProperty("k").GetInt32();
            if(kind is 2 or 3)return;
            float y=(kind==4?cell.GetProperty("rt"):cell.GetProperty("t")).GetSingle()*TempleStageView.HeightScale;
            float head=kind==1?(cell.TryGetProperty("oh",out var crown)&&crown.ValueKind==JsonValueKind.Number?crown.GetSingle()*TempleStageView.HeightScale:1.21f):2.1f;
            // Tall mast/rigging may extend beyond the frame; fit the actual
            // combat surface and standing headroom instead of the masthead.
            if(_ship&&kind==1)head=Mathf.Min(head,2.1f);
            foreach(float dx in new[]{0f,1f})foreach(float dz in new[]{0f,1f})
            {
                _bounds.Add(new(x+dx,y,z+dz));
                // Match solid pillar crowns and keep standing-player headroom on walkable cells.
                _bounds.Add(new(x+dx,y+head,z+dz));
            }
        }
    }
    public void Fit()
    {
        if(_bounds.Count==0)return;
        var viewport=camera.GetViewport().GetVisibleRect().Size;
        if(viewport.X<=0||viewport.Y<=0)return;
        // The tall Pyramid otherwise hits the vertical limit with sea filling its sides.
        // A shallower elevation lets the HUD-safe fit bring its terraces closer.
        const float pyramidRise=.44f;
        var direction=_castle||_blizzard?new Vector3(0,.72f,.694f):
            _pyramid?new Vector3(0,pyramidRise,Mathf.Sqrt(1-pyramidRise*pyramidRise)):new Vector3(0,.60f,.80f);
        // Ease the view down on wide handhelds so the fit can move closer
        // without cropping the front or back row. Keep the tablet viewpoint.
        float wide=OS.HasFeature("ios")&&!_training?Mathf.SmoothStep(16f/9,2.1f,viewport.Aspect()):0;
        if(wide>0)
        {
            float rise=direction.Y*(1-.14f*wide);
            direction=new(0,rise,Mathf.Sqrt(1-rise*rise));
        }
        var projection=_portableFit?default:camera.GetCameraProjection();
        // Centered frontal view keeps the broad stepped silhouette and visible vertical risers.
        bool Place(float distance)
        {
            camera.Position=_center+direction*distance;
            if(_portableFit)camera.Basis=new(Vector3.Right,new(0,direction.Z,-direction.Y),direction);
            else camera.LookAt(_center);
            camera.HOffset=0;camera.VOffset=0;
            for(int pass=0;pass<5;pass++)
            {
                var project=_portableFit?PortableProjection(viewport):BatchProjection(viewport,projection);
                Vector2 min=new(float.MaxValue,float.MaxValue),max=new(float.MinValue,float.MinValue);
                foreach(var point in _ship?_shipFitBounds:_bounds){var screen=project(point)/viewport;min=min.Min(screen);max=max.Max(screen);}
                // Keep the full playable silhouette inside the HUD-safe band while using more
                // of the available screen for the arena instead of the surrounding water.
                var delta=(min+max)*.5f-new Vector2(.5f,_training?.445f:_ship?.4675f:_buoy?.475f:_hollow?.48f:.5175f);
                // Sea Sick earns space for the curved hull and raised ends, and
                // keeps the near wale above the control-hint row.
                if(pass==4)
                {
                    if(min.X<(_ship?.11f:_buoy?.055f:.025f)||max.X>(_ship?.89f:_buoy?.945f:.975f)||min.Y<.145f||max.Y>(_training?.745f:_ship?.79f:_buoy?.855f:_hollow?.82f:.89f))return false;
                    foreach(var point in _ship?_shipCompositionBounds:_compositionBounds)
                    {
                        var screen=project(point)/viewport;
                        if(screen.X<.025f||screen.X>.975f||screen.Y<.13f||screen.Y>.90f)return false;
                    }
                    return true;
                }
                var origin=project(_center);
                float pixelsX=(project(_center+camera.GlobalBasis.X)-origin).Length();
                float pixelsY=(project(_center+camera.GlobalBasis.Y)-origin).Length();
                camera.HOffset+=delta.X*viewport.X/Mathf.Max(pixelsX,.01f);
                camera.VOffset-=delta.Y*viewport.Y/Mathf.Max(pixelsY,.01f);
            }
            return false;
        }
        float near=12,far=110;
        for(int i=0;i<22;i++){float mid=(near+far)*.5f;if(Place(mid))far=mid;else near=mid;}
        Place(far);
        _offset=new(camera.HOffset,camera.VOffset);
        MeasureDepth();
    }
    /// <summary>Re-measure playable view depth for the camera's current transform.</summary>
    public void MeasureDepth()
    {
        if(_bounds.Count==0)return;
        if(_portableFit){MeasurePortableDepth();return;}
        float nearest=float.MaxValue,farthest=0,distance=0;
        var view=camera.GetCameraTransform().AffineInverse();
        foreach(var point in _bounds)
        {
            var position=view*(MapTransform*point);float depth=-position.Z;
            nearest=Mathf.Min(nearest,depth);farthest=Mathf.Max(farthest,depth);
            distance=Mathf.Max(distance,position.Length());
        }
        PlayableDepth=new(Mathf.Max(nearest,.1f),farthest);
        PlayableDistance=distance;
    }
    public void Shake(float time,float intensity)
    {
        camera.HOffset=_offset.X+Mathf.Sin(time*75)*intensity;
        camera.VOffset=_offset.Y+Mathf.Cos(time*83)*intensity*.5f;
    }
}
