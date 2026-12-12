using Bomber.Client.Sessions;
using Bomber.Game.Matches;

namespace BlastCircuit.Testing;

/// <summary>QA-only movement ownership: release on observed sends, with a corridor-derived cutoff.</summary>
internal sealed class ObservedInputNudge(PlayerInput press,int generation,long baselineSamples,long started,long pendingTicks,long fullStickTicks,int requiredSamples=2)
{
    // A partial stick pulse leaves room for delay before neutral reaches the
    // authority. A third sent sample keeps the shorter steps observable.
    internal const int CrossplaySamples=3;
    private const float CrossplayStrength=.6f;
    internal static PlayerInput CrossplayPress(float x,float z)=>new(x*CrossplayStrength,z*CrossplayStrength);

    // Ground speed scales with stick magnitude. Bound even a weaker input
    // by the slowest pulse the fixture has verified.
    internal long CorridorTicks {get;}=(long)(fullStickTicks/Math.Clamp(double.Hypot(press.X,press.Z),CrossplayStrength,1d));

    internal sealed record Release(string Reason,bool Delivered,long Timestamp,InputSendObservation? Observation);
    private Release? _release;
    private long _firstCapture;
    internal Release? Decision=>Volatile.Read(ref _release);

    internal bool Pressed(InputSendObservation? progress,long now,int currentGeneration)
    {
        if(Decision is not null)return false;
        if(currentGeneration!=generation){Finish("session-changed",false,now,progress);return false;}
        if(progress is { } sample&&sample.Generation==generation&&sample.Input.X==press.X&&sample.Input.Z==press.Z&&sample.CapturedAt>=started)
            Interlocked.CompareExchange(ref _firstCapture,Math.Max(started,sample.RunStartedAt),0);
        long first=Volatile.Read(ref _firstCapture);
        if(now>=(first==0?started+pendingTicks:first+CorridorTicks))
        {Finish(first==0?"sender-timeout":"corridor-cutoff",false,now,progress);return false;}
        if(progress is { } sent&&sent.CapturedAt>=started&&sent.ContainsNewSends(press,generation,baselineSamples,requiredSamples))
        {Finish(requiredSamples==2?"two-sent-samples":$"{requiredSamples}-sent-samples",true,now,progress);return false;}
        return Decision is null;
    }
    internal static bool NeutralSent(InputSendObservation? sample,PlayerInput neutral,int generation,Release release)=>
        sample is {} sent&&sent.Generation==generation&&sent.Input==neutral&&sent.CapturedAt>=release.Timestamp&&
        sent.SentSequence==sent.CapturedSequence&&sent.SentSequence>(release.Observation?.SentSequence??0)&&
        sent.TotalSentSamples>(release.Observation?.TotalSentSamples??0)&&sent.MatchingSentSamples>0;
    internal void Cancel(long now)=>Finish("cancelled",false,now,null);
    private void Finish(string reason,bool delivered,long now,InputSendObservation? sample)=>
        Interlocked.CompareExchange(ref _release,new(reason,delivered,now,sample),null);
}
