using System.Diagnostics;
using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;

internal static class TeamBattleNetworkChecks
{
    public static async Task Run(Uri server, string hosting)
    {
        var teams = new TeamRules { Enabled = true }.WithSeat(0,BattleTeam.Red).WithSeat(1,BattleTeam.Red);
        var settings = new SessionSettings(Stage:"rock-garden", Bots:0, Wins:1, SuddenDeath:false, Ghosts:false)
            { Hosting=hosting, Teams=teams };
        await using var owner = await NetworkSession.ConnectAsync(server,"Team owner",settings,NetworkMode.CreatePrivate);
        await using var guest = await NetworkSession.ConnectAsync(server,"Team guest",settings,NetworkMode.JoinCode,owner.JoinCode);
        var clients = new List<NetworkSession> { owner, guest };
        var states = new Dictionary<NetworkSession,JsonElement>();
        var results = new Dictionary<NetworkSession,JsonElement>();

        await Until(() => clients.All(c => c.Party is { Phase:"lobby", TeamsReady:false, CanStart:false }),"both clients reject a single occupied team");
        owner.RequestStart();
        var accepted = teams with { TeamAttack=true };
        accepted = accepted.WithSeat(1,BattleTeam.Blue);
        owner.SetRoomSettings(settings with { Teams=accepted });
        await Until(() => clients.All(c => c.Party is { Phase:"lobby", CanStart:true, Settings:{} rules } && TeamRules.FromSettings(rules)==accepted),
            "leader repair propagates, re-enabling Start");
        if (hosting == "peer")
            await Until(() => clients.All(c => c.ConnectionQualitySamples >= 3),"room samples peer relay connections");

        owner.RequestStart();
        await Until(() => clients.All(c => c.Party is { Phase:"playing" } p &&
            p.Hosting==(hosting=="peer"?"peer":"cluster") && states.TryGetValue(c,out var state) && state.GetProperty("phase").GetInt32()==1),
            "both clients are playing on the requested authority");
        Check(clients.All(c => states[c].GetProperty("players").EnumerateArray().OrderBy(p=>p.GetProperty("slot").GetInt32())
            .Select(p=>p.GetProperty("team").GetInt32()).SequenceEqual(new[] {1,2})), "both snapshots retain Red and Blue lobby picks");

        // A short press is traditional placement. Holding while awaiting a
        // remote snapshot could instead transition to overhead bomb carry.
        owner.SendInput(0,new PlayerInput(0,0,A:true));
        await Task.Delay(85);
        owner.SendInput(0, default);
        await Until(() => clients.All(c => states[c].GetProperty("bombs").GetArrayLength()>0),"ordinary bomb input reaches both clients");
        await Until(() => clients.All(results.ContainsKey),"both clients get the battle result");
        Check(results.Values.All(r => r.GetProperty("details").GetProperty("winningTeam").GetInt32()==2 &&
            r.GetProperty("winners").EnumerateArray().Select(p=>p.GetString()).SequenceEqual(new[] {guest.PlayerId})),
            "Blue Team and its member are the accepted winners");
        await Until(() => clients.All(c => c.Party is { Phase:"lobby", CanStart:true, Settings:{} rules } && TeamRules.FromSettings(rules)==accepted),
            "same connected room returns with the same rules");

        results.Clear();
        owner.RequestStart();
        await Until(() => clients.All(c => c.Party is { Phase:"playing", Match:2 }),"the rematch starts in the same room");
        try
        {
            await using var late = await NetworkSession.ConnectAsync(server, "Late guest", settings, NetworkMode.JoinCode, owner.JoinCode);
            Check(false,"a newcomer must not enter an active Team Battle");
        }
        catch (HttpRequestException error) when (error.StatusCode is System.Net.HttpStatusCode.Conflict)
        {
            Check(true,"a newcomer is rejected while team seats are locked");
        }
        // The social owner need not host the simulation. Keep the elected
        // authority connected so this tests a forfeit, not host migration.
        bool keepGuest = hosting == "peer" && owner.Party?.AuthorityId == guest.PlayerId;
        var departing = keepGuest ? owner : guest;
        var remaining = keepGuest ? guest : owner;
        await departing.DisposeAsync();
        clients.Remove(departing);
        await Until(() => results.ContainsKey(remaining),"permanent departure resolves the remaining team match");
        var forfeit = results[remaining].GetProperty("details");
        Check(forfeit.GetProperty("reason").GetString()=="forfeit" &&
            forfeit.GetProperty("winningTeam").GetInt32()==(keepGuest ? 2 : 1),
            "the remaining side wins by forfeit");

        void Check(bool passed, string message)
        {
            if (!passed) throw new InvalidOperationException($"Team Battle ({hosting}): {message}");
            Console.WriteLine($"PASS Team Battle ({hosting}) — {message}");
        }

        async Task Until(Func<bool> ready, string message)
        {
            var clock = Stopwatch.StartNew();
            do
            {
                foreach (var client in clients)
                {
                    client.Advance(1d / 60);
                    if (client.IsEnded) throw new InvalidOperationException(client.Status);
                    foreach (var frame in client.DrainMessages())
                    {
                        var type = frame.GetProperty("t").GetString();
                        if (type=="state") states[client]=frame.GetProperty("d");
                        else if (type=="party.result") results[client]=frame.GetProperty("d");
                    }
                }
                if (ready()) { Check(true,message); return; }
                await Task.Delay(15);
            } while (clock.Elapsed < TimeSpan.FromSeconds(16));
            Check(false,message);
        }
    }
}
