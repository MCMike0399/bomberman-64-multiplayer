using System.Text.Json;
using System.Text.Json.Nodes;
using Bomber.Client.Peer;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;

internal static class PeerFrameChecks
{
    public static int Run()
    {
        int checks=0;
        void Check(bool ok,string name){if(!ok)throw new Exception(name);checks++;}
        var widths=new List<int>();
        using(var peer=new PeerRoomClient("p0","room",null,(_,_)=>{},frame=>
        {
            if(frame.GetProperty("t").ValueEquals("stage"))
                widths.Add(frame.GetProperty("d").GetProperty("width").GetInt32());
        },()=>[]))
        {
            void Start(int match,int seats)=>peer.Handle(JsonSerializer.SerializeToElement(new
            {
                t="party.status",
                d=new { leaderId="p0", phase="playing", match, canStart=false, bots=0, hosting="peer",
                    epoch=match, seed=64, adaptive=true,
                    settings=new SessionSettings(Stage:"rock-garden",Bots:0).ToWireSettings(),
                    players=Enumerable.Range(0,seats).Select(slot=>new
                        {playerId=$"p{slot}",displayName=$"P{slot}",slot,connected=slot<4,appearance=slot}) }
            }));
            Start(1,5);
            Start(2,4);
        }
        Check(widths.SequenceEqual(new[]{23,19}),
            "A peer match honors a reconnecting fifth seat until the seat is released before the rematch");

        JsonElement restored=default;
        long seq=0;
        using(var host=new PeerRoomClient("p0","room",null,(_,_)=>{},frame=>
        {
            if(frame.GetProperty("t").ValueEquals("state"))restored=frame.GetProperty("d");
        },()=>NetworkSession.EncodeInput(default,++seq)))
        {
            void Roster(bool rejoined)=>host.Handle(JsonSerializer.SerializeToElement(new
            {
                t="party.status",
                d=new { leaderId="p0",phase="playing",match=1,canStart=false,bots=1,hosting="peer",
                    epoch=1,seed=64,adaptive=true,
                    settings=new SessionSettings(Stage:"rock-garden",Bots:1).ToWireSettings(),
                    players=Enumerable.Range(0,4).Select(slot=>new
                        {playerId=$"p{slot}",displayName=$"P{slot}",slot,connected=slot!=1||rejoined,appearance=slot}) }
            }));
            Roster(false);
            Roster(true);
            var clock=System.Diagnostics.Stopwatch.StartNew();
            while(restored.ValueKind==JsonValueKind.Undefined && clock.Elapsed.TotalSeconds<3)
            {
                host.Advance();
                Thread.Sleep(4);
            }
            var players=restored.GetProperty("players");
            Check(players.GetArrayLength()==5 && players.EnumerateArray().Any(p=>p.GetProperty("bot").GetBoolean() &&
                p.GetProperty("slot").GetInt32()==4),"Restoring a reserved human slot must preserve the CPU in the fifth seat");
        }

        var gutter=new LocalMatch(new MatchOptions{Stage="in-the-gutter",HumanPlayers=8,BotPlayers=0,Seed=64});
        for(int tick=0;tick<110;tick++)gutter.Tick();
        Check(PeerFrameRules.Valid(JsonSerializer.SerializeToElement(JsonNode.Parse(gutter.StageJson!)!)),"Gutter authored posts and grates cross peer validation");
        Check(PeerFrameRules.Valid(JsonSerializer.SerializeToElement(JsonNode.Parse(gutter.StateJson!)!)),"bounded shallow current crosses peer validation");
        Check(new SessionSettings(Stage:"in-the-gutter").ToWireSettings()["stage"]=="in-the-gutter","Gutter survives room settings transport");
        foreach(string field in new[]{"x","time"})
        {
            var broken=JsonNode.Parse(gutter.StateJson!)!;
            broken["d"]!["gutter"]![field]=field=="x"?100:1e200;
            Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(broken)),"reject invalid Gutter current "+field);
        }
        var legacyGutter=JsonNode.Parse(gutter.StateJson!)!;
        legacyGutter["d"]!["gutter"]!.AsObject().Remove("eye");
        Check(PeerFrameRules.Valid(JsonSerializer.SerializeToElement(legacyGutter)),"older Gutter frames may omit the eye");
        var invalidEye=JsonNode.Parse(gutter.StateJson!)!;
        invalidEye["d"]!["gutter"]!["eye"]!["z"]=99;
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalidEye)),"reject out-of-arena eye aim");
        var match=new LocalMatch(new MatchOptions{HumanPlayers=2,BotPlayers=6});
        var grass=new LocalMatch(new MatchOptions{Stage="field-of-grass",HumanPlayers=8,BotPlayers=0,RoundSeconds=60});
        for(int tick=0;tick<65;tick++)grass.Tick();
        using var grassStage=JsonDocument.Parse(grass.StageJson!);
        using var grassState=JsonDocument.Parse(grass.StateJson!);
        Check(PeerFrameRules.Valid(grassStage.RootElement)&&PeerFrameRules.Valid(grassState.RootElement),"Field of Grass slopes and live meteor state cross peer validation");
        Check(new SessionSettings(Stage:"field-of-grass").ToWireSettings()["stage"]=="field-of-grass","Field of Grass room setting survives the wire");
        var sea=new LocalMatch(new MatchOptions{Stage="lost-at-sea",HumanPlayers=8,BotPlayers=0,RoundSeconds=60});
        for(int tick=0;tick<100;tick++)sea.Tick();
        using var seaStage=JsonDocument.Parse(sea.StageJson!);using var seaState=JsonDocument.Parse(sea.StateJson!);
        Check(PeerFrameRules.Valid(seaStage.RootElement)&&PeerFrameRules.Valid(seaState.RootElement),"Lost at Sea real stage and beacon warning cross peer validation");
        foreach(string field in new[]{"beacon","age"})
        {
            var invalidSurge=JsonNode.Parse(sea.StateJson!)!;
            invalidSurge["d"]!["seaSurge"]![field]=field=="beacon"?4:99;
            Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalidSurge)),"reject invalid Lost at Sea surge "+field);
        }
        foreach(string flag in new[]{"twin","brace"})
        {
            var invalidFlag=JsonNode.Parse(sea.StateJson!)!;invalidFlag["d"]!["seaSurge"]![flag]=1;
            Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalidFlag)),"reject a non-boolean Lost at Sea surge "+flag+" flag");
        }
        var olderSurge=JsonNode.Parse(sea.StateJson!)!;olderSurge["d"]!["seaSurge"]!.AsObject().Remove("twin");olderSurge["d"]!["seaSurge"]!.AsObject().Remove("brace");
        Check(PeerFrameRules.Valid(JsonSerializer.SerializeToElement(olderSurge)),"accept a single-sector surge without the swell set or brace flags");
        Check(new SessionSettings(Stage:"lost-at-sea").ToWireSettings()["stage"]=="lost-at-sea","Lost at Sea room setting survives the wire");
        var snow=new LocalMatch(new MatchOptions{Stage="blizzard-battle",HumanPlayers=2,BotPlayers=0});
        for(int tick=0;tick<110;tick++)snow.Tick();
        Check(PeerFrameRules.Valid(JsonSerializer.SerializeToElement(JsonNode.Parse(snow.StageJson!)!)),"Blizzard Battle stage crosses peer validation");
        Check(PeerFrameRules.Valid(JsonSerializer.SerializeToElement(JsonNode.Parse(snow.StateJson!)!)),"authoritative wind crosses peer validation");
        var badHeight=JsonNode.Parse(snow.StageJson!)!;badHeight["d"]!["coverHeight"]=1e200;
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(badHeight)),"reject nonfinite ice cover height");
        badHeight=JsonNode.Parse(snow.StageJson!)!;badHeight["d"]!.AsObject().Remove("coverHeight");
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(badHeight)),"Blizzard geometry requires its authored cover height");
        var invalidSnow=JsonNode.Parse(snow.StateJson!)!;invalidSnow["d"]!["blizzard"]!["x"]=100;
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalidSnow)),"reject unbounded peer wind");
        invalidSnow=JsonNode.Parse(snow.StateJson!)!;invalidSnow["d"]!["blizzard"]!["time"]=1e200;
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalidSnow)),"reject nonfinite peer weather clock");
        using var stage=JsonDocument.Parse(match.StageJson!);
        using var state=JsonDocument.Parse(match.StateJson!);
        Check(PeerFrameRules.Valid(stage.RootElement),"real authored peer stage accepted");
        Check(PeerFrameRules.Valid(state.RootElement),"real peer snapshot accepted");
        var warningState = JsonNode.Parse(match.StateJson!)!;
        warningState["d"]!["coverWarnings"] = JsonSerializer.SerializeToNode(new[] { new { x = 3, z = 5, remaining = 3f } });
        Check(PeerFrameRules.Valid(JsonSerializer.SerializeToElement(warningState)), "valid cover warning crosses the peer boundary");
        foreach (var (field, value) in new[] { ("x", 32), ("z", -1), ("remaining", 4) })
        {
            var invalidWarning = warningState.DeepClone();
            invalidWarning["d"]!["coverWarnings"]![0]![field] = value;
            Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalidWarning)), "reject invalid cover warning " + field);
        }
        warningState["d"]!["coverWarnings"] = new JsonObject();
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(warningState)), "reject malformed cover warning list");
        int valid=0;
        match.Message+=json=>{using var d=JsonDocument.Parse(json);if(d.RootElement.GetProperty("t").GetString()=="state"){Check(PeerFrameRules.Valid(d.RootElement),"actual bomb/bot snapshots satisfy peer boundary");valid++;}};
        for(int i=0;i<300;i++){match.SetInput(0,new PlayerInput(1,0,A:i%30==0));match.Tick();}
        Check(valid>100,"validator exercised live gameplay and presentation events");
        var castle=new LocalMatch(new MatchOptions{Stage="top-rules",HumanPlayers=2,BotPlayers=0});
        using var castleStage=JsonDocument.Parse(castle.StageJson!);
        Check(PeerFrameRules.Valid(castleStage.RootElement),"Top Rules peer stage accepts fractional stairs, underpasses and authored wall heights");
        var ship=new LocalMatch(new MatchOptions{Stage="sea-sick",HumanPlayers=8,BotPlayers=0});
        using var shipStage=JsonDocument.Parse(ship.StageJson!);
        Check(PeerFrameRules.Valid(shipStage.RootElement),"Sea Sick authored posts and gallery stairs survive peer validation");
        Check(new SessionSettings(Stage:"sea-sick").ToWireSettings()["stage"]=="sea-sick","Sea Sick room settings retain their stage on the wire");
        var brokenShip=JsonNode.Parse(ship.StageJson!)!;brokenShip["d"]!["cells"]![8*19+9]!.AsObject().Remove("oh");
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(brokenShip)),"Sea Sick requires the mast's collision crown before rendering");
        var greedy=new LocalMatch(new MatchOptions{Stage="greedy-trap",HumanPlayers=4,BotPlayers=0});
        using var greedyStage=JsonDocument.Parse(greedy.StageJson!);
        Check(PeerFrameRules.Valid(greedyStage.RootElement),"Greedy Trap real stage survives peer validation");
        var brokenGreedy=JsonNode.Parse(greedy.StageJson!)!;
        brokenGreedy["d"]!["cells"]![0]!.AsObject().Remove("oh");
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(brokenGreedy)),"reject missing Greedy Trap wall crown before renderer access");
        Check(new SessionSettings(Stage:"greedy-trap").ToWireSettings()["stage"]=="greedy-trap","room settings retain Greedy Trap on the wire");
        void InvalidCastle(Action<JsonNode> change,string label)
        {
            var frame=JsonNode.Parse(castle.StageJson!)!;change(frame["d"]!);
            Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(frame)),label);
        }
        InvalidCastle(d=>d.AsObject().Remove("underpasses"),"reject castle without its lower-passage metadata");
        InvalidCastle(d=>d["underpasses"]![0]=19*17,"reject out-of-bounds underpass index");
        InvalidCastle(d=>d["underpasses"]![0]=0,"reject underpass on a solid wall");
        InvalidCastle(d=>d["cells"]![5]!["oh"]=-1,"reject negative castle wall height");
        InvalidCastle(d=>d["cells"]![5]!["oh"]=1e200,"reject non-finite castle wall height");
        InvalidCastle(d=>d["cells"]![5]!.AsObject().Remove("oh"),"reject castle wall with no authored crown");
        InvalidCastle(d=>d["cells"]![2*19+2]!["rf"]=1e200,"reject invalid fractional ramp height");
        InvalidCastle(d=>d["cells"]![2*19+2]!["rz"]=99,"reject unbounded stair direction");
        var layered=new LocalMatch(new MatchOptions{Stage="up-and-down",HumanPlayers=2,BotPlayers=0});
        using var layeredStage=JsonDocument.Parse(layered.StageJson!);
        Check(PeerFrameRules.Valid(layeredStage.RootElement),"Up & Down fractional stairs and both floors accepted together");
        var badLayer=JsonNode.Parse(layered.StageJson!)!;badLayer["d"]!["cells"]![21*24+18]!["below"]=new JsonObject();
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(badLayer)),"reject incomplete lower cell before renderer parsing");
        badLayer=JsonNode.Parse(layered.StageJson!)!;var lower=badLayer["d"]!["cells"]![21*24+18]!["below"]!;
        lower["below"]=lower.DeepClone();
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(badLayer)),"reject unsupported third terrain layer");
        badLayer=JsonNode.Parse(layered.StageJson!)!;badLayer["d"]!["cells"]![21*24+18]!["below"]!["rf"]=1e200;
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(badLayer)),"reject non-finite lower ramp");
        var invalid=JsonNode.Parse(match.StateJson!)!;
        invalid["d"]!["players"]![0]!["x"]=1e200;
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalid)),"reject non-finite render coordinates");
        invalid=JsonNode.Parse(match.StateJson!)!;invalid["d"]!["softBlocks"]="not-base64!";
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalid)),"reject malformed block bitset");
        invalid=JsonNode.Parse(match.StageJson!)!;invalid["d"]!["width"]=100000;
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalid)),"reject stage allocation abuse");
        invalid=JsonNode.Parse(match.StateJson!)!;invalid["d"]!["players"]![0]!.AsObject().Remove("alive");
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalid)),"reject missing required player fields");
        var garden=new LocalMatch(new MatchOptions{Stage="rock-garden",HumanPlayers=3,BotPlayers=0,RoundSeconds=60});
        for(int tick=0;tick<64;tick++)garden.Tick();
        using var meteorState=JsonDocument.Parse(garden.StateJson!);
        Check(meteorState.RootElement.GetProperty("d").GetProperty("meteors").GetArrayLength()>0&&PeerFrameRules.Valid(meteorState.RootElement),"real Rock Garden fireball warnings pass peer presentation boundary");
        invalid=JsonNode.Parse(garden.StateJson!)!;
        var meteor=invalid["d"]!["meteors"]![0]!.DeepClone();
        invalid["d"]!["meteors"]=new JsonArray(Enumerable.Range(0,9).Select(_=>meteor.DeepClone()).ToArray());
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalid)),"reject oversized fireball render allocation");
        foreach(var (field,value) in new[]{("remaining",-1d),("remaining",10d),("x",1e200)})
        {
            invalid=JsonNode.Parse(garden.StateJson!)!;invalid["d"]!["meteors"]![0]![field]=value;
            Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalid)),"reject malformed fireball warning "+field);
        }
        var legacyMeteor=JsonNode.Parse(garden.StateJson!)!;
        legacyMeteor["d"]!["meteors"]![0]!.AsObject().Remove("duration");
        Check(PeerFrameRules.Valid(JsonSerializer.SerializeToElement(legacyMeteor)),"accept legacy fixed-duration meteor warnings");
        foreach (var duration in new[] { .5, .9, 1.3 })
        {
            invalid=JsonNode.Parse(garden.StateJson!)!;
            invalid["d"]!["meteors"]![0]!["remaining"]=1.1;
            invalid["d"]!["meteors"]![0]!["duration"]=duration;
            Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalid)),"reject invalid duration or remaining beyond duration");
        }
        invalid=JsonNode.Parse(garden.StateJson!)!;
        invalid["d"]!["meteors"]![0]!["remaining"]=.7;
        invalid["d"]!["meteors"]![0]!["duration"]=.85;
        Check(PeerFrameRules.Valid(JsonSerializer.SerializeToElement(invalid)),"accept a partially elapsed fast meteor");
        var duel=new LocalMatch(new MatchOptions{HumanPlayers=2,BotPlayers=0,Wins=1});
        for(int i=0;i<65;i++)duel.Tick();
        duel.SetInput(0,new PlayerInput(0,0,A:true));
        duel.Tick();duel.SetInput(0,default);
        for(int i=0;i<1000&&!duel.IsEnded;i++)duel.Tick();
        Check(duel.IsEnded&&PeerFrameRules.Valid(JsonSerializer.SerializeToElement(new{t="party.result",d=duel.Result},Burbuja.Realtime.Abstractions.RealtimeJson.Default)),"real completed match produces valid peer results");
        Check(!PeerFrameRules.Valid(JsonSerializer.SerializeToElement(new{t="party.result",d=new{reason="won",winners=new[]{"peer"},details=new{scoreboard="bad"}}})),"malformed peer scoreboard is rejected before UI");
        Console.WriteLine($"PASS {checks} peer frame boundary checks");return checks;
    }
}
