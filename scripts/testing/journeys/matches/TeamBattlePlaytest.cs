using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using BlastCircuit.UI.Menu;
using Godot;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task TeamBattleJourney()
    {
        var menu = _root.FindChildren("*","",true,false).OfType<ArcadeMenu>().Single();
        var settings = new SessionSettings(Stage:"rock-garden", Bots:0, Wins:1, SuddenDeath:false, Ghosts:false) { Hosting="server" };

        menu.Configure(settings, humans:2);
        _root.Navigate("Roster");
        await Frames(4);
        await ActivateNamed("RosterContinue");
        await ActivateNamed("TeamBattleSettings");
        Check(_root.ScreenName=="Teams" && NamedButton("BattleFormat").HasFocus(), "Team rules open with keyboard focus on the format");
        await ActivateNamed("BattleFormat");
        await ActivateNamed("TeamSeat0");
        await ActivateNamed("TeamSeat1");
        await Capture("team-rules-one-side");
        await ActivateNamed("TeamRulesDone");
        await ActivateNamed("LaunchMatch");
        Check(_root.ScreenName=="Setup" && VisibleText(_root).Contains("at least two occupied teams"), "A one-team local roster cannot launch");
        await ActivateNamed("TeamBattleSettings");
        await ActivateNamed("TeamSeat1");
        await Capture("team-rules-red-blue");
        await KeyPress(Key.Escape);
        Check(_root.ScreenName=="Setup" && NamedButton("TeamBattleSettings").HasFocus(), "Back restores the Team Battle opener");
        await ActivateNamed("LaunchMatch");
        await WaitState(state=>state.GetProperty("phase").GetInt32()==1,"local Team Battle reaches the fight",180);
        Check(Teams(State).SequenceEqual(new[] { 1, 2 }), "Selected Red and Blue sides reach local authority");
        await Capture("local-team-hud");
        Input(0,new PlayerInput(0,0,A:true)); await Frames(4); Input(0,default);
        await WaitState(state=>state.GetProperty("phase").GetInt32()==3,"a real local bomb ends the round",260);
        Check(VisibleText(_root).Contains("Blue Team wins the match!"), "Local HUD announces the winning team");
        await Capture("local-team-announcement");
        for (int i=0; i<180 && _root.ScreenName!="Results"; i++) await Frames(1);
        Check(_root.ScreenName=="Results" && VisibleText(_root).Contains("Blue Team Wins!"), "Local Results name the winning team");
        await Capture("local-team-results");
        await KeyPress(Key.Space);
        await Frames(3);
        Check(_root.ScreenName=="Setup" && _root.ActiveSession is null && menu.Settings.Teams.Enabled &&
            menu.Settings.Teams.Choice(1)==BattleTeam.Blue, "Local rematch keeps team settings");

        await _root.StartOnlineAsync(new Uri(_server),"Red host",settings,NetworkMode.CreatePrivate);
        var host = (NetworkSession)_root.ActiveSession!;
        await using var guest = await NetworkSession.ConnectAsync(new Uri(_server),"Blue guest",settings,NetworkMode.JoinCode,host.JoinCode);
        using var liveGuest = KeepFixtureLive(guest);
        await WaitLobby(() => host.Party?.CanStart == true && guest.Party?.CanStart == true, "private room has both humans");
        await ActivateNamed("EditRoomSettings");
        await ActivateNamed("TeamBattleSettings");
        await ActivateNamed("BattleFormat");
        await ActivateNamed("TeamAttack");
        await ActivateNamed("TeamSeat0");
        await ActivateNamed("TeamSeat1");
        await ActivateNamed("TeamRulesDone");
        await ActivateNamed("LaunchMatch");
        await WaitLobby(() => host.Party is { CanStart:false, TeamsReady:false } && guest.Party is { TeamsReady:false },
            "accepted one-team room rules block both clients from starting");
        // Socket status can arrive a frame before its coalesced lobby redraw.
        await WaitLobby(() => NamedButton("StartRoom").Disabled && VisibleText(_root).Contains("Two occupied teams"),
            "lobby explains the blocked Team Battle");
        await ActivateNamed("EditRoomSettings");
        await ActivateNamed("TeamBattleSettings");
        await ActivateNamed("TeamSeat1");
        await ActivateNamed("TeamRulesDone");
        await ActivateNamed("LaunchMatch");
        await WaitLobby(() => host.Party?.CanStart == true && guest.Party?.Settings is { } accepted &&
            TeamRules.FromSettings(accepted) == menu.OnlineSettings.Teams, "guest receives edited team and Team Attack settings");
        await WaitLobby(() =>
        {
            string labels=VisibleText(_root);
            return !NamedButton("StartRoom").Disabled && labels.Contains("Team Attack On") && labels.Contains("◆ Red") && labels.Contains("● Blue");
        }, "waiting room shows named sides and the accepted Team Attack rule");
        await Capture("online-team-lobby");
        await ActivateNamed("StartRoom");
        await WaitState(state=>state.GetProperty("phase").GetInt32()==1,"dedicated Team Battle reaches the fight",450);
        Check(Teams(State).SequenceEqual(new[] { 1, 2 }), "Dedicated authority starts with the lobby's exact teams");
        await NetworkPulse(host,new PlayerInput(0,0,A:true));
        await WaitState(state=>state.GetProperty("phase").GetInt32()==3,"a real online bomb ends the round",450);
        Check(VisibleText(_root).Contains("Blue Team wins the match!"), "Online HUD announces the team's match win");
        await Capture("online-team-announcement");
        await WaitLobby(() => _root.ScreenName=="Results", "online team battle reaches Results");
        Check(VisibleText(_root).Contains("Blue Team Wins!"), "Online Results name the winning team");
        await Capture("online-team-results");
        await WaitLobby(() => _root.ScreenName=="Setup" && host.Party?.Phase=="lobby", "online rematch returns to the same room");
        Check(ReferenceEquals(_root.ActiveSession,host) && menu.OnlineSettings.Teams.Choice(1)==BattleTeam.Blue,
            "online rematch keeps the connection and team settings");
        _root.Navigate("Modes");

        static IEnumerable<int> Teams(JsonElement state) => state.GetProperty("players").EnumerateArray()
            .OrderBy(p=>p.GetProperty("slot").GetInt32()).Select(p=>p.GetProperty("team").GetInt32());
        async Task WaitLobby(Func<bool> ready, string description)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); ulong first = Engine.GetProcessFrames();
            while (!ready() && Waiting(clock, 35, first)) { await Frames(1); await Task.Delay(16); }
            Check(ready(),description);
        }
    }
}
