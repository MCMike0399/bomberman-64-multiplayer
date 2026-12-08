namespace Bomber.Game.Simulation.Rules;

/// <summary>Meteor pacing as Hurry runs down. A warning keeps its duration once announced.</summary>
public static class MeteorRules
{
    public const float OpeningFallSeconds = 1.2f;
    public const float MinimumFallSeconds = .85f;
    private const float OpeningGapSeconds = .9f;
    private const float MinimumGapSeconds = .25f;

    public static (float FallSeconds, float GapSeconds) Pacing(int roundSeconds, float timeLeft)
    {
        float progress = (float)HurryRules.Progress(roundSeconds, timeLeft);
        return (OpeningFallSeconds + (MinimumFallSeconds - OpeningFallSeconds) * progress,
            OpeningGapSeconds + (MinimumGapSeconds - OpeningGapSeconds) * progress);
    }
}
