using Bomber.Game.Simulation.Stages;

namespace Bomber.Game.Simulation.Rules;

/// <summary>Shared battle flood height, speed and elevation contact.</summary>
public static class FloodRules
{
    public const float InactiveLevel = -1;
    public const float InitialLevel = -.75f;
    public const float TutorialRisePerSecond = 1f / 12f;

    // Leave the Pyramid's tier-five crown and Up & Down's tier-four ring dry.
    private static float EndLevel(string stageId) => stageId == BlastStages.UpAndDown ? 3.75f : 4.25f;

    public static float RisePerSecond(string stageId, int roundSeconds) =>
        (EndLevel(stageId) - InitialLevel) / HurryRules.WindowSeconds(roundSeconds);

    public static float Level(string stageId, float fightSeconds, int roundSeconds)
    {
        if (fightSeconds < HurryRules.StartsAt(roundSeconds)) return InactiveLevel;
        var progress = HurryRules.Progress(roundSeconds, roundSeconds - (double)fightSeconds);
        return (float)(InitialLevel + (EndLevel(stageId) - InitialLevel) * progress);
    }

    public static bool Submerged(float surface, float water) => surface <= water;
}
