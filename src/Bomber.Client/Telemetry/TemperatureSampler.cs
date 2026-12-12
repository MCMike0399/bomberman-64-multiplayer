namespace Bomber.Client.Telemetry;

/// <summary>Polled by the visible HUD. A slow driver can occupy at most one worker.</summary>
public sealed class TemperatureSampler
{
    private readonly Func<Temperatures> _read;
    private Task<Temperatures>? _pending;
    private long? _started;
    public Temperatures Current { get; private set; }

    public TemperatureSampler() : this(Temperatures.Read) { }
    internal TemperatureSampler(Func<Temperatures> read) => _read = read;

    public void Hide()
    {
        Current = default;
        _started = null;
    }

    public void Poll(long milliseconds)
    {
        if (_pending is { IsCompleted: true })
        {
            if (_started != null) Current = _pending.Result;
            _pending = null;
        }
        if (milliseconds - _started > 6000) Current = default;
        if (_pending != null || milliseconds - _started < 2000) return;
        _started = milliseconds;
        _pending = Task.Run(() =>
        {
            try { return _read(); }
            catch (Exception) { return default; } // Optional telemetry must never interrupt a match.
        });
    }
}
