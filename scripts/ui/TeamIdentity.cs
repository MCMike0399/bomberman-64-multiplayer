using System.Text.Json;
using Bomber.Game.Matches;
using Godot;

namespace BlastCircuit.UI;

internal static class TeamIdentity
{
    public static BattleTeam Read(JsonElement data, string property = "team") =>
        data.ValueKind == JsonValueKind.Object && data.TryGetProperty(property, out var field) &&
        field.ValueKind == JsonValueKind.Number && field.TryGetInt32(out int value) && value is >= 1 and <= 4
            ? (BattleTeam)value : BattleTeam.None;

    public static string Mark(BattleTeam team) => team switch
    {
        BattleTeam.Red => "◆", BattleTeam.Blue => "●", BattleTeam.Green => "▲", BattleTeam.Yellow => "■", _ => "",
    };
    public static string Name(BattleTeam team) => $"{Mark(team)} {team}";
    public static Color Color(BattleTeam team) => team switch
    {
        BattleTeam.Red => new("ff898b"), BattleTeam.Blue => new("82c4ff"),
        BattleTeam.Green => new("94df9d"), BattleTeam.Yellow => new("ffe08a"),
        _ => ArcadeTheme.Cream,
    };
}
