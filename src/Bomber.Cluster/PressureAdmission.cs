using Burbuja.Realtime.Abstractions;
using Microsoft.Extensions.Hosting;

namespace Bomber.Cluster;

/// <summary>Refresh advice outside game loops. Existing claims survive pressure; only new work is deferred.</summary>
public sealed class PressureAdmission(PressureSnapshot snapshot) : BackgroundService, ISessionResourceAdmission
{
    private volatile bool _allowed = true;

    public bool CanIncrease(string resource) => _allowed;
    public void Refresh() => _allowed = snapshot.AllowsLocalClaims();
    public override Task StartAsync(CancellationToken ct) { Refresh(); return base.StartAsync(ct); }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try { while (await timer.WaitForNextTickAsync(stoppingToken)) Refresh(); }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }
}
