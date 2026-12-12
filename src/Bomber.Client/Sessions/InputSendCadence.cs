namespace Bomber.Client.Sessions;

/// <summary>One dedicated input may go out early. Repay it with the next unchanged sample.</summary>
internal sealed class InputSendCadence
{
    private bool _sentEarly;

    public bool ShouldSend(bool tick, bool changed)
    {
        if (tick)
        {
            if (!_sentEarly || changed) return true;
            _sentEarly = false;
            return false;
        }
        if (_sentEarly || !changed) return false;
        _sentEarly = true;
        return true;
    }
}
