using Bomber.Client.Forge;
using Bomber.Client.Sessions;
using Bomber.Game.Forge;
using Godot;

namespace BlastCircuit.App;

public partial class GameRoot
{
    private const string ForgeScreen = "Forge";
    private bool InForgePlaytest => _session is LocalSession && _router.Origin == ForgeScreen;

    private void ConfigureForge(string[] args)
    {
        string? output = args.FirstOrDefault(arg => arg.StartsWith("--playtest-output=", StringComparison.Ordinal))?
            .Split('=', 2)[1];
        string directory = !string.IsNullOrWhiteSpace(output)
            ? System.IO.Path.Combine(System.IO.Path.GetFullPath(output), "forge-library")
            : ProjectSettings.GlobalizePath(PreferencesPath.StartsWith("user://qa-", StringComparison.Ordinal)
                ? PreferencesPath + ".forge" : "user://forge");
        _menu.Forge.Configure(new ForgeLibrary(directory));
        ApplicationShutdown.Current.ConfigureWindowCloseGuard(GuardForgeWindowClose);
        _menu.Forge.PlaytestRequested += StartForgePlaytest;
        _menu.Forge.LeaveRequested += () =>
        {
            if (_router.Top.Screen == ForgeScreen)
                Present(_router.Back().To, back: true);
        };
    }

    private bool GuardForgeWindowClose()
    {
        if (!_menu.Forge.HasUnsavedChanges) return false;
        if (ScreenName != "Quit") Navigate("Quit");
        return true;
    }

    private void StartForgePlaytest(ForgeDocument document)
    {
        if (ScreenName != ForgeScreen || _session is not null || _connecting) return;
        LocalSession session;
        try
        {
            session = LocalSession.StartForge(document, LocalMatchSeedOverride ?? System.Random.Shared.Next());
        }
        catch (ArgumentException error)
        {
            _menu.Forge.Notice(error.Message);
            return;
        }
        _lastServer = null;
        _practice = false;
        Begin(session, online: false, origin: ForgeScreen);
        _hud.ForgeTitle = document.Rules.Name + " · " + document.Map.Name;
    }
}
