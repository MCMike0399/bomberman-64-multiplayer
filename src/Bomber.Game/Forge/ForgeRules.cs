namespace Bomber.Game.Forge;
public sealed record ForgeRules
{
    public string Name { get; init; } = "Custom Battle";
    public ForgeMode Mode { get; init; } = ForgeMode.Survival;
    public int Bots { get; init; } = 1;
    public string BotDifficulty { get; init; } = "normal";
    public int Wins { get; init; } = 1;
    public int RoundSeconds { get; init; } = 120;
    public bool SuddenDeath { get; init; }
    public bool Ghosts { get; init; } = true;
    public int ScoreTarget { get; init; } = 3;
    public int RespawnSeconds { get; init; } = 2;
}
