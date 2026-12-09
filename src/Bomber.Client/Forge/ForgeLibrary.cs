using Bomber.Game.Forge;
namespace Bomber.Client.Forge;
public sealed class ForgeLibrary(string directory)
{
    private readonly string _directory = Path.GetFullPath(directory);
    private string PathFor(Guid id) => Path.Combine(_directory, id.ToString("D") + ".json");
    public IReadOnlyList<ForgeLibraryEntry> List()
    {
        if (!Directory.Exists(_directory)) return [];
        var entries = new List<ForgeLibraryEntry>();
        foreach (var path in Directory.EnumerateFiles(_directory, "*.json").OrderBy(p => p, StringComparer.Ordinal))
        {
            if (!Guid.TryParseExact(Path.GetFileNameWithoutExtension(path), "D", out var id) || id == Guid.Empty) continue;
            try
            {
                var document = Load(id);
                entries.Add(new(id, string.IsNullOrWhiteSpace(document.Map.Name) ? "Untitled draft" : document.Map.Name));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatException) { entries.Add(new(id, Path.GetFileName(path), ex.Message)); }
        }
        return entries.OrderBy(entry => entry.Error is not null).ThenBy(entry => entry.Name,StringComparer.OrdinalIgnoreCase).ThenBy(entry => entry.Id).ToArray();
    }
    public ForgeDocument Load(Guid id)
    {
        if (id == Guid.Empty) throw new ArgumentException("Creation identity is required.", nameof(id));
        using var stream = new FileStream(PathFor(id), FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Length > ForgeCodec.MaxBytes) throw new FormatException("Creation exceeds the size limit.");
        var bytes = new byte[(int)stream.Length]; stream.ReadExactly(bytes);
        var document = ForgeCodec.Decode(bytes);
        if (document.Id != id) throw new FormatException("Creation identity does not match its filename.");
        return document;
    }
    public void Save(ForgeDocument document)
    {
        var bytes = ForgeCodec.Encode(document);
        Directory.CreateDirectory(_directory);
        if (File.Exists(PathFor(document.Id))) _ = Load(document.Id);
        var temporary = Path.Combine(_directory, "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes); stream.Flush(true); }
            File.Move(temporary, PathFor(document.Id), true);
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
}
