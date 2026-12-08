// Product-owned simulation, MIT (see ../LICENSE).
namespace Bomber.Game.Simulation.Rules;

/// <summary>Owns Tally's points and respawn deadlines. The session still owns movement, deaths and results.</summary>
internal sealed class TallyRound(int scoreTarget, int respawnTicks)
{
    private readonly Dictionary<int, int> _points = [];
    private readonly Dictionary<int, long> _respawnAt = [];
    public int ScoreTarget { get; } = scoreTarget;
    public int? TargetWinner { get; private set; }

    public void RecordElimination(int victim, int? creditedRival, long tick)
    {
        if (TargetWinner is not null) return;
        _respawnAt[victim] = tick + respawnTicks;
        if (creditedRival is not { } rival || rival == victim) return;
        int points = _points[rival] = Points(rival) + 1;
        if (points >= ScoreTarget) TargetWinner = rival;
    }

    public int Points(int seat) => _points.GetValueOrDefault(seat);
    public long RemainingTicks(int seat, long tick) => Math.Max(0, _respawnAt.GetValueOrDefault(seat) - tick);

    public bool TakeDueRespawn(int seat, long tick) =>
        _respawnAt.TryGetValue(seat, out long at) && tick >= at && _respawnAt.Remove(seat);

    public int? TimeLimitWinner(IEnumerable<int> seats)
    {
        int best = -1;
        int? leader = null;
        foreach (int seat in seats)
        {
            int score = Points(seat);
            if (score > best) { best = score; leader = seat; }
            else if (score == best) leader = null;
        }
        return leader;
    }
}
