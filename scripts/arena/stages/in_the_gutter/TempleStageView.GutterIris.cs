using System.Text.Json;
using Bomber.Game.Simulation.Rules;
using BlastCircuit.Rendering;
using Godot;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private const float GutterIrisScale=.76f;
    private Node3D? _gutterIris;
    private MeshInstance3D? _gutterIrisJet;
    private MeshInstance3D? _gutterIrisSplash;
    private StandardMaterial3D? _gutterIrisLens;
    private Node3D? _gutterCapWarning;
    private StandardMaterial3D? _gutterCapWarningPaint;
    private Vector3? _gutterIrisTarget;
    private bool _gutterIrisLocked;
    private float _gutterIrisYaw;

    private void BuildGutterIris(Material brick,Material cream,Material brass,Material dark)
    {
        float top=1.1f*HeightScale;
        var post=Prop(this,"CopperLockCenterBollard",new(10.5f,0,10.5f));
        Box(post,new(0,top/2-.04f,0),new(.90f,top-.08f,.90f),brick,.07f);
        Box(post,new(0,top-.06f,0),new(.96f,.12f,.96f),cream,.045f);
        Box(post,new(0,top+.20f,0),new(.24f,.44f,.24f),dark,.043f);
        _gutterIris=Prop(post,"CopperLockIrisGimbal",new(0,top+.56f,0),scale:GutterIrisScale);
        Bead(_gutterIris,Vector3.Zero,new(.91f,.85f,.78f),brass).Name="CopperLockIrisHousing";
        var eye=Prop(_gutterIris,"CopperLockIrisEye",new(0,.075f,.16f));
        PresentationMath.Orient(eye,new(-.38f,0,0));
        Bead(eye,Vector3.Zero,new(.74f,.62f,.55f),cream);
        Bead(eye,new(0,0,.19f),new(.40f,.38f,.21f),dark);
        _gutterIrisLens=new StandardMaterial3D{AlbedoColor=new("8dc1bd"),Roughness=.4f,
            EmissionEnabled=true,Emission=new("7bd1c8"),EmissionEnergyMultiplier=.12f};
        Bead(eye,new(0,-.01f,.283f),new(.23f,.25f,.08f),_gutterIrisLens).Name="CopperLockIrisLens";
        Bead(eye,new(-.057f,.067f,.326f),Vector3.One*.062f,cream);
        AddGutterWake(post,new(0,.07f,0),1);
        AddGutterFoam(post,new(0,.074f,0),1.1f);
        if(!IncludeScenery)return;

        _gutterCapWarning=Prop(this,"CopperLockPressureWarning",Vector3.Zero);
        _gutterCapWarning.Visible=false;
        _gutterCapWarningPaint=Glow(new("ffc568"),.45f,.72f);
        foreach(float side in new[]{-.90f,.90f})
        {
            Box(_gutterCapWarning,new(side,0,0),new(.105f,.018f,1.9f),_gutterCapWarningPaint,.008f);
            Box(_gutterCapWarning,new(0,0,side),new(1.9f,.018f,.105f),_gutterCapWarningPaint,.008f);
        }

        var spray=Glow(new("b5e7e3"),.65f);
        _gutterIrisJet=Bead(this,Vector3.Zero,Vector3.One,spray);
        _gutterIrisJet.Name="CopperLockIrisJet";
        _gutterIrisJet.Visible=false;
        _gutterIrisJet.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        _gutterIrisSplash=Bead(this,Vector3.Zero,Vector3.One,spray);
        _gutterIrisSplash.Name="CopperLockIrisSplash";
        _gutterIrisSplash.Visible=false;
        _gutterIrisSplash.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
    }

    private void SetGutterIrisTarget(JsonElement current)
    {
        _gutterIrisTarget=null;
        _gutterIrisLocked=false;
        if(!current.TryGetProperty("eye",out var eye)||eye.ValueKind!=JsonValueKind.Object)return;
        _gutterIrisTarget=new(eye.GetProperty("x").GetSingle(),eye.GetProperty("y").GetSingle()*HeightScale,
            eye.GetProperty("z").GetSingle());
        _gutterIrisLocked=eye.GetProperty("locked").GetBoolean();
    }

    private void ProcessGutterIris(float delta)
    {
        if(_gutterIris is null||_gutterIrisLens is null||_gutterIrisJet is null||_gutterIrisSplash is null)return;
        _gutterIrisJet.Visible=false;
        _gutterIrisSplash.Visible=false;
        if(_gutterCapWarning!=null)_gutterCapWarning.Visible=false;
        _gutterIrisLens.EmissionEnergyMultiplier=.12f;
        if(_gutterIrisTarget is not {} target)return;
        var origin=_gutterIris.Position+_gutterIris.GetParent<Node3D>().Position;
        var heading=target-origin;
        _gutterIrisYaw=Mathf.LerpAngle(_gutterIrisYaw,Mathf.Atan2(heading.X,heading.Z),1-Mathf.Exp(-5f*delta));
        _gutterIris.Basis=PresentationMath.Rotation(new(0,_gutterIrisYaw,0),Vector3.One*GutterIrisScale);
        if(!_gutterIrisLocked)return;

        float age=_gutterClock%GutterRules.IrisCycleSeconds;
        float charge=Mathf.Clamp(Mathf.InverseLerp(GutterRules.IrisChargeAt,GutterRules.IrisShotAt,age),0,1);
        if(_gutterCapWarning!=null&&_gutterCapWarningPaint!=null&&
            target.Y==GutterRules.CapHeight*HeightScale&&age<GutterRules.IrisImpactAt)
        {
            _gutterCapWarning.Position=target+Vector3.Up*.05f;
            _gutterCapWarning.Visible=true;
            _gutterCapWarningPaint.EmissionEnergyMultiplier=.35f+charge*.85f;
        }
        if(age<GutterRules.IrisShotAt)
        {
            _gutterIrisLens.EmissionEnergyMultiplier=.12f+charge*.77f;
            return;
        }
        Vector3 front=_gutterIris.Basis.Z;
        origin+=front*.49f+Vector3.Up*.12f;
        target+=Vector3.Up*.16f;
        float progress=(age-GutterRules.IrisShotAt)/GutterRules.IrisShotSeconds;
        if(progress<1)
        {
            var travel=target-origin;
            _gutterIrisJet.Position=origin.Lerp(target,progress);
            _gutterIrisJet.Basis=Basis.LookingAt(travel,Vector3.Up).Scaled(new(.10f,.10f,.64f));
            _gutterIrisJet.Visible=true;
        }
        else
        {
            float splash=Mathf.Clamp((age-GutterRules.IrisImpactAt)/GutterRules.IrisSplashSeconds,0,1);
            if(splash>=1)return;
            _gutterIrisSplash.Position=target;
            _gutterIrisSplash.Scale=new(.30f+splash*.63f,.18f*(1-splash),.20f+splash*.28f);
            _gutterIrisSplash.Visible=true;
        }
    }
}
