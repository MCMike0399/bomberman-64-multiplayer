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
    private readonly ShaderMaterial?[] _seaTreadPaint=new ShaderMaterial?[LostAtSeaRules.BeaconCount];
    private readonly MeshInstance3D?[] _seaSurgePlanes=new MeshInstance3D?[2];
    private readonly ShaderMaterial?[] _seaSurgePaints=new ShaderMaterial?[2];
    private int _seaVisualBeacon=-1;
    private bool _seaVisualTwin,_seaVisualBrace,_seaVisualBlast;
    private float _seaVisualAge;
    private bool _seaImpactAccepted;
    private Color SeaSignalColor=>new(_seaVisualBlast
        ?(_seaImpactAccepted?"fff1ad":"ff7453"):(_seaImpactAccepted?"c4f7ff":"ffbf4a"));
    private Color SeaSignalEmission=>new(_seaVisualBlast
        ?(_seaImpactAccepted?"ff9f28":"ff3618"):(_seaImpactAccepted?"72dcff":"ff9a2e"));

    public void SetSeaSurge(JsonElement surge)
    {
        if(_seaSurgePlanes[0] is null)return;
        _seaVisualBeacon=-1;
        if(surge.ValueKind!=JsonValueKind.Object)return;
        int index=surge.GetProperty("beacon").GetInt32();
        if(index<0||index>=LostAtSeaRules.BeaconCount)return;
        _seaVisualBeacon=index;
        _seaVisualTwin=surge.TryGetProperty("twin",out var twin)&&twin.ValueKind==JsonValueKind.True;
        var brace=surge.TryGetProperty("brace",out var value)?value.ValueKind:JsonValueKind.Undefined;
        _seaVisualBrace=brace==JsonValueKind.True;
        _seaVisualBlast=brace==JsonValueKind.False;
        _seaVisualAge=surge.GetProperty("age").GetSingle();
        _seaImpactAccepted=_seaVisualAge>=LostAtSeaRules.WarningSeconds;
    }

    /// <summary>Sectors flooding in the current presented surge: one, or two for a swell set.</summary>
    private bool SeaSectorStruck(int beacon)=>_seaVisualBeacon>=0&&
        (beacon==_seaVisualBeacon||_seaVisualTwin&&beacon==LostAtSeaRules.Partner(_seaVisualBeacon));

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
            _seaTreadPaint[index]=paint;
            AddChild(new MeshInstance3D
            {
                Name="SalvageGripTread"+index,Mesh=plane,MaterialOverride=paint,
                Position=new((tread.Left+tread.Right)/2,.015f,(tread.Back+tread.Front)/2),
                Scale=new(width,1,depth),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            });
        }
        if(!IncludeScenery)return;
        for(int slot=0;slot<_seaSurgePlanes.Length;slot++)
        {
            _seaSurgePaints[slot]=new ShaderMaterial{Shader=StageShader(SeaSurgeShader),RenderPriority=-4};
            _seaSurgePlanes[slot]=new MeshInstance3D
            {
                Name=slot==0?"SalvageBeaconSector":"SalvageSwellSetSector",Mesh=plane,MaterialOverride=_seaSurgePaints[slot],Visible=false,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(_seaSurgePlanes[slot]);
        }
        BuildSeaCountInLanterns(enamel,rubber);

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
        if(_seaSurgePlanes[0] is null)return;
        bool surgeActive=_seaVisualBeacon>=0;
        // The decorative night pool can outshine the active sector's lens.
        if(_seaDeckWarmLight is {} light)light.Visible=!surgeActive;
        if(surgeActive&&WeatherActive)
        {
            float finish=_seaImpactAccepted?LostAtSeaRules.WarningSeconds+LostAtSeaRules.WashSeconds
                :LostAtSeaRules.WarningSeconds-.001f;
            _seaVisualAge=Math.Min(_seaVisualAge+delta,finish);
        }
        float progress=_seaImpactAccepted
            ?Mathf.Clamp((_seaVisualAge-LostAtSeaRules.WarningSeconds)/LostAtSeaRules.WashSeconds,0,1)
            :Mathf.Clamp(_seaVisualAge/LostAtSeaRules.WarningSeconds,0,1);

        int slot=0;
        for(int index=0;index<LostAtSeaRules.BeaconCount;index++)
        {
            bool struck=SeaSectorStruck(index);
            // Rubber in a flooding sector pulses cyan while standing on it braces a
            // player. Treads stay unlit when the sector is charging a Hurry blast.
            _seaTreadPaint[index]?.SetShaderParameter(Uniform.Brace,!_seaVisualBrace?0f:struck&&!_seaImpactAccepted
                ?.55f+.45f*PresentationMath.Sin(_seaVisualAge*9f):struck?1f-progress:0f);
            if(!struck)continue;
            var beacon=LostAtSeaRules.Beacons[index];
            var zone=beacon.Zone;
            float width=zone.Right-zone.Left,depth=zone.Front-zone.Back;
            var plane=_seaSurgePlanes[slot]!;var paint=_seaSurgePaints[slot]!;slot++;
            plane.Visible=true;
            plane.Position=new((zone.Left+zone.Right)/2,.042f,(zone.Back+zone.Front)/2);
            plane.Scale=new(width,1,depth);
            paint.SetShaderParameter(Uniform.ZoneSize,new Vector2(width,depth));
            paint.SetShaderParameter(Uniform.Inward,new Vector2(beacon.X<Width/2?1:-1,beacon.Z<Depth/2?1:-1));
            paint.SetShaderParameter(Uniform.Impact,_seaImpactAccepted);
            paint.SetShaderParameter(Uniform.Blast,_seaVisualBlast);
            paint.SetShaderParameter(Uniform.Progress,progress);
            if(_seaSectorLenses[index] is {} lens)
            {
                lens.AlbedoColor=SeaSignalColor;
                lens.Emission=SeaSignalEmission;
                lens.EmissionEnergyMultiplier=2.4f+.60f*PresentationMath.Sin(_seaVisualAge*11f);
            }
        }
        for(;slot<_seaSurgePlanes.Length;slot++)_seaSurgePlanes[slot]!.Visible=false;
        ProcessSeaCountInLanterns(progress);
        ProcessSeaSwellCrests(progress);
    }

    private const string SeaTreadShader="""
shader_type spatial;
uniform vec2 tread_size=vec2(5.0,2.0);
uniform float brace=0.0;
void fragment(){
    vec2 p=(UV+.5)*tread_size;
    vec2 borders=min(p,tread_size-p);
    float edge=min(borders.x,borders.y);
    float edge_band=1.0-smoothstep(.085,.11,edge);
    float hazard=step(.44,fract((p.x+p.y)*2.5));
    float centered=(tread_size.x>tread_size.y?p.y:p.x);
    float ribs=1.0-smoothstep(.05,.15,abs(fract(centered*7.0)-.5));
    vec3 stripe=mix(vec3(.81,.61,.26),vec3(.62,.97,1.0),brace);
    ALBEDO=mix(vec3(.095,.145,.195)+.037*ribs,mix(vec3(.13,.19,.24),stripe,hazard),edge_band);
    EMISSION=vec3(.25,.80,1.0)*brace*(.55*edge_band+.12*ribs);
    ROUGHNESS=.94;
}
""";

    private const string SeaSurgeShader="""
shader_type spatial;
render_mode unshaded, blend_mix, depth_draw_never;
uniform vec2 zone_size=vec2(10.5);
uniform vec2 inward=vec2(1.0);
uniform bool impact=false;
uniform bool blast=false;
uniform float progress=0.0;
void fragment(){
    vec2 uv=UV+.5;
    vec2 p=uv*zone_size;
    vec2 boundary=min(p,zone_size-p);
    float edge=min(boundary.x,boundary.y);
    float border=1.0-smoothstep(.12,.22,edge);
    float along=(uv.x*inward.x+uv.y*inward.y)*.5+.5-(inward.x+inward.y)*.25;
    if(impact && blast){
        float burn=1.0-smoothstep(.14,1.0,progress);
        float flash=1.0-smoothstep(0.0,.20,progress);
        float shock=1.0-smoothstep(.015,.09,abs(max(abs(uv.x-.5),abs(uv.y-.5))*2.0-progress*2.4));
        float embers=pow(max(0.0,sin(p.x*3.1+p.y*2.3-progress*38.0)),5.0);
        float heat=max(max(shock,flash),max(embers*.4,border*.65));
        ALBEDO=mix(vec3(.88,.11,.015),vec3(1.45,1.17,.57),heat);
        ALPHA=(.25+.52*heat)*burn;
    }else if(impact){
        float foam=1.0-smoothstep(.03,.16,abs(along-progress+sin(p.x*2.7+p.y)*.029));
        float spray=pow(max(0.0,sin(p.x*3.1+p.y*1.3+progress*29.0)),3.0);
        float recede=1.0-smoothstep(.40,1.0,progress);
        ALBEDO=mix(vec3(.11,.54,.71),vec3(.81,.98,1.0),max(foam,border)*.84);
        ALPHA=(.22+.30*foam+.20*border+.095*spray)*recede;
    }else{
        float chevrons=step(.68,fract(along*9.0-progress*3.5));
        float pulse=.78+.22*sin(progress*34.0);
        vec3 dark=blast?vec3(.45,.045,.023):vec3(.53,.25,.10);
        vec3 bright=blast?vec3(1.0,.25,.11):vec3(1.0,.67,.20);
        ALBEDO=mix(dark,bright,max(border,chevrons*.49));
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
