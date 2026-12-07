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
    private Node3D? _gutterIrisBody;
    private Node3D? _gutterLowerBill;
    private readonly List<(MeshInstance3D Wing, Vector3 RestRotation, int Side)> _gutterWings = [];
    private MeshInstance3D? _gutterIrisJet;
    private MeshInstance3D? _gutterIrisSplash;
    private StandardMaterial3D? _gutterBillGlow;
    private MeshInstance3D? _gutterCapWarning;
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
        var body = _gutterIrisBody = Prop(_gutterIris, "CopperLockSongbirdBody", Vector3.Zero);
        Sphere(body, new(0, -.23f, -.20f), new(1.12f, .91f, 1.23f), plumage);
        Sphere(body, new(0, .23f, .035f), new(1.39f, 1.21f, 1.30f), plumage)
            .Name = "CopperLockSongbirdHead";
        var crest = Sphere(body, new(-.11f, .82f, -.12f), new(.30f, .31f, .37f), plumage);
        crest.Rotation = new(-.50f, 0, .33f);
        Sphere(body, new(.13f, .78f, -.23f), new(.23f, .25f, .32f), plumage);

        foreach (int side in new[] { -1, 1 })
        {
            var wing = Sphere(body, new(side * .53f, -.25f, -.18f), new(.37f, .35f, .74f), wingPaint);
            wing.Rotation = new(.30f, -side * .31f, side * .36f);
            _gutterWings.Add((wing, wing.Rotation, side));
            Sphere(_gutterIris, new(side * .21f, -.52f, .24f), new(.28f, .17f, .32f), billPaint);

            var eye = Prop(body, "CopperLockSongbirdEye", new(side * .31f, .33f, .58f));
            eye.Rotation = new(-.22f, side * .44f, 0);
            Sphere(eye, Vector3.Zero, new(.19f, .265f, .11f), eyePaint);
            Sphere(eye, new(-.027f, .051f, .050f), Vector3.One * .054f, wingPaint);
            var cheek = Sphere(body, new(side * .46f, .11f, .485f), new(.23f, .123f, .073f), blush);
            cheek.Rotation = new(.06f, side * .62f, 0);
        }

        // The pressure aperture lives in the seam of the toy's bill.
        Sphere(body, new(0, .102f, .715f), new(.44f, .205f, .49f), billPaint);
        _gutterLowerBill = Prop(body, "CopperLockSongbirdLowerBill", new(0, .008f, .60f));
        Sphere(_gutterLowerBill, new(0, -.049f, .12f), new(.37f, .127f, .43f), billPaint);
        _gutterBillGlow = new StandardMaterial3D
        {
            AlbedoColor = new("703f36"), Roughness = .56f, EmissionEnabled = true,
            Emission = new("ffd282"), EmissionEnergyMultiplier = .12f
        };
        Sphere(body, GutterJetMuzzle - Vector3.Back * .08f, new(.24f, .055f, .18f), _gutterBillGlow)
            .Name = "CopperLockPressureNozzle";
        AddGutterWake(post,new(0,.07f,0),1);
        AddGutterFoam(post,new(0,.074f,0),1.1f);
        if(!IncludeScenery)return;

        _gutterCapWarningPaint = Glow(new("ffc568"), .45f, .72f);
        _gutterCapWarning = GutterRing(this, Vector3.Zero, GutterRules.IrisHitRadius, .025f,
            _gutterCapWarningPaint, new(Mathf.Pi / 2, 0, 0));
        _gutterCapWarning.Name = "CopperLockPressureWarning";
        _gutterCapWarning.Visible = false;
        _gutterCapWarning.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;

        var spray=Glow(new("b5e7e3"),.65f);
        _gutterIrisJet=Bead(this,Vector3.Zero,Vector3.One,spray);
        _gutterIrisJet.Name="CopperLockIrisJet";
        _gutterIrisJet.Visible=false;
        _gutterIrisJet.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        _gutterIrisSplash = GutterRing(this, Vector3.Zero, GutterRules.IrisHitRadius, .03f, spray);
        _gutterIrisSplash.Name = "CopperLockIrisSplash";
        _gutterIrisSplash.Visible = false;
        _gutterIrisSplash.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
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

    private static Transform3D GutterShotPose(float pitch, float windup, float snap, float recoil) =>
        new(PresentationMath.Rotation(new(pitch - .22f * windup + .10f * snap - .16f * recoil, 0, 0),
                new(1 + .06f * windup, 1 - .09f * windup, 1 + .08f * snap)),
            new(0, -.08f * windup, -.12f * windup + .10f * snap - .11f * recoil));

    private void ProcessGutterIris(float delta)
    {
        if (_gutterIris is null || _gutterIrisBody is null || _gutterLowerBill is null ||
            _gutterBillGlow is null || _gutterIrisJet is null || _gutterIrisSplash is null ||
            _gutterCapWarning is null || _gutterCapWarningPaint is null)
            return;

        _gutterIrisJet.Visible = _gutterIrisSplash.Visible = _gutterCapWarning.Visible = false;
        float age = _gutterClock % GutterRules.IrisCycleSeconds;
        float shotAge = age - GutterRules.IrisShotAt;
        bool locked = _gutterIrisLocked && age >= GutterRules.IrisChargeAt &&
            age < GutterRules.IrisImpactAt + GutterRules.IrisSplashSeconds;
        float charge = locked ? Mathf.Clamp(Mathf.InverseLerp(GutterRules.IrisChargeAt, GutterRules.IrisShotAt, age), 0, 1) : 0;
        float windup = shotAge < 0 ? Mathf.SmoothStep(.54f, .90f, charge) : 0;
        float snap = locked && shotAge >= 0 ? 1 - Mathf.SmoothStep(0, .105f, shotAge) : 0;
        float recoil = locked && shotAge >= 0 ?
            Mathf.SmoothStep(0, .095f, shotAge) * (1 - Mathf.SmoothStep(.095f, .40f, shotAge)) : 0;

        var post = _gutterIris.GetParent<Node3D>();
        var pivot = post.Position + _gutterIris.Position;
        float pitch = 0;
        if (_gutterIrisTarget is {} target)
        {
            var heading = target + Vector3.Up * .07f - pivot;
            float yaw = Mathf.Atan2(heading.X, heading.Z);
            _gutterIrisYaw = locked && charge >= .90f ? yaw :
                Mathf.LerpAngle(_gutterIrisYaw, yaw, 1 - Mathf.Exp(-10 * delta));
            pitch = Mathf.Atan2(-heading.Y, new Vector2(heading.X, heading.Z).Length()) * (locked ? 1 : .45f);
            pitch = Mathf.Clamp(pitch, -.42f, .42f);
        }
        _gutterIris.Basis = PresentationMath.Rotation(new(0, _gutterIrisYaw, 0), Vector3.One * GutterIrisScale);
        _gutterIrisBody.Transform = GutterShotPose(pitch, windup, snap, recoil);
        _gutterLowerBill.Rotation = new(.32f * snap + .09f * windup, 0, 0);
        foreach (var (wing, rest, side) in _gutterWings)
            wing.Rotation = rest + new Vector3(-.19f * recoil, 0, -side * (.29f * windup + .16f * recoil));
        _gutterBillGlow.EmissionEnergyMultiplier = .12f + (shotAge < 0 ? .77f * charge : 1.4f * snap);

        if (!locked || _gutterIrisTarget is not {} aim) return;
        var impact = aim + Vector3.Up * .07f;
        if (aim.Y == GutterRules.CapHeight * HeightScale && age < GutterRules.IrisImpactAt)
        {
            _gutterCapWarning.Position = aim + Vector3.Up * .043f;
            _gutterCapWarningPaint.EmissionEnergyMultiplier = .46f + charge * .94f;
            _gutterCapWarning.Visible = true;
        }
        if (shotAge < 0) return;

        float progress = shotAge / GutterRules.IrisShotSeconds;
        if (progress < 1)
        {
            // Rebuild the muzzle at release, so a delayed snapshot cannot drag
            // the travelling dart back toward the bird as it recoils.
            var release = GutterShotPose(pitch, 0, 1, 0);
            var origin = post.Position + _gutterIris.Transform * (release * GutterJetMuzzle);
            var travel = impact - origin;
            var head = origin.Lerp(impact, progress);
            float length = Mathf.Clamp(travel.Length() * progress, .06f, .84f);
            _gutterIrisJet.Position = head - travel.Normalized() * (length * .5f);
            _gutterIrisJet.Basis = Basis.LookingAt(travel, Vector3.Up) * Basis.FromScale(new(.13f, .13f, length));
            _gutterIrisJet.Visible = true;
        }
        else
        {
            float splash = Mathf.Clamp((age - GutterRules.IrisImpactAt) / GutterRules.IrisSplashSeconds, 0, 1);
            float radius = Mathf.Lerp(.30f, 1.15f, Mathf.SmoothStep(0, 1, splash));
            _gutterIrisSplash.Position = aim + Vector3.Up * .049f;
            _gutterIrisSplash.Basis = PresentationMath.Rotation(new(Mathf.Pi / 2, 0, 0),
                new(radius, Mathf.Max(.05f, 1 - splash), radius));
            _gutterIrisSplash.Visible = true;
        }
    }
}
