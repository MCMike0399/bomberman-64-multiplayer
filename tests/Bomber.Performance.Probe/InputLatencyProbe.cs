using System.Diagnostics;
using System.Text.Json;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.State;

internal static class InputLatencyProbe
{
    public static async Task Run(string[] args)
    {
        if (args.Length != 2 || !Uri.TryCreate(args[0], UriKind.Absolute, out var origin) ||
            !origin.IsLoopback || origin.Scheme != "http" || args[1] is not ("server" or "peer"))
            throw new ArgumentException("--input-latency http://LOOPBACK:PORT server|peer");

        bool relay = args[1] == "peer";
        var settings = new SessionSettings(Stage: "rock-garden", Bots: 0, SuddenDeath: false)
            { Hosting = args[1], Advanced = new AdvancedRules { BlockPercent = 0 } };
        await using var owner = await NetworkSession.ConnectAsync(origin, "Owner", settings);
        await using var guest = await NetworkSession.ConnectAsync(origin, "Guest", settings, NetworkMode.JoinCode, owner.JoinCode);
        NetworkSession[] clients = [owner, guest];
        int snapshots = 0;
        var state = new Dictionary<NetworkSession, JsonElement>();
        await Until(() => clients.All(c => c.Party?.CanStart == true && (!relay || c.ConnectionQualitySamples >= 3)));
        owner.RequestStart();
        await Until(() => clients.All(c => c.Party?.Hosting == (relay ? "peer" : "cluster") &&
            state.TryGetValue(c, out var s) && s.GetProperty("phase").GetInt32() == (int)RoundPhase.Fight));
        var player = relay ? clients.Single(c => c.PlayerId != c.Party!.AuthorityId) : guest;
        JsonElement Actor() => state[player].GetProperty("players").EnumerateArray()
            .Single(p => p.GetProperty("id").GetString() == player.PlayerId);

        var random = new Random(701);
        var feedback = new List<double>();
        var sampling = new List<double>();
        using var process = Process.GetCurrentProcess();
        var clock = Stopwatch.StartNew();
        long initial = 0, allocated = 0;
        TimeSpan cpu = default;
        for (int i = -6; i < 48; i++)
        {
            if (i == 0)
            {
                initial = player.InputSequence;
                allocated = GC.GetTotalAllocatedBytes();
                cpu = process.TotalProcessorTime;
                snapshots = 0;
                clock.Restart();
            }
            var input = new PlayerInput(i % 2 == 0 ? .4f : -.4f, 0);
            long previous = player.InputSequence;
            long start = Stopwatch.GetTimestamp();
            player.SendInput(0, input);
            await Until(() => Actor().GetProperty("ack") is { ValueKind: JsonValueKind.Number } ack &&
                ack.GetInt64() > previous && Actor().GetProperty("fx").GetSingle() * input.X > 0);
            if (i >= 0) feedback.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
            if (!relay && i >= 0)
            {
                var sample = player.LatestInputSend!;
                if (sample.Input != input || sample.RunStartedAt < start) throw new Exception("Missing direction change");
                sampling.Add(Stopwatch.GetElapsedTime(start, sample.RunStartedAt).TotalMilliseconds);
            }
            int duration = random.Next(185, 246);
            await Until(() => Stopwatch.GetElapsedTime(start).TotalMilliseconds >= duration);
        }
        double seconds = clock.Elapsed.TotalSeconds;
        if (clients.Any(c => c.ConnectionGeneration != 1 || c.Party?.Match != 1) || relay && player.PeerTransport != "Relay")
            throw new Exception("Unexpected reconnect, rematch or direct transport");
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            route = args[1], seconds, inputHz = (player.InputSequence - initial) / seconds, snapshotHz = snapshots / seconds / 2,
            cpuMsPerSecond = (process.TotalProcessorTime - cpu).TotalMilliseconds / seconds,
            allocatedKiBPerSecond = (GC.GetTotalAllocatedBytes() - allocated) / 1024d / seconds,
            feedbackMs = feedback, samplingMs = sampling
        }));

        async Task Until(Func<bool> done)
        {
            long began = Stopwatch.GetTimestamp();
            while (true)
            {
                foreach (var client in clients)
                {
                    if (client.IsEnded) throw new IOException(client.Status);
                    client.Advance(1d / 120);
                    foreach (var frame in client.DrainMessages())
                        if (frame.GetProperty("t").ValueEquals("state"))
                        {
                            state[client] = frame.GetProperty("d");
                            snapshots++;
                        }
                }
                if (done()) return;
                if (Stopwatch.GetElapsedTime(began).TotalSeconds > 15) throw new TimeoutException("No lobby or input progress");
                await Task.Delay(4);
            }
        }
    }
}
