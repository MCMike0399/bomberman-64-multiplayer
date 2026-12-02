using System.Diagnostics;
using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;
using BlastCircuit.Testing.Fixtures;
using Godot;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private const float NetworkNudgeDistance=1.25f;

    private async Task NetworkMovementPreview()
    {
        var origin = new Uri(_server);
        await using var proxy = new NetworkFaultProxy(origin);
        var settings = new SessionSettings(Stage: "rock-garden", Bots: 0, RoundSeconds: 300, SuddenDeath: false)
        { Hosting = "server", Advanced = new AdvancedRules { BlockPercent = 0, DropPercent = 0 } };
        await using var owner = await NetworkSession.ConnectAsync(origin, "Preview control", settings, NetworkMode.CreatePrivate);
        using var liveOwner = KeepFixtureLive(owner);
        bool originalSetting = _root.PreviewOnlineMovement;
        try
        {
            _root.PreviewOnlineMovement = false;
            await _root.StartOnlineAsync(proxy.Origin, "Preview guest", settings, NetworkMode.JoinCode, owner.JoinCode);
            var guest = (NetworkSession)_root.ActiveSession!;
            string playerId = guest.PlayerId!;
            JsonElement Player() => State.GetProperty("players").EnumerateArray().Single(p => p.GetProperty("id").GetString() == playerId);
            float X() => Player().GetProperty("x").GetSingle();
            float DrawnX() => _root.RenderedPlayerPosition(playerId)?.X ?? float.NaN;
            async Task Until(Func<bool> condition, string label, double timeout = 12)
            {
                var clock = Stopwatch.StartNew();
                while (!condition() && clock.Elapsed.TotalSeconds < timeout) { await Frames(1); await Task.Delay(10); }
                Check(condition(), label);
            }

            await Until(() => owner.Party?.CanStart == true, "preview fixture has two connected humans");
            owner.RequestStart();
            await WaitState(s => s.GetProperty("phase").GetInt32() == 1, "preview fixture enters Fight", 600);
            await Until(() => guest.LatestInputSend?.SentSequence > 2 && float.IsFinite(DrawnX()), "preview fixture has rendered input acknowledgments");
            var east = new PlayerInput(1, 0);
            float before = X();
            proxy.Pause(TimeSpan.FromMilliseconds(650), upstream: true, downstream: false);
            Input(0, east);
            await Frames(4); await Task.Delay(55);
            Check(Math.Abs(DrawnX() - before) < .04f && Math.Abs(X() - before) < .01f,
                "interpolation control stays at its acknowledged pose during a short upstream delay");
            _root.PreviewOnlineMovement = true;
            await Until(() => DrawnX() > before + .05f, "opt-in pose moves before the server receives the direction", .35);
            Check(Math.Abs(X() - before) < .01f && DrawnX() <= before + .31f,
                "early motion is presentation-only and stays within two movement ticks");

            await Until(() => X() > 17.5f, "accepted movement reaches the eastern wall");
            await Frames(5);
            Check(DrawnX() <= 17.61f, "the projected pose stays outside the wall at the corner");
            Input(0, default);
            await NetworkTap(guest, new PlayerInput(0, 0, A: true));
            await WaitState(s => s.GetProperty("bombs").GetArrayLength() > 0, "server accepts the escape-test bomb", 600);
            float bombX = State.GetProperty("bombs")[0].GetProperty("x").GetSingle();
            proxy.Pause(TimeSpan.FromMilliseconds(350), upstream: true, downstream: false);
            Input(0, new PlayerInput(-1, 0));
            await Until(() => X() < bombX - 2.5f, "escape movement reaches the authority after the upstream pause");
            Input(0, default);
            await WaitState(s => s.GetProperty("events").EnumerateArray().Any(e => e.GetProperty("kind").GetString() == "blast"),
                "the escape-test bomb explodes on the server", 600);
            Check(HealthyNetworkActor(Player()), "the accepted blast outcome leaves the escaped player alive");

            int generation = guest.ConnectionGeneration;
            string? lobby = guest.LobbyId;
            int? match = guest.Party?.Match;
            proxy.Jitter(TimeSpan.FromMilliseconds(1100));
            await Task.Delay(1200);
            proxy.ClearFaults();
            proxy.DropConnections();
            await Until(() => guest.ConnectionGeneration > generation && guest.ConnectionNotice is null &&
                guest.LobbyId == lobby && guest.Party is { Phase: "playing" } restored && restored.Match == match,
                "the same match recovers after jitter and a socket reset");
            await Until(() => Player().GetProperty("ack") is { ValueKind: JsonValueKind.Number } sample &&
                sample.TryGetInt64(out long ack) && ack > 0 &&
                Math.Abs(DrawnX() - X()) < .04f, "the neutral pose settles on fresh authority after reconnect");
        }
        finally
        {
            Input(0, default);
            _root.PreviewOnlineMovement = originalSetting;
            _root.Back();
            await Frames(2);
        }
    }
    // Diagnostic leaf: real server input, independent of render cadence.
    private async Task NetworkInputPulse()
    {
        await _root.StartOnlineAsync(new Uri(_server),"Pulse host",new SessionSettings(Bots:0,Ghosts:false){Hosting="server"},NetworkMode.CreatePrivate);
        var host=(NetworkSession)_root.ActiveSession!;
        await using var guest=await NetworkSession.ConnectAsync(new Uri(_server),"Pulse guest",new SessionSettings(Bots:0),NetworkMode.JoinCode,host.JoinCode);
        using var live=KeepFixtureLive(guest);
        try
        {
            var ready=Stopwatch.StartNew();
            while(host.Party?.CanStart!=true&&ready.Elapsed.TotalSeconds<20){await Frames(1);await Task.Delay(16);}
            Check(host.Party?.CanStart==true,"input pulse fixture has two connected humans");
            host.RequestStart();
            await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"input pulse fixture reaches fight",600);
            long fightAt=State.GetProperty("serverTime").GetInt64();
            await WaitState(s=>s.GetProperty("serverTime").GetInt64()>fightAt+2000,"input pulse starts after the ready/fight transition settles",600);
            var player=State.GetProperty("players").EnumerateArray().Single(p=>p.GetProperty("id").GetString()==host.PlayerId);
            var before=new Vector2(player.GetProperty("x").GetSingle(),player.GetProperty("z").GetSingle());
            var direction=SafeNetworkNudge(player);
            var clock=Stopwatch.StartNew();
            long pulseSequence=await NetworkNudge(host,new PlayerInput(direction.X,direction.Y));
            var wait=Stopwatch.StartNew();
            while(State.GetProperty("players").EnumerateArray().Single(p=>p.GetProperty("id").GetString()==host.PlayerId).GetProperty("ack").GetInt64()<=pulseSequence&&wait.Elapsed.TotalSeconds<15){await Frames(1);await Task.Delay(16);}
            player=State.GetProperty("players").EnumerateArray().Single(p=>p.GetProperty("id").GetString()==host.PlayerId);
            Check(player.GetProperty("ack").GetInt64()>pulseSequence,"movement observation acknowledges input after the pulse release");
            float distance=before.DistanceTo(new(player.GetProperty("x").GetSingle(),player.GetProperty("z").GetSingle()));
            Event("network-input-movement",new{distance,elapsedMs=clock.Elapsed.TotalMilliseconds,alive=HealthyNetworkActor(player),events=host.ConnectionEvents});
            Check(HealthyNetworkActor(player),"bounded input leaves the actor alive on its supported floor");
            Check(distance>.12f&&distance<=NetworkNudgeDistance,"one short movement pulse is accepted within its verified clear corridor");
            // A carried timed bomb keeps burning: create, carry and throw it on one wall-clock schedule.
            var others=State.GetProperty("players").EnumerateArray().Where(p=>p.GetProperty("id").GetString()!=host.PlayerId)
                .Select(p=>new Vector2(p.GetProperty("x").GetSingle(),p.GetProperty("z").GetSingle()));
            var offset=SafeCarriedThrow(player,others);
            var target=new Vector2(player.GetProperty("x").GetSingle(),player.GetProperty("z").GetSingle())+offset;
            using var authorityEvents=host.CaptureAuthorityEvents(State);
            var effects=new Dictionary<long,JsonElement>();
            await NetworkCarryThrow(host,offset);
            wait.Restart();
            while(!effects.Values.Any(e=>e.GetProperty("kind").GetString()=="blast"&&e.GetProperty("playerId").GetString()==host.PlayerId)&&wait.Elapsed.TotalSeconds<15)
            {
                foreach(var effect in authorityEvents.DrainThrough(State.GetProperty("presentationSeq").GetInt64()))
                    effects.Add(effect.GetProperty("seq").GetInt64(),effect);
                await Frames(1);await Task.Delay(16);
            }
            JsonElement? Effect(string kind)=>effects.Values.Where(e=>e.GetProperty("kind").GetString()==kind&&e.GetProperty("playerId").GetString()==host.PlayerId)
                .Select(e=>(JsonElement?)e).FirstOrDefault();
            var lifted=Effect("bomb-carry");var thrown=Effect("throw");var blast=Effect("blast");
            string? bomb=lifted?.GetProperty("entityId").GetString();
            Event("network-carry-throw-effects",new{target=new{x=target.X,z=target.Y},effects=effects.Values});
            Check(bomb is not null&&thrown?.GetProperty("entityId").GetString()==bomb&&blast?.GetProperty("entityId").GetString()==bomb,
                "one scheduled input creates, carries, throws and bursts the same accepted bomb");
            Check(blast is {} burst&&new Vector2(burst.GetProperty("x").GetSingle(),burst.GetProperty("z").GetSingle()).DistanceTo(target)<=.5f,
                "the relative aim lands the burning bomb at its verified clear target");
            player=State.GetProperty("players").EnumerateArray().Single(p=>p.GetProperty("id").GetString()==host.PlayerId);
            Check(HealthyNetworkActor(player)&&!effects.Values.Any(e=>e.GetProperty("kind").GetString()=="death"),
                "the thrown carried fuse leaves every actor alive");
        }
        finally{Input(0,default);_root.Back();await Frames(2);}
    }

    private static bool HealthyNetworkActor(JsonElement player)=>player.GetProperty("alive").GetBoolean()&&
        !player.GetProperty("ghost").GetBoolean()&&!player.GetProperty("falling").GetBoolean()&&!player.GetProperty("airborne").GetBoolean();

    private Vector2 SafeNetworkNudge(JsonElement player)
    {
        Check(HealthyNetworkActor(player)&&player.GetProperty("statusEffect").GetString()=="none","nudge starts from a healthy actor at its ordinary speed");
        var stage=BlastStages.Get(_root.LatestStage!.Value.GetProperty("id").GetString()!);
        var origin=new Vector2(player.GetProperty("x").GetSingle(),player.GetProperty("z").GetSingle());
        float height=player.GetProperty("y").GetSingle();
        var cover=Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!);
        bool Clear(Vector2 point)
        {
            // Include the actual .4 body radius and a .05 safety margin.
            foreach(float dx in new[]{-.45f,.45f})foreach(float dz in new[]{-.45f,.45f})
            {
                float x=point.X+dx,z=point.Y+dz;int cx=(int)MathF.Floor(x),cz=(int)MathF.Floor(z);
                if(!stage.AtHeight(cx,cz,height).IsPassable||Math.Abs(stage.SurfaceAt(x,z,height)-height)>.01f)return false;
                int index=cz*stage.Width+cx;
                if((uint)cx>=(uint)stage.Width||(uint)cz>=(uint)stage.Height||(cover[index>>3]&(1<<(index&7)))!=0)return false;
            }
            return true;
        }
        var inward=new Vector2(stage.Width*.5f,stage.Height*.5f)-origin;
        foreach(var direction in new[]{Vector2.Left,Vector2.Right,Vector2.Up,Vector2.Down}.OrderByDescending(d=>d.Dot(inward)))
            if(Enumerable.Range(0,26).All(i=>Clear(origin+direction*(i*.05f))))
            {Event("network-input-path",new{id=player.GetProperty("id").GetString(),x=origin.X,z=origin.Y,dx=direction.X,dz=direction.Y,supportedDistance=NetworkNudgeDistance});return direction;}
        throw new InvalidOperationException("No short supported clear nudge from the actual actor position");
    }

    /// <summary>Plans where a freshly carried ordinary bomb is thrown so its blast reaches nobody. Candidates are
    /// flat open cells on the carrier's tier; the shared authority flight model must land each one there (under
    /// every possible blizzard gust), clear of the carrier and of the disc every other actor can still nudge
    /// inside. Returns the landing offset relative to the carrier.</summary>
    private Vector2 SafeCarriedThrow(JsonElement carrier,IEnumerable<Vector2> others)
    {
        Check(HealthyNetworkActor(carrier)&&carrier.GetProperty("carrying").ValueKind==JsonValueKind.Null&&
            carrier.GetProperty("bombType").GetString()=="normal","a healthy empty-handed actor plans an ordinary timed bomb");
        var stage=BlastStages.Get(_root.LatestStage!.Value.GetProperty("id").GetString()!);
        var origin=new Vector2(carrier.GetProperty("x").GetSingle(),carrier.GetProperty("z").GetSingle());
        float height=carrier.GetProperty("y").GetSingle();
        float radius=new BlastBomb{FireLevel=carrier.GetProperty("fire").GetInt32(),Mode="normal"}.BlastRadius;
        var cover=Convert.FromBase64String(State.GetProperty("softBlocks").GetString()!);
        var actors=others.ToArray();
        bool Covered(int cx,int cz)=>(uint)cx<(uint)stage.Width&&(uint)cz<(uint)stage.Height&&(cover[(cz*stage.Width+cx)>>3]&(1<<((cz*stage.Width+cx)&7)))!=0;
        bool Flat(Vector2 point)
        {
            foreach(float dx in new[]{-.45f,.45f})foreach(float dz in new[]{-.45f,.45f})
            {
                float x=point.X+dx,z=point.Y+dz;int cx=(int)MathF.Floor(x),cz=(int)MathF.Floor(z);
                if((uint)cx>=(uint)stage.Width||(uint)cz>=(uint)stage.Height||!stage.AtHeight(cx,cz,height).IsPassable||
                    Math.Abs(stage.SurfaceAt(x,z,height)-height)>.01f||Covered(cx,cz))return false;
            }
            return true;
        }
        // A blizzard drifts the arc; check calm air and every full-strength gust direction.
        var winds=new List<System.Numerics.Vector2>{System.Numerics.Vector2.Zero};
        if(State.TryGetProperty("blizzard",out var weather)&&weather.ValueKind==JsonValueKind.Object)
            foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
                winds.Add(new System.Numerics.Vector2(sx,sz)*(BlizzardRules.WindSpeed*.70710678f));
        // Others may still move up to one nudge corridor; the blast sphere never reaches past its radius on a plane.
        float selfClearance=radius+1f,otherClearance=radius+NetworkNudgeDistance+.75f;
        (Vector2 Target,Vector2 Landing,float Margin)? best=null;
        for(int cz=0;cz<stage.Height;cz++)for(int cx=0;cx<stage.Width;cx++)
        {
            var target=new Vector2(cx+.5f,cz+.5f);float distance=origin.DistanceTo(target);
            if(distance is <2.5f or >6.5f||!Flat(target))continue;
            var direction=(target-origin)/distance;
            var velocity=BombThrowRules.AimedVelocity(direction.X,direction.Y,BombThrowRules.RangeToTarget(distance,0));
            float margin=float.PositiveInfinity;Vector2 landing=default;
            foreach(var wind in winds)
            {
                var projection=BombThrowRules.Project(new(origin.X,height+BombThrowRules.LaunchHeight,origin.Y),velocity,
                    (x,z)=>stage.SurfaceAt(x,z,height),_=>false,5,null,(x,z)=>stage.AtHeight(x,z,height).Kind,Covered,stage:stage,windAt:_=>wind);
                landing=new(projection.Last.X,projection.Last.Z);
                if(projection.End!=ThrowProjectionEnd.Landing||Math.Abs(projection.Last.Y-height)>.01f||!Flat(landing)||
                    (wind==System.Numerics.Vector2.Zero&&landing.DistanceTo(target)>.35f)){margin=float.NegativeInfinity;break;}
                margin=Math.Min(margin,landing.DistanceTo(origin)-selfClearance);
                foreach(var actor in actors)
                {
                    margin=Math.Min(margin,landing.DistanceTo(actor)-otherClearance);
                    // A descending bomb knocks down a head it falls onto: keep the falling half of the arc off everyone.
                    foreach(var point in projection.Points.Skip(projection.Points.Count/2))
                        if(new Vector2(point.X,point.Z).DistanceTo(actor)<NetworkNudgeDistance+1f)margin=float.NegativeInfinity;
                }
            }
            if(margin>=0&&(best is null||margin>best.Value.Margin))best=(target,landing,margin);
        }
        if(best is not {} plan)throw new InvalidOperationException("No verified clear landing for a carried bomb from the actual actor position");
        Event("carried-throw-plan",new{id=carrier.GetProperty("id").GetString(),x=origin.X,z=origin.Y,targetX=plan.Target.X,targetZ=plan.Target.Y,
            landingX=plan.Landing.X,landingZ=plan.Landing.Y,radius,margin=plan.Margin,windy=winds.Count>1});
        return plan.Target-origin;
    }
}
