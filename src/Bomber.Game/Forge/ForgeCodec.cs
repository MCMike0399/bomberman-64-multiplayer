using System.Text.Json;
using System.Text.Json.Serialization;
namespace Bomber.Game.Forge;
public static class ForgeCodec
{
    public const int MaxBytes = 262144;
    private static readonly JsonSerializerOptions Options = new() { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, PropertyNameCaseInsensitive = false };
    public static byte[] Encode(ForgeDocument document)
    {
        CheckStructure(document);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(document, Options);
        if (bytes.Length > MaxBytes) throw new FormatException("Creation exceeds the size limit.");
        return bytes;
    }
    public static ForgeDocument Decode(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length == 0 || bytes.Length > MaxBytes) throw new FormatException("Creation is empty or exceeds the size limit.");
        try
        {
            using var json = JsonDocument.Parse(bytes.ToArray());
            CheckJson(json.RootElement);
            var document = JsonSerializer.Deserialize<ForgeDocument>(bytes, Options) ?? throw new FormatException("Creation is empty.");
            CheckStructure(document);
            return document;
        }
        catch (JsonException ex) { throw new FormatException("Creation contains invalid JSON: " + ex.Message, ex); }
        catch (NotSupportedException ex) { throw new FormatException("Creation contains unsupported data.", ex); }
    }
    private static void RequireFields(JsonElement element, params string[] fields)
    {
        if (element.ValueKind != JsonValueKind.Object) throw new FormatException("Creation contains an invalid object.");
        var remaining = new HashSet<string>(fields, StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
            if (!remaining.Remove(property.Name)) throw new FormatException("Creation contains an unknown or duplicate field: " + property.Name);
        if (remaining.Count != 0) throw new FormatException("Creation is missing fields: " + string.Join(", ", remaining));
    }
    private static void CheckJson(JsonElement root)
    {
        RequireFields(root, "Version", "Id", "Map", "Rules");
        var map = root.GetProperty("Map");
        RequireFields(map, "Name", "Width", "Height", "Cells");
        var cells = map.GetProperty("Cells");
        if (cells.ValueKind != JsonValueKind.Array || cells.GetArrayLength() > 441) throw new FormatException("Creation cells are invalid or too numerous.");
        foreach (var cell in cells.EnumerateArray()) RequireFields(cell, "Terrain", "Tier", "RampX", "RampZ", "Prop", "Spawn");
        RequireFields(root.GetProperty("Rules"), "Name", "Mode", "Bots", "BotDifficulty", "Wins", "RoundSeconds", "SuddenDeath", "Ghosts", "ScoreTarget", "RespawnSeconds");
    }
    internal static void CheckStructure(ForgeDocument? document)
    {
        if (document is null || document.Version != 1) throw new FormatException("Unsupported creation version.");
        if (document.Id == Guid.Empty || document.Map is null || document.Rules is null) throw new FormatException("Creation is missing its identity, map or rules.");
        var map = document.Map;
        if (map.Name is null || map.Name.Length > 120 || document.Rules.Name is null || document.Rules.Name.Length > 120 || document.Rules.BotDifficulty is null || document.Rules.BotDifficulty.Length > 20) throw new FormatException("Creation labels are missing or too long.");
        if (map.Width is < 9 or > 21 || map.Height is < 9 or > 21 || map.Cells.IsDefault || map.Cells.Length != map.Width * map.Height) throw new FormatException("Creation dimensions or cell count are invalid.");
        foreach (var cell in map.Cells)
            if (!Enum.IsDefined(cell.Terrain) || !Enum.IsDefined(cell.Prop) || cell.Tier is < 0 or > 2 || cell.RampX is < -1 or > 1 || cell.RampZ is < -1 or > 1 || cell.Spawn is < 0 or > 8) throw new FormatException("Creation contains an out-of-range cell value.");
        var rules = document.Rules;
        if (!Enum.IsDefined(rules.Mode)) throw new FormatException("Creation contains an unknown game mode.");
        if (rules.Bots is < 1 or > 7 || rules.BotDifficulty is not ("easy" or "normal" or "hard")
            || rules.Wins is < 1 or > 5 || rules.RoundSeconds is < 60 or > 300
            || rules.ScoreTarget is < 1 or > 20 || rules.RespawnSeconds is < 1 or > 6)
            throw new FormatException("Rules contain an out-of-range value.");
    }
}
