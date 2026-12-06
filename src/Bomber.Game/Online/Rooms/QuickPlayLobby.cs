using Bomber.Game.Diagnostics;

namespace Bomber.Game.Online.Rooms;

/// <summary>Public-only roster clock and wait metrics. The room still owns admission and authority.</summary>
internal sealed class QuickPlayLobby
{
    private readonly Dictionary<string, DateTimeOffset> _waiting = new(StringComparer.Ordinal);
    private IReadOnlyList<string> _roster = [];
    private DateTimeOffset? _capacityWaitSince;

    public DateTimeOffset? Deadline { get; private set; }

    public void ObserveArrival(string player, DateTimeOffset now) => _waiting.TryAdd(player, now);

    public bool Refresh(IReadOnlyList<string> connected, DateTimeOffset now, bool reconnect)
    {
        foreach (string player in connected) ObserveArrival(player, now);
        // Cleanup of an already disconnected seat is not another roster change.
        if (!reconnect && connected.SequenceEqual(_roster) && (connected.Count < 2 || Deadline is not null)) return false;
        if (Deadline is not null)
        {
            if (connected.Count >= 2) QuickPlayMetrics.CountdownResets.Add(1);
            else QuickPlayMetrics.CountdownCancellations.Add(1);
        }
        EndCapacityWait(now, "roster_changed");
        _roster = connected;
        Deadline = connected.Count >= 2 ? now.AddMinutes(1) : null;
        return true;
    }

    public void Depart(string player, DateTimeOffset now, string reason)
    {
        if (!_waiting.Remove(player, out var since)) return;
        var tag = new KeyValuePair<string, object?>("reason", reason);
        QuickPlayMetrics.WaitingDepartures.Add(1, tag);
        QuickPlayMetrics.WaitBeforeDeparture.Record(Math.Max(0, (now - since).TotalSeconds), tag);
    }

    public void BeginCapacityWait(DateTimeOffset now) => _capacityWaitSince ??= now;
    public void ClearDeadline() => Deadline = null;

    public void SuspendForMaintenance(DateTimeOffset now)
    {
        ClearDeadline();
        EndCapacityWait(now, "server_draining");
        _waiting.Clear();
    }

    public void AcceptStart(DateTimeOffset now, Func<string, bool> isConnected)
    {
        foreach (var (id, since) in _waiting)
            if (isConnected(id)) QuickPlayMetrics.TimeToMatch.Record((now - since).TotalSeconds);
        _waiting.Clear();
        EndCapacityWait(now, "started");
    }

    private void EndCapacityWait(DateTimeOffset now, string outcome)
    {
        if (_capacityWaitSince is not { } since) return;
        _capacityWaitSince = null;
        QuickPlayMetrics.CapacityWait.Record((now - since).TotalSeconds, new KeyValuePair<string, object?>("outcome", outcome));
    }
}
