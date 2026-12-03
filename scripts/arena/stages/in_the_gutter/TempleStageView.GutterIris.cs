using System.Text.Json;
using Bomber.Game.Simulation.Rules;
using BlastCircuit.Rendering;
using Godot;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private const float GutterIrisScale = .85f;
    private static readonly Vector3 GutterJetMuzzle = new(0, -.15f, .83f);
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
        var enamel = _art.Toy(new Color("cf9a49"), .59f);
        var teal = _art.Toy(new Color("367b77"), .62f);
        var ivory = _art.Toy(new Color("fff0c7"), .74f);
        Box(post, new(0, top + .30f, 0), new(.64f, .64f, .64f), teal, .09f);
        Bead(post, new(0, top + .60f, 0), new(.86f, .22f, .86f), dark);
        // The wider housing turns above the standing space around the center post.
        _gutterIris = Prop(post, "CopperLockIrisGimbal", new(0, top + 1.01f, 0), scale: GutterIrisScale);
        Bead(_gutterIris, new(0, -.04f, -.10f), new(1.44f, .79f, 1.31f), teal)
            .Name = "CopperLockIrisUnderbody";
        Bead(_gutterIris, new(0, .12f, -.18f), new(1.58f, .81f, 1.38f), enamel)
            .Name = "CopperLockIrisShell";
        foreach (int side in new[] { -1, 1 })
        {
            var cheek = Bead(_gutterIris, new(side * .63f, -.12f, -.14f), new(.47f, .23f, .82f), brass);
            cheek.Rotation = new(0, side * .34f, 0);
        }

        Bead(_gutterIris, new(0, GutterJetMuzzle.Y, .55f), new(.48f, .29f, .56f), brass)
            .Name = "CopperLockPressureNozzle";
        Bead(_gutterIris, GutterJetMuzzle, new(.27f, .15f, .05f), dark);

        var eye = Prop(_gutterIris, "CopperLockIrisEye", new(0, .22f, .34f));
        eye.Rotation = new(-.32f, 0, 0);
        Bead(eye, Vector3.Zero, new(1.01f, .64f, .50f), dark);
        Bead(eye, new(0, 0, .16f), new(.83f, .50f, .32f), ivory);
        Bead(eye, new(0, 0, .27f), new(.47f, .39f, .20f), teal);
        _gutterIrisLens = new StandardMaterial3D
        {
            AlbedoColor = new("173b41"), Roughness = .33f, EmissionEnabled = true,
            Emission = new("5be0ce"), EmissionEnergyMultiplier = .12f
        };
        Bead(eye, new(0, 0, .35f), new(.25f, .29f, .09f), _gutterIrisLens).Name = "CopperLockIrisLens";
        Bead(eye, new(-.07f, .08f, .386f), Vector3.One * .083f, ivory);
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
        _gutterIris.Basis = PresentationMath.Rotation(new(0, _gutterIrisYaw, 0), Vector3.One * GutterIrisScale);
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
        origin += _gutterIris.Basis * GutterJetMuzzle;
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
