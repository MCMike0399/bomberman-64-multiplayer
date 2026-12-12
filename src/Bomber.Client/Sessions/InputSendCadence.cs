namespace Bomber.Client.Sessions;

/// <summary>One dedicated input may go out early. Repay it with the next unchanged sample.</summary>
internal sealed class InputSendCadence
{
    public bool CanSendEarly { get; private set; } = true;

    public bool ShouldSend(bool tick, bool changed)
    {
        if (tick)
        {
            if (CanSendEarly || changed) return true;
            CanSendEarly = true;
            return false;
        }
        if (!CanSendEarly || !changed) return false;
        CanSendEarly = false;
        return true;
    }
}
