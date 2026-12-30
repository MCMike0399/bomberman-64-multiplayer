using Godot;
using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using BlastCircuit.Arena.Effects;
using BlastCircuit.Arena.Models;
using BlastCircuit.Audio;
using BlastCircuit.Rendering;
using BlastCircuit.Arena.Stages;
namespace BlastCircuit.Arena;

/// <summary>Snapshot-driven presentation. Geometry, movement authority, and UI never share mutable entities.</summary>
public partial class ArenaView : Node3D
{
    public static readonly Color[] Colors=ArtMaterials.PlayerColors;
    private readonly ArtMaterials _art=new();
    private readonly Dictionary<string,PlayerInput> _localInputs=[];
    private readonly Dictionary<string,BombThrowPreview> _throwPreviews=[];
    private bool _battleActive, _watchingLive;
    private bool BattleMotionActive => _battleActive || _watchingLive;
    private MeshInstance3D? _tutorialTarget;
    public void SetBattleActive(bool active,bool watchingLive=false)
    {
        _battleActive=active;
        _watchingLive=watchingLive;
        if(_terrain!=null){_terrain.WeatherActive=BattleMotionActive;if(_terrain.Weather!=null)_terrain.Weather.Active=BattleMotionActive;}
        if(!active && _tutorialTarget!=null)_tutorialTarget.Visible=false;
        if(!active)ClearThrowPreviews();
        foreach(var meteor in _entities.Values.OfType<MeteorView>())meteor.SetProcess(BattleMotionActive);
        foreach(var warning in _entities.Values.OfType<CoverRespawnWarning>())warning.SetProcess(BattleMotionActive);
    }
    public IReadOnlyList<ThrowPreviewState> ThrowPreviews {get;private set;}=[];
    public void SetLocalInput(string playerId,PlayerInput input)=>_localInputs[playerId]=input;
    public event Action<string,string?>? PlayerFeedback;
    private readonly Node3D _dynamic=new(),_effects=new();
    private readonly Node3D _stageAssembly=new(){Name="StageAssembly"};
    private float _shipClock;
    public Transform3D StageAssemblyTransform=>_stageAssembly.Transform;
    public const float ShipRollAmplitude=Mathf.Pi/90,ShipPitchAmplitude=.0035f;
    public float ShipRollSine=>-_stageAssembly.Basis.Z.Y;
    public float ShipMotionClock=>_shipClock;
    private readonly Dictionary<string,Node3D> _entities=[];
    private readonly List<BomberModel> _livingBombers=[];
    private readonly HashSet<string> _seenEntities=new(StringComparer.Ordinal);
    private readonly List<string> _staleEntities=[];
    private readonly Dictionary<string,Vector3> _targets=[];
    private readonly Dictionary<string,SnapshotMotion> _playerMotion=[];
    private readonly Dictionary<string,float> _facings=[];
    private readonly Dictionary<string,string> _ghostHosts=[];
    private readonly Dictionary<string,string> _holders=[];
    private readonly Dictionary<string,(Color Suit,float Facing)> _lastLooks=[];
    private long _snapshotTick;
    private readonly Dictionary<int,Node3D> _blocks=[];
    private readonly Dictionary<string,ExplosionView> _explosions=[];
    private readonly HashSet<string> _snapshotHazards=[];
    private readonly List<string> _expiredExplosions=[];
    private string? _softBlockEncoding;
    private byte[] _softBlockBits=[];
    private readonly Dictionary<string,int> _effectCounts=[];
    private readonly PresentationCursor _presentation=new();
    private readonly Dictionary<int,Node3D> _walls=[];
    private TempleStageView? _terrain;
    private Godot.Environment _environment=null!;
    private ProceduralSkyMaterial _sky=null!;
    private DirectionalLight3D.ShadowMode _highShadowMode;
    private DirectionalLight3D _keyLight=null!,_fillLight=null!;
    public StageTime TimeOfDay {get;private set;}=StageTime.Midday;
    private Camera3D _camera=null!;
    private readonly CameraAttributesPractical _cameraAttributes=new() {DofBlurAmount=.075f};
    private Transform3D _depthCueTransform,_depthCueMapTransform;
    private BattleCameraRig _cameraRig=null!;
    private BattleAudio _audio=null!;
    private string _stage="";
    private double _clock;
    private float _shake;
    private int _lastRound=-1;
    private bool _wasHurry;
    private readonly Dictionary<string,int> _pickups=[];
    public float WaterHeight=>_terrain?.WaterHeight??0;
    public IReadOnlyList<BombRenderPose> BombRenderPoses=>_entities.Where(pair=>pair.Value is BombModel).Select(pair=>
    {
        var bomb=(BombModel)pair.Value;float? socketY=null;
        if(bomb.CarrierId is {} carrier&&_entities.TryGetValue("p:"+carrier,out var player)&&player is BomberModel actor)socketY=actor.BombSocket.Y;
        var position=bomb.GlobalPosition;
        return new BombRenderPose(pair.Key,bomb.CarrierId,position.X,position.Y,position.Z,socketY);
    }).ToArray();
    public float LargestBombScale=>_entities.Values.OfType<BombModel>().Select(b=>b.VisualScale).DefaultIfEmpty(0).Max();
    public int PumpAnimationCount=>_entities.Values.OfType<BomberModel>().Sum(p=>p.PumpAnimationCount);
    public float PumpIntensity=>_entities.Values.OfType<BomberModel>().Select(p=>p.PumpIntensity).DefaultIfEmpty(0).Max();
    public int CarriedBombs=>_entities.Values.OfType<BombModel>().Count(b=>b.CarrierId!=null);
    public int VisiblePowerups=>_entities.Values.Count(n=>n is PowerupModel);
    public string StageId=>_stage;
    internal double TerrainBuildMilliseconds {get;private set;}
    internal double StageCameraMilliseconds {get;private set;}
    public int VisiblePlayerCount=>_entities.Values.Count(n=>n is BomberModel);
    public BattleAudio Audio=>_audio;
    public object PresentationState=>new {sequence=_presentation.Sequence,audio=_audio.Counts,voicePlays=_audio.VoicePlayCount,droppedCues=_audio.DroppedCueCount,effects=_effectCounts,explosions=_explosions.Values.Where(GodotObject.IsInstanceValid).Select(v=>new {tier=v.Tier,radius=v.Radius,age=v.Age,phase=v.Phase,bodyAspect=v.BodyAspect,geometry=v.GeometryCount,flares=v.FlareCount,powerWave=v.PowerWaveVisible,hazard=v.HazardActive,extent=v.VisualExtent}).ToArray()};
    public void ResetPresentationBaseline()=>_presentation.Reset();
    public Task PrepareEffects(PreparationDrawBatch batch)=>EffectWarmup.Run(GetParent(),_art,_environment,_keyLight,_fillLight,batch);

    /// <summary>Render one arena's real terrain, scenery, sky and lights in a scratch viewport
    /// with the live format. A software rasterizer compiles pipelines on first draw; doing it
    /// here, before play, keeps that compilation out of a live round.</summary>
    public async Task PrepareStage(string id,PreparationDrawBatch batch)
    {
        if(DisplayServer.GetName()=="headless")return;
        var owner=GetParent();
        var viewport=new SubViewport {Name="StageWarmup",OwnWorld3D=true,Size=new(128,128),RenderTargetUpdateMode=SubViewport.UpdateMode.Always};
        GraphicsQuality.ApplyViewport(viewport);
        owner.AddChild(viewport);
        try
        {
            var world=new Node3D();viewport.AddChild(world);
            var look=(Godot.Environment)_environment.Duplicate();ApplyStageBackground(look,id);
            world.AddChild(new WorldEnvironment {Environment=look});
            world.AddChild((DirectionalLight3D)_keyLight.Duplicate());world.AddChild((DirectionalLight3D)_fillLight.Duplicate());
            var layout=BlastStages.Get(id);
            var terrain=new TempleStageView(_art);world.AddChild(terrain);
            terrain.Build(TempleStageView.LayoutData(layout));
            terrain.SetLighting(StageLighting.For(TimeOfDay));terrain.WeatherActive=true;
            // Cover variants depend on the cell, so sample the authority's soft-block candidates.
            var covers=new List<int>();
            for(int x=1;x<layout.Width-1;x++)for(int z=1;z<layout.Height-1;z++)
                if(layout.At(x,z).Kind==CellKind.Floor&&!layout.ClearCells.Contains((x,z)))covers.Add(z*layout.Width+x);
            for(int i=0;i<Math.Min(32,covers.Count);i++)terrain.AddChild(terrain.CreateCover(covers[i*covers.Count/Math.Min(32,covers.Count)]));
            var center=new Vector3(terrain.Width/2f,0,terrain.Depth/2f);float span=Math.Max(terrain.Width,terrain.Depth);
            var camera=new Camera3D {Position=center+new Vector3(0,span*.9f,span*.75f),Current=true};world.AddChild(camera);camera.LookAt(center);
            for(int frame=0;frame<3;frame++)await EffectWarmup.Draw(owner,batch);
            using var pixels=viewport.GetTexture().GetImage();
            if(pixels.IsEmpty())throw new InvalidOperationException("Arena warmup viewport did not render: "+id);
        }
        finally
        {
            if(GodotObject.IsInstanceValid(owner)&&GodotObject.IsInstanceValid(viewport))
            {if(viewport.GetParent()==owner)owner.RemoveChild(viewport);viewport.QueueFree();}
        }
    }
    private static void ApplyStageBackground(Godot.Environment environment,string id)
    {
        environment.BackgroundMode=id==BlastStages.TopRules?Godot.Environment.BGMode.Color:Godot.Environment.BGMode.Sky;
        environment.BackgroundColor=new Color("18162e");
        environment.FogSkyAffect=id==BlastStages.TopRules?0:1;
    }
    public void ApplyGraphicsQuality()
    {
        GraphicsQuality.ApplyArena(_environment,_cameraAttributes);
        bool sunShadows=GraphicsQuality.Current!=GraphicsPreset.Low;
        if(_keyLight.ShadowEnabled!=sunShadows)_keyLight.ShadowEnabled=sunShadows;
        var shadowMode=GraphicsQuality.Current==GraphicsPreset.Medium?DirectionalLight3D.ShadowMode.Parallel2Splits:_highShadowMode;
        if(_keyLight.DirectionalShadowMode!=shadowMode)_keyLight.DirectionalShadowMode=shadowMode;
        // Smaller shadow texels need more depth bias to avoid speckled self-shadowing.
        float grazingSun=TimeOfDay is StageTime.Morning or StageTime.Afternoon?2:1;
        _keyLight.ShadowBias=grazingSun*(GraphicsQuality.Current switch {GraphicsPreset.Low=>.12f,GraphicsPreset.Medium=>.06f,_=>.025f});
        ApplySunShadowFilter();
        _terrain?.SetSceneryVisible(GraphicsQuality.Current!=GraphicsPreset.Low);
    }

    private void ApplySunShadowFilter()
    {
        // Rock Garden uses filtered sun shadows to avoid blocker-search bands on its broad turf.
        bool high = GraphicsQuality.Current == GraphicsPreset.High;
        bool garden = _stage == BlastStages.RockGarden;
        _keyLight.LightAngularDistance = high && !garden
            ? (TimeOfDay == StageTime.Afternoon ? 2.4f : 1.8f)
            : 0;
        _keyLight.ShadowBlur = high && garden ? 3f : 1f;
    }

    public override void _Ready()
    {
        AddChild(_stageAssembly);_stageAssembly.AddChild(_dynamic);_stageAssembly.AddChild(_effects);_audio=new BattleAudio();AddChild(_audio);
        _sky=new ProceduralSkyMaterial {SkyCurve=.22f,GroundCurve=.3f,SunAngleMax=8,SunCurve=.08f,UseDebanding=true};
        _environment=new Godot.Environment
        {
            BackgroundMode=Godot.Environment.BGMode.Sky,Sky=new Sky {SkyMaterial=_sky},
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightSkyContribution=0,
            TonemapMode=Godot.Environment.ToneMapper.Filmic,ReflectedLightSource=Godot.Environment.ReflectionSource.Sky,
            SsaoRadius=.7f,SsaoIntensity=1.65f,SsaoPower=1.25f,
            GlowEnabled=true,GlowIntensity=.17f,GlowBloom=.025f,GlowHdrThreshold=.9f,
            AdjustmentEnabled=true,AdjustmentContrast=1.08f,AdjustmentSaturation=1.02f,
            // Haze starts beyond the playable arena (see ApplyDepthCues) in the horizon
            // color, so the diorama melts into its horizon without fogging play. Aerial
            // perspective stays off: a downward camera would sample the dark lower sky.
            FogEnabled=true,FogMode=Godot.Environment.FogModeEnum.Depth,FogDensity=.32f,FogDepthCurve=1.6f,
            FogSunScatter=.15f,
            SsilRadius=2.6f,SsilIntensity=.75f,SsilNormalRejection=.8f
        };
        AddChild(new WorldEnvironment {Environment=_environment});
        _keyLight=new DirectionalLight3D {ShadowEnabled=true,
            DirectionalShadowMaxDistance=65,ShadowBias=.025f,ShadowNormalBias=.45f,LightAngularDistance=1.8f};AddChild(_keyLight);
        _highShadowMode=_keyLight.DirectionalShadowMode;
        _fillLight=new DirectionalLight3D {RotationDegrees=new(-25,135,0),SkyMode=DirectionalLight3D.SkyModeEnum.LightOnly};AddChild(_fillLight);
        SetTimeOfDay(TimeOfDay);
        _camera=new Camera3D {Projection=Camera3D.ProjectionType.Perspective,Fov=36,Near=.1f,Far=180,Current=true,Attributes=_cameraAttributes};AddChild(_camera);
        _cameraRig=new BattleCameraRig(_camera);
        AddNameplateCanvas();
        GetViewport().SizeChanged+=FitCamera;
        VisibilityChanged+=UpdateProcessing;
        UpdateProcessing();
    }
    public void SetTimeOfDay(StageTime time)
    {
        TimeOfDay=Enum.IsDefined(time)?time:StageTime.Midday;
        if(_environment==null)return;
        var look=StageLighting.For(TimeOfDay);
        _keyLight.RotationDegrees=look.KeyRotation;_keyLight.LightColor=look.KeyColor;_keyLight.LightEnergy=look.KeyEnergy;
        ApplyGraphicsQuality();
        _fillLight.LightColor=look.Fill;_fillLight.LightEnergy=look.FillEnergy;
        _environment.AmbientLightColor=look.Ambient;_environment.AmbientLightEnergy=look.AmbientEnergy;
        _environment.FogLightColor=look.Horizon;
        _sky.SkyTopColor=look.Zenith;_sky.SkyHorizonColor=look.Horizon;
        _sky.GroundHorizonColor=look.Horizon;_sky.GroundBottomColor=look.Ground;
        _sky.SkyEnergyMultiplier=look.SkyEnergy;_sky.GroundEnergyMultiplier=look.SkyEnergy;
        _terrain?.SetLighting(look);
        foreach(var bomb in _entities.Values.OfType<BombModel>())bomb.SetNight(TimeOfDay==StageTime.Night);
    }
    private void UpdateProcessing()
    {
        ProcessMode=IsVisibleInTree()?ProcessModeEnum.Inherit:ProcessModeEnum.Disabled;
        GetViewport().Disable3D=!IsVisibleInTree();
        UpdateNameplateVisibility();
        if(!IsVisibleInTree())_audio?.StopAll();
        if(_camera!=null)foreach(var preview in _throwPreviews.Values)preview.UpdateScreen(_camera);
    }
    public void ResetMatch()
    {
        ClearMovementPreview();
        _closureAdvancing=false;_closureFront=0;
        if(_tutorialTarget!=null)_tutorialTarget.Visible=false;
        _localInputs.Clear();ClearThrowPreviews();
        _seenEntities.Clear();_staleEntities.Clear();_snapshotHazards.Clear();_expiredExplosions.Clear();
        _softBlockEncoding=null;_softBlockBits=[];
        _playerMotion.Clear();_facings.Clear();_ghostHosts.Clear();_holders.Clear();_lastLooks.Clear();_snapshotTick=0;
        _audio.StopAll();
        foreach(Node child in _dynamic.GetChildren())child.QueueFree();
        foreach(Node child in _effects.GetChildren())child.QueueFree();
        _entities.Clear();_livingBombers.Clear();_targets.Clear();_blocks.Clear();_explosions.Clear();_presentation.Reset();_walls.Clear();_pickups.Clear();_lastRound=-1;_wasHurry=false;
    }
    public void Stage(JsonElement data)
    {
        TerrainBuildMilliseconds=0;
        StageCameraMilliseconds=0;
        string id=data.GetProperty("id").GetString()!;
        _closureRoundSeconds=Math.Max(1,data.GetProperty("roundSeconds").GetInt32());
        if(_stage==id && _terrain?.Width==data.GetProperty("width").GetInt32() &&
            _terrain.Depth==data.GetProperty("height").GetInt32())return;
        _closureAdvancing=false;_closureFront=0;
        _stage=id;_shipClock=0;_stageAssembly.Transform=Transform3D.Identity;_cameraRig.MapTransform=Transform3D.Identity;ClearThrowPreviews();
        ApplySunShadowFilter();
        _softBlockEncoding=null;_softBlockBits=[];
        ApplyStageBackground(_environment,id);
        _playerMotion.Clear();_facings.Clear();_ghostHosts.Clear();_holders.Clear();_lastLooks.Clear();
        _terrain?.QueueFree();_terrain=new TempleStageView(_art);_stageAssembly.AddChild(_terrain);
        long buildStart=System.Diagnostics.Stopwatch.GetTimestamp();
        _terrain.Build(data);
        TerrainBuildMilliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(buildStart).TotalMilliseconds;
        _terrain.SetLighting(StageLighting.For(TimeOfDay));
        _terrain.WeatherActive=BattleMotionActive;
        foreach(Node child in _dynamic.GetChildren())child.QueueFree();
        foreach(Node child in _effects.GetChildren())child.QueueFree();
        _snapshotHazards.Clear();
        _entities.Clear();_livingBombers.Clear();_targets.Clear();_blocks.Clear();_explosions.Clear();_presentation.Reset();_walls.Clear();_pickups.Clear();_lastRound=-1;_wasHurry=false;
        long cameraStart=System.Diagnostics.Stopwatch.GetTimestamp();
        _cameraRig.SetStage(data);
        ApplyDepthCues();
        if(_freeCamera?.Current==true)
        {
            ClearCameraShot();
            ResetFreeCamera();
        }
        StageCameraMilliseconds=System.Diagnostics.Stopwatch.GetElapsedTime(cameraStart).TotalMilliseconds;
    }

    /// <summary>Software rasterizers: draw first-use gameplay geometry in the arena world once
    /// its lit match state arrives, during the round intro. Each throw arc owns its material,
    /// so freeing the last arc releases the generated shader and its pipelines; the primed arc
    /// is therefore hidden, never freed, to keep them for the round's first real arc.</summary>
    public bool PrimeFirstUseGeometry {get;set;}
    private BombThrowPreview? _primeProbe;
    private int _primeFrames,_primedRevision=-1;
    internal void PrimeInArena()
    {
        bool alive=_primeProbe!=null&&GodotObject.IsInstanceValid(_primeProbe);
        if(_terrain==null||alive&&_primedRevision==GraphicsQuality.Revision)return;
        var previous=alive?_primeProbe:null;
        _primedRevision=GraphicsQuality.Revision;
        // Small, at the arena centre, for two intro frames: drawn and shadow-casting like a real arc.
        _primeProbe=new BombThrowPreview {Name="FirstUsePrime",Position=new(_terrain.Width/2f,.6f,_terrain.Depth/2f),Scale=Vector3.One*.3f};
        _effects.AddChild(_primeProbe);_primeFrames=2;
        previous?.QueueFree();
    }
    private void AdvancePrime()
    {
        if(_primeFrames<=0||_primeProbe==null||!GodotObject.IsInstanceValid(_primeProbe)||--_primeFrames>0)return;
        _primeProbe.HidePreview();
    }

    private void FitCamera(){_cameraRig.Fit();ApplyDepthCues();}
    /// <summary>Nearest/farthest playable view depth used to keep blur and haze off the arena.</summary>
    public Vector2 PlayableDepth=>_cameraRig.PlayableDepth;
    /// <summary>Tilt-shift style blur and horizon haze begin just outside the fitted playable depth.</summary>
    private void ApplyDepthCues()
    {
        var depth=_cameraRig.PlayableDepth;
        _cameraAttributes.DofBlurFarDistance=depth.Y+2;
        _cameraAttributes.DofBlurFarTransition=Mathf.Max(10,depth.Y*.45f);
        _cameraAttributes.DofBlurNearDistance=Mathf.Max(.5f,depth.X-2.5f);
        _cameraAttributes.DofBlurNearTransition=Mathf.Max(1,depth.X*.2f);
        _environment.FogDepthBegin=_cameraRig.PlayableDistance+3;
        _environment.FogDepthEnd=_cameraRig.PlayableDistance+70;
    }
    public override void _Process(double delta)
    {
        _clock+=delta;float dt=(float)delta;
        AdvancePrime();
        AdvanceShipMotion(dt);
        _cameraRig.MapTransform=_stageAssembly.GlobalTransform;
        float positionBlend=1-Mathf.Exp(-20*dt),facingBlend=1-Mathf.Exp(-18*dt);
        // Include projection offsets in the effective view used by radial fog.
        var viewTransform=_camera.GetCameraTransform();
        if(viewTransform!=_depthCueTransform||_cameraRig.MapTransform!=_depthCueMapTransform){_depthCueTransform=viewTransform;_depthCueMapTransform=_cameraRig.MapTransform;_cameraRig.MeasureDepth();ApplyDepthCues();}
        foreach(var (id,snapshot) in _targets)
        {
            if(!_entities.TryGetValue(id,out var node))continue;
            if(node is BombModel {CarrierId:not null})continue;
            var target=node is BombModel bomb?bomb.FlightTarget(snapshot,dt):snapshot;
            Vector3 previous=node.Position;
            var position=_playerMotion.TryGetValue(id,out var motion)?motion.Advance(dt):previous.DistanceSquaredTo(target)>16?target:previous.Lerp(target,positionBlend);
            if (id == _previewPlayer) position = PreviewMovement(position, target, dt);
            node.Position=position;
            if(_facings.TryGetValue(id,out var angle))node.Rotation=new Vector3(0,Mathf.LerpAngle(node.Rotation.Y,angle,facingBlend),0);
            if(node is BomberModel model)
            {
                model.Animate(dt,_ghostHosts.ContainsKey(id)?0:new Vector2(position.X-previous.X,position.Z-previous.Z).Length());
                model.ApplyGripNameOffset(dt);
            }
        }
        // Ride directly above the carrier's rendered hands; separate snapshot buffers would let the two drift apart.
        foreach(var (victim,carrier) in _holders)
            if(_entities.TryGetValue(victim,out var held)&&_entities.TryGetValue(carrier,out var lifter))
                held.Position=new(lifter.Position.X,held.Position.Y,lifter.Position.Z);
        foreach(var (id,entity) in _entities)
        {
            if(entity is BomberModel model)
            {
                var host = _ghostHosts.TryGetValue(id, out var hostId) ? _entities.GetValueOrDefault(hostId) as BomberModel : null;
                model.ApplyGhostPose(host, dt);
            }
            else if(entity is BombModel {CarrierId: { } carrier} bomb&&_entities.TryGetValue("p:"+carrier,out var player)&&player is BomberModel actor)
            {
                var socket=_dynamic.ToLocal(actor.BombSocket);
                // The socket already animates the lift. A second lerp cuts through the helmet.
                bomb.FollowHands(socket,_targets[id].Y);
            }
        }
        // Finish snapshots can keep advertising a hazard after its effect has faded.
        foreach(var (id,explosion) in _explosions)
            if(!GodotObject.IsInstanceValid(explosion)&&!_snapshotHazards.Contains(id))_expiredExplosions.Add(id);
        foreach(var id in _expiredExplosions)_explosions.Remove(id);
        _expiredExplosions.Clear();
        AdvanceClosure(dt);
        if(_freeCamera?.Current==true)UpdateFreeCamera();
        _shake=Mathf.MoveToward(_shake,0,dt*.6f);_cameraRig.Shake((float)_clock,_shake);
        if (_nameplates.Visible) _nameplates.QueueRedraw();
        _terrain?.UpdatePlayerCutaways(_freeCamera?.Current==true?_freeCamera:_camera, _livingBombers);
        foreach(var preview in _throwPreviews.Values)preview.UpdateScreen(_camera);
    }
    public override void _ExitTree(){if(_cameraRig!=null)GetViewport().SizeChanged-=FitCamera;VisibilityChanged-=UpdateProcessing;}
    private static float F(JsonElement e,string key)=>e.GetProperty(key).GetSingle();
    private static Vector3 PositionOf(JsonElement e)=>new(F(e,"x"),F(e,"y")*TempleStageView.HeightScale,F(e,"z"));
}

public sealed record BombRenderPose(string Id,string? CarrierId,float X,float Y,float Z,float? SocketY);
