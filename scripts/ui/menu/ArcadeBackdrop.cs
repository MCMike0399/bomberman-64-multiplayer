using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Simulation.Stages;
using System.Text.Json;
using BlastCircuit.Arena.Models;
using BlastCircuit.Rendering;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Arena.Effects;
namespace BlastCircuit.UI.Menu;

/// <summary>A sunlit paper countryside behind the actual menu controls, with a stage for each page.</summary>
public partial class ArcadeBackdrop : RenderSurface
{
    public bool Quiet {get;set;}
    public bool Results {get;set;}
    public string Page {get;set;}="Modes";
    private readonly List<BomberModel> _heroes=[];
    private readonly List<BomberModel> _rosterModels=[];
    private readonly ArtMaterials _characterMaterials=new();
    private int _selectedSlot;
    private readonly int[] _renderedAppearances=new int[8];
    private LocalRoster? _roster;
    private SubViewport _viewport=null!;
    private Node3D _world=null!,_bench=null!,_turntable=null!,_landscape=null!,_arenaMount=null!,_resultsStage=null!,_resultsBoard=null!;
    private Node3D _starfield=null!;
    private readonly List<(Node3D Node,float Speed,float Span)> _drifters=[];
    private readonly List<(Node3D Node,Vector3 Home,float Phase)> _bobbers=[];
    private readonly List<(MeshInstance3D Spark,float Phase)> _sparks=[];
    private TempleStageView? _miniature;
    private readonly Dictionary<string,TempleStageView> _miniatures=[];
    private string _arenaId="";
    private Camera3D _camera=null!;
    private Godot.Environment _environment=null!;
    private Vector2 _parallax;
    private double _clock,_untilDraw;
    private bool _wasResults;
    private float _boardCenter,_boardHeight;
    private int _graphicsRevision=-1;
    public override void _Ready()
    {
        MouseFilter=MouseFilterEnum.Ignore;
        _viewport=new SubViewport {OwnWorld3D=true,Size=new(1440,900),RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};SetViewport(_viewport);
        _world=new Node3D();_viewport.AddChild(_world);
        // Late dusk over a paper countryside: deep indigo overhead, a last ember glow on the horizon and
        // horizon-coloured depth fog so far sheets soften like stacked tracing paper.
        var sky=new ProceduralSkyMaterial {SkyTopColor=new Color("0f0e22"),SkyHorizonColor=new Color("6a3a4a"),SkyCurve=.12f,
            GroundHorizonColor=new Color("4a2c3c"),GroundBottomColor=new Color("161321"),SunAngleMax=1,UseDebanding=true};
        _environment=new Godot.Environment {BackgroundMode=Godot.Environment.BGMode.Sky,Sky=new Sky {SkyMaterial=sky},
            AmbientLightSource=Godot.Environment.AmbientSource.Color,AmbientLightColor=new Color("57507e"),AmbientLightEnergy=.55f,
            TonemapMode=Godot.Environment.ToneMapper.Filmic,TonemapExposure=1.05f,ReflectedLightSource=Godot.Environment.ReflectionSource.Disabled,
            GlowEnabled=true,GlowIntensity=.6f,GlowBloom=.04f,GlowHdrThreshold=1.1f,
            FogEnabled=true,FogMode=Godot.Environment.FogModeEnum.Depth,FogLightColor=new Color("4b2d43"),FogDepthBegin=30,FogDepthEnd=92,FogDepthCurve=1.3f,FogSkyAffect=0};
        _world.AddChild(new WorldEnvironment {Environment=_environment});
        // Warm footlights carry the characters; a cool moon rims them and silvers the paper ridges.
        _world.AddChild(new DirectionalLight3D {RotationDegrees=new(-34,-30,0),LightColor=new Color("ffd3a6"),LightEnergy=1.05f,ShadowEnabled=true,ShadowOpacity=.7f,ShadowBlur=1.4f,DirectionalShadowMaxDistance=32,DirectionalShadowMode=DirectionalLight3D.ShadowMode.Parallel4Splits,ShadowBias=.08f});
        _world.AddChild(new DirectionalLight3D {RotationDegrees=new(-30,160,0),LightColor=new Color("9fb2ff"),LightEnergy=.75f});
        _camera=new Camera3D {Position=new(0,4.5f,18.5f),Fov=43,Current=true};_world.AddChild(_camera);_camera.LookAt(new(0,1.6f,-1));
        _landscape=new Node3D {Name="PaperCountryside"};_world.AddChild(_landscape);BuildLandscape();
        var clay=Surface("d96f4b",.62f);var cream=Surface("f6ead6",.7f);var butter=Surface("f2c158",.35f,.25f);
        // Mode select: a clay turntable for the three hosts, studded like a music box.
        _turntable=new Node3D {Name="HostTurntable",Position=new(-5.5f,0,1.15f)};_world.AddChild(_turntable);
        Disc(_turntable,new(0,-.1f,0),4.55f,.42f,clay).CastShadow=GeometryInstance3D.ShadowCastingSetting.On;
        Disc(_turntable,new(0,.135f,0),4.4f,.07f,cream).CastShadow=GeometryInstance3D.ShadowCastingSetting.On;
        // A warm follow spot pools on the hosts so the turntable reads as a little stage at night.
        _turntable.AddChild(new SpotLight3D {Position=new(.6f,8.5f,5.2f),RotationDegrees=new(-57,0,0),LightColor=new Color("ffcf9a"),LightEnergy=2.6f,SpotRange=16,SpotAngle=24,SpotAngleAttenuation=.7f});
        for(int i=0;i<18;i++)
        {
            float a=i*Mathf.Tau/18;
            Sphere(_turntable,new(Mathf.Cos(a)*4.56f,-.08f,Mathf.Sin(a)*4.56f),Vector3.One*.2f,butter);
        }
        for(int i=0;i<3;i++)
        {
            int suit=i==0?1:i==1?0:2;
            var pedestal=new Node3D {Position=new(-8.2f+i*2.7f,.17f,1.25f+(i==1?.1f:0)),Scale=Vector3.One*(i==1?2.25f:1.85f)};_world.AddChild(pedestal);
            var hero=new BomberModel(_characterMaterials,ArtMaterials.PlayerColors[suit],"");
            pedestal.AddChild(hero);hero.ShowName(false);_heroes.Add(hero);
        }
        // Player select: one long footlit bench so the eight seats read as a single team photo.
        _bench=new Node3D {Name="RosterBench"};_world.AddChild(_bench);
        ChamferBox(_bench,new(0,.14f,1.55f),new(22.4f,.8f,3.3f),clay,.12f);
        ChamferBox(_bench,new(0,.56f,1.55f),new(22.1f,.06f,3.05f),cream,.04f);
        for(int i=0;i<8;i++)Disc(_bench,new(-8.4f+i*2.4f,.57f,1.6f),.62f,.02f,Surface("ecd9b9",.75f));
        for(int i=0;i<8;i++)
        {
            var pedestal=new Node3D {Position=new(-8.4f+i*2.4f,.58f,1.6f),Scale=Vector3.One*1.93f};_world.AddChild(pedestal);
            var player=new BomberModel(_characterMaterials,ArtMaterials.PlayerColors[i],"");
            pedestal.AddChild(player);player.ShowName(false);_rosterModels.Add(player);
        }
        _arenaMount=new Node3D {Name="ArenaDiorama",Position=new(-4.3f,2.6f,.4f),Scale=Vector3.One*.86f,RotationDegrees=new(21,-16,0)};_world.AddChild(_arenaMount);
        Cylinder(_arenaMount,new(0,-.60f,0),4.7f,.3f,clay);
        Cylinder(_arenaMount,new(0,-.39f,0),4.55f,.15f,cream);
        for(int i=0;i<24;i++)
        {
            float a=i*Mathf.Tau/24;
            Sphere(_arenaMount,new(Mathf.Cos(a)*4.72f,-.6f,Mathf.Sin(a)*4.72f),Vector3.One*.17f,butter);
        }
        BuildResultsStage();
    }
    private void BuildResultsStage()
    {
        _resultsStage=new Node3D {Name="VictoryTheatre",Visible=false};_world.AddChild(_resultsStage);
        var butter=Surface("f2c158",.3f,.35f);var clay=Surface("d96f4b",.6f);var cream=Surface("f6ead6",.7f);var sage=Surface("3f5a63",.6f);
        _resultsBoard=new Node3D();_resultsStage.AddChild(_resultsBoard);SetResultCount(8);
        // Stacked foreground steps and tall wings give the theatre real near/far planes.
        ChamferBox(_resultsStage,new(-5.1f,-.1f,1.0f),new(7.2f,.42f,5.7f),clay,.14f);
        ChamferBox(_resultsStage,new(-5.1f,.14f,1.0f),new(6.7f,.10f,5.2f),cream,.08f);
        foreach(float x in new[]{-10.7f,10.7f})
        {
            Cylinder(_resultsStage,new(x,1.55f,3.8f),.43f,4.0f,sage);
            Cylinder(_resultsStage,new(x,-.34f,3.8f),.65f,.25f,clay);
            Cylinder(_resultsStage,new(x,3.4f,3.8f),.57f,.20f,cream);
            Sphere(_resultsStage,new(x,3.75f,3.8f),Vector3.One*.58f,butter);
        }
        // A sunburst behind the winner rather than a flat image: paper rays fanning from the dais.
        foreach(float radius in new[]{3.0f,3.22f})
        {
            var arch=new MeshInstance3D {Mesh=PrimitiveTemplates.Get("TorusMesh",("inner_radius",radius-.055f),("outer_radius",radius+.055f),("rings",72),("ring_segments",12)),MaterialOverride=butter,Position=new(-5.15f,2.55f,-2.9f),RotationDegrees=new(90,0,0)};_resultsStage.AddChild(arch);
        }
        for(int i=0;i<9;i++)
        {
            float a=Mathf.Pi*.14f+i*Mathf.Pi*.09f;
            var glint=Box(_resultsStage,new(-5.15f+Mathf.Cos(a)*3.55f,2.55f+Mathf.Sin(a)*3.55f,-2.9f),new(.13f,.45f,.13f),i%2==0?clay:butter);glint.RotationDegrees=new(0,0,-a*180/Mathf.Pi);
        }
        _resultsStage.AddChild(new OmniLight3D {Position=new(-5,3.7f,2),LightColor=new Color("ffdc9e"),LightEnergy=1.1f,OmniRange=7});
        _resultsStage.AddChild(new OmniLight3D {Position=new(4.4f,4,3),LightColor=new Color("ffe9d8"),LightEnergy=.5f,OmniRange=6});
    }
    public void SetResultCount(int count)
    {
        if(_resultsBoard==null)return;
        foreach(var child in _resultsBoard.GetChildren()){_resultsBoard.RemoveChild(child);child.QueueFree();}
        // The stage floor hides anything below y≈.5, so large fields get a capped board and denser rows.
        float height=Math.Min(6.2f,1.8f+.75f*Math.Clamp(count,3,8)),center=6.7f-height/2;
        _boardCenter=center;_boardHeight=height;
        // A clay frame, butter mat and charcoal face: the standings print onto it in cream.
        ChamferBox(_resultsBoard,new(4,center,.45f),new(11,height,.55f),Surface("ad5232",.6f),.16f);
        ChamferBox(_resultsBoard,new(4,center,.76f),new(10.78f,height-.21f,.13f),Surface("f2c158",.35f,.3f),.12f);
        ChamferBox(_resultsBoard,new(4,center,.85f),new(10.53f,height-.44f,.1f),Surface("2a2428",.8f),.10f);
        foreach(float x in new[]{-1.13f,9.13f})foreach(float y in new[]{6.33f,6.7f-height+.37f})Sphere(_resultsBoard,new(x,y,.97f),Vector3.One*.11f,Surface("d96f4b",.5f));
    }
    /// <summary>The standings board's velvet face in this control's coordinates, inscribed within its perspective outline.</summary>
    public Rect2? ResultsBoardFace()
    {
        if(!Results||_camera==null||_viewport.Size.X<2||_boardHeight<=0)return null;
        float halfX=10.53f/2-.1f,halfY=(_boardHeight-.44f)/2-.1f;
        var scale=Size/new Vector2(_viewport.Size.X,_viewport.Size.Y);
        Vector2 Corner(float x,float y)=>_camera.UnprojectPosition(new Vector3(4+x,_boardCenter+y,.9f))*scale;
        Vector2 topLeft=Corner(-halfX,halfY),topRight=Corner(halfX,halfY),bottomLeft=Corner(-halfX,-halfY),bottomRight=Corner(halfX,-halfY);
        float left=Math.Max(topLeft.X,bottomLeft.X),right=Math.Min(topRight.X,bottomRight.X);
        float top=Math.Max(topLeft.Y,topRight.Y),bottom=Math.Min(bottomLeft.Y,bottomRight.Y);
        // The theatre floor's front lip sits nearer the camera than the board and can occlude its base.
        bottom=Math.Min(bottom,_camera.UnprojectPosition(new Vector3(4,.145f,3.55f)).Y*scale.Y);
        return right>left&&bottom>top?new Rect2(left,top,right-left,bottom-top):null;
    }
    public void SelectArena(string id)
    {
        if(_arenaId==id)return;
        if(_miniature!=null)
        {
            _miniature.Visible=false;
            _miniature.ProcessMode=ProcessModeEnum.Disabled;
        }
        if(!_miniatures.TryGetValue(id,out var miniature))
        {
            miniature=BuildMiniature(id);
            _miniatures.Add(id,miniature);
        }
        _miniature=miniature;_arenaId=id;
        miniature.Visible=true;miniature.ProcessMode=ProcessModeEnum.Inherit;
    }

    /// <summary>Retain and draw the real miniatures behind the loading overlay, in the current render format.</summary>
    private string _preparationStep="idle",_preparationArena="";
    private int _preparationReadbacks,_preparationPlanned;
    private Vector2I _preparationSize;
    private readonly List<object> _preparationTimings=[];
    public object PreparationDiagnostics=>new{step=_preparationStep,arena=_preparationArena,
        readbacks=_preparationReadbacks,planned=_preparationPlanned,timings=_preparationTimings.ToArray(),
        visible=IsVisibleInTree(),viewportUpdate=_viewport.RenderTargetUpdateMode.ToString(),viewportSize=_viewport.Size.ToString(),
        preparationSize=_preparationSize.ToString()};
    public async Task PrepareArenas(IEnumerable<string> ids,PreparationDrawBatch batch)
    {
        string selected=_arenaId;bool visible=_arenaMount.Visible;
        var planned=ids.ToArray();_preparationPlanned=planned.Length;_preparationReadbacks=0;_preparationTimings.Clear();
        var outputSize=_viewport.Size;
        try
        {
            if(!IsVisibleInTree())
            {
                // Warm the retained scene and render format behind the overlay at a
                // bounded pixel size. Keep both dimensions safe for High's depth mip chain.
                const int longestEdge=512;
                float scale=Math.Min(1f,(float)longestEdge/Math.Max(outputSize.X,outputSize.Y));
                _viewport.Size=new(Math.Max(32,Mathf.RoundToInt(outputSize.X*scale)),
                    Math.Max(32,Mathf.RoundToInt(outputSize.Y*scale)));
            }
            _preparationSize=_viewport.Size;
            GraphicsQuality.ApplyViewport(_viewport);
            ApplyGraphics();
            _arenaMount.Visible=true;
            foreach(string id in planned)
            {
                _preparationArena=id;_preparationStep="before-build-draw";
                var clock=System.Diagnostics.Stopwatch.StartNew();
                // Yield before each procedural build so the loading screen can draw.
                await EffectWarmup.Draw(this,batch);
                double loadingMs=clock.Elapsed.TotalMilliseconds;clock.Restart();var pipelinesBefore=GraphicsQuality.PipelineCompilations();
                _preparationStep="select-arena";SelectArena(id);
                double buildMs=clock.Elapsed.TotalMilliseconds;var drawMs=new double[3];
                for(int frame=0;frame<3;frame++)
                {
                    clock.Restart();
                    _preparationStep="miniature-draw-"+frame;
                    _viewport.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
                    await EffectWarmup.Draw(this,batch);
                    drawMs[frame]=clock.Elapsed.TotalMilliseconds;
                }
                clock.Restart();
                _preparationStep="readback";
                using var pixels=_viewport.GetTexture().GetImage();
                if(pixels.IsEmpty())throw new InvalidOperationException("Arena preview did not render: "+id);
                _preparationReadbacks++;
                _preparationTimings.Add(new{arena=id,loadingMs,buildMs,drawMs,readbackMs=clock.Elapsed.TotalMilliseconds,
                    pipelines=GraphicsQuality.PipelineCompilations().Zip(pipelinesBefore,(after,before)=>after-before).ToArray()});
            }
        }
        finally
        {
            _preparationStep="restore";
            if(!EffectWarmup.Stopping&&GodotObject.IsInstanceValid(this)&&IsInsideTree())
            {
                if(_viewport.Size!=outputSize)_viewport.Size=outputSize;
                if(selected.Length>0)SelectArena(selected);
                _arenaMount.Visible=visible;
            }
            _preparationStep="idle";
        }
    }

    private TempleStageView BuildMiniature(string id)
    {
        var layout=BlastStages.Get(id);
        var data=TempleStageView.LayoutData(layout);
        float scale=(id==BlastStages.SeaSick?8.0f:8.1f)/(id==BlastStages.SeaSick?29f:(Math.Max(layout.Width,layout.Height)+(id==BlastStages.InTheGutter?9.6f:0)));
        var miniature=new TempleStageView(new ArtMaterials()) {IncludeScenery=false,Scale=Vector3.One*scale,
            Position=new(id==BlastStages.SeaSick?-12.2f*scale:-layout.Width*scale/2,id==BlastStages.SeaSick?-.30f+2.1f*scale:0,-layout.Height*scale/2)};
        _arenaMount.AddChild(miniature);miniature.Build(data);
        if(id==BlastStages.BlizzardBattle)
            for(int z=1;z<layout.Height-1;z++)for(int x=1;x<layout.Width-1;x++)
                if(!layout.ClearCells.Contains((x,z)))miniature.AddChild(miniature.CreateCover(z*layout.Width+x));
        // Keep the authority terrain/materials, while trimming exterior scenery to the display plinth.
        foreach(var child in miniature.GetChildren())
        {
            if(child is Node3D scenery&&child.Name=="GreedyExterior"){scenery.Visible=false;continue;}
            // The trimmed display plinth has no open sea, so it needs no seabed.
            if(child is MeshInstance3D seabed&&(seabed.Name=="Seabed"||seabed.Name=="ObservationOceanBed"))seabed.Visible=false;
            if(child is MeshInstance3D water&&PrimitiveTemplates.Is(water.Mesh,"PlaneMesh")){water.Mesh=PrimitiveTemplates.With(water.Mesh,"size",new Vector2(layout.Width+.8f,layout.Height+.8f));water.Position=new(layout.Width/2f,-.53f,layout.Height/2f);}
            else if(child is MeshInstance3D exterior&&PrimitiveTemplates.Is(exterior.Mesh,"BoxMesh")&&(child.Name=="GardenExterior"||child.Name=="FrozenExterior"||child.Name=="FieldExterior"))
            {
                // ArtGeometry caches meshes used by gameplay too; resize a private menu copy.
                exterior.Mesh=PrimitiveTemplates.With(exterior.Mesh,"size",new Vector3(layout.Width+.8f,PrimitiveTemplates.Parameter(exterior.Mesh,"size").AsVector3().Y,layout.Height+.8f));
            }
            // Gameplay's deep sea foundation would project through the display plinth.
            else if(id!=BlastStages.SeaSick&&child is MeshInstance3D {Mesh:not null} terrain&&terrain.Mesh.GetAabb().Position.Y< -3.5f)terrain.Visible=false;
        }
        if(id==BlastStages.SeaSick)miniature.FitSeaSickMiniature(4.55f/scale);
        if(id==BlastStages.UpAndDown)miniature.FitUpAndDownMiniature(4.45f/scale,-.31f/scale);
        return miniature;
    }
    public LineupPose Pose(int slot)=>slot<_rosterModels.Count?new(_clock,_rosterModels[slot].WalkPose,_rosterModels[slot].Position.Y,_renderedAppearances[slot],_rosterModels[slot].IsVisibleInTree()):default;
    public void ConfigureRoster(LocalRoster roster,int selected)
    {
        _roster=roster;_selectedSlot=selected;
        for(int i=0;i<_rosterModels.Count;i++)
        {
            _renderedAppearances[i]=roster.Slots[i].Appearance;
            _rosterModels[i].SetSuitColor(ArtMaterials.PlayerColors[roster.Slots[i].Appearance]);
            Dim(_rosterModels[i],roster.Slots[i].Role==RosterRole.Off?.80f:0);
        }
    }
    private static void Dim(Node node,float transparency)
    {
        if(node is GeometryInstance3D geometry)geometry.Transparency=transparency;
        foreach(var child in node.GetChildren())Dim(child,transparency);
    }
    internal static StandardMaterial3D Surface(string color,float roughness=.4f,float metallic=0)=>new(){AlbedoColor=new Color(color),Roughness=roughness,Metallic=metallic};
    internal static MeshInstance3D Box(Node parent,Vector3 position,Vector3 size,Material material)
    {var mesh=new MeshInstance3D {Position=position,Mesh=PrimitiveTemplates.Get("BoxMesh",("size",size)),MaterialOverride=material};parent.AddChild(mesh);return mesh;}
    internal static MeshInstance3D ChamferBox(Node parent,Vector3 position,Vector3 size,Material material,float bevel=.08f)
    {
        var builder=new SurfaceTool();builder.Begin(Mesh.PrimitiveType.Triangles);
        float halfX=size.X/2,halfY=size.Y/2,halfZ=size.Z/2;
        Vector3[] Ring(float x,float y,float z,float corner)=>[new(-x+corner,y,z),new(x-corner,y,z),new(x,y-corner,z),new(x,-y+corner,z),new(x-corner,-y,z),new(-x+corner,-y,z),new(-x,-y+corner,z),new(-x,y-corner,z)];
        var rear=Ring(halfX-bevel,halfY-bevel,-halfZ,bevel*.3f);
        var rim=Ring(halfX,halfY,halfZ-bevel,bevel);
        var face=Ring(halfX-bevel,halfY-bevel,halfZ,bevel*.3f);
        void Triangle(Vector3 a,Vector3 b,Vector3 c)
        {
            var normal=(b-a).Cross(c-a).Normalized();
            // Godot's front faces are clockwise; keep the outward shading normal.
            foreach(var v in new[]{a,c,b}){builder.SetNormal(normal);builder.AddVertex(v);}
        }
        for(int i=0;i<8;i++)
        {
            int j=(i+1)%8;
            Triangle(new(0,0,halfZ),face[j],face[i]);
            Triangle(new(0,0,-halfZ),rear[i],rear[j]);
            Triangle(rear[i],rim[i],rim[j]);Triangle(rear[i],rim[j],rear[j]);
            Triangle(rim[i],face[i],face[j]);Triangle(rim[i],face[j],rim[j]);
        }
        var mesh=new MeshInstance3D {Position=position,Mesh=builder.Commit(),MaterialOverride=material};parent.AddChild(mesh);return mesh;
    }
    internal static MeshInstance3D Sphere(Node parent,Vector3 position,Vector3 scale,Material material)
    {var mesh=new MeshInstance3D {Position=position,Scale=scale,Mesh=PrimitiveTemplates.Get("SphereMesh",("radius",.5f),("height",1),("radial_segments",32),("rings",16)),MaterialOverride=material};parent.AddChild(mesh);return mesh;}
    internal static MeshInstance3D Cylinder(Node parent,Vector3 position,float radius,float height,Material material)
    {var mesh=new MeshInstance3D {Position=position,Mesh=PrimitiveTemplates.Get("CylinderMesh",("top_radius",radius),("bottom_radius",radius),("height",height),("radial_segments",48)),MaterialOverride=material};parent.AddChild(mesh);return mesh;}
    private void ApplyGraphics()
    {
        if(_graphicsRevision==GraphicsQuality.Revision)return;
        _environment.SsaoEnabled=GraphicsQuality.Current==GraphicsPreset.High;
        _environment.SsaoRadius=.4f;_environment.SsaoIntensity=.8f;_environment.SsaoPower=1.2f;
        _graphicsRevision=GraphicsQuality.Revision;
    }
    public override void _Process(double delta)
    {
        base._Process(delta);
        if(!IsVisibleInTree())return;
        ApplyGraphics();
        _clock+=delta;_untilDraw+=delta;
        if(_untilDraw<GraphicsQuality.MenuFrameInterval)return;float dt=(float)Math.Min(_untilDraw,.1);_untilDraw=0;
        bool modes=Page=="Modes";_turntable.Visible=modes;
        for(int i=0;i<_heroes.Count;i++)
        {
            var hero=_heroes[i];hero.Visible=modes;
            if(hero.Visible){hero.Animate(dt,i==1?dt*.35f:0);hero.RotationDegrees=new(0,(i==0?14:i==2?-16:0)+Mathf.Sin((float)_clock*.6f+i*1.7f)*6,0);}
        }
        for(int i=0;i<_rosterModels.Count;i++)
        {
            var player=_rosterModels[i];player.Visible=Quiet&&!Results;
            if(player.Visible)player.Animate(dt,i==_selectedSlot&&_roster?.Slots[i].Role!=RosterRole.Off?dt*2.1f:0);
        }
        _arenaMount.Visible=Page is "Setup" or "Practice" or "HostSetup";
        // The selected arena sways on its display stand so the miniature reads as a held object.
        if(_arenaMount.Visible)_arenaMount.RotationDegrees=new(21,-16+Mathf.Sin((float)_clock*.35f)*7,0);
        _bench.Visible=Quiet&&!Results;_resultsStage.Visible=Results;
        if(_wasResults!=Results){_wasResults=Results;_environment.AmbientLightEnergy=Results?.5f:.55f;}
        AnimateLandscape(dt);
        var mouse=GetGlobalMousePosition()/GetViewportRect().Size-new Vector2(.5f,.5f);
        _parallax=_parallax.Lerp(mouse,1-Mathf.Exp(-dt*2));
        _camera.Position=new(_parallax.X*.32f,4.5f-_parallax.Y*.18f,18.5f);
        _camera.LookAt(new Vector3(0,1.6f,-1));
        _viewport.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
    }
}
