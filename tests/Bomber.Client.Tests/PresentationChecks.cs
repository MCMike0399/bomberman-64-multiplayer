using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;

static class PresentationChecks
{
    public static async Task Run(Action<bool,string> check)
    {
        var cursor=new PresentationCursor();
        check(cursor.Read(State(5,1,3,5)).Count==0&&cursor.Sequence==5,"Presentation join establishes a silent history baseline");
        check(cursor.Read(State(5,1,3,5)).Count==0,"Repeated first snapshot never replays historical cues");
        var fresh=cursor.Read(State(8,8,5,6,7));
        check(fresh.Select(Seq).SequenceEqual(new long[]{6,7,8})&&cursor.Sequence==8,"Fresh accepted effects are returned in sequence order");
        check(cursor.Read(State(8,5,6,7,8)).Count==0,"Repeated authoritative snapshot cannot duplicate played effects");
        check(cursor.Read(State(7,6,7)).Count==0&&cursor.Sequence==8,"Reordered older snapshot cannot rewind the presentation cursor");
        var tail=cursor.Read(State(150,148,149,150));
        check(tail.Select(Seq).SequenceEqual(new long[]{148,149,150})&&cursor.Sequence==150,"A history gap consumes the available authoritative tail without inventing missing actions");
        check(cursor.Read(State(150,148,149,150)).Count==0,"Recovered tail is consumed only once");
        cursor.Reset();
        check(cursor.Sequence==0&&cursor.Read(State(153,150,151,152,153)).Count==0&&cursor.Sequence==153,"Reconnect reset silently baselines newly received history");
        check(cursor.Read(State(154,151,152,153,154)).Select(Seq).SequenceEqual(new long[]{154}),"After reconnect only newly accepted actions become cues");
        // Read must own the returned elements: transport/message documents may be disposed immediately.
        IReadOnlyList<JsonElement> retained;
        using(var doc=JsonDocument.Parse("""{"presentationSeq":155,"events":[{"seq":155,"kind":"pump"}]}"""))retained=cursor.Read(doc.RootElement);
        check(retained.Single().GetProperty("kind").GetString()=="pump","Presentation event payload survives transport document disposal");

        using var capture=new NetworkSession.AuthorityEventCapture(State(5,5),_=>{});
        var busyRoom = new MessageBuffer();
        busyRoom.Add(JsonSerializer.SerializeToElement(new { t = "party.status" }));
        busyRoom.Add(JsonSerializer.SerializeToElement(new { t = "state" }));
        for (int i = 0; i < 200; i++) busyRoom.Add(JsonSerializer.SerializeToElement(new { t = "room.chat", d = i }));
        var backlog = busyRoom.Drain();
        check(!busyRoom.Overflowed && backlog[0].GetProperty("t").ValueEquals("party.status") &&
            backlog[1].GetProperty("t").ValueEquals("state") && backlog.Last().GetProperty("d").GetInt32() == 199,
            "A backlog drops old chat before displacing gameplay or disconnecting the room");

        var coalesced=new MessageBuffer();
        foreach(var state in new[]{State(6,6),State(8,6,7,8),State(8,8),State(8)})
        {
            capture.Record(state);
            coalesced.Add(JsonSerializer.SerializeToElement(new {t="state",d=state}));
        }
        var rendered=coalesced.Drain().Single().GetProperty("d");
        check(rendered.GetProperty("events").GetArrayLength()==0,"A later snapshot can retire all action events before the display drains");
        check(capture.DrainThrough(6).Select(Seq).SequenceEqual(new long[]{6}),"A capture only releases authority events through the rendered sequence");
        check(capture.DrainThrough(rendered.GetProperty("presentationSeq").GetInt64()).Select(Seq).SequenceEqual(new long[]{7,8}),
            "A capture retains each received action across snapshot replacement and server history expiry");
        check(capture.DrainThrough(8).Count==0,"Draining again never counts a received action twice");
        capture.Record(State(137,Enumerable.Range(9,129).Select(i=>(long)i).ToArray()));
        bool overflowed=false;
        try{capture.DrainThrough(137);}catch(InvalidOperationException){overflowed=true;}
        check(overflowed,"A capture fails closed when its bounded event storage fills");

        using var states=new NetworkSession.AuthorityStateCapture(_=>{});
        void ReceiveState(string json)
        {
            using var document=JsonDocument.Parse(json);
            states.Record(document.RootElement);
            coalesced.Add(JsonSerializer.SerializeToElement(new {t="state",d=document.RootElement}));
        }
        ReceiveState("""{"round":1,"players":[{"ack":20}],"bombs":[{"id":"b1","y":0}]}""");
        ReceiveState("""{"round":1,"players":[{"ack":23}],"bombs":[]}""");
        ReceiveState("""{"round":2,"players":[{"ack":25}],"bombs":[]}""");
        check(coalesced.Drain().Single().GetProperty("d").GetProperty("round").GetInt32()==2,
            "Only the newest round remains in the display inbox");
        var received=states.Drain();
        check(received.Select(s=>s.GetProperty("round").GetInt32()).SequenceEqual(new[]{1,1,2})&&
              received[0].GetProperty("bombs")[0].GetProperty("id").ValueEquals("b1")&&
              received[1].GetProperty("players")[0].GetProperty("ack").GetInt32()==23,
            "A scoped authority witness retains an earlier live bomb and later same-round acknowledgement across replacement");
        check(states.Drain().Count==0,"Drained states cannot be observed twice");
        for(int i=0;i<129;i++)states.Record(State(1));
        overflowed=false;
        try{states.Drain();}catch(InvalidOperationException){overflowed=true;}
        check(overflowed,"An authority state capture fails closed at its pending-state bound");

        await using var local=new LocalSession(new SessionSettings(Bots:0),1,practice:true);
        var initial=Latest(local);cursor.Reset();cursor.Read(initial);
        for(var i=0;i<64;i++)local.Advance(1d/30);
        cursor.Read(Latest(local));
        local.SendInput(0,new PlayerInput(0,0,true));local.SendInput(0,default);
        // Simulate a slow renderer: many 15 Hz states coalesce, but accepted transient actions remain.
        for(var i=0;i<96;i++)local.Advance(1d/30);
        var snapshot=Latest(local);var actions=cursor.Read(snapshot);
        foreach(var kind in new[]{"bomb-drop","blast","death","respawn"})
            check(actions.Count(e=>e.GetProperty("kind").GetString()==kind)==1,"Coalesced LocalSession state preserves exactly one "+kind+" action");
        var blast=actions.Single(e=>e.GetProperty("kind").GetString()=="blast");
        var keys=new[]{"seq","tick","round","kind","entityId","playerId","x","y","z","magnitude","radius","reason","causedBy"};
        check(keys.All(key=>blast.TryGetProperty(key,out _))&&!blast.TryGetProperty("EntityId",out _),"Local event serialization preserves the complete camelCase presentation contract");
        check(blast.GetProperty("playerId").GetString()=="local-0"&&blast.GetProperty("entityId").GetString()!.StartsWith("b")&&blast.GetProperty("radius").GetSingle()>1,"Local presentation blast carries the authoritative owner identity and radius");
        var death=actions.Single(e=>e.GetProperty("kind").GetString()=="death");
        check(death.GetProperty("reason").GetString()=="explosion"&&death.GetProperty("causedBy").GetString()=="local-0","Client receives the actual authoritative elimination reason and attacker");
        check(cursor.Read(snapshot).Count==0,"Local coalesced state replay cannot duplicate audio");
        cursor.Reset();
        check(cursor.Read(snapshot).Count==0,"Reconnecting to actual local state does not replay its prior blast or death");
    }
    private static long Seq(JsonElement e)=>e.GetProperty("seq").GetInt64();
    private static JsonElement State(long sequence,params long[] events)=>JsonSerializer.SerializeToElement(new
    {
        presentationSeq=sequence,events=events.Select(seq=>new {seq,kind="kick"})
    });
    private static JsonElement Latest(LocalSession session)=>session.DrainMessages().Last(m=>m.GetProperty("t").GetString()=="state").GetProperty("d");
}
