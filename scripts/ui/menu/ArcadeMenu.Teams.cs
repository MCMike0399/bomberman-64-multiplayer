using System.Text.Json;
using Bomber.Game.Matches;
using Godot;

namespace BlastCircuit.UI.Menu;

public partial class ArcadeMenu
{
    private void BuildTeams()
    {
        var screen = Screen("Teams");
        var title = StudioTheme.Heading(screen, "Team Battle", 46);
        title.Position = new(80, 52);
        var done = StudioTheme.Button(screen, "Done", () => BackRequested?.Invoke(), true);
        done.Name = "TeamRulesDone";
        done.Position = new(1190, 60);
        done.Size = new(165, 50);

        var rules = Card(screen, new(64, 145), new(420, 470));
        GroupLabel(rules, "Format");
        var format = TeamDial(rules, "BattleFormat", "Format", () => _teams.Enabled ? "Teams" : "Free-for-all",
            _ => _teams = _teams with { Enabled = !_teams.Enabled });
        _teamAttack = TeamDial(rules, "TeamAttack", "Team Attack", () => _teams.TeamAttack ? "On" : "Off",
            _ => _teams = _teams with { TeamAttack = !_teams.TeamAttack });
        rules.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        // The live split is the page's answer, so it sits large at the foot of the rules.
        GroupLabel(rules, "Line-up");
        _teamStatus = StudioTheme.Text(Inset(rules, 22), "", 20, StudioTheme.ButterSoft, true);
        _teamStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;

        for (int column = 0; column < 2; column++)
        {
            var seats = Card(screen, new(510 + column * 430, 145), new(412, 470));
            GroupLabel(seats, column == 0 ? "Seats 1–4" : "Seats 5–8");
            for (int i = 0; i < 4; i++)
            {
                int slot = column * 4 + i;
                _teamSeats[slot] = TeamDial(seats, $"TeamSeat{slot}", $"Seat {slot + 1}", () =>
                {
                    var choice = _teams.Choice(slot);
                    return choice == BattleTeam.None && _teamPreview.TryGetValue(slot, out var assigned)
                        ? $"Auto · {assigned}" : choice == BattleTeam.None ? "Auto" : choice.ToString();
                }, direction => _teams = _teams.WithSeat(slot, (BattleTeam)(((int)_teams.Choice(slot) + 5 + direction) % 5)));
            }
        }
        // One help line under the cards replaces the always-on paragraphs.
        var help = new PanelContainer { Position = new(64, 635), Size = new(1292, 0), MouseFilter = MouseFilterEnum.Ignore };
        help.AddThemeStyleboxOverride("panel", StudioTheme.Well(14));
        screen.AddChild(help);
        _teamHint = HintLine(help, () => _teams.Enabled ? "The last team standing earns the round. Everyone on that team shares the point." : "Every bomber battles for themselves.");
        Explain(_teamHint, format, "Teams share each round point. Free-for-all: every bomber for themselves.");
        Explain(_teamHint, _teamAttack, () => _teams.TeamAttack ? "Allies can hurt each other." : "Allies cannot blast, stun or grab each other. Your own bombs and arena hazards still hurt.");
        foreach (var seat in _teamSeats)
            Explain(_teamHint, seat, "Auto fills the smallest team. Pick a colour to group friends. Colours mark nameplates, not suits.");
        Explain(_teamHint, done, "Back to match setup.");
        RegisterNavigation("Teams", [], [done], [format, _teamAttack], _teamSeats[..4], _teamSeats[4..]);
    }

    private ArcadeRuleDial TeamDial(Node parent, string name, string caption, Func<string> read, Action<int> change)
    {
        var dial = new ArcadeRuleDial
        {
            Name = name, Caption = caption, ValueWidth = 158, ReadValue = read,
            ChangeValue = direction =>
            {
                change(direction);
                RefreshTeams();
                RoomSettingsChanged?.Invoke();
            },
        };
        parent.AddChild(dial);
        return dial;
    }

    public void ShowTeams()
    {
        if (_page != "Teams") _teamReturn = _page;
        RefreshTeams();
        ShowScreen("Teams");
    }

    public void CloseTeams() => ShowScreen(_teamReturn, restoreFocus: true);

    private static (int Slot, string Name, bool Connected)[] TeamMembers(JsonElement? party) =>
        party is { } data ? data.GetProperty("players").EnumerateArray().Select(p =>
            (p.GetProperty("slot").GetInt32(), p.GetProperty("displayName").GetString()!, p.GetProperty("connected").GetBoolean())).ToArray() : [];

    private void RefreshTeams()
    {
        bool online = _teamReturn is "HostSetup" or "RematchSetup";
        var members = online ? TeamMembers(_party) :
            Enumerable.Range(0, _localPlayers.Roster.Humans).Select(slot => (Slot: slot, Name: $"P{slot+1}", Connected: true)).ToArray();
        if (online && members.Length == 0) members = [(0, "Room owner", true)];
        var humans = members.Select(member => member.Slot).ToArray();
        int bots = online ? (int)_bots.Value : _localPlayers.Roster.CpuPlayers;
        var cpu = TeamRules.BotSlots(humans, bots);
        _teamPreview = _teams.Assign(humans.Concat(cpu));
        _teamAttack.Disabled = !_teams.Enabled;
        for (int i = 0; i < _teamSeats.Length; i++)
        {
            int bot = Array.IndexOf(cpu, i);
            var member = members.FirstOrDefault(member => member.Slot == i);
            _teamSeats[i].Caption = member.Name is not null ? $"P{i + 1} · Human" : bot >= 0 ? $"CPU {bot + 1}" : $"Seat {i + 1} · Empty";
            _teamSeats[i].TooltipText = member.Name ?? "";
            _teamSeats[i].Disabled = !_teams.Enabled || !_teamPreview.ContainsKey(i);
        }
        _teamStatus.Text = !_teams.Enabled ? "Free-for-all" :
            !_teams.HasOpponents(humans, bots, members.Where(member => member.Connected).Select(member => member.Slot))
            ? "Choose at least two occupied teams before starting." :
            string.Join("  ·  ", _teamPreview.Values.GroupBy(team => team).OrderBy(group => group.Key)
                .Select(group => $"{group.Key} {group.Count()}"));
        RefreshNavigation();
    }
}
