using Bomber.Game.Matches;
using Bomber.Game.Simulation;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;
using static GameFixtures;

/// <summary>Real inputs across both stories, with shared authority/geometry and wire data.</summary>
internal static class TopRulesChecks
{
    public static int Run()
    {
        int passed = 0;
        const int deck = 3;
        void Check(string name, Action action) { action(); passed++; Console.WriteLine("PASS " + name); }
        LocalMatch Match(StageLayout? layout = null) => layout is null
            ? new(new MatchOptions { Stage = BlastStages.TopRules, HumanPlayers = 1, BotPlayers = 0, Practice = true })
            : new(new MatchOptions { Stage = BlastStages.TopRules, HumanPlayers = 1, BotPlayers = 0, Practice = true }, layout);
        Check("Top Rules selects and serializes both stories", () =>
        {
            var match = Match();
            var data = Data(match.StageJson!);
            Assert(data.GetProperty("id").GetString() == "top-rules", "Stage fell back to another arena.");
            Assert(data.GetProperty("underpasses").GetArrayLength() > 40, "Network stage lost lower passages.");
            var stage = BlastStages.Get(BlastStages.TopRules);
            Assert(stage.Spawns.Distinct().Count() == 8, "Eight distinct safe starts required.");
            Assert(stage.SurfaceAt(5.5f, 8.5f) == deck && stage.SurfaceAt(5.5f, 8.5f, .25f) == 0, "Bridge must have two supports.");
        });
        Check("Top Rules ordinary movement descends stairs and crosses beneath all three bridges", () =>
        {
            var match = Match(); Fight(match);
            Walk(match, 5.5f, 1.5f); Walk(match, 2.5f, 1.5f); Walk(match, 2.5f, 6.5f);
            Assert(Player(match).GetProperty("y").GetSingle() == 0, "Rear staircase did not reach lower floor.");
            Walk(match, 16.5f, 6.5f);
            Assert(Player(match).GetProperty("y").GetSingle() == 0, "Lower route snapped onto a bridge.");
            Walk(match, 16.5f, 1.5f);
            Assert(Player(match).GetProperty("y").GetSingle() == deck, "Opposite stairs did not reach upper perimeter.");
            Walk(match, 13.5f, 1.5f); Walk(match, 13.5f, 8.5f); Walk(match, 5.5f, 8.5f);
            Assert(Player(match).GetProperty("y").GetSingle() == deck, "Crosswalk lost upper support.");
            Walk(match, 5.5f, 15.5f); Walk(match, 2.5f, 15.5f); Walk(match, 2.5f, 10.5f);
            Assert(Player(match).GetProperty("y").GetSingle() == 0, "Front stairs did not reach lower floor.");
            Walk(match, 16.5f, 10.5f); Walk(match, 16.5f, 15.5f);
            Assert(Player(match).GetProperty("y").GetSingle() == deck, "Fourth staircase disconnected.");
        });
        Check("Top Rules lower bombs stay below bridges and preserve their fuse", () =>
        {
            var match = Match(); Fight(match);
            Walk(match, 5.5f, 1.5f); Walk(match, 2.5f, 1.5f); Walk(match, 2.5f, 6.5f); Walk(match, 5.5f, 6.5f);
            match.SetInput(0, new PlayerInput(0, 0, A: true)); Step(match, 2); match.SetInput(0, default); Step(match, 2);
            var bomb = State(match).GetProperty("bombs")[0];
            Assert(bomb.GetProperty("y").GetSingle() == 0, "Ground bomb appeared on upper deck.");
            Walk(match, 2.5f, 6.5f); Step(match, 90);
            Assert(State(match).GetProperty("bombs").GetArrayLength() == 0, "Bomb fuse stopped under deck.");
            Assert(Events(match).Any(e => Kind(e) == "blast"), "No real detonation under deck.");
        });
        Check("Top Rules keeps the upper walkway safe from the largest lower-court blast", () =>
        {
            var stage = BlastStages.Get(BlastStages.TopRules);
            var soft = new SoftBlockGrid(stage.Width, stage.Height);
            float upper = stage.SurfaceAt(5.5f, 4.5f);
            var bomb = new BlastBomb { FireLevel = 5, Pumps = 3, IsRed = true };
            Assert(!BlastGeometry.HitsPlayer(stage, soft, 5.5f, 0, 4.5f, bomb.BlastRadius, 5.5f, upper, 4.5f, true),
                "A fully pumped red bomb at floor level reached the player directly overhead.");
            Assert(BlastGeometry.Contains(stage, soft, 4.5f, 0, 4.5f, 4, 6.5f, 0, 4.5f, true),
                "The horizontal blast must still travel under the bridge.");
            Assert(BlastGeometry.HitsPlayer(stage, soft, 5.5f, .85f, 4.5f, bomb.BlastRadius, 5.5f, upper, 4.5f, true),
                "An elevated bomb directly beneath a walkway should still reach it.");
            Assert(BlastGeometry.HitsPlayer(stage, soft, 5.5f, upper, 4.5f, bomb.BlastRadius, 5.5f, 0, 4.5f, true),
                "A powered bomb placed above must still threaten people beneath it.");
        });
        Check("Top Rules walking off a bridge falls to court and cannot climb back through its slab", () =>
        {
            var match=Match();Fight(match);Walk(match,5.5f,4.5f);
            match.SetInput(0,new PlayerInput(1,0));bool falling=false;
            for(int tick=0;tick<20;tick++){match.Tick();falling|=Player(match).GetProperty("falling").GetBoolean();}
            match.SetInput(0,default);Step(match,30);
            Assert(falling&&Player(match).GetProperty("y").GetSingle()==0,"Bridge exit skipped real gravity or did not reach court.");
            Walk(match,5.5f,4.5f);
            Assert(Player(match).GetProperty("y").GetSingle()==0,"Lower player climbed through upper slab.");
        });
        Check("Top Rules authority resolves the largest lower blast against the lower story only", () =>
        {
            var stage = BlastStages.Get(BlastStages.TopRules);
            var fixture = new StageLayout { Id = stage.Id, Width = stage.Width, Height = stage.Height, Cells = stage.Cells,
                DecksBlockBlasts = stage.DecksBlockBlasts, Spawns = [(4, 4), (5, 4)], SoftBlockDensity = 0 };
            var match = new LocalMatch(new MatchOptions { Stage = stage.Id, HumanPlayers = 2, BotPlayers = 0, Practice = true }, fixture);
            Fight(match);
            var session = (BlastSession)typeof(LocalMatch).GetField("_session", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(match)!;
            session.AiTestAddBomb(new BlastBomb { Id = "max-court-bomb", X = 5.5f, Z = 4.5f, CellX = 5, CellZ = 4,
                Tier = 0, FuseTimer = .01f, FireLevel = 5, Pumps = 3, IsRed = true });
            Step(match, 12);
            Assert(Events(match).Any(e => Kind(e) == "death" && e.GetProperty("playerId").GetString() == "local-0"),
                "The detonated bomb did not eliminate the lower player.");
            Assert(!Events(match).Any(e => Kind(e) == "death" && e.GetProperty("playerId").GetString() == "local-1"),
                "The detonated bomb eliminated a player on the walkway.");
        });
        Check("Top Rules kicked lower bomb passes under bridge without hitting upper player", () =>
        {
            var original=BlastStages.Get(BlastStages.TopRules);
            var fixture=new StageLayout{Id=original.Id,Width=original.Width,Height=original.Height,Cells=original.Cells,Spawns=[(4,4),(5,4)]};
            var match=new LocalMatch(new MatchOptions{Stage=BlastStages.TopRules,HumanPlayers=2,BotPlayers=0,Practice=true},fixture);Fight(match);
            match.SetInput(0,new PlayerInput(1,0));Step(match,1);
            match.SetInput(0,new PlayerInput(0,0,A:true));Step(match,2);match.SetInput(0,default);Step(match,2);
            match.SetInput(0,new PlayerInput(0,0,A:true));Step(match,2);match.SetInput(0,default);
            bool crossed=false;
            for(int tick=0;tick<15;tick++)
            {
                match.Tick();
                foreach(var bomb in State(match).GetProperty("bombs").EnumerateArray())
                    crossed|=bomb.GetProperty("x").GetSingle()>6&&bomb.GetProperty("y").GetSingle()<.2f;
            }
            Assert(crossed,"Lower kick stopped at bridge wall or teleported onto deck.");
            Assert(!Player(match,1).GetProperty("stunned").GetBoolean()&&Player(match,1).GetProperty("y").GetSingle()==deck,"Lower bomb hit upper player.");
        });
        Check("Top Rules lower throw and shared projection stay below the raised walkway", () =>
        {
            var original=BlastStages.Get(BlastStages.TopRules);
            var fixture=new StageLayout{Id=original.Id,Width=original.Width,Height=original.Height,Cells=original.Cells,Spawns=[(4,4)]};
            var match=Match(fixture);Fight(match);Walk(match,5.5f,4.5f);
            var stage=original;
            var projection=BombThrowRules.Project(new(5.5f,BombThrowRules.LaunchHeight,4.5f),BombThrowRules.AimedVelocity(1,0,4.5f),
                (x,z)=>stage.SurfaceAt(x,z),_=>false,cellKind:(x,z)=>stage.At(x,z).Kind,hasCover:(_,_)=>false,
                stage:stage);
            Assert(projection.Last.Y==0&&projection.Points.Max(p=>p.Y)<deck,"Lower advisory throw passed through deck ceiling.");
            match.SetInput(0,new PlayerInput(0,0,A:true,B:true));Step(match,2);
            match.SetInput(0,new PlayerInput(0,0,B:true,Aim:true));Step(match,2);
            match.SetInput(0,default);
            bool landed=false;
            for(int tick=0;tick<90&&!landed;tick++)
            {
                match.Tick();
                foreach(var bomb in State(match).GetProperty("bombs").EnumerateArray())
                    if(bomb.GetProperty("state").GetInt32()==0)
                    {Assert(bomb.GetProperty("y").GetSingle()==0,"Lower throw landed on upper deck.");landed=true;}
            }
            Assert(landed,$"Lower throw never settled on the court. {State(match).GetProperty("bombs")}");
        });
        Check("Top Rules fast falling kick lands on the upper slab instead of tunneling to the court", () =>
        {
            var match=Match();Fight(match);
            var session=(BlastSession)typeof(LocalMatch).GetField("_session",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)!.GetValue(match)!;
            // Isolated contact witness: this descending shot crosses the entire
            // slab in one authority tick. The native journey uses ordinary inputs.
            var bomb=new BlastBomb{Id="fast-descent",X=5.5f,Z=6.5f,CellX=5,CellZ=6,Tier=deck,
                State=BombState.Flying,ResumeRollingAfterFall=true,FlyY=deck+.05f,FlyVY=-12};
            session.AiTestAddBomb(bomb);Step(match,2);
            Assert(bomb.State==BombState.Resting&&bomb.Tier==deck&&Math.Abs(bomb.FlyY-deck)<.001f,"Falling kick selected support after crossing below the deck.");
        });
        Check("Top Rules authored castle walls stop low lobs and block elevated blasts", () =>
        {
            var stage=BlastStages.Get(BlastStages.TopRules);
            var flight=BombThrowRules.AdvanceStatic(new(5.5f,deck+.45f,1.5f),new(0,0,-6),.25f,
                (x,z)=>stage.SurfaceAt(x,z),(x,z)=>stage.At(x,z).Kind,(_,_)=>false,
                stage:stage);
            Assert(flight.Position.Z>=1.3f&&flight.Velocity.Z==0,"Low lob passed through tall rear masonry.");
            var soft=new SoftBlockGrid(stage.Width,stage.Height);
            Assert(!BlastGeometry.Contains(stage,soft,5.5f,deck+.2f,1.5f,3,5.5f,deck+.2f,-.5f,true),"Elevated blast passed through rear wall.");
            var cells=Data(Match().StageJson!).GetProperty("cells");
            Assert(Math.Abs(cells[5].GetProperty("oh").GetSingle()-stage.At(5,0).ObstacleHeight!.Value)<.001f,"Wall crown was lost on the network boundary.");
        });
        return passed;
    }
}
