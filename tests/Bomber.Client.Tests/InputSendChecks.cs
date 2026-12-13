using BlastCircuit.Testing;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;

internal static class InputSendChecks
{
    internal static int Run()
    {
        int checks=0;
        void Check(bool condition,string name){if(!condition)throw new Exception(name);checks++;}
        var cadence = new InputSendCadence();
        Check(cadence.ShouldSend(tick: true, changed: false), "A quiet session sends periodic input");
        Check(!cadence.ShouldSend(tick: false, changed: false), "Unrelated socket work cannot duplicate input");
        Check(cadence.ShouldSend(tick: false, changed: true), "A change can leave before the next tick");
        Check(!cadence.ShouldSend(tick: false, changed: true), "Further edges wait for the regular budget");
        Check(cadence.ShouldSend(tick: true, changed: true), "A queued release takes priority over suppressing a repeat");
        Check(!cadence.ShouldSend(tick: false, changed: true), "Continuous changes cannot accumulate extra sends");
        Check(!cadence.ShouldSend(tick: true, changed: false), "The first duplicate repays the early send");
        Check(cadence.ShouldSend(tick: false, changed: true), "Another isolated change can leave immediately");
        Check(!cadence.ShouldSend(tick: true, changed: false) && cadence.ShouldSend(tick: true, changed: false),
            "Only one repeat is suppressed before keepalives resume");

        var press=new PlayerInput(1,0,B:true);var hold=new PlayerInput(0,0,B:true);
        var tracker=new InputSendTracker(1);
        var first=tracker.Capture(press,10,1600);
        Check(first.TotalSentSamples==0&&first.MatchingSentSamples==0,"Capturing/allocating an input does not count as sending it");
        var one=tracker.Complete(first);
        Check(one.TotalSentSamples==1&&!one.ContainsNewSends(press,1,0,2),"One successful input send is insufficient");
        var second=tracker.Capture(press,11,1633);
        Check(second.TotalSentSamples==1&&second.RunStartedAt==1600,"A delayed or failed second send cannot advance the counter");
        var two=tracker.Complete(second);
        Check(two.ContainsNewSends(press,1,0,2)&&two.SentSequence==11,"Two matching completed sends provide the observation");
        Check(!two.ContainsNewSends(press,2,0,2)&&!two.ContainsNewSends(hold,1,0,2)&&!two.ContainsNewSends(press,1,2,2),"Wrong generation/input or old sends cannot satisfy a new nudge");
        var neutral=tracker.Capture(hold,12,1666);
        Check(neutral.MatchingSentSamples==0&&!neutral.ContainsNewSends(press,1,0,2),"Prior movement sends cannot be attributed to a neutral sample");
        var gate=new ObservedInputNudge(press,1,0,1000,5000,200);
        Check(gate.Pressed(null,1500,1),"A stalled producer does not expire an unsampled intent after a guessed pulse duration");
        Check(gate.Pressed(first,1600,1)&&gate.Pressed(one,1601,1)&&gate.Pressed(second,1633,1),"Intent remains until two actual sends complete");
        Check(!gate.Pressed(two,1634,1)&&gate.Decision is {Delivered:true,Reason:"two-sent-samples"},"A late first sample releases on observation, inside its own corridor budget");
        Check(!gate.Pressed(two,1700,1),"Released movement cannot be resurrected by a late frame");
        var pending=new ObservedInputNudge(press,1,0,1000,5000,200);
        Check(!pending.Pressed(null,6000,1)&&pending.Decision is {Delivered:false,Reason:"sender-timeout"},"An unsampled intent eventually cancels without claiming delivery");
        var cutoff=new ObservedInputNudge(press,1,0,1000,5000,200);
        Check(cutoff.Pressed(first,1600,1)&&!cutoff.Pressed(first,1800,1)&&cutoff.Decision is {Delivered:false,Reason:"corridor-cutoff"},"Once sampling starts, the verified corridor bounds the hold");
        var replaced=new ObservedInputNudge(press,1,0,1000,5000,200);
        Check(!replaced.Pressed(two,1640,2)&&replaced.Decision is {Delivered:false,Reason:"session-changed"},"Session replacement cancels the old controller");
        var neutralCaptured=new InputSendObservation(1,hold,12,1640,1640,11,2,0);
        Check(!ObservedInputNudge.NeutralSent(neutralCaptured,hold,1,gate.Decision!),"Capturing neutral does not prove its send completed");
        var neutralSent=neutralCaptured with{SentSequence=12,TotalSentSamples=3,MatchingSentSamples=1};
        Check(ObservedInputNudge.NeutralSent(neutralSent,hold,1,gate.Decision!),"Nudge completion requires a real matching neutral send");
        Check(!ObservedInputNudge.NeutralSent(neutralSent,hold,2,gate.Decision!)&&
            !ObservedInputNudge.NeutralSent(neutralSent with{CapturedAt=1600},hold,1,gate.Decision!)&&
            !ObservedInputNudge.NeutralSent(two,hold,1,gate.Decision!),"Wrong generation, pre-release and pressed observations cannot confirm neutral");
        var crossplay=ObservedInputNudge.CrossplayPress(1,0);
        var crossplayTracker=new InputSendTracker(1);
        var crossplayGate=new ObservedInputNudge(crossplay,1,0,1000,5000,200,
            requiredSamples:ObservedInputNudge.CrossplaySamples);
        for(int i=0;i<3;i++)
        {
            long now=1600+33*i;
            var sent=crossplayTracker.Complete(crossplayTracker.Capture(crossplay,i+1,now));
            Check(crossplayGate.Pressed(sent,now,1)==(i<2),"Crossplay releases after three completed analog sends");
        }
        // Mac crossplay saw only two completed sends after 224 ms. At 60%
        // stick this is still inside the one-cell movement budget.
        var slow=new ObservedInputNudge(crossplay,1,0,1000,5000,222,ObservedInputNudge.CrossplaySamples);
        var delayed=new InputSendTracker(1);
        var firstPulse=delayed.Complete(delayed.Capture(crossplay,1,1000));
        var secondPulse=delayed.Complete(delayed.Capture(crossplay,2,1177));
        Check(slow.Pressed(firstPulse,1000,1)&&slow.Pressed(secondPulse,1224,1),
            "A partial-stick pulse still has room for its third send after the full-stick cutoff");
        var thirdPulse=delayed.Complete(delayed.Capture(crossplay,3,1240));
        Check(!slow.Pressed(thirdPulse,1240,1)&&slow.Decision is {Delivered:true},
            "The delayed third completed send releases the partial-stick pulse");
        var stalled=new ObservedInputNudge(crossplay,1,0,1000,5000,222,ObservedInputNudge.CrossplaySamples);
        Check(stalled.Pressed(firstPulse,1000,1)&&!stalled.Pressed(secondPulse,1371,1)&&
            stalled.Decision is {Delivered:false,Reason:"corridor-cutoff"},
            "A third send missing beyond one cell of partial-stick movement still fails");
        foreach(int ticks in new[]{2,10,13})
        {
            var (distance,supported)=ReplayPulse(crossplay,ticks);
            Check(distance>.12f&&distance<=1.25f&&supported,
                $"Crossplay movement after {ticks} held ticks stays observable and supported in the verified corridor (distance {distance:F2})");
        }
        var (fullStickDistance,_)=ReplayPulse(new(1,0),10);
        Check(fullStickDistance>1.25f,"The old full-stick pulse reproduces the corridor overrun at ten held ticks");
        return checks;
    }

    private static (float Distance,bool Supported) ReplayPulse(PlayerInput press,int ticks)
    {
        var match=new LocalMatch(new MatchOptions{HumanPlayers=3,BotPlayers=0,SuddenDeath=false,
            Advanced=new AdvancedRules{BlockPercent=0}});
        for(int i=0;i<65;i++)match.Tick();
        System.Text.Json.JsonElement Actor()=>match.StateMessage!.Value.GetProperty("d").GetProperty("players")[1];
        float startX=Actor().GetProperty("x").GetSingle();
        match.SetInput(1,press);
        for(int i=0;i<ticks;i++)match.Tick();
        match.SetInput(1,default);
        match.Tick();
        match.Tick();
        var actor=Actor();
        return (actor.GetProperty("x").GetSingle()-startX,
            actor.GetProperty("alive").GetBoolean()&&!actor.GetProperty("airborne").GetBoolean());
    }
}
