using System.Diagnostics.Metrics;

namespace Bomber.Game.Diagnostics;

public static class QuickPlayMetrics
{
    public const string MeterName = "Blast.QuickPlay";
    private static readonly Meter Meter = new(MeterName);
    internal static readonly Histogram<double> TimeToMatch = Meter.CreateHistogram<double>("blast.quickplay.time_to_match", "s");
    internal static readonly Histogram<double> WaitBeforeDeparture = Meter.CreateHistogram<double>("blast.quickplay.wait_before_departure", "s");
    internal static readonly Histogram<double> CapacityWait = Meter.CreateHistogram<double>("blast.quickplay.capacity_wait", "s");
    internal static readonly Counter<long> CountdownResets = Meter.CreateCounter<long>("blast.quickplay.countdown_resets");
    internal static readonly Counter<long> CountdownCancellations = Meter.CreateCounter<long>("blast.quickplay.countdown_cancellations");
    internal static readonly Counter<long> WaitingDepartures = Meter.CreateCounter<long>("blast.quickplay.waiting_departures");
}
