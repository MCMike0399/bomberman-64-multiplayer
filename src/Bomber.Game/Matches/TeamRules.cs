namespace Bomber.Game.Matches;

public enum BattleTeam { None, Red, Blue, Green, Yellow }

/// <summary>Match format and optional team picks for the eight authority seats. Zero means Auto.</summary>
public sealed record TeamRules
{
    public const string FormatKey = "battle-format", AttackKey = "team-attack", SeatsKey = "team-seats";
    public bool Enabled { get; init; }
    public bool TeamAttack { get; init; }
    private string Seats { get; init; } = "00000000";

    public BattleTeam Choice(int slot) => (BattleTeam)(Seats[slot] - '0');

    public TeamRules WithSeat(int slot, BattleTeam team)
    {
        if (slot is < 0 or >= 8) throw new ArgumentOutOfRangeException(nameof(slot));
        if (!Enum.IsDefined(team)) throw new ArgumentOutOfRangeException(nameof(team));
        return this with { Seats = Seats[..slot] + (char)('0' + (int)team) + Seats[(slot + 1)..] };
    }

    public static TeamRules FromSettings(IReadOnlyDictionary<string, string> settings)
    {
        var format = settings.GetValueOrDefault(FormatKey, "ffa");
        var attack = settings.GetValueOrDefault(AttackKey, "off");
        var seats = settings.GetValueOrDefault(SeatsKey, "00000000");
        if (format is not ("ffa" or "teams") || attack is not ("on" or "off") ||
            seats.Length != 8 || seats.Any(c => c is < '0' or > '4'))
            throw new FormatException("Invalid Team Battle rules.");
        return new() { Enabled = format == "teams", TeamAttack = attack == "on", Seats = seats };
    }

    public void WriteTo(IDictionary<string, string> settings)
    {
        settings[FormatKey] = Enabled ? "teams" : "ffa";
        settings[AttackKey] = TeamAttack ? "on" : "off";
        settings[SeatsKey] = Seats;
    }

    public static int[] BotSlots(IEnumerable<int> humanSlots, int bots) =>
        Enumerable.Range(0, 8).Except(humanSlots).Take(Math.Clamp(bots, 0, 7)).ToArray();

    public Dictionary<int, BattleTeam> Assign(IEnumerable<int> slots)
    {
        var teams = slots.Distinct().Order().ToDictionary(slot => slot, slot => Enabled ? Choice(slot) : BattleTeam.None);
        if (!Enabled) return teams;

        // Auto uses the explicitly picked sides, with Red/Blue as the default pairing.
        // Resolve all manual picks first so Auto fills the smallest side, not a modulo seat number.
        var manual = teams.Values.Where(team => team != BattleTeam.None).Distinct().ToArray();
        var sides = manual.Concat([BattleTeam.Red, BattleTeam.Blue]).Distinct().Take(Math.Max(2, manual.Length));
        var counts = sides.ToDictionary(team => team, team => teams.Values.Count(value => value == team));
        foreach (int slot in teams.Keys)
        {
            if (teams[slot] != BattleTeam.None) continue;
            var side = counts.MinBy(pair => (pair.Value, pair.Key)).Key;
            teams[slot] = side;
            counts[side]++;
        }
        return teams;
    }

    public bool HasOpponents(IEnumerable<int> reservedHumanSlots, int bots, IEnumerable<int>? connectedHumanSlots = null)
    {
        if (!Enabled) return true;
        var seats = reservedHumanSlots.ToArray();
        var cpu = BotSlots(seats, bots);
        var teams = Assign(seats.Concat(cpu));
        return (connectedHumanSlots ?? seats).Concat(cpu).Select(slot => teams[slot]).Distinct().Take(2).Count() == 2;
    }
}
