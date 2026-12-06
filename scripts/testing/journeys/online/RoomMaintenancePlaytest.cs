using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Online;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task RoomMaintenance()
    {
        var origin = new Uri(_server);
        string? key = Godot.OS.GetEnvironment("BLAST_QA_OPERATOR_KEY");
        if (!origin.IsLoopback || string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("Maintenance QA requires an owned loopback server and fixture operator key.");

        using var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = origin, Timeout = TimeSpan.FromSeconds(8) };
        http.DefaultRequestHeaders.Add("x-api-key", key);
        http.DefaultRequestHeaders.Add(OnlineProtocol.HeaderName, OnlineProtocol.WireRevision);
        var fleet = await http.GetFromJsonAsync<JsonElement>("/realtime/v1/servers");
        string serverId = Uri.EscapeDataString(fleet.GetProperty("value").EnumerateArray().Single().GetProperty("serverId").GetString()!);
        var settings = new SessionSettings(Stage: "rock-garden", Bots: 0, Wins: 1, SuddenDeath: false, Ghosts: false) { Hosting = "server" };
        await _root.StartOnlineAsync(origin, "Amber", settings, NetworkMode.CreatePrivate);
        var host = (NetworkSession)_root.ActiveSession!;
        await using var guest = await NetworkSession.ConnectAsync(origin, "Cobalt", settings, NetworkMode.JoinCode, host.JoinCode);
        using var live = KeepFixtureLive(guest);
        await Until(() => host.Party is { CanStart: true, Alert: null } &&
            NamedButton("StartRoom").IsVisibleInTree() && !NamedButton("StartRoom").Disabled, "the room starts ready");
        try
        {
            await SetState("drain");
            await Until(() => host.Party is { CanStart: false, Alert: "server-restart" } && NamedButton("StartRoom").Disabled &&
                VisibleText(_root).Contains("New battles are paused") &&
                VisibleText(_root).Contains("Please leave this room"), "the waiting room warns the player and disables Start");
            await Capture("maintenance-lobby");
            await SetState("activate");
            await Until(() => host.Party is { CanStart: true, Alert: null } && !NamedButton("StartRoom").Disabled &&
                !VisibleText(_root).Contains("Server restart pending"), "activating clears the warning and restores Start");
            await ActivateNamed("StartRoom");
            await WaitState(state => state.GetProperty("phase").GetInt32() == 1, "the dedicated match reaches Fight", 450);
            long before = State.GetProperty("serverTime").GetInt64();
            await SetState("drain");
            await Until(() => _root.ScreenName == "Match" && State.GetProperty("serverTime").GetInt64() > before &&
                guest.Party?.Alert == "server-restart" && VisibleText(_root).Contains("Finish this battle"),
                "both players are warned while the same live match continues");
            await Capture("maintenance-battle");
            await KeyPress(Godot.Key.Escape);
            await Until(() => _root.ScreenName == "Pause" && VisibleText(_root).Contains("Finish this battle"),
                "the game menu keeps the live restart warning visible");
            await Capture("maintenance-pause");
            await ActivateNamed("ResumeGame");
            await NetworkPulse(host, new PlayerInput(0, 0, A: true));
            await Until(() => _root.ScreenName == "Results" && VisibleText(_root).Contains("Please leave this room"),
                "the warning is still visible after the match reaches Results");
            await Capture("maintenance-results");
            await Until(() => _root.ScreenName == "Setup" && NamedButton("LaunchMatch").Disabled &&
                VisibleText(_root).Contains("New battles are paused") && VisibleText(_root).Contains("Please leave this room"),
                "the rematch screen keeps the warning and prevents another start");
            _root.Navigate("Modes");
            await Until(() => _root.ActiveSession is null && !VisibleText(_root).Contains("Server restart pending"),
                "leaving the room clears its warning");
        }
        finally { await SetState("activate"); }

        async Task SetState(string operation)
        {
            using var reply = await http.PostAsync($"/realtime/v1/servers/{serverId}/{operation}", null);
            reply.EnsureSuccessStatusCode();
        }
        async Task Until(Func<bool> ready, string description)
        {
            var clock = Stopwatch.StartNew();
            ulong first = Godot.Engine.GetProcessFrames();
            while (!ready() && Waiting(clock, 25, first)) { await Frames(1); await Task.Delay(16); }
            Check(ready(), description);
        }
    }
}
