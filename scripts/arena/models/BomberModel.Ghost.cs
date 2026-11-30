using Godot;

namespace BlastCircuit.Arena.Models;

public partial class BomberModel
{
    private static readonly Vector3 GloveCenter = new(0, -.22f, .05f);
    private Transform3D _ghostHostHead;
    private float _ghostHostScale = 1;
    private float _ghostGripFloor;
    private float _ghostGripBlend, _grippedNameLift, _grippedNameTarget;
    private bool? _ghostNameBeforeGrip;

    internal (Vector3 Left, Vector3 Right) GripGloveCenters =>
        (_leftArm.ToGlobal(GloveCenter), _rightArm.ToGlobal(GloveCenter));

    internal void ApplyGripNameOffset(float dt)
    {
        if (_grippedNameLift == 0 && _grippedNameTarget == 0) return;
        _grippedNameLift = Mathf.MoveToward(_grippedNameLift, _grippedNameTarget, dt * 5);
        _grippedNameTarget = 0;
        _nameLabel.Position += Vector3.Up * _grippedNameLift;
    }

    internal void ApplyGhostPose(BomberModel? host, float dt)
    {
        if (!_ghost)
        {
            _ghostGripBlend = 0;
            UpdateGhostName(false);
            return;
        }
        var arena = GetParentNode3D();
        if (host is not null)
        {
            _ghostHostHead = arena.GlobalTransform.AffineInverse() * host._head.GlobalTransform;
            _ghostHostScale = host.StatusScale;
            _ghostGripFloor = float.NegativeInfinity;
            if (host.KnockdownPose > 0)
            {
                // A flopped helmet turns its rear grip points into the floor.
                // Keep the contact frame near the visible sides as the host tumbles.
                Basis helmet = _ghostHostHead.Basis;
                Quaternion facing = helmet.Orthonormalized().GetRotationQuaternion()
                    .Slerp(host.Quaternion, host.KnockdownPose);
                _ghostHostHead.Basis = new Basis(facing) * Basis.FromScale(helmet.Scale);
                _ghostGripFloor = host.Position.Y;
            }
        }

        _ghostGripBlend = Mathf.MoveToward(_ghostGripBlend, host is null ? 0 : 1, dt * (host is null ? 5 : 9));
        float grip = Mathf.SmoothStep(0, 1, _ghostGripBlend);
        if (grip > 0)
        {
            // The socket rides the rendered helmet, including its bob, turns and hit reactions.
            var approach = new Vector3(0, .19f, -.30f) * Mathf.Sin(grip * Mathf.Pi);
            Vector3 gripPosition = _ghostHostHead * new Vector3(0, -.37f, -.51f);
            gripPosition.Y = Mathf.Max(gripPosition.Y, _ghostGripFloor);
            Position = Position.Lerp(gripPosition, grip) + _ghostHostHead.Basis * approach;
            Quaternion facing = Basis.Orthonormalized().GetRotationQuaternion();
            Quaternion headFacing = _ghostHostHead.Basis.Orthonormalized().GetRotationQuaternion();
            Vector3 gripScale = Scale * Mathf.Lerp(1, _ghostHostScale, grip);
            Basis = new Basis(facing.Slerp(headFacing, grip)) * Basis.FromScale(gripScale);
        }

        float hover = Mathf.Sin(_time * 4);
        float wriggle = Mathf.Sin(_time * 10);
        _body.Position = new Vector3(0, Mathf.Lerp(.22f + hover * .075f, 0, grip), 0);
        _body.Scale = Vector3.One;
        _body.Rotation = new(
            Mathf.Lerp(.12f + _speed * .26f, .10f + wriggle * .035f, grip), 0,
            Mathf.Lerp(_bank.Value * .6f + hover * .06f, wriggle * .055f, grip));
        _upperBody.Rotation = Vector3.Zero;
        _head.Scale = Vector3.One;
        _head.Rotation = _head.Rotation.Lerp(new Vector3(-.10f, wriggle * .08f, -wriggle * .04f), grip);
        _leftLeg.Position = new(-.15f, .40f, 0);
        _rightLeg.Position = new(.15f, .40f, 0);
        float splay = Mathf.Lerp(.19f, .36f, grip);
        _leftLeg.Rotation = new(Mathf.Lerp(.4f + hover * .12f, -.64f + wriggle * .11f, grip), 0, -splay);
        _rightLeg.Rotation = new(Mathf.Lerp(.5f - hover * .12f, -.57f - wriggle * .11f, grip), 0, splay);
        float toeCurl = Mathf.Lerp(.15f, .39f, grip);
        _leftBoot.Rotation = new(toeCurl, Mathf.Lerp(-.24f, .35f, grip), 0);
        _rightBoot.Rotation = new(toeCurl, Mathf.Lerp(.17f, -.35f, grip), 0);
        _leftBoot.Scale = _rightBoot.Scale = BootScale;
        _leftArm.Position = new(-.25f, .68f, 0);
        _rightArm.Position = new(.25f, .68f, 0);
        _leftArm.Rotation = new(-.7f + hover * .13f, 0, -.77f);
        _rightArm.Rotation = new(-.7f - hover * .13f, 0, .77f);
        _leftArm.Scale = _rightArm.Scale = Vector3.One;
        if (grip > 0)
        {
            var helmet = arena.GlobalTransform * _ghostHostHead;
            GripArm(_leftArm, helmet * new Vector3(-.36f, .12f, -.31f), grip);
            GripArm(_rightArm, helmet * new Vector3(.36f, .08f, -.31f), grip);
        }
        if (host is not null)
        {
            float antennaTop = host.ToLocal(_antennaBall.GlobalPosition + Vector3.Up * .30f).Y;
            host._grippedNameTarget = Mathf.Max(0, antennaTop - host._nameLabel.Position.Y + host._grippedNameLift) * grip;
        }
        UpdateGhostName(grip >= .5f);
    }

    private void UpdateGhostName(bool hide)
    {
        if (hide)
        {
            _ghostNameBeforeGrip ??= _nameLabel.Visible;
            _nameLabel.Visible = false;
        }
        else if (_ghostNameBeforeGrip is { } visible)
        {
            _nameLabel.Visible = visible;
            _ghostNameBeforeGrip = null;
        }
    }

    private void GripArm(Node3D arm, Vector3 contact, float blend)
    {
        Vector3 reach = _upperParts.ToLocal(contact) - arm.Position;
        float length = reach.Length();
        if (length < .001f) return;
        float stretch = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0, length * length - GloveCenter.Z * GloveCenter.Z)) / -GloveCenter.Y, .8f, 1.8f);
        Vector3 armScale = new(1, stretch, 1);
        Quaternion grip = new((GloveCenter * armScale).Normalized(), reach / length);
        arm.Quaternion = arm.Quaternion.Slerp(grip, blend);
        arm.Scale = Vector3.One.Lerp(armScale, blend);
    }
}
