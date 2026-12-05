using System.Diagnostics;
using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;

internal static class PeerNetworkChecks
{
    public static async Task Run(Uri origin)
    {
        await RunStage(origin,"rock-garden");
        await RunStage(origin,"top-rules");
    }
    private static async Task RunStage(Uri origin,string stage)
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(50));
        var settings = new SessionSettings(Stage:stage,Bots:0,Wins:1){Hosting="peer"};
        await using var host = await NetworkSession.ConnectAsync(origin,"Peer host",settings,NetworkMode.CreatePrivate,cancellationToken:deadline.Token,fastReceiveRecovery:false);
        Check(host.IsLeader && host.Party?.CanStart == false,"peer host waits for a second human");
        await using var second = await NetworkSession.ConnectAsync(origin,"Peer second",settings,NetworkMode.JoinCode,host.JoinCode,cancellationToken:deadline.Token,fastReceiveRecovery:false);
        await using var third = await NetworkSession.ConnectAsync(origin,"Peer third",settings,NetworkMode.JoinCode,host.JoinCode,cancellationToken:deadline.Token,fastReceiveRecovery:false);
        var sessions = new List<NetworkSession>{host,second,third};
        var states = new Dictionary<string,JsonElement>();
        var results = new Dictionary<string,JsonElement>();
        NetworkSession? transportOnly = null;
        await Until(()=>host.Party?.CanStart==true && third.Party is not null);
        second.RequestStart(); await Pump(200);
        Check(host.Party?.Phase=="lobby","peer guest cannot start");
        host.RequestStart();
        await Until(()=>sessions.All(s=>states.TryGetValue(s.PlayerId!,out var state)&&state.GetProperty("phase").GetInt32()==1));
        Check(sessions.All(s=>s.PeerTransport=="Relay"),"forced relay scenario is labeled honestly");
        Check(sessions.All(s=>s.Party?.Hosting=="peer"),"private lobby selected player authority");
        var before = Position(states[host.PlayerId!],second.PlayerId!);
        second.SendInput(0,new PlayerInput(0,1,A:true));
        await Until(()=>Position(states[host.PlayerId!],second.PlayerId!)!=before && states[third.PlayerId!].GetProperty("bombs").GetArrayLength()>0);
        second.ReleaseInputs();
        Check(states[third.PlayerId!].GetProperty("players").GetArrayLength()==3,"host simulation and guest intent reach all peers");
        if(stage=="top-rules")
        {
            async Task Walk(float x,float z)
            {
                var clock=Stopwatch.StartNew();
                while(clock.Elapsed<TimeSpan.FromSeconds(8))
                {
                    var player=states[host.PlayerId!].GetProperty("players").EnumerateArray().Single(p=>p.GetProperty("id").GetString()==host.PlayerId);
                    float dx=x-player.GetProperty("x").GetSingle(),dz=z-player.GetProperty("z").GetSingle();
                    if(Math.Abs(dx)<.18f&&Math.Abs(dz)<.18f){host.ReleaseInputs();return;}
                    host.SendInput(0,new PlayerInput(Math.Clamp(dx*3,-1,1),Math.Clamp(dz*3,-1,1)));
                    await Pump(20);
                }
                throw new Exception("Peer castle route did not reach "+x+","+z);
            }
            await Walk(5.5f,1.5f);await Walk(2.5f,1.5f);await Walk(2.5f,6.5f);await Walk(16.5f,6.5f);
            await Until(()=>states[third.PlayerId!].GetProperty("players").EnumerateArray().Any(p=>p.GetProperty("id").GetString()==host.PlayerId&&p.GetProperty("x").GetSingle()>16&&p.GetProperty("y").GetSingle()==0));
            Check(true,"peer-hosted Top Rules descends fractional stairs and crosses below three bridges as observed by a guest");
        }
        int epoch=host.Party!.Epoch;
        var outgoing=sessions.Single(s=>s.PlayerId==host.Party.HostId);
        sessions.Remove(outgoing); await outgoing.DisposeAsync();
        var leader=sessions[0]; var other=sessions[1];
        await Until(()=>leader.IsLeader && leader.Party?.Phase=="lobby" && other.Party?.Epoch>epoch);
        Check(leader.Party!.Epoch>epoch && leader.LobbyId==other.LobbyId,"host departure keeps the same room and invalidates old match");
        states.Clear(); leader.RequestStart();
        await Until(()=>sessions.All(s=>s.Party?.Hosting=="peer"&&states.TryGetValue(s.PlayerId!,out var state)&&state.GetProperty("players").GetArrayLength()==2));
        Check(leader.IsLeader && !other.IsLeader,"remaining players start a fresh two-peer match");
        await Until(()=>states[leader.PlayerId!].GetProperty("phase").GetInt32()==1);
        leader.SendInput(0,new PlayerInput(0,0,A:true));await Pump(100);leader.ReleaseInputs();
        await Until(()=>states[other.PlayerId!].GetProperty("phase").GetInt32()==3);
        Check(other.Party?.Phase=="playing"&&!results.ContainsKey(other.PlayerId!),"peer receives the final arena announcement before results");
        await Pump(1500);
        Check(other.Party?.Phase=="playing"&&states[other.PlayerId!].GetProperty("phase").GetInt32()==3&&!results.ContainsKey(other.PlayerId!),"peer finish remains visible before result delivery");
        await Until(()=>other.Party?.Phase=="results"&&results.ContainsKey(other.PlayerId!));
        Check(results[other.PlayerId!].GetProperty("winners").EnumerateArray().Any(p=>p.GetString()==other.PlayerId),"peer result comes from an actual bomb elimination");
        await Until(()=>other.Party?.Phase=="lobby"&&leader.Party?.Phase=="lobby");
        leader.RequestStart();await Until(()=>sessions.All(s=>s.Party?.Phase=="playing"));
        var stalled=sessions.Single(s=>s.PlayerId==leader.Party!.HostId);
        int playingEpoch=leader.Party!.Epoch;
        int stalledGeneration=stalled.ConnectionGeneration;
        // Drain reliable socket frames without advancing peer authority or renewing its lease.
        // Stopping both fills the bounded client queue before the server lease expires.
        transportOnly=stalled;
        sessions.Remove(stalled);
        var remaining=sessions.Single();
        await Until(()=>remaining.Party is {Phase:"lobby",HostId:null} party&&party.Epoch>playingEpoch);
        Check(stalled.Status=="Connected"&&stalled.ConnectionGeneration==stalledGeneration&&remaining.Party!.LeaderId==leader.PlayerId,
            "a stalled authority lease reopens the room without closing its socket or changing social ownership");
        Console.WriteLine("PASS "+stage+" peer relay gameplay, authenticated start, departure migration and stalled-host recovery");

        async Task Pump(int milliseconds)
        {
            var timer=Stopwatch.StartNew();
            while(timer.ElapsedMilliseconds<milliseconds)
            {
                foreach(var s in sessions)
                {
                    s.Advance(.02);
                    foreach(var m in s.DrainMessages())
                    {
                        if(m.GetProperty("t").GetString()=="state")states[s.PlayerId!]=m.GetProperty("d").Clone();
                        if(m.GetProperty("t").GetString()=="party.result")results[s.PlayerId!]=m.GetProperty("d").Clone();
                    }
                    if(s.IsEnded)throw new Exception(s.Status);
                }
                transportOnly?.DrainMessages();
                await Task.Delay(20,deadline.Token);
            }
        }
        async Task Until(Func<bool> condition){while(!condition())await Pump(20);}
        static float Position(JsonElement state,string id)=>state.GetProperty("players").EnumerateArray().First(p=>p.GetProperty("id").GetString()==id).GetProperty("z").GetSingle();
        static void Check(bool ok,string text){if(!ok)throw new Exception("FAIL "+text);Console.WriteLine("PASS "+text);}
    }
}
