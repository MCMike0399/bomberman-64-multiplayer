using System.Diagnostics;
using System.Numerics;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;

internal static class LocalMovementPreviewChecks
{
    internal static int Run()
    {
        int checks = 0;
        void Check(bool condition, string message) { if (!condition) throw new Exception(message); checks++; }
        long now = Stopwatch.Frequency * 5;
        var east = new PlayerInput(1, 0);
        var sent = new InputSendObservation(4, east, 15, now, now, 15, 15, 4);
        Vector2 Lead(PlayerInput input, long ack, InputSendObservation? sample = null, int generation = 4, long? snapshot = null) =>
            LocalMovementPreview.Offset(input, generation, ack, sample, snapshot ?? now, now);

        Check(Vector2.Distance(Lead(east, 12), new(.15f, 0)) < .0001f, "Movement is visible before the first send.");
        Check(Vector2.Distance(Lead(east, 12, sent), new(.3f, 0)) < .0001f, "Unacknowledged movement is bounded to two ticks.");
        Check(Lead(east, 15, sent) == Vector2.Zero, "Acknowledged movement no longer adds a lead.");
        Check(Lead(new(0, 1), 12, sent).Y > 0 && Lead(new(0, 1), 12, sent).X == 0, "A direction change discards old movement.");
        Check(Lead(east, 12, sent, generation: 5) == Vector2.Zero, "Reconnect invalidates older samples.");
        Check(Lead(east, 12, sent, snapshot: now - Stopwatch.Frequency) == Vector2.Zero, "Stale snapshots suppress movement projection.");
        Check(Lead(east, 12, sent with { CapturedAt = now - Stopwatch.Frequency }) == Vector2.Zero, "A stalled sender suppresses prediction.");
        Check(Lead(east with { A = true }, 12, sent) == Vector2.Zero && Lead(default, 12, sent) == Vector2.Zero, "Action and neutral input add no lead.");
        Check(Math.Abs(Lead(new(1, 1), 12).Length() - .15f) < .0001f, "Diagonal movement respects the fixed distance bound.");
        Vector2 offset = new(.3f, 0);
        foreach (Vector2 desire in new[] { Vector2.Zero, new Vector2(-.3f, 0) })
        {
            Vector2 forward = new(.03f, 0);
            Vector2 corrected = LocalMovementPreview.Reconcile(offset, desire, forward, 1f / 30);
            Check(forward.X + corrected.X >= offset.X - .0001f && corrected.X < offset.X,
                "Stopping or reversing consumes the lead while the drawn pose continues forward.");
        }
        Check(LocalMovementPreview.Reconcile(offset, Vector2.Zero, Vector2.Zero, 1f / 30).X is > 0 and < .3f,
            "An ineligible preview fades its lead over multiple frames.");
        return checks;
    }
}
