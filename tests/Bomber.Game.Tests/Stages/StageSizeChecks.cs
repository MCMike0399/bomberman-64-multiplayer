using System.Text.Json;
using Burbuja.Realtime.Abstractions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using static GameFixtures;

internal static class StageSizeChecks
{
    public static void Run(Action<string,Action> run)
    {
        run("Peer match keeps the selected arena after a departure, reconnect and round reset", () =>
        {
            var roster = Enumerable.Range(0,5).Select(i=>new RealtimePlayer($"p{i}",$"Player {i}",i,new Dictionary<string,string>())).ToArray();
            var stages = new List<JsonElement>();
            var settings = new MatchOptions { Stage=BlastStages.TopRules, HumanPlayers=5, BotPlayers=0,
                RoundSeconds=60, SuddenDeath=false }.ToSettings();
            var peer = new PeerMatch("test",settings,64,roster,new Dictionary<string,int>(),(recipient,type,data)=>
            {
                if (type=="stage" && recipient=="p0") stages.Add(JsonSerializer.SerializeToElement(data));
            });
            for(int i=0;i<90;i++)peer.Advance();
            peer.RemovePlayer("p4");
            peer.ReleaseInput("p0");
            peer.Reconnect("p0");
            for(int i=0;i<2200 && stages[^1].GetProperty("round").GetInt32()<2;i++)peer.Advance();
            Assert(stages.Count>=3 && stages[^1].GetProperty("round").GetInt32()==2 &&
                stages.All(stage=>stage.GetProperty("width").GetInt32()==23),"Peer changed size during a match");
        });

        foreach (string id in new[] { BlastStages.SunkenTemple, BlastStages.RockGarden, BlastStages.TopRules,
            BlastStages.BlizzardBattle, BlastStages.GreedyTrap, BlastStages.FieldOfGrass, BlastStages.SeaSick,
            BlastStages.UpAndDown, BlastStages.InTheGutter, BlastStages.LostAtSea })
        run($"Round size follows occupied seats on {id}", () =>
        {
            var footprints = new Dictionary<int,(int Width,int Height,int Floors)>();
            foreach (int seats in new[] { 1, 2, 3, 4, 5, 6, 7, 8 })
            {
                var match = new LocalMatch(new MatchOptions { Stage=id, HumanPlayers=1, BotPlayers=seats-1, Practice=seats==1 });
                var stage = match.StageMessage!.Value.GetProperty("d");
                var cells = stage.GetProperty("cells");
                int width = stage.GetProperty("width").GetInt32(), height = stage.GetProperty("height").GetInt32();
                footprints[seats] = (width,height,cells.EnumerateArray().Count(c => (CellKind)c.GetProperty("k").GetInt32() is CellKind.Floor or CellKind.Ramp));
                Assert(cells.GetArrayLength()==width*height && stage.GetProperty("id").GetString()==id,"Wrong stage packet");
                var players = State(match).GetProperty("players").EnumerateArray().ToArray();
                var starts = players.Select(p=>((int)p.GetProperty("x").GetSingle(),(int)p.GetProperty("z").GetSingle())).ToHashSet();
                Assert(starts.Count==seats,"Opening players must occupy distinct cells");
                var bits = Convert.FromBase64String(State(match).GetProperty("softBlocks").GetString()!);
                foreach (var (x,z) in starts)
                {
                    Assert((CellKind)cells[z*width+x].GetProperty("k").GetInt32()==CellKind.Floor,"Unsupported spawn");
                    foreach (int i in new[]{z*width+x,z*width+x+1,z*width+x-1,(z+1)*width+x,(z-1)*width+x})
                        Assert((bits[i/8] & (1<<(i%8)))==0,"Cover blocks a spawn exit");
                }
            }
            Assert(Enumerable.Range(1,4).All(i=>footprints[i]==footprints[4] && footprints[i+4]==footprints[5]),"Wrong size within a roster band");
            bool shared = id is BlastStages.UpAndDown or BlastStages.InTheGutter or BlastStages.LostAtSea;
            Assert(shared ? footprints[4]==footprints[5] : footprints[4].Floors<footprints[5].Floors,
                $"Unexpected playable area at the fifth seat on {id}: {footprints[4]} -> {footprints[5]}");
        });
    }
}
