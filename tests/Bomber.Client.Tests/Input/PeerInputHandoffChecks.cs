using System.Diagnostics;
using System.Text.Json;
using Bomber.Client.Peer;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Burbuja.Realtime.Abstractions;

internal static class PeerInputHandoffChecks
{
    public static int Run()
    {
        JsonElement state = default;
        var host = new PeerMatch("room", new MatchOptions { HumanPlayers = 2, BotPlayers = 0 }.ToSettings(), 64,
            [new("a", "Host", 0, new Dictionary<string, string>()), new("b", "Guest", 1, new Dictionary<string, string>())],
            new Dictionary<string, int>(), (_, type, data) => { if (type == "state") state = JsonSerializer.SerializeToElement(data); });
        for (int i = 0; i < 62; i++) host.Advance();

        var link = new DelayedLink();
        long sequence = 0;
        bool released = false;
        using var guest = new PeerRoomClient("b", "room", () => link, (_, data) =>
        {
            if (data is not PeerFrameEnvelope frame) return;
            host.Receive("b", frame.Payload);
            if (link.Press.HasValue && !frame.Payload.GetProperty("d").GetProperty("a").GetBoolean()) released = true;
        }, _ => { }, () => NetworkSession.EncodeInput(new PlayerInput(0, 0, A: link.Ready && !link.Press.HasValue), ++sequence));
        guest.Handle(JsonSerializer.SerializeToElement(new
        {
            t = "party.status",
            d = new { leaderId = "a", phase = "playing", match = 1, canStart = false, bots = 0, hosting = "peer", epoch = 1,
                players = new[] { new { playerId = "a", connected = true }, new { playerId = "b", connected = true } } }
        }));
        var timeout = Stopwatch.StartNew();
        while (!released && timeout.Elapsed.TotalSeconds < 5) { guest.Advance(); Thread.Sleep(4); }
        if (!released || link.Press is not { } late) throw new Exception("Expected a delayed direct press followed by a relay release");
        host.Receive("b", late);
        for (int i = 0; i < 4; i++) host.Advance();
        if (state.GetProperty("bombs").GetArrayLength() != 1 || host.LastSequence("b") != sequence)
            throw new Exception("The faster relay release overtook the direct press");
        Console.WriteLine("PASS one peer action survives an overtaking relay release and delayed original");
        return 1;
    }

    private sealed class DelayedLink : IPeerLink
    {
        public bool Connected => true;
        public bool Ready { get; private set; }
        public JsonElement? Press { get; private set; }
        public event Action<JsonElement>? Signal { add { } remove { } }
        public event Action<byte[]>? Received;
        public void Start(bool offer) { }
        public void Poll() { }
        public void AcceptSignal(JsonElement signal) { }
        public void Dispose() { }
        public bool Send(byte[] packet)
        {
            using var doc = JsonDocument.Parse(packet);
            if (doc.RootElement.TryGetProperty("ping", out var ping))
            {
                Received?.Invoke(JsonSerializer.SerializeToUtf8Bytes(new { epoch = 1, pong = ping }));
                Ready = true;
                return true;
            }
            if (Press.HasValue) return false;
            var frame = doc.RootElement.GetProperty("payload");
            if (frame.GetProperty("d").GetProperty("a").GetBoolean()) Press = frame.Clone();
            return true;
        }
    }
}
