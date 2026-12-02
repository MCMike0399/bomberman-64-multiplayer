using System.Diagnostics;
using System.Numerics;
using Bomber.Game.Matches;

namespace Bomber.Client.Sessions;

/// <summary>Bounded presentation lead for ordinary ground movement.</summary>
public static class LocalMovementPreview
{
    public static Vector2 Offset(PlayerInput input, int generation, long acknowledgment,
        InputSendObservation? send, long snapshotAt, long now)
    {
        if (snapshotAt <= 0 || snapshotAt > now || Stopwatch.GetElapsedTime(snapshotAt, now).TotalSeconds > .2 ||
            !float.IsFinite(input.X) || !float.IsFinite(input.Z) || input.A || input.B || input.R || input.Aim || input.Stop)
            return Vector2.Zero;

        var direction = new Vector2(Math.Clamp(input.X, -1, 1), Math.Clamp(input.Z, -1, 1));
        float length = direction.Length();
        if (length > 1) direction /= length;

        // Give a newly sampled direction one tick of immediate lead. Once the
        // socket has sampled it, bound the lead by its unacknowledged sequences.
        long ticks = 1;
        if (send is not null)
        {
            if (send.Generation != generation || send.CapturedAt > now ||
                Stopwatch.GetElapsedTime(send.CapturedAt, now).TotalSeconds > .15)
                return Vector2.Zero;
            if (send.Input.X == input.X && send.Input.Z == input.Z)
                ticks = Math.Clamp(send.CapturedSequence - acknowledgment, 0, 2);
        }
        return direction * (ticks * Bomber.Game.Simulation.BlastSession.OrdinaryPlayerSpeed / LocalMatch.TickRate);
    }

    public static Vector2 Reconcile(Vector2 current, Vector2 desired, Vector2 authorityAdvance, float seconds)
    {
        if (Vector2.Dot(current, desired) < 0) desired = Vector2.Zero;
        var change = desired - current;
        float distance = change.Length();
        if (distance == 0) return current;
        bool correcting = Vector2.Dot(change, current) < 0;
        float step = Math.Min(distance, (correcting ? 4.5f : 9f) * Math.Clamp(seconds, 0, .05f));
        if (correcting)
        {
            var heading = Vector2.Normalize(current);
            float advance = Vector2.Dot(authorityAdvance, heading);
            float retract = -Vector2.Dot(change / distance, heading);
            // An acknowledgment can consume the lead, but should not turn a
            // still-advancing authoritative pose into a backwards footstep.
            if (advance > 0 && retract > 0) step = Math.Min(step, advance / retract);
        }
        return current + change / distance * step;
    }
}
