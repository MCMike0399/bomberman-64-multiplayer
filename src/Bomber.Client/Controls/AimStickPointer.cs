using System.Numerics;
using Bomber.Game.Simulation.Rules;
namespace Bomber.Client.Controls;

/// <summary>Twin-stick throw pointing: right-stick tilt picks the direction, deflection the distance.
/// A spring-loaded stick sweeps back through shorter deflections when it is let go; a fast inward
/// sweep keeps the last target, so releasing the stick never shortens the chosen throw.</summary>
public sealed class AimStickPointer
{
    public const float MinRange = 1f;
    /// <summary>Real sticks rarely report a full 1.0, especially on diagonals.</summary>
    public const float OuterDeflection = .92f;
    /// <summary>Deflection lost per second that is treated as a release rather than deliberate aim.</summary>
    public const float ReleaseSpeed = 6f;
    private const float SmoothingSeconds = .03f;
    private float _previous;
    private Vector2 _deliberateDirection;
    private bool _returningToCenter;
    private Vector2? _held;

    /// <summary>Returns the landing offset in arena cells, or null at rest (the authority keeps the last one).</summary>
    public Vector2? Step(float x, float z, float dt)
    {
        var direction = InputPolicy.Direction(x, z, InputPolicy.StickDeadzone);
        if (direction == Vector2.Zero) { Reset(); return null; }
        double length = Math.Sqrt((double)x * x + (double)z * z);
        float deflection = (float)Math.Clamp((length - InputPolicy.StickDeadzone) / (OuterDeflection - InputPolicy.StickDeadzone), 0, 1);
        bool timedSample = float.IsFinite(dt) && dt > 0;
        float range = MinRange + .5f * deflection * (1 + deflection) * (BombThrowRules.MaxAimRange - MinRange);
        var target = direction * range;
        if (_held is { } kept)
        {
            bool sameDirection = Vector2.Dot(direction, _deliberateDirection) > .85f;
            bool pulledOutward = deflection > _previous + .04f;
            bool fallingFast = timedSample && (_previous - deflection) / dt > ReleaseSpeed;
            _returningToCenter = sameDirection && !pulledOutward && (_returningToCenter || fallingFast);
            if (_returningToCenter)
            {
                target = kept;
            }
            else if (timedSample)
            {
                float keptRange = kept.Length();
                var heading = kept / keptRange;
                float alignment = Vector2.Dot(heading, direction);
                // A decisive reversal takes effect immediately. Smaller turns ease without passing through center.
                if (alignment > -.5f)
                {
                    float weight = 1 - MathF.Exp(-dt / SmoothingSeconds);
                    float turn = MathF.Atan2(heading.X * direction.Y - heading.Y * direction.X, alignment);
                    var (sin, cos) = MathF.SinCos(turn * weight);
                    var easedDirection = new Vector2(heading.X * cos - heading.Y * sin, heading.X * sin + heading.Y * cos);
                    target = easedDirection * (keptRange + (range - keptRange) * weight);
                }
            }
        }
        _previous = deflection;
        if (!_returningToCenter) _deliberateDirection = direction;
        _held = target;
        return target;
    }

    public void Reset() { _previous = 0; _deliberateDirection = Vector2.Zero; _held = null; _returningToCenter = false; }
}
