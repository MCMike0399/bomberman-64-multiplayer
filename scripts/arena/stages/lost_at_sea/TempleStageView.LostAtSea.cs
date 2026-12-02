using Godot;
using System.Text.Json;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private void BuildLostAtSea()
    {
        Name="LostAtSeaTerrain";
        BuildGlassBuoy();
    }

    private readonly StandardMaterial3D?[] _seaSectorLenses=new StandardMaterial3D?[LostAtSeaRules.BeaconCount];
    private MeshInstance3D? _seaSurgePlane;
    private ShaderMaterial? _seaSurgePaint;
    private int _seaVisualBeacon=-1;
    private float _seaVisualAge;
    private bool _seaWashAccepted;

    public void SetSeaSurge(JsonElement surge)
    {
        if(_seaSurgePlane is null)return;
        _seaVisualBeacon=-1;
        if(surge.ValueKind!=JsonValueKind.Object)return;
        int index=surge.GetProperty("beacon").GetInt32();
        if(index<0||index>=LostAtSeaRules.BeaconCount)return;
        _seaVisualBeacon=index;
        _seaVisualAge=surge.GetProperty("age").GetSingle();
        _seaWashAccepted=_seaVisualAge>=LostAtSeaRules.WarningSeconds;
    }

    private void BuildSeaSalvageDeck(Material enamel,Material rubber,Material orange)
    {
        for(int z=1;z<Depth-1;z++)for(int x=1;x<Width-1;x++)
        {
            if(Layout.At(x,z).Kind!=CellKind.Pillar)continue;
            var lens=BuildBuoyBeacon(x,z,enamel,rubber,orange);
            for(int i=0;i<LostAtSeaRules.BeaconCount;i++)
            {
                var beacon=LostAtSeaRules.Beacons[i];
                if(beacon.X==x&&beacon.Z==z)_seaSectorLenses[i]=lens;
            }
        }
        if(_seaSectorLenses.Any(lens=>lens is null))return;

        if(!SceneryMeshes.TryGetValue("lost-at-sea-deck-patch",out var plane))
        {
            var surface=new SurfaceTool();surface.Begin(Mesh.PrimitiveType.Triangles);
            BuoyQuad(surface,new(-.5f,0,-.5f),new(.5f,0,-.5f),new(.5f,0,.5f),new(-.5f,0,.5f),Vector3.Up);
            surface.Index();
            SceneryMeshes["lost-at-sea-deck-patch"]=plane=surface.Commit();
        }
        var treadShader=StageShader(SeaTreadShader);
        for(int index=0;index<LostAtSeaRules.BeaconCount;index++)
        {
            var tread=LostAtSeaRules.Beacons[index].Tread;
            float width=tread.Right-tread.Left,depth=tread.Front-tread.Back;
            var paint=new ShaderMaterial{Shader=treadShader};
            paint.SetShaderParameter("tread_size",new Vector2(width,depth));
            AddChild(new MeshInstance3D
            {
                Name="SalvageGripTread"+index,Mesh=plane,MaterialOverride=paint,
                Position=new((tread.Left+tread.Right)/2,.015f,(tread.Back+tread.Front)/2),
                Scale=new(width,1,depth),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        if(!IncludeScenery)return;
        _seaSurgePaint=new ShaderMaterial{Shader=StageShader(SeaSurgeShader),RenderPriority=-4};
        _seaSurgePlane=new MeshInstance3D
        {
            Name="SalvageBeaconSector",Mesh=plane,MaterialOverride=_seaSurgePaint,Visible=false,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_seaSurgePlane);

        var hatch=Prop(this,"SalvageWinchHatch",new(Width/2f,-.36f,Depth/2f));
        Box(hatch,Vector3.Zero,new(2.75f,.16f,2.3f),rubber,.09f);
        Box(hatch,new(0,.086f,0),new(2.56f,.024f,2.13f),enamel,.03f);
        foreach(float side in new[]{-1f,1f})
        {
            Box(hatch,new(side*.8f,.107f,0),new(.28f,.018f,1.87f),orange,.008f);
            Box(hatch,new(0,.116f,side*.81f),new(1.23f,.035f,.10f),rubber,.012f);
        }
    }

    private void ProcessSeaSurge(float delta)
    {
        if(_seaSurgePlane is null||_seaSurgePaint is null)return;
        bool surgeActive=_seaVisualBeacon>=0;
        _seaSurgePlane.Visible=surgeActive;
        // The decorative night pool can outshine the active sector's lens.
        if(_seaDeckWarmLight is {} light)light.Visible=!surgeActive;
        if(!surgeActive)return;

        if(WeatherActive)
        {
            float finish=_seaWashAccepted?LostAtSeaRules.WarningSeconds+LostAtSeaRules.WashSeconds
                :LostAtSeaRules.WarningSeconds-.001f;
            _seaVisualAge=Math.Min(_seaVisualAge+delta,finish);
        }

        var beacon=LostAtSeaRules.Beacons[_seaVisualBeacon];
        var zone=beacon.Zone;
        float width=zone.Right-zone.Left,depth=zone.Front-zone.Back;
        _seaSurgePlane.Position=new((zone.Left+zone.Right)/2,.042f,(zone.Back+zone.Front)/2);
        _seaSurgePlane.Scale=new(width,1,depth);
        _seaSurgePaint.SetShaderParameter("zone_size",new Vector2(width,depth));
        _seaSurgePaint.SetShaderParameter("inward",new Vector2(beacon.X<Width/2?1:-1,beacon.Z<Depth/2?1:-1));
        _seaSurgePaint.SetShaderParameter("wash",_seaWashAccepted);
        _seaSurgePaint.SetShaderParameter("progress",_seaWashAccepted
            ?Mathf.Clamp((_seaVisualAge-LostAtSeaRules.WarningSeconds)/LostAtSeaRules.WashSeconds,0,1)
            :Mathf.Clamp(_seaVisualAge/LostAtSeaRules.WarningSeconds,0,1));
        if(_seaSectorLenses[_seaVisualBeacon] is {} lens)
        {
            lens.AlbedoColor=new Color(_seaWashAccepted?"b3f5ff":"ffb941");
            lens.Emission=new Color(_seaWashAccepted?"72dcff":"ff992d");
            lens.EmissionEnergyMultiplier=2.4f+.60f*PresentationMath.Sin(_seaVisualAge*11f);
        }
    }

    private const string SeaTreadShader="""
shader_type spatial;
uniform vec2 tread_size=vec2(5.0,2.0);
void fragment(){
    vec2 p=(UV+.5)*tread_size;
    vec2 borders=min(p,tread_size-p);
    float edge=min(borders.x,borders.y);
    float edge_band=1.0-smoothstep(.085,.11,edge);
    float hazard=step(.44,fract((p.x+p.y)*2.5));
    float centered=(tread_size.x>tread_size.y?p.y:p.x);
    float ribs=1.0-smoothstep(.05,.15,abs(fract(centered*7.0)-.5));
    ALBEDO=mix(vec3(.095,.145,.195)+.037*ribs,mix(vec3(.13,.19,.24),vec3(.81,.61,.26),hazard),edge_band);
    ROUGHNESS=.94;
}
""";

    private const string SeaSurgeShader="""
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never;
uniform vec2 zone_size=vec2(10.5);
uniform vec2 inward=vec2(1.0);
uniform bool wash=false;
uniform float progress=0.0;
void fragment(){
    vec2 uv=UV+.5;
    vec2 p=uv*zone_size;
    vec2 boundary=min(p,zone_size-p);
    float edge=min(boundary.x,boundary.y);
    float border=1.0-smoothstep(.12,.22,edge);
    float along=(uv.x*inward.x+uv.y*inward.y)*.5+.5-(inward.x+inward.y)*.25;
    if(wash){
        float foam=1.0-smoothstep(.03,.16,abs(along-progress+sin(p.x*2.7+p.y)*.029));
        float spray=pow(max(0.0,sin(p.x*3.1+p.y*1.3+progress*29.0)),3.0);
        float recede=1.0-smoothstep(.40,1.0,progress);
        ALBEDO=mix(vec3(.11,.54,.71),vec3(.81,.98,1.0),max(foam,border)*.84);
        ALPHA=(.22+.30*foam+.20*border+.095*spray)*recede;
    }else{
        float chevrons=step(.68,fract(along*9.0-progress*3.5));
        float pulse=.78+.22*sin(progress*34.0);
        ALBEDO=mix(vec3(.53,.25,.10),vec3(1.0,.67,.20),max(border,chevrons*.49));
        ALPHA=(.08+max(border*.73,chevrons*.26))*pulse;
    }
}
""";

    private Node3D CreateSeaCargo(Node3D root,int cell)
    {
        root.Name="ObservationCargo"+cell;
        var wood=_art.Toy(new("cfae42"),.85f);var ends=_art.Toy(new("e9cb65"),.82f);
        var binding=_art.Toy(new("566879"),.7f);
        float height=Layout.SoftBlockHeight*HeightScale;
        Box(root,new(0,height/2,0),new(.82f,height,.82f),wood,.045f);
        foreach(float z in new[]{-.425f,.425f})
        {
            foreach(float sign in new[]{-1f,1f})
            {
                var brace=Box(root,new(0,height/2,z),new(.09f,height*1.1f,.035f),ends,.01f);
                brace.Rotation=new(0,0,sign*.72f);
            }
            foreach(float y in new[]{.075f,height-.075f})Box(root,new(0,y,z),new(.87f,.075f,.055f),binding,.01f);
        }
        Box(root,new(0,height+.015f,0),new(.88f,.03f,.88f),ends,.015f);
        return root;
    }
}
