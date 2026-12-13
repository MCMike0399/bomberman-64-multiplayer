using System.Diagnostics;
using System.Text.Json;
using Bomber.Client.Peer;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using BlastCircuit.App;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task PeerRooms()
    {
        var settings=new SessionSettings(Stage:"top-rules",Bots:0,Wins:1){Hosting="peer"};
        await DrawPeerArenaBeforeJoining(settings);
        _root.Navigate("Online"); await Frames(3); await Capture("peer-online-options");
        Check(_root.FindChildren("*","",true,false).OfType<Godot.Button>().Any(b=>b.IsVisibleInTree()&&b.Text=="Create private room") && _root.FindChildren("*","",true,false).OfType<Godot.Button>().Any(b=>b.IsVisibleInTree()&&b.Text=="Play online"),"online screen offers automatic private rooms and public matchmaking");
        await _root.StartOnlineAsync(new Uri(_server),"Peer host",settings,NetworkMode.CreatePrivate);
        var host=(NetworkSession)_root.ActiveSession!;
        Check(host.Party?.HostingPolicy=="peer"&&!host.Party.CanStart,"peer room requires two connected people");
        await Capture("peer-waiting-for-player");
        bool dropDirect=false;
        await using var second=await NetworkSession.ConnectAsync(new Uri(_server),"Peer second",new SessionSettings(Bots:0),NetworkMode.JoinCode,host.JoinCode,peerFactory:()=>new FaultablePeerLink(()=>dropDirect,!new Uri(_server).IsLoopback));
        await using var third=await NetworkSession.ConnectAsync(new Uri(_server),"Peer third",new SessionSettings(Bots:0),NetworkMode.JoinCode,host.JoinCode,peerFactory:()=>new GodotPeerLink(useStun:!new Uri(_server).IsLoopback));
        var peers=new[]{second,third};
        var states=new Dictionary<string,JsonElement>();
        var parties=new Dictionary<string,JsonElement>();
        // Real clients advance every engine frame, including between waits; a
        // fixture that becomes host must keep renewing its lease.
        void Record(NetworkSession peer,JsonElement message)
        {
            string? type=message.GetProperty("t").GetString();
            if(type=="state")states[peer.PlayerId!]=message.GetProperty("d").Clone();
            if(type=="party.status")parties[peer.PlayerId!]=message.GetProperty("d").Clone();
        }
        using var liveSecond=KeepFixtureLive(second,m=>Record(second,m));
        using var liveThird=KeepFixtureLive(third,m=>Record(third,m));
        await Until(()=>host.Party?.CanStart==true&&peers.All(p=>p.Party?.CanStart==true)&&NamedButton("StartRoom").IsVisibleInTree()&&!NamedButton("StartRoom").Disabled,"three peers join lobby and the rendered start control is ready");
        await ActivateNamed("StartRoom");
        await Until(()=>host.PeerTransport=="Direct P2P"&&peers.All(p=>p.PeerTransport=="Direct P2P")&&_root.LatestState is {} s&&s.GetProperty("phase").GetInt32()==1,"actual encrypted WebRTC channels connect");
        Check(_root.ScreenName=="Match","peer authority enters rendered gameplay");
        Check(_root.LatestStage is {} castleStage&&castleStage.GetProperty("id").GetString()=="top-rules"&&castleStage.GetProperty("underpasses").GetArrayLength()>40,"peer-hosted castle geometry reaches the real composition root");
        second.SendInput(0,new PlayerInput(0,1,A:true));
        await Until(()=>_root.LatestState is {} s&&s.GetProperty("bombs").GetArrayLength()>0&&states.TryGetValue(third.PlayerId!,out var remote)&&remote.GetProperty("bombs").GetArrayLength()>0,"remote direct input creates a bomb visible to other peers");
        second.ReleaseInputs(); await Capture("peer-direct-three-players");
        Check(host.DirectPacketsReceived>0&&second.DirectPacketsSent>0&&third.DirectPacketsReceived>0,"gameplay packets traversed real direct channels, not only signalling");
        await Until(()=>host.PeerTransport=="Direct P2P"&&peers.All(p=>p.PeerTransport=="Direct P2P"),"all direct links are healthy immediately before injecting loss");
        dropDirect=true;
        await Until(()=>second.PeerTransport=="Relay","silent direct-link failure selects the relay within the health timeout");
        long beforeRelay=states[third.PlayerId!].GetProperty("presentationSeq").GetInt64();
        second.SendInput(0,new PlayerInput(0,-1,A:true));
        await Until(()=>states[third.PlayerId!].GetProperty("presentationSeq").GetInt64()>beforeRelay,"gameplay continues through relay after silent direct loss");
        second.ReleaseInputs();dropDirect=false;
        await Until(()=>second.PeerTransport=="Direct P2P","healthy direct transport resumes after fallback");
        int epoch=host.Party!.Epoch;
        var room=new[]{host,second,third};
        var outgoing=room.Single(p=>p.PlayerId==host.Party.HostId);
        var survivors=room.Where(p=>p!=outgoing).ToArray();
        if(outgoing==host)_root.Back();
        if(outgoing==second)liveSecond.Dispose();
        if(outgoing==third)liveThird.Dispose();
        await outgoing.DisposeAsync();
        // Disconnect reopens the lobby before the queued leave retires the seat.
        // A start issued between those transitions can be cancelled by the roster change.
        await Until(()=>survivors[0].IsLeader&&survivors.All(p=>p.Party is {Phase:"lobby",CanStart:true} party&&
            party.Epoch>epoch&&HasSurvivingRoster(p,party.Epoch)),
            "leaving the elected authority reopens the same lobby and removes its seat for both survivors");
        states.Clear();survivors[0].RequestStart();
        await Until(()=>survivors.All(p=>p.PeerTransport=="Direct P2P"&&p.Party?.Phase=="playing"&&
            (p==host?_root.LatestState is {} state&&state.GetProperty("players").GetArrayLength()==2:
            states.TryGetValue(p.PlayerId!,out var remote)&&remote.GetProperty("players").GetArrayLength()==2)),
            "replacement authority rebuilds direct channels and starts a fresh match");
        Check(survivors.All(p=>p.LobbyId==host.LobbyId),"host takeover keeps the room identity");
        Event("peer-transport",new {routes=survivors.Select(p=>p.PeerTransport),epoch=survivors[0].Party!.Epoch});
        await Capture("peer-host-takeover-complete");
        liveSecond.Dispose();liveThird.Dispose();await second.DisposeAsync();await third.DisposeAsync();
        if(outgoing!=host){_root.Back();await host.DisposeAsync();}
        await PeerFullRoom();

        bool HasSurvivingRoster(NetworkSession session,int acceptedEpoch)
        {
            JsonElement? observed=session==host?_root.LatestParty:parties.GetValueOrDefault(session.PlayerId!);
            if(observed is not {ValueKind:JsonValueKind.Object} data||data.GetProperty("epoch").GetInt32()!=acceptedEpoch)
                return false;
            var seats=data.GetProperty("players").EnumerateArray().ToArray();
            return seats.Length==survivors.Length&&survivors.All(p=>seats.Any(seat=>
                seat.GetProperty("playerId").GetString()==p.PlayerId&&seat.GetProperty("connected").GetBoolean()));
        }

        async Task Until(Func<bool> predicate,string description)
        {
            var clock=Stopwatch.StartNew();ulong startFrame=Godot.Engine.GetProcessFrames();
            while(!predicate()&&Waiting(clock,20,startFrame))await Frames(1);
            if(!predicate())File.WriteAllText(Path.Combine(_output,"peer-room-diagnostics.json"),JsonSerializer.Serialize(new{description,host=PeerDiagnostics(host),peers=peers.Select(PeerDiagnostics),cadence=new{second=liveSecond.Cadence,third=liveThird.Cadence}},new JsonSerializerOptions{WriteIndented=true,NewLine="\n"}));
            Check(predicate(),description);
        }
    }

    private async Task DrawPeerArenaBeforeJoining(SessionSettings settings)
    {
        if(_headless)return;
        // A fresh rendered process can stall longer than the host lease on its
        // first arena draw. Draw the real stage before opening a network room.
        _root.StartLocal(settings,1,practice:true);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"renderer warms the peer arena: "+settings.Stage,900);
        await Frames(3);
        _root.Back();await Frames(3);
    }

    private async Task PeerFullRoom()
    {
        var settings=new SessionSettings(Bots:0){Hosting="peer"};
        await DrawPeerArenaBeforeJoining(settings);
        await _root.StartOnlineAsync(new Uri(_server),"Eight-peer host",settings,NetworkMode.CreatePrivate);
        var host=(NetworkSession)_root.ActiveSession!;
        var guests=new List<NetworkSession>();var states=new Dictionary<string,JsonElement>();
        var rosters=new Dictionary<string,int>();var actorIndices=new Dictionary<string,int>();
        var observations=new List<object>();object? firstFailureSnapshot=null;int failedCheckpoints=0;string? actionPlayer=null;
        bool forceRelayFirst=Godot.OS.GetEnvironment("BLAST_QA_CAPACITY_FORCE_RELAY")=="true";
        int[] joinOrder=Godot.OS.GetEnvironment("BLAST_QA_PEER_JOIN_ORDER")=="reverse"?[7,6,5,4,3,2,1]:[1,2,3,4,5,6,7];
        void Record(NetworkSession peer,JsonElement m)
        {
            string? type=m.GetProperty("t").GetString();
            if(type=="state")states[peer.PlayerId!]=m.GetProperty("d").Clone();
            if(type=="party.status")rosters[peer.PlayerId!]=m.GetProperty("d").GetProperty("players").EnumerateArray().Count(p=>p.GetProperty("connected").GetBoolean());
        }
        int? ActorSlot(NetworkSession peer)
        {
            if(!states.TryGetValue(peer.PlayerId!,out var state))return null;
            var player=state.GetProperty("players").EnumerateArray().FirstOrDefault(p=>p.GetProperty("id").GetString()==peer.PlayerId);
            return player.ValueKind==JsonValueKind.Object?player.GetProperty("slot").GetInt32():null;
        }
        // A private room qualifies its authority from measured connection quality.
        // A seven-frame rotation makes a 30 FPS fixture report artificial latency.
        // Give each guest one paced poll/drain owner, including during joins.
        var live=new List<FixtureLive>();
        try
        {
            foreach(int i in joinOrder)
            {
                bool forceThis=forceRelayFirst&&guests.Count==0;
                var joining=NetworkSession.ConnectAsync(new Uri(_server),$"Peer {i+1}",new SessionSettings(Bots:0),NetworkMode.JoinCode,host.JoinCode,peerFactory:()=>forceThis?(IPeerLink)new FaultablePeerLink(()=>true,useStun:!new Uri(_server).IsLoopback):new GodotPeerLink(useStun:!new Uri(_server).IsLoopback));
                while(!joining.IsCompleted)
                {
                    await Frames(1);
                    await Task.Delay(16);
                }
                var joined=await joining;guests.Add(joined);actorIndices[joined.PlayerId!]=i;
                live.Add(KeepFixtureLive(joined,m=>Record(joined,m)));
                await Frames(1);
            }
            // CanStart means the two-human minimum, not that every pending
            // socket has joined. Wait for all eight in each accepted roster.
            await Until(()=>host.IsLeader&&host.Party?.CanStart==true&&guests.All(p=>p.Party?.CanStart==true&&
                rosters.GetValueOrDefault(p.PlayerId!)==8&&p.Party.Epoch==host.Party.Epoch),"eight compatible peers converge on the complete roster before start");
            var authorityClock=Stopwatch.StartNew();host.RequestStart();
            // A queued Start can spend most of its wait qualifying a host.
            // Match links are created only after the server elects that host.
            await Until(()=>host.Party is {Phase:"playing",HostId:not null},
                "eight-player room starts with a qualified peer authority");
            Exception? directFailure=null;
            try
            {await Until(()=>host.PeerTransport=="Direct P2P"&&guests.All(p=>p.PeerTransport=="Direct P2P"&&states.TryGetValue(p.PlayerId!,out var state)&&state.GetProperty("players").GetArrayLength()==8&&state.GetProperty("phase").GetInt32()==1),"eight direct peers receive complete authoritative fight snapshots");}
            catch(InvalidOperationException error){directFailure=error;} // Keep the failed check; collect fallback evidence before rethrowing.
            Check(guests.All(p=>states.TryGetValue(p.PlayerId!,out var state)&&state.GetProperty("players").GetArrayLength()==8&&state.GetProperty("phase").GetInt32()==1),"all eight actors retain authoritative fight snapshots through their current routes");
            Check(_root.LatestState!.Value.GetProperty("serverTime").GetInt64()<=authorityClock.ElapsedMilliseconds+300,"peer authority cannot accelerate with headless/render frame speed");
            var actionGuest=guests.FirstOrDefault(p=>p.PeerTransport!="Direct P2P")??guests[0];actionPlayer=actionGuest.PlayerId;
            try
            {
                Input(0,new PlayerInput(0,0,A:true));actionGuest.SendInput(0,new PlayerInput(0,0,A:true));
                await Until(()=>states.Values.All(s=>s.GetProperty("bombs").EnumerateArray().Any(b=>b.GetProperty("ownerId").GetString()==host.PlayerId)&&s.GetProperty("bombs").EnumerateArray().Any(b=>b.GetProperty("ownerId").GetString()==actionPlayer)),"host and selected remote bomb owners reach all eight players");
                await Capture("peer-eight-players");
            }
            finally{Input(0,default);actionGuest.ReleaseInputs();}
            if(directFailure is not null)System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(directFailure).Throw();
        }
        finally{foreach(var owner in live)owner.Dispose();foreach(var peer in guests)await peer.DisposeAsync();_root.Back();}
        static object? Quality(NetworkSession session)
        {
            if(session.ConnectionQuality is not { } quality)return null;
            var links=quality.GetProperty("links").EnumerateArray().ToArray();
            return new{frameGap=quality.GetProperty("frameGap").GetDouble(),links=links.Length,
                worstRtt=links.Length==0?0:links.Max(link=>link.GetProperty("rtt").GetDouble()),
                worstLoss=links.Length==0?0:links.Max(link=>link.GetProperty("loss").GetDouble()),
                fewestSamples=links.Length==0?0:links.Min(link=>link.GetProperty("samples").GetInt32())};
        }
        async Task Until(Func<bool> predicate,string description)
        {
            var clock=Stopwatch.StartNew();ulong startFrame=Godot.Engine.GetProcessFrames();
            while(!predicate()&&Waiting(clock,20,startFrame))await Frames(1);
            long checkpointUtc=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();bool passed=predicate();
            var diagnostic=new{description,passed,actionPlayer,host=host.PeerTransport,hostStatus=host.Status,hostParty=host.Party,hostQuality=Quality(host),
                guests=guests.Select((p,index)=>new{p.PlayerId,actorIndex=actorIndices[p.PlayerId!],joinOrdinal=index+1,slot=ActorSlot(p),
                    p.PeerTransport,p.DirectPacketsSent,p.DirectPacketsReceived,p.Status,quality=Quality(p),notice=p.Party?.Notice,
                    members=rosters.GetValueOrDefault(p.PlayerId!),phase=p.Party?.Phase,epoch=p.Party?.Epoch,
                    state=states.TryGetValue(p.PlayerId!,out var state)?state.GetProperty("players").GetArrayLength():0,
                    statePhase=states.TryGetValue(p.PlayerId!,out var phaseState)?phaseState.GetProperty("phase").GetInt32():-1,
                    serverTime=states.TryGetValue(p.PlayerId!,out var timedState)?timedState.GetProperty("serverTime").GetInt64():-1}).ToArray()};
            var hostInfo=PeerDiagnostics(host);var guestInfo=guests.Select(PeerDiagnostics).ToArray();var cadence=live.Select(owner=>owner.Cadence).ToArray();
            var observation=new{checkpointUtcUnixMs=checkpointUtc,capturedUtcUnixMs=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),room=diagnostic,host=hostInfo,guests=guestInfo,cadence};
            observations.Add(observation);
            if(!passed){failedCheckpoints++;firstFailureSnapshot??=observation;}
            Event("peer-capacity-observation",diagnostic);
            File.WriteAllText(Path.Combine(_output,"peer-capacity-diagnostics.json"),JsonSerializer.Serialize(new{room=diagnostic,
                joinOrder,forceRelayFirst,orderScope="Logical actor labels; each process creates new guest identities and ephemeral ports.",cadence,
                host=hostInfo,guests=guestInfo,failedCheckpoints,firstFailure=firstFailureSnapshot,history=observations.ToArray()},new JsonSerializerOptions{WriteIndented=true,NewLine="\n"}));
            Check(passed,description);
        }
    }

    private sealed class FaultablePeerLink(Func<bool> drop, bool useStun) : IPeerLink
    {
        private readonly GodotPeerLink _inner=new(useStun);
        public bool Connected=>_inner.Connected;
        public bool Failed=>_inner.Failed;
        public bool CaptureDiagnostics=>_inner.CaptureDiagnostics;
        public void SetDiagnosticContext(PeerLinkDiagnosticContext context)=>_inner.SetDiagnosticContext(context);
        public event Action<JsonElement>? Signal;
        public event Action<byte[]>? Received;
        public void Start(bool offer)
        {_inner.Signal+=s=>Signal?.Invoke(s);_inner.Received+=p=>{if(!drop())Received?.Invoke(p);};_inner.Start(offer);}
        public void AcceptSignal(JsonElement signal)=>_inner.AcceptSignal(signal);
        public void Poll()=>_inner.Poll();
        public bool Send(byte[] packet)=>drop()||_inner.Send(packet);
        public bool SendState(byte[] packet)=>drop()||_inner.SendState(packet);
        public void Dispose()=>_inner.Dispose();
    }
}
