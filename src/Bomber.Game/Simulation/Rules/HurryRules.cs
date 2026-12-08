namespace Bomber.Game.Simulation.Rules;

/// <summary>Round-clock timing shared by battle hazards, forecasts and visuals.</summary>
public static class HurryRules
{
    private const int MaximumWindowSeconds = 60;

    public static int WindowSeconds(int roundSeconds) => Math.Min(roundSeconds, MaximumWindowSeconds);

    public static int StartsAt(int roundSeconds) => roundSeconds - WindowSeconds(roundSeconds);

    public static double Progress(int roundSeconds, double timeLeft)
    {
        int window = WindowSeconds(roundSeconds);
        return Math.Clamp(window - timeLeft, 0, window) / window;
    }

    // Sweep pairs of columns and leave the center lane intact on odd-width arenas.
    private static int WallPairs(int width) => width / 2;

    public static float WallColumnsPerSecond(int width, int roundSeconds) =>
        (float)WallPairs(width) / WindowSeconds(roundSeconds);

    public static double WallProgress(int width, int roundSeconds, double timeLeft) =>
        WallPairs(width) * Progress(roundSeconds, timeLeft);
}
