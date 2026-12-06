using System.Text.Json;
using Bomber.Game.Simulation.Rules;
using BlastCircuit.Rendering;
using Godot;
using static BlastCircuit.Rendering.ArtGeometry;

namespace BlastCircuit.Arena.Stages;

public partial class TempleStageView
{
    private const float GutterIrisScale = .85f;
    private static readonly Vector3 GutterJetMuzzle = new(0, .035f, .97f);
    private Node3D? _gutterIris;
    private MeshInstance3D? _gutterIrisJet;
    private MeshInstance3D? _gutterIrisSplash;
    private StandardMaterial3D? _gutterBillGlow;
    private Node3D? _gutterCapWarning;
    private StandardMaterial3D? _gutterCapWarningPaint;
    private Vector3? _gutterIrisTarget;
    private bool _gutterIrisLocked;
    private float _gutterIrisYaw;

    private void BuildGutterIris(Material brick,Material cream,Material brass)
    {
        float top=1.1f*HeightScale;
        var post=Prop(this,"CopperLockCenterBollard",new(10.5f,0,10.5f));
        Box(post,new(0,top/2-.04f,0),new(.90f,top-.08f,.90f),brick,.07f);
        Box(post,new(0,top-.06f,0),new(.96f,.12f,.96f),cream,.045f);
        var plumage = _art.Toy(new Color("f5bc57"), .71f);
        var wingPaint = _art.Toy(new Color("fff0c6"), .77f);
        var billPaint = _art.Toy(new Color("eb934d"), .67f);
        var blush = _art.Toy(new Color("f09a83"), .84f);
        var eyePaint = _art.Toy(new Color("392f39"), .54f);
        var pedestal = _art.Toy(new Color("39756f"), .72f);
        RoundedBox(post, new(0, top + .35f, 0), new(.63f, .73f, .63f), pedestal, .56f);
        Sphere(post, new(0, top + .72f, 0), new(.77f, .22f, .77f), brass);
        // The round body and wings overhang the pillar but clear standing players.
        _gutterIris = Prop(post, "CopperLockIrisGimbal", new(0, top + 1.25f, 0), scale: GutterIrisScale);
        Sphere(_gutterIris, new(0, -.23f, -.20f), new(1.12f, .91f, 1.23f), plumage);
        Sphere(_gutterIris, new(0, .23f, .035f), new(1.39f, 1.21f, 1.30f), plumage)
            .Name = "CopperLockSongbirdHead";
        var crest = Sphere(_gutterIris, new(-.11f, .82f, -.12f), new(.30f, .31f, .37f), plumage);
        crest.Rotation = new(-.50f, 0, .33f);
        Sphere(_gutterIris, new(.13f, .78f, -.23f), new(.23f, .25f, .32f), plumage);

        foreach (int side in new[] { -1, 1 })
        {
            var wing = Sphere(_gutterIris, new(side * .53f, -.25f, -.18f), new(.37f, .35f, .74f), wingPaint);
            wing.Rotation = new(.30f, -side * .31f, side * .36f);
            Sphere(_gutterIris, new(side * .21f, -.52f, .24f), new(.28f, .17f, .32f), billPaint);

            var eye = Prop(_gutterIris, "CopperLockSongbirdEye", new(side * .31f, .33f, .58f));
            eye.Rotation = new(-.22f, side * .44f, 0);
            Sphere(eye, Vector3.Zero, new(.19f, .265f, .11f), eyePaint);
            Sphere(eye, new(-.027f, .051f, .050f), Vector3.One * .054f, wingPaint);
            var cheek = Sphere(_gutterIris, new(side * .46f, .11f, .485f), new(.23f, .123f, .073f), blush);
            cheek.Rotation = new(.06f, side * .62f, 0);
        }

        // The pressure aperture lives in the seam of the toy's bill.
        Sphere(_gutterIris, new(0, .102f, .715f), new(.44f, .205f, .49f), billPaint);
        Sphere(_gutterIris, new(0, -.041f, .72f), new(.37f, .127f, .43f), billPaint);
        _gutterBillGlow = new StandardMaterial3D
        {
            AlbedoColor = new("703f36"), Roughness = .56f, EmissionEnabled = true,
            Emission = new("ffd282"), EmissionEnergyMultiplier = .12f
        };
        Sphere(_gutterIris, GutterJetMuzzle - Vector3.Back * .08f, new(.24f, .055f, .18f), _gutterBillGlow)
            .Name = "CopperLockPressureNozzle";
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
        if(_gutterIris is null||_gutterBillGlow is null||_gutterIrisJet is null||_gutterIrisSplash is null)return;
        _gutterIrisJet.Visible=false;
        _gutterIrisSplash.Visible=false;
        if(_gutterCapWarning!=null)_gutterCapWarning.Visible=false;
        _gutterBillGlow.EmissionEnergyMultiplier=.12f;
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
            _gutterBillGlow.EmissionEnergyMultiplier=.12f+charge*.77f;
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
