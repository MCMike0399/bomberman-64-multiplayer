using Godot;
using Bomber.Game.Simulation.Rules;
using BlastCircuit.Rendering;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

/// <summary>Lost at Sea surge cues outside the marked footprint: three rim lanterns
/// count in each warning and an ocean swell rolls toward the flooding side.</summary>
public partial class TempleStageView
{
    private const int SeaCountInLanterns=3;
    private readonly StandardMaterial3D?[,] _seaCountIn=new StandardMaterial3D?[LostAtSeaRules.BeaconCount,SeaCountInLanterns];
    private readonly Node3D?[] _seaCrests=new Node3D?[2];
    private readonly Vector3[] _seaCrestState=new Vector3[2]; // x, z, height above the resting sea
    private StandardMaterial3D? _seaCrestWater,_seaCrestFoam;

    private void BuildSeaCountInLanterns(Material enamel,Material rubber)
    {
        float wall=Layout.At(0,1).ObstacleHeight!.Value*HeightScale;
        // Northwest offsets: side wall, rounded corner, then the far wall.
        Vector2[] corner=[new(.5f,7f),new(.72f,.72f),new(7f,.5f)];
        for(int index=0;index<LostAtSeaRules.BeaconCount;index++)
        {
            var beacon=LostAtSeaRules.Beacons[index];
            for(int step=0;step<SeaCountInLanterns;step++)
            {
                float x=beacon.X<Width/2?corner[step].X:Width-corner[step].X;
                float z=beacon.Z<Depth/2?corner[step].Y:Depth-corner[step].Y;
                var root=Prop(this,$"SurgeCountInLantern{index}_{step}",new(x,wall,z));
                Box(root,new(0,.13f,0),new(.1f,.26f,.1f),rubber,.02f);
                Box(root,new(0,.27f,0),new(.3f,.05f,.3f),enamel,.02f);
                var lens=new StandardMaterial3D{AlbedoColor=new("3e4757"),Roughness=.4f,
                    ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,DisableFog=true,
                    EmissionEnabled=true,Emission=new("ffb959"),EmissionEnergyMultiplier=0};
                var bulb=Bead(root,new(0,.45f,0),new(.34f,.32f,.34f),lens);
                bulb.Name="SurgeCountInLens";bulb.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                Bead(root,new(0,.63f,0),new(.26f,.08f,.26f),enamel);
                _seaCountIn[index,step]=lens;
            }
        }
    }

    private void ProcessSeaCountInLanterns(float progress)
    {
        bool night=_lighting?.Label=="Night";
        int lit=_seaWashAccepted?SeaCountInLanterns:Math.Min(SeaCountInLanterns,(int)(progress*SeaCountInLanterns)+1);
        for(int index=0;index<LostAtSeaRules.BeaconCount;index++)
        {
            bool struck=SeaSectorStruck(index);
            for(int step=0;step<SeaCountInLanterns;step++)
            {
                if(_seaCountIn[index,step] is not {} lens)continue;
                if(!struck||step>=lit)
                {
                    lens.AlbedoColor=new Color(night?"5a5650":"3e4757");
                    lens.Emission=new Color("ffb959");
                    lens.EmissionEnergyMultiplier=0;
                    continue;
                }
                bool newest=!_seaWashAccepted&&step==lit-1;
                lens.AlbedoColor=new Color(_seaWashAccepted?"c4f7ff":"ffbf4a");
                lens.Emission=new Color(_seaWashAccepted?"72dcff":"ff9a2e");
                lens.EmissionEnergyMultiplier=_seaWashAccepted?3.0f+.9f*PresentationMath.Sin(_seaVisualAge*23f)
                    :newest?2.6f+1.0f*PresentationMath.Sin(_seaVisualAge*14f):3.0f;
            }
        }
    }

    private void BuildSeaSwellCrests()
    {
        if(_water is null)return;
        // From the battle camera a swell reads by its outline: a band of lighter,
        // raised water with broken whitewater along the edge facing the pontoon.
        _seaCrestWater=new StandardMaterial3D{AlbedoColor=new(new Color("6cb2d6"),.72f),Roughness=.45f,
            Transparency=BaseMaterial3D.TransparencyEnum.Alpha,CullMode=BaseMaterial3D.CullModeEnum.Back};
        _seaCrestFoam=new StandardMaterial3D{AlbedoColor=new("e4f8fc"),Roughness=.7f};
        for(int slot=0;slot<_seaCrests.Length;slot++)
        {
            var crest=Prop(this,"OceanSwellCrest"+slot,Vector3.Zero);
            crest.Visible=false;
            Bead(crest,Vector3.Zero,new(2.6f,1,9.4f),_seaCrestWater).CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            // Local +X faces the pontoon.
            for(int fleck=0;fleck<13;fleck++)
            {
                float along=(fleck-6)*.66f,taper=1-Math.Abs(fleck-6)/7.5f;
                float wobble=.16f*PresentationMath.Sin(fleck*2.3f);
                float size=(.32f+.18f*Math.Abs(PresentationMath.Sin(fleck*1.7f)))*taper+.12f;
                Bead(crest,new(.72f+wobble,.38f*taper,along),new(size*1.25f,.2f,size*1.6f),_seaCrestFoam)
                    .CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
                if(fleck%3==0)
                    Bead(crest,new(.05f-wobble,.34f*taper,along+.3f),new(size*.6f,.12f,size*.7f),_seaCrestFoam)
                        .CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
            }
            _seaCrests[slot]=crest;
        }
    }

    private void ProcessSeaSwellCrests(float progress)
    {
        int slot=0;
        if(_seaCrestWater is not null)
            _seaCrestWater.AlbedoColor=new Color(new Color(_lighting?.Label=="Night"?"2d6690":"6cb2d6"),.72f);
        for(int index=0;index<LostAtSeaRules.BeaconCount&&slot<_seaCrests.Length;index++)
        {
            if(!SeaSectorStruck(index)||_seaCrests[slot] is not {} crest)continue;
            var beacon=LostAtSeaRules.Beacons[index];
            float side=beacon.X<Width/2?-1:1;
            float rest=side<0?-1.3f:Width+1.3f,far=side<0?-9.5f:Width+9.5f;
            float z=(beacon.Zone.Back+beacon.Zone.Front)/2,x,height;
            if(!_seaWashAccepted)
            {
                float travel=Mathf.SmoothStep(0,1,progress);
                x=Mathf.Lerp(far,rest,travel);height=Mathf.Lerp(.25f,1f,travel);
            }
            else
            {
                // The swell breaks against the pontoon as the deck wash spreads.
                x=rest-side*.9f*progress;height=1-progress;
            }
            float water=SceneryWaterHeight;
            crest.Visible=height>.02f;
            crest.Position=new(x,water-.36f+height*.34f,z);
            crest.Rotation=new(0,side<0?0:Mathf.Pi,0);
            crest.Scale=new(1,Math.Max(.05f,height),1);
            _seaCrestState[slot]=new(x,z,height);
            slot++;
        }
        for(;slot<_seaCrests.Length;slot++)
        {
            if(_seaCrests[slot] is {} idle)idle.Visible=false;
            _seaCrestState[slot]=default;
        }
    }

    /// <summary>Extra height a floating prop gains as a presented swell passes beneath it.</summary>
    private float SeaSwellLift(float x,float z)
    {
        float lift=0;
        foreach(var crest in _seaCrestState)
        {
            if(crest.Z<=0)continue;
            float along=1-Mathf.SmoothStep(3.4f,4.8f,Math.Abs(z-crest.Y));
            float across=x-crest.X;
            lift+=crest.Z*.55f*along*Mathf.Exp(-across*across/1.8f);
        }
        return lift;
    }
}
