using Bomber.Game.Matches;
using Bomber.Game.Simulation.Ai;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;
using static GameFixtures;

/// <summary>Reference-stage routes exercised through ordinary authoritative inputs.</summary>
internal static class UpAndDownChecks
{
    public static void Run(Action<string, Action> run)
    {
        var stock=BlastStages.Get(BlastStages.UpAndDown);
        float rearRail=stock.Spawns[0].Z+.5f;
        run("Up & Down has a high open ring, three elevations and water gaps", () =>
        {
            var stage = BlastStages.Get(BlastStages.UpAndDown);
            Assert(stage.At(2, stage.Spawns[0].Z).Tier == 4, "Outer ring must be level with the crown.");
            Assert(stage.At(13, 10).Tier < 4 && stage.At(13, 11).Tier == 4 &&
                stage.At(10, 14).Tier == 4 && stage.At(10, 15).Tier < 4,
                "The four-row crown should sit near the ring's center, with five rear link rows and six in front.");
            for (int z = 15; z < 21; z++)
                Assert(Enumerable.Range(3, 18).Where(x => stage.At(x, z).Tier == 4).SequenceEqual([12, 13]),
                    $"The two-lane south link must stay inside the crown's east coping at row {z}.");
            Assert(stage.At(14, 14).Tier < 4, "The crown join still has a protruding shoulder.");
            for (int z = 6; z < 11; z++)
                Assert(Enumerable.Range(3, 18).Where(x => stage.At(x, z).Tier == 4).SequenceEqual([10, 11]),
                    $"The two-lane rear link must meet the crown's west edge at row {z}.");
            Assert(stage.At(4, 10).Tier == 2, "Side piers must sit below the ring.");
            foreach (int z in new[] { 11, 12 })
                foreach (int x in new[] { 7, 8, 9, 14, 15, 16 })
                    Assert(stage.At(x, z).Kind == CellKind.Water,
                        "The two passages should have two open rows between their pier-side stair entrances.");
            Assert(stage.At(10, 15).Tier == 0, "Central reward deck must be the lowest level.");
            Assert(stage.At(8, 3).Kind == CellKind.Water, "The filled terrace still closes the sea gap.");
            Assert(stage.Spawns.Length == 8 && stage.Spawns.All(s => stage.At(s.X, s.Z).Tier == 4), "All eight spawns belong on the upper ring.");
        });
        run("Up & Down ordinary movement uses the added lanes on every rail, link and flight", () =>
        {
            var match = new LocalMatch(new MatchOptions { Stage = BlastStages.UpAndDown, HumanPlayers = 1, BotPlayers = 0, Practice = true });
            Fight(match);
            void Go(float x, float z, float y)
            {
                Walk(match, x, z);
                var player = Player(match);
                Assert(player.GetProperty("alive").GetBoolean() && !player.GetProperty("airborne").GetBoolean() &&
                    Math.Abs(player.GetProperty("y").GetSingle() - y) < .04f &&
                    !Events(match).Any(e => Kind(e) == "death" || Kind(e) == "respawn"),
                    $"New lane is not safely walkable at {x},{z}, elevation {y}: {player}");
            }

            Go(1.5f, 5.5f, 4); Go(1.5f, 22.5f, 4); Go(22.5f, 22.5f, 4);
            Go(22.5f, 4.5f, 4); Go(1.5f, 4.5f, 4); Go(10.5f, 4.5f, 4);
            Go(10.5f, 10.5f, 4); Go(10.5f, 13.5f, 4); Go(10.5f, 14.5f, 4); Go(5.5f, 14.5f, 2);
            Go(5.5f, 10.5f, 2); Go(11.5f, 10.5f, 0); Go(18.5f, 10.5f, 2);
            Go(18.5f, 20.5f, 2); Go(11.5f, 20.5f, 0); Go(5.5f, 20.5f, 2);
            Go(5.5f, 14.5f, 2); Go(18.5f, 14.5f, 2); Go(12.5f, 14.5f, 4);
            // Each lane should continue straight from the crown into the front rail.
            Go(12.5f, 14.5f, 4); Go(12.5f, 16.5f, 4); Go(12.5f, 22.5f, 4);
            Go(13.5f, 22.5f, 4); Go(13.5f, 16.5f, 4); Go(13.5f, 14.5f, 4);
        });
        run("Up & Down inputs traverse all six flights and both real underpasses", () =>
        {
            var match=new LocalMatch(new MatchOptions {Stage=BlastStages.UpAndDown,HumanPlayers=1,BotPlayers=0,Practice=true});
            Fight(match);
            void Go(float x,float z,float y)
            {
                Walk(match,x,z);
                Assert(Math.Abs(Player(match).GetProperty("y").GetSingle()-y)<.04f,$"Wrong floor at {x},{z}: {Player(match)}");
                Assert(Player(match).GetProperty("alive").GetBoolean()&&!Player(match).GetProperty("airborne").GetBoolean(),"A connected route became a fall.");
            }
            Go(11.5f,rearRail,4);Go(11.5f,13.5f,4);
            Go(5.5f,13.5f,2);Go(5.5f,9.5f,2);Go(10.5f,9.5f,0);
            Go(10.5f,15.5f,0);Go(13.5f,15.5f,0);Go(13.5f,9.5f,0);
            Go(18.5f,9.5f,2);Go(18.5f,22.5f,2);
            Go(18.5f,21.5f,2);Go(11.5f,21.5f,0);Go(12.5f,21.5f,0);Go(12.5f,23.5f,0);
            Go(12.5f,9.5f,0);Go(5.5f,9.5f,2);Go(5.5f,21.5f,2);
            Go(11.5f,21.5f,0);Go(11.5f,9.5f,0);Go(18.5f,9.5f,2);
            Go(18.5f,13.5f,2);Go(11.5f,13.5f,4);Go(13.5f,13.5f,4);
            Go(13.5f,21.5f,4);Go(2.5f,21.5f,4);Go(2.5f,rearRail,4);
        });
        run("Up & Down ordinary inward side drops land on both middle piers", () =>
        {
            foreach (int side in new[] {-1, 1}) foreach (float z in new[] {rearRail+1,8.5f,12.5f,18.5f,20.5f})
            {
                var match=new LocalMatch(new MatchOptions {Stage=BlastStages.UpAndDown,HumanPlayers=1,BotPlayers=0,Practice=true});
                Fight(match);
                float rail=side<0?2.5f:21.5f;
                if(side>0)Walk(match,rail,rearRail);
                Walk(match,rail,z);
                match.SetInput(0,new PlayerInput(-side,0));
                bool fell=false,landed=false;
                string? death=null;
                for(int tick=0;tick<60;tick++)
                {
                    match.Tick();var p=Player(match);
                    fell|=p.GetProperty("falling").GetBoolean();
                    if(fell&&!p.GetProperty("airborne").GetBoolean())
                    {
                        landed=p.GetProperty("alive").GetBoolean()&&Math.Abs(p.GetProperty("y").GetSingle()-2)<.01f;
                        break;
                    }
                    if(Events(match).FirstOrDefault(e=>Kind(e)=="death") is {ValueKind:System.Text.Json.JsonValueKind.Object} casualty)
                    {death=casualty.GetRawText();break;}
                }
                Assert(fell&&landed,$"Inward side drop missed the middle pier: side={side}, z={z}, death={death}, player={Player(match)}");
            }
        });
        run("Up & Down inward drops from both end rails land on the middle piers", () =>
        {
            var stage=BlastStages.Get(BlastStages.UpAndDown);
            foreach(var (row,direction) in new[]{(stage.Spawns[1].Z,-1),(stage.Spawns[0].Z,1)})
            foreach(float pier in new[]{5.5f,18.5f})
            {
                var match=new LocalMatch(new MatchOptions {Stage=stage.Id,HumanPlayers=1,BotPlayers=0,Practice=true});
                Fight(match);
                Walk(match,2.5f,row+.5f);
                Walk(match,pier,row+.5f);
                match.SetInput(0,new PlayerInput(0,direction));
                bool fell=false;
                string? waterContact=null;
                for(int tick=0;tick<45;tick++)
                {
                    match.Tick();
                    var player=Player(match);
                    fell|=player.GetProperty("falling").GetBoolean();
                    waterContact=Events(match).FirstOrDefault(e=>Kind(e)=="respawn"&&e.GetProperty("reason").GetString()=="water")
                        is { ValueKind: System.Text.Json.JsonValueKind.Object } respawn ? respawn.GetRawText() : null;
                    if(waterContact is not null)break;
                    if(fell&&!player.GetProperty("airborne").GetBoolean())break;
                }
                var landed=Player(match);
                Assert(fell&&waterContact is null&&landed.GetProperty("alive").GetBoolean()&&landed.GetProperty("y").GetSingle()==2,
                    $"Inward end-rail drop missed the middle pier: x={pier}, row={row}, water={waterContact}, player={landed}");
            }
        });
        run("Up & Down front flight extensions catch inward drops from the ring", () =>
        {
            foreach(float x in new[]{8.5f,15.5f})
            {
                var match = new LocalMatch(new MatchOptions { Stage = BlastStages.UpAndDown, HumanPlayers = 1, BotPlayers = 0, Practice = true });
                Fight(match);
                Walk(match, 2.5f, 21.5f);
                Walk(match, x, 21.5f);
                match.SetInput(0, new PlayerInput(0, -1));
                bool fell = false;
                for (int tick = 0; tick < 45; tick++)
                {
                    match.Tick();
                    var player = Player(match);
                    if (player.GetProperty("falling").GetBoolean())
                    {
                        fell = true;
                        match.SetInput(0, default);
                    }
                    if (fell && !player.GetProperty("airborne").GetBoolean()) break;
                }
                var landed = Player(match);
                Assert(fell && landed.GetProperty("alive").GetBoolean() &&
                    !landed.GetProperty("airborne").GetBoolean() && landed.GetProperty("y").GetSingle() is >.67f and <1.33f &&
                    landed.GetProperty("z").GetSingle() is >=20 and <21,
                    $"Inward drop missed the widened front flight at x={x}: {landed}");
            }
        });
        run("Up & Down middle channels stay open and living players can leave all four outer rails", () =>
        {
            var stage=BlastStages.Get(BlastStages.UpAndDown);
            foreach(int z in new[]{17,18})
            foreach(int x in new[]{7,8,9,14,15,16})
                Assert(stage.AtHeight(x,z,2).Kind==CellKind.Water,"Added lower decking fills an open water gap between the piers.");
            foreach(var (x,z,dx,dz) in new[]{(1.5f,12.5f,-1,0),(22.5f,12.5f,1,0),(7.5f,rearRail-1,0,-1),(7.5f,22.5f,0,1)})
            {
                var edge=new LocalMatch(new MatchOptions{Stage=BlastStages.UpAndDown,HumanPlayers=1,BotPlayers=0,Practice=true});
                Fight(edge);
                if(dx==1)Walk(edge,x,rearRail);
                if(dz==1)Walk(edge,2.5f,z);
                Walk(edge,x,z);
                edge.SetInput(0,new PlayerInput(dx,dz));
                bool leftRail=false,reachedWater=false;
                for(int tick=0;tick<45;tick++)
                {
                    edge.Tick();
                    if (Player(edge).GetProperty("falling").GetBoolean())
                    {
                        leftRail = true;
                        edge.SetInput(0, default);
                    }
                    reachedWater|=Events(edge).Any(e=>Kind(e)=="respawn"&&e.GetProperty("reason").GetString()=="water");
                    if(reachedWater)break;
                }
                Assert(leftRail&&reachedWater,$"Outside rail edge at {x},{z} blocked a living player: {Player(edge)}");
            }
        });

        run("Up & Down low-deck cover yields a smooth scrape under held cardinal input", () =>
        {
            var stage = BlastStages.Get(BlastStages.UpAndDown);
            var match = new LocalMatch(new MatchOptions
            {
                Stage = stage.Id, HumanPlayers = 2, BotPlayers = 0,
                Advanced = new AdvancedRules { BlockPercent = 100 }
            });
            Fight(match);
            var cover = Convert.FromBase64String(State(match).GetProperty("softBlocks").GetString()!);
            bool HasCover(int x, int z)
            {
                int i = z * stage.Width + x;
                return (cover[i / 8] & (1 << (i % 8))) != 0;
            }
            int blockZ = Enumerable.Range(15, 5).First(z => HasCover(11, z));
            Walk(match, 11.5f, rearRail);
            Walk(match, 11.5f, 13.5f);
            Walk(match, 5.5f, 13.5f);
            Walk(match, 5.5f, 9.5f);
            Walk(match, 12.5f, 9.5f);
            Walk(match, 12.5f, 14.5f);
            Walk(match, 12.5f, blockZ - .65f);
            const float grazeX = 12.37f;
            float X() => Player(match).GetProperty("x").GetSingle();
            float Z() => Player(match).GetProperty("z").GetSingle();
            for (int tick = 0; tick < 4 && Math.Abs(X() - grazeX) > .002f; tick++)
            {
                match.SetInput(0, new PlayerInput(Math.Clamp((grazeX - X()) / .30f, -1, 1), 0));
                Step(match, 2);
            }

            Assert(Math.Abs(X() - grazeX) <= .002f, "Failed to approach the corner at a shallow angle.");
            float startX = X();
            float startZ = Z();
            match.SetInput(0, new PlayerInput(0, 1));
            for (int snapshot = 0; snapshot < 9; snapshot++)
            {
                float x = X(), z = Z();
                Step(match, 2);
                float dx = X() - x, dz = Z() - z;
                Assert(dz > 0, $"Stopped beside cover at ({x}, {z}).");
                Assert(dx * dx + dz * dz <= .312f * .312f, "Corner contact sped up the player.");
                float gapX = Math.Max(X() - 12, 0);
                float gapZ = Z() - Math.Clamp(Z(), blockZ, blockZ + 1);
                Assert(gapX * gapX + gapZ * gapZ >= .394f * .394f, "Player penetrated the cover.");
                var player = Player(match);
                Assert(player.GetProperty("alive").GetBoolean() && !player.GetProperty("airborne").GetBoolean() &&
                    player.GetProperty("y").GetSingle() == 0, "Corner contact left the supported low deck.");
            }
            Assert(Z() > blockZ + 1 && Z() > startZ + 2, "Held input did not carry the player past the block.");
            Assert(X() > startX + .02f && X() < startX + .10f, "Corner correction was missing or too large.");
        });
        run("Up & Down random pier and low-deck stone blocks retain advanced density and empty practice", () =>
        {
            foreach(int seed in new[]{0,17,64})foreach(int percent in new[]{0,50,100})
            {
                var match=new LocalMatch(new MatchOptions {Stage=BlastStages.UpAndDown,Seed=seed,
                    Advanced=new AdvancedRules {BlockPercent=percent}});
                var stage=BlastStages.Get(BlastStages.UpAndDown);
                byte[] bits=Convert.FromBase64String(State(match).GetProperty("softBlocks").GetString()!);
                var actual=new HashSet<(int X,int Z)>();
                for(int x=0;x<stage.Width;x++)for(int z=0;z<stage.Height;z++)
                    if((bits[(z*stage.Width+x)/8]&(1<<((z*stage.Width+x)%8)))!=0)actual.Add((x,z));
                Assert(actual.Count==36*percent/100&&actual.All(c=>stage.At(c.X,c.Z).Tier<4&&stage.At(c.X,c.Z).Below is null&&!stage.ClearCells.Contains(c)),"Density moved authored stone blocks into travel routes.");
            }
            var practice=new LocalMatch(new MatchOptions {Stage=BlastStages.UpAndDown,Practice=true});
            Assert(Convert.FromBase64String(State(practice).GetProperty("softBlocks").GetString()!).All(b=>b==0),"Authored cover leaked into practice.");
        });
        run("Up & Down CPU graph keeps bridge and underpass routes separate", () =>
        {
            var stage=BlastStages.Get(BlastStages.UpAndDown);var graph=NavigationGraph.For(stage);
            int upper=graph.Cell(18.5f,21.5f,4),lower=graph.Cell(18.5f,21.5f,2);
            Assert(upper!=lower&&graph.Height[upper]==4&&graph.Height[lower]==2,"Navigation merged two floors.");
            foreach (int row in new[] { 13, 14 })
            {
                int westRamp=graph.Cell(9.5f,row+.5f),eastRamp=graph.Cell(14.5f,row+.5f);
                Assert(graph.Edges[westRamp*4+2]==graph.Cell(10.5f,row+.5f,4)&&
                    graph.Edges[eastRamp*4+1]==graph.Cell(13.5f,row+.5f,4),
                    $"CPU navigation must climb onto the crown, not route under it, on stair row {row}.");
            }
            Assert(graph.Edges[lower*4]>=0&&graph.Edges[lower*4+3]>=0,"Pier underpass is a dead end for CPUs.");
            var seen=new HashSet<int>{upper};var queue=new Queue<int>();queue.Enqueue(upper);
            while(queue.TryDequeue(out int node))for(int d=0;d<4;d++)
            {int next=graph.Edges[node*4+d];if(next>=0&&seen.Add(next))queue.Enqueue(next);}
            Assert(Enumerable.Range(0,graph.Count).Where(n=>graph.Walkable[n]).All(seen.Contains),"A playable surface is absent from CPU routing.");
            Assert(graph.Z(lower)==21&&graph.X(lower)==18,"Underpass node lost its planar coordinates.");
        });
        run("Up & Down bridge slab blocks rising bombs and separates blast levels", () =>
        {
            var stage=BlastStages.Get(BlastStages.UpAndDown);var cover=new SoftBlockGrid(stage.Width,stage.Height);
            Assert(stage.Ceiling(18.5f,21.5f,.3f,2.9f,3.6f,.61f)<3.3f,"Bomb passed upward through the bridge underside.");
            Assert(!BlastGeometry.Contains(stage,cover,18.5f,2,21.5f,4,18.5f,4,21.5f,true),"Blast passed through a solid bridge slab.");
            Assert(BlastGeometry.Contains(stage,cover,18.5f,2,20.5f,2,18.5f,2,22.5f,true),"Bridge became an invisible wall beneath its deck.");
            var match=new LocalMatch(new MatchOptions {Stage=BlastStages.UpAndDown,HumanPlayers=1,BotPlayers=0,Practice=true});
            Fight(match);Walk(match,11.5f,rearRail);Walk(match,11.5f,13.5f);Walk(match,18.5f,13.5f);Walk(match,18.5f,21.5f);
            match.SetInput(0,new PlayerInput(0,0,A:true));Step(match,2);match.SetInput(0,default);Step(match,2);
            var bomb=State(match).GetProperty("bombs")[0];
            Assert(bomb.GetProperty("y").GetSingle()==2,"A bomb placed beneath the ring teleported onto it.");
        });
        run("Up & Down complete stage message retains underpasses and fractional flights", () =>
        {
            var stage=BlastStages.Get(BlastStages.UpAndDown);
            var match=new LocalMatch(new MatchOptions {Stage=stage.Id});
            var message=Data(match.StageJson!);var cells=message.GetProperty("cells");
            Assert(cells[21*stage.Width+18].GetProperty("below").GetProperty("t").GetInt32()==2,"Network stage omitted the pier underpass.");
            Assert(Math.Abs(cells[13*stage.Width+8].GetProperty("rf").GetSingle()-8f/3)<.0001f,"Network stage rounded a long ramp to an integer stair.");
            match.RequestStage();
            Assert(Data(match.StageJson!).GetProperty("cells").GetRawText()==cells.GetRawText(),"A late stage request lost layered geometry.");
        });
        run("Up & Down shared throw projection meets the underside and lands below", () =>
        {
            var stage=BlastStages.Get(BlastStages.UpAndDown);
            var projection=BombThrowRules.Project(new(18.5f,2+BombThrowRules.LaunchHeight,21.5f),
                BombThrowRules.AimedVelocity(0,1,0),(x,z)=>stage.SurfaceAt(x,z),_=>false,
                cellKind:(x,z)=>stage.At(x,z).Kind,hasCover:(_,_)=>false,waterLevel:-1,stage:stage);
            Assert(projection.End==ThrowProjectionEnd.Landing&&Math.Abs(projection.Last.Y-2)<.001f,"Underpass advisory landed on the upper ring.");
            Assert(projection.Points.Max(p=>p.Y)+BombThrowRules.CoverHeight<=4-CellDef.DeckThickness+.002f,"Advisory passed through the underside.");
        });
        run("Up & Down flood eliminates low then middle terrain and leaves the ring", () =>
        {
            var stage=BlastStages.Get(BlastStages.UpAndDown);
            // Isolated lifecycle fixture, using the real terrain and explicit starting levels.
            var fixture=new StageLayout {Id=stage.Id,Width=stage.Width,Height=stage.Height,Cells=stage.Cells,
                Spawns=[(11,16),(5,17),stage.Spawns[0]],RisingWater=stage.RisingWater,SoftBlockDensity=0};
            var match=new LocalMatch(new MatchOptions {HumanPlayers=3,BotPlayers=0,RoundSeconds=60},fixture);
            Step(match,62);
            Assert(State(match).GetProperty("hurryMode").GetString()=="water","Wrong stage hazard.");
            Step(match,11 * LocalMatch.TickRate);
            Assert(!Player(match).GetProperty("alive").GetBoolean()&&Player(match,1).GetProperty("alive").GetBoolean(),"Flood did not separate bottom and middle levels.");
            Step(match,27 * LocalMatch.TickRate);
            Assert(!Player(match,1).GetProperty("alive").GetBoolean()&&Player(match,2).GetProperty("alive").GetBoolean(),"Flood did not separate middle and upper levels.");
            Assert(State(match).GetProperty("closedLeft").GetInt32()==0,"Flood also closed columns.");
        });
    }
}
