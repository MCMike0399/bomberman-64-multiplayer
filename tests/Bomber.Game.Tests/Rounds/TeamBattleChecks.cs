using System.Text.Json;
using Bomber.Game.Matches;
using Bomber.Game.Online;
using Burbuja.Realtime.Abstractions;
using static GameFixtures;

internal static class TeamBattleChecks
{
    public static void Run(Action<string,Action> run)
    {
        run("private room team settings are accepted atomically", () =>
        {
            var defaults = new MatchOptions().ToSettings();
            var edit = JsonSerializer.SerializeToElement(new Dictionary<string,string>
            {
                ["battle-format"] = "teams", ["team-attack"] = "on", ["team-seats"] = "11220000",
            });
            Assert(RoomRules.TryUpdate(defaults, edit, out var accepted), "The private room rejected valid Team Battle settings.");
            Assert(accepted["battle-format"] == "teams" && accepted["team-attack"] == "on" &&
                accepted["team-seats"] == "11220000", "The accepted settings lost the user's team choices.");
            var malformed = JsonSerializer.SerializeToElement(new Dictionary<string,string> { ["team-seats"] = "902" });
            Assert(!RoomRules.TryUpdate(accepted, malformed, out var unchanged) && ReferenceEquals(accepted, unchanged),
                "Malformed team settings must leave the current rules untouched.");
        });

        run("team settings are validated before legacy room creation completes", () =>
        {
            IRealtimeGame[] games = [new BomberRealtimeGame(), new PeerRoomGame()];
            var acceptedMalformed = new List<string>();
            foreach (var game in games)
            {
                try
                {
                    game.CreateSession(new("fixture", game.Id, new Dictionary<string, string>
                    {
                        ["party"] = "on", ["team-seats"] = "9",
                    }, 64));
                    acceptedMalformed.Add(game.Id);
                }
                catch (FormatException) { }
            }
            Assert(acceptedMalformed.Count == 0, "Room creation accepted invalid teams: " + string.Join(", ", acceptedMalformed));
        });

        run("legacy bare battles cannot bypass the Team Battle lobby gate", () =>
        {
            var game = new BomberRealtimeGame();
            bool rejected = false;
            try
            {
                game.CreateSession(new("fixture", game.Id, new Dictionary<string, string>
                {
                    ["battle-format"] = "teams", ["team-seats"] = "11111111",
                }, 64));
            }
            catch (ArgumentException) { rejected = true; }
            Assert(rejected, "A bare battle must not start Team Battle without validating occupied sides.");
        });

        run("peer team roster rejects an unknown seat without blocking a reconnect", () =>
        {
            var settings = new MatchOptions { BotPlayers = 0, Teams = new() { Enabled = true } }.ToSettings();
            var host = new RealtimePlayer("host", "Host", 0, new Dictionary<string, string>());
            var guest = new RealtimePlayer("guest", "Guest", 1, new Dictionary<string, string>());
            var late = new RealtimePlayer("late", "Late", 2, new Dictionary<string, string>());
            var match = new PeerMatch("fixture", settings, 64, [host, guest], new Dictionary<string, int>(), (_, _, _) => { });
            match.ReleaseInput(guest.PlayerId);
            match.RestorePlayer(late, 2);
            Assert(match.Players.Select(p => p.PlayerId).SequenceEqual(new[] { "host", "guest" }),
                "An unknown seat changed the locked roster.");
            match.RestorePlayer(guest, 1);
            Assert(match.IsConnected(guest.PlayerId), "Restoring an existing seat did not reconnect it.");
        });

        run("mixed local rosters balance automatically and keep suits", () =>
        {
            var match = new LocalMatch(new MatchOptions { HumanPlayers = 2, BotPlayers = 3,
                PlayerAppearances = [7, 6, 5, 4, 3], Teams = new() { Enabled = true } });
            var seats = State(match).GetProperty("players").EnumerateArray().OrderBy(p => p.GetProperty("slot").GetInt32()).ToArray();
            Assert(seats.Select(Team).SequenceEqual(new[] { 1, 2, 1, 2, 1 }), "Five seats should balance 3–2 across Red and Blue.");
            Assert(seats.Select(p => p.GetProperty("appearance").GetInt32()).SequenceEqual(new[] { 7, 6, 5, 4, 3 }),
                "Team assignment must not overwrite a player's suit.");
        });

        run("friendly fire is optional, self and enemy blasts remain lethal", () =>
        {
            foreach (bool attack in new[] { false, true })
            {
                var match = Match([(2,3),(3,3),(2,4),(7,3)], "11220000", attack);
                Fight(match);
                Detonate(match, 0);
                Assert(!Alive(match, 0), "A bomber is never immune to their own bomb.");
                Assert(!Alive(match, 2), "An enemy standing in the blast was not hit.");
                Assert(Alive(match, 1) == !attack, "Teammate damage did not follow Team Attack.");
                Assert(Alive(match, 3), "An out-of-range opponent died.");
                Assert(State(match).GetProperty("phase").GetInt32() == (attack ? 3 : 1),
                    "The round must continue as long as two teams have survivors.");
            }
        });

        run("team score is shared with eliminated allies and survives the round reset", () =>
        {
            var match = Match([(1,3),(7,3),(7,6),(1,4),(4,6)], "11122000", wins:2);
            for (int round = 1; round <= 2; round++)
            {
                Fight(match);
                Detonate(match, 3); // Blue's first bomber goes out, taking one Red with them.
                Assert(!Alive(match, 0) && !Alive(match, 3) && Alive(match, 4), "The fixture did not trade the first two bombers.");
                Detonate(match, 4);
                Assert(State(match).GetProperty("phase").GetInt32() == 3, "The last two Red bombers did not win together.");
                Assert(Events(match).Single(e => Kind(e) == "round-over").GetProperty("team").GetInt32() == 1, "Round result names the wrong side.");
                Assert(State(match).GetProperty("players").EnumerateArray().Select(p => p.GetProperty("wins").GetInt32())
                    .SequenceEqual(new[] { round, round, round, 0, 0 }), "The whole Red team should have one shared point per round.");
                Assert(!match.IsEnded, "The match cut off its round announcement.");
                for (int i = 0; i < 95 && !match.IsEnded && State(match).GetProperty("phase").GetInt32() == 3; i++) match.Tick();
            }
            Assert(match.IsEnded && match.Result!.Winners.SequenceEqual(new[] { "local-0", "local-1", "local-2" }),
                "Match results must credit the full Red team, including the eliminated member.");
        });

        run("multiple color teams can draw without awarding any points", () =>
        {
            var match = Match([(1,1),(7,1),(7,7),(1,7)], "12340000");
            Fight(match);
            Assert(State(match).GetProperty("players").EnumerateArray().Select(Team).SequenceEqual(new[] { 1, 2, 3, 4 }),
                "Explicit picks must support four distinct colors.");
            for (int i = 0; i < 1900 && State(match).GetProperty("phase").GetInt32() != 3; i++) match.Tick();
            Assert(Events(match).Single(e => Kind(e) == "round-over").GetProperty("reason").GetString() == "time_up", "Timed round did not draw.");
            Assert(State(match).GetProperty("players").EnumerateArray().All(p => p.GetProperty("wins").GetInt32() == 0),
                "A draw awarded a team point.");
        });
    }

    private static LocalMatch Match((int X,int Z)[] spawns, string seats, bool attack = false, int wins = 1) =>
        new(new MatchOptions { HumanPlayers = spawns.Length, BotPlayers = 0, Ghosts = false, SuddenDeath = false,
            Wins = wins, RoundSeconds = 60, Teams = TeamRules.FromSettings(new Dictionary<string,string>
            {
                ["battle-format"] = "teams", ["team-attack"] = attack ? "on" : "off", ["team-seats"] = seats,
            }) }, FlatArena(spawns));

    private static int Team(JsonElement player) => player.GetProperty("team").GetInt32();
    private static bool Alive(LocalMatch match, int slot) => Player(match, slot).GetProperty("alive").GetBoolean();
    private static void Detonate(LocalMatch match, int slot)
    {
        match.SetInput(slot, new PlayerInput(0, 0, A:true)); Step(match, 2);
        match.SetInput(slot, default); Step(match, 82);
    }
}
