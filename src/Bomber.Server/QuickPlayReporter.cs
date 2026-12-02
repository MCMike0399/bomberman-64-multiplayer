using System.Diagnostics.Metrics;
using Bomber.Game.Diagnostics;

namespace Bomber.Server;

internal sealed class QuickPlayReporter(ILogger<QuickPlayReporter> logger) : IHostedService, IDisposable
{
    private readonly MeterListener _listener = new();

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == QuickPlayMetrics.MeterName) listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<double>((i, value, tags, _) => Report(i, value, tags));
        _listener.SetMeasurementEventCallback<long>((i, value, tags, _) => Report(i, value, tags));
        _listener.Start();
        return Task.CompletedTask;
    }

    private void Report(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        string? outcome = null;
        foreach (var tag in tags)
            if (tag.Key is "outcome" or "reason") outcome = tag.Value as string;
        logger.LogInformation("quick_play_metric metric={Metric} value={Value} unit={Unit} outcome={Outcome}",
            instrument.Name, value, instrument.Unit ?? "count", outcome ?? "-");
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        Dispose();
        return Task.CompletedTask;
    }
    public void Dispose() => _listener.Dispose();
}
