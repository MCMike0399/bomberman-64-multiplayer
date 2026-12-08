using Bomber.Client.Forge;
using Bomber.Client.Sessions;
using Bomber.Game.Forge;

internal static class ForgeLibraryChecks
{
    public static int Run()
    {
        int checks = 0;
        var folder = Directory.CreateTempSubdirectory("blast-forge-");
        try
        {
            var library = new ForgeLibrary(folder.FullName);
            var document = ForgeDocument.Create();
            document = document with { Map = document.Map with { Name = "../A local court" } };
            library.Save(document);
            var path = Path.Combine(folder.FullName, document.Id.ToString("D") + ".json");
            Assert(File.Exists(path) && Directory.GetFiles(folder.FullName).SequenceEqual(new[] { path }), "Title changed the file path or save left debris.");
            Assert(new ForgeLibrary(folder.FullName).Load(document.Id).Map.Name == document.Map.Name, "A fresh library did not load the saved title.");

            var updated = document with { Rules = document.Rules with { Mode = ForgeMode.Tally, ScoreTarget = 7 } };
            library.Save(updated);
            Assert(library.List().Count == 1 && library.Load(document.Id).Rules == updated.Rules, "Resaving duplicated a creation or lost its rules.");

            var corrupt = ForgeDocument.Create();
            var badPath = Path.Combine(folder.FullName, corrupt.Id.ToString("D") + ".json");
            File.WriteAllText(badPath, "{invalid");
            Assert(library.List().Count == 2 && library.List().Single(entry => entry.Id == corrupt.Id).Error is not null, "A corrupt file hid the usable creation.");
            Reject<FormatException>(() => library.Save(corrupt));
            Assert(File.ReadAllText(badPath) == "{invalid", "A failed save overwrote a corrupt file.");

            Reject<ArgumentException>(() => new SessionSettings(Stage: ForgeCompiler.Compile(updated).Id).ToWireSettings());
            Assert(new SessionSettings().ToCreationSettings().Count == 16, "Forge altered room-creation settings.");
            Console.WriteLine($"PASS: {checks} Forge library and online exclusion checks");
            return checks;
        }
        finally { folder.Delete(recursive: true); }

        void Assert(bool condition, string reason)
        {
            if (!condition) throw new InvalidOperationException(reason);
            checks++;
        }
        void Reject<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (T) { checks++; return; }
            throw new InvalidOperationException("Expected " + typeof(T).Name);
        }
    }
}
