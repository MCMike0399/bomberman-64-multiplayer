using System.Numerics;
using System.Reflection;
using Bomber.Game.Simulation;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;
using static GameFixtures;

internal static class LostAtSeaChecks
{
    public static void Run(Action<string,Action> run)
    {
        run("Lost at Sea keeps four salvage beacons and eight supported nonslip rim starts",()=>
        {
            var stage=BlastStages.Get(BlastStages.LostAtSea);
            var towers=new HashSet<(int,int)>{(6,6),(14,6),(14,14),(6,14)};
            for(int x=1;x<20;x++)for(int z=1;z<20;z++)
                Assert(stage.At(x,z).Kind==(towers.Contains((x,z))?CellKind.Pillar:CellKind.Floor),"Lost at Sea topology differs from its glass court.");
            Assert(stage.Spawns.Distinct().Count()==8&&stage.Spawns.All(s=>stage.At(s.X,s.Z).IsPassable&&!SlipperyGlassRules.OnGlass(stage,s.X+.5f,s.Z+.5f)),"Every seat needs a distinct grippy rim start.");
            Assert(SlipperyGlassRules.OnGlass(stage,10.5f,10.5f)&&!SlipperyGlassRules.OnGlass(stage,2.5f,10.5f)&&!SlipperyGlassRules.OnGlass(stage,5.5f,5.5f),"Glass/rim traction boundary is incorrect.");
        });
        run("Lost at Sea release coasts and reversing direction takes anticipation",()=>
        {
            var release=Practice();Walk(release,2.5f,8.5f);release.SetInput(0,new(1,0));Step(release,40);
            float start=Player(release).GetProperty("x").GetSingle();release.SetInput(0,default);Step(release,10);
            Assert(Player(release).GetProperty("x").GetSingle()>start+.8f,"Releasing the stick stopped glass momentum immediately.");
            var reverse=Practice();Walk(reverse,2.5f,8.5f);reverse.SetInput(0,new(1,0));Step(reverse,40);
            start=Player(reverse).GetProperty("x").GetSingle();reverse.SetInput(0,new(-1,0));Step(reverse,10);
            Assert(Player(reverse).GetProperty("x").GetSingle()>start+.5f,"An instantaneous reversal bypassed slippery glass.");
            Step(reverse,25);
            Assert(Player(reverse).GetProperty("x").GetSingle()<start+1,"Held countersteering failed to reverse actual travel.");
        });
        run("Lost at Sea pale rim stops immediately and ordinary arenas keep their movement",()=>
        {
            foreach(string id in new[]{BlastStages.LostAtSea,BlastStages.RockGarden})
            {
                var match=new LocalMatch(new MatchOptions{Stage=id,HumanPlayers=1,BotPlayers=0,Practice=true});Fight(match);
                match.SetInput(0,new(0,1));Step(match,12);match.SetInput(0,default);Step(match,2);
                var before=Player(match);Step(match,15);var after=Player(match);
                Assert(before.GetProperty("x").GetSingle()==after.GetProperty("x").GetSingle()&&before.GetProperty("z").GetSingle()==after.GetProperty("z").GetSingle(),"Nonslip movement gained coast on "+id);
            }
        });
        run("Lost at Sea planted bomb aim stops carried momentum without changing the floor",()=>
        {
            var match=Practice();Walk(match,2.5f,8.5f);match.SetInput(0,new(1,0));Step(match,35);
            match.SetInput(0,new(1,0,A:true,B:true));Step(match,2);match.SetInput(0,new(0,0,B:true,Aim:true));Step(match,4);
            var before=Player(match);Assert(before.GetProperty("aiming").GetBoolean(),"Ordinary carry and aim failed on glass.");Step(match,10);
            Assert(before.GetProperty("x").GetSingle()==Player(match).GetProperty("x").GetSingle()&&Player(match).GetProperty("y").GetSingle()==0,"Planted aim leaked slide velocity or invented a floor height.");
        });
        run("Lost at Sea neutral friction is bounded and cleanup clears inertial state",()=>
        {
            var velocity=new Vector2(4.5f,0);
            for(int i=0;i<60;i++)velocity=SlipperyGlassRules.Advance(velocity,Vector2.Zero,1f/30);
            Assert(velocity==Vector2.Zero,"Neutral glass motion never settled.");
            var player=new BlastPlayer{SlideVX=4,SlideVZ=-2};player.ClearInput();
            Assert(player.SlideVX==0&&player.SlideVZ==0,"Round/disconnect/practice input reset retained old glass motion.");
        });
        run("Lost at Sea kicked bombs coast on glass and brake on the nonslip rim",()=>
        {
            foreach(bool glass in new[]{false,true})
            {
                var match=Practice();Walk(match,2.5f,8.5f);
                match.SetInput(0,glass?new(1,0):new(0,1));Step(match,1);match.SetInput(0,default);Step(match,1);
                match.SetInput(0,new(0,0,A:true));Step(match,2);match.SetInput(0,default);Step(match,2);
                match.SetInput(0,glass?new(1,0,A:true):new(0,1,A:true));Step(match,2);match.SetInput(0,default);Step(match,30);
                var bomb=State(match).GetProperty("bombs")[0];
                Assert(bomb.GetProperty("fuse").GetSingle()<2,"Glass changed a real kicked bomb fuse.");
                Assert(bomb.GetProperty("state").GetInt32()==(glass?1:0),"Kicked bomb did not distinguish slippery glass from grippy rim.");
                if(glass)Assert(bomb.GetProperty("x").GetSingle()>10,"Glass kick lost its sustained momentum.");
            }
        });
        run("Lost at Sea kick hop never changes ground traction",()=>
        {
            (float Speed,float X) Sample(bool hop)
            {
                var match=Practice();
                var session=(BlastSession)typeof(LocalMatch).GetField("_session",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(match)!;
                var bomb=new BlastBomb{Id="traction-hop",X=8.5f,Z=8.5f,VX=12,State=BombState.Rolling,
                    KickHopRemaining=hop?BlastBomb.KickHopSeconds:0};
                session.AiTestAddBomb(bomb);Step(match,7);return(bomb.VX,bomb.X);
            }
            var flat=Sample(false);var hopped=Sample(true);
            Assert(Math.Abs(flat.Speed-hopped.Speed)<.001f&&Math.Abs(flat.X-hopped.X)<.001f,
                $"Kick hop selected different ground traction: flat {flat}, hopped {hopped}.");
        });
        run("Lost at Sea cargo is seeded, scalable and absent from the safe rim",()=>
        {
            var patterns=new HashSet<string>();
            for(int seed=0;seed<16;seed++)foreach(int percent in new[]{0,50,100})
            {
                var match=new LocalMatch(new MatchOptions{Stage=BlastStages.LostAtSea,HumanPlayers=8,BotPlayers=0,Seed=seed,Advanced=new(){BlockPercent=percent}});
                string encoded=State(match).GetProperty("softBlocks").GetString()!;var bits=Convert.FromBase64String(encoded);
                Assert(bits.Sum(b=>System.Numerics.BitOperations.PopCount((uint)b))==32*percent/100,"Cargo did not honor block density.");
                if(percent==100)patterns.Add(encoded);
                for(int x=0;x<21;x++)for(int z=0;z<21;z++)if((bits[(z*21+x)/8]&(1<<((z*21+x)%8)))!=0)
                    Assert(x is >=5 and <=15&&z is >=5 and <=15&&x!=10&&z!=10&&!LostAtSeaRules.OnTread(x+.5f,z+.5f),"Cargo blocked the rim, a protected cross lane or a salvage tread.");
            }
            Assert(patterns.Count>=12,"Cargo is still stamping a fixed layout.");
        });
        run("Lost at Sea announces a single sector, knocks down in battle and rotates through all four",()=>
        {
            var match=new LocalMatch(new MatchOptions{Stage=BlastStages.LostAtSea,HumanPlayers=4,BotPlayers=0,
                Seed=64,RoundSeconds=180,SuddenDeath=false,Advanced=new(){BlockPercent=0}});
            Fight(match);
            var order=new List<int>();
            bool knockedDown=false;
            for(int tick=0;tick<2280;tick++)
            {
                match.Tick();
                var state=State(match);
                if(!state.TryGetProperty("seaSurge",out var surge)||surge.ValueKind!=System.Text.Json.JsonValueKind.Object)continue;
                int beacon=surge.GetProperty("beacon").GetInt32();
                if(order.Count==0||order[^1]!=beacon)order.Add(beacon);
                var first=state.GetProperty("players")[0];
                knockedDown|=beacon==0&&first.GetProperty("knockdownReason").GetString()=="sea-surge";
                Assert(state.GetProperty("players").EnumerateArray().All(p=>p.GetProperty("alive").GetBoolean()),
                    "An ordinary surge eliminated a player.");
            }
            Assert(order.Distinct().Count()==4&&knockedDown,"The stage did not produce the four visible beacons and a real ordinary wash.");
        });
        run("Lost at Sea Hurry warns before a lethal sector blast and a rim exit evades it",()=>
        {
            LocalMatch Start()=>new(new MatchOptions{Stage=BlastStages.LostAtSea,HumanPlayers=3,BotPlayers=0,Seed=64,
                RoundSeconds=60,Ghosts=false,Advanced=new(){BlockPercent=0}});
            var stay=Start();
            for(int tick=0;tick<100;tick++)stay.Tick();
            var warning=State(stay);
            Assert(warning.GetProperty("hurryMode").GetString()=="sea-surge"&&warning.GetProperty("closedLeft").GetInt32()==0&&
                warning.GetProperty("meteors").GetArrayLength()==0,"Lost at Sea still uses shared fireballs or closing walls.");
            Assert(warning.GetProperty("seaSurge").GetProperty("beacon").GetInt32()==0&&Player(stay).GetProperty("alive").GetBoolean(),
                "The first warning failed to mark the occupied northwest sector before damage.");
            var first=Player(stay);
            Session(stay).AiTestPlayers.Single(p=>p.Slot==0).HasHeart=true;
            Step(stay,4);
            Assert(Player(stay).GetProperty("heart").GetBoolean(),"The target must hold a heart before impact.");
            Step(stay,115);
            var impact=State(stay);
            Assert(!Player(stay).GetProperty("alive").GetBoolean()&&impact.GetProperty("players")[1].GetProperty("alive").GetBoolean(),
                "The sector blast must eliminate the heart holder and spare the player outside.");
            var events=impact.GetProperty("events").EnumerateArray().ToArray();
            Assert(events.Count(e=>e.GetProperty("kind").GetString()=="sea-surge-blast")==1&&
                events.Any(e=>e.GetProperty("kind").GetString()=="death"&&e.GetProperty("reason").GetString()=="sea-surge-blast"&&
                    e.GetProperty("playerId").GetString()==first.GetProperty("id").GetString()&&e.GetProperty("causedBy").ValueKind==System.Text.Json.JsonValueKind.Null),
                "A single environmental blast and its uncredited elimination must be observable.");

            var leave=Start();Step(leave,100);leave.SetInput(0,new(1,0));Step(leave,66);leave.SetInput(0,default);Step(leave,42);
            Assert(Player(leave).GetProperty("x").GetSingle()>12&&Player(leave).GetProperty("alive").GetBoolean(),
                "A player could not escape the published sector along the grippy rim.");
        });
        run("Lost at Sea upgrades a live warning when Hurry begins without resetting its count-in",()=>
        {
            var match=new LocalMatch(new MatchOptions{Stage=BlastStages.LostAtSea,HumanPlayers=3,BotPlayers=0,Seed=64,
                RoundSeconds=76,Advanced=new(){BlockPercent=0}});
            Fight(match);
            for(int tick=0;tick<500&&State(match).GetProperty("seaSurge").ValueKind!=System.Text.Json.JsonValueKind.Object;tick++)match.Tick();
            var state=State(match);
            var warning=state.GetProperty("seaSurge");
            Assert(state.GetProperty("phase").GetInt32()==(int)RoundPhase.Fight&&warning.GetProperty("brace").GetBoolean(),
                "The first sector must warn as an ordinary wave before Hurry.");
            for(int tick=0;tick<90&&State(match).GetProperty("phase").GetInt32()!=(int)RoundPhase.Hurry;tick++)match.Tick();
            state=State(match);
            var charging=state.GetProperty("seaSurge");
            Assert(state.GetProperty("phase").GetInt32()==(int)RoundPhase.Hurry&&
                charging.GetProperty("beacon").GetInt32()==warning.GetProperty("beacon").GetInt32()&&!charging.GetProperty("brace").GetBoolean()&&
                charging.GetProperty("age").GetSingle() is >1 and <3&&Player(match).GetProperty("alive").GetBoolean(),
                "Hurry should change the current warning to a blast without restarting or striking early.");
            Step(match,55);
            state=State(match);
            Assert(!Player(match).GetProperty("alive").GetBoolean()&&state.GetProperty("events").EnumerateArray().Any(e=>
                e.GetProperty("kind").GetString()=="sea-surge-blast"),"The already marked sector must blast on its original schedule.");
        });
        run("Lost at Sea swell sets flood two opposite sectors after the opening lap",()=>
        {
            var match=new LocalMatch(new MatchOptions{Stage=BlastStages.LostAtSea,HumanPlayers=4,BotPlayers=0,
                Seed=64,RoundSeconds=300,SuddenDeath=false,Advanced=new(){BlockPercent=0}});
            Fight(match);
            var surges=new List<(int Beacon,bool Twin)>();
            float previousAge=-1;
            HashSet<string>? swellHits=null;
            for(int tick=0;tick<3000&&swellHits is null;tick++)
            {
                match.Tick();
                var state=State(match);
                if(state.GetProperty("seaSurge") is not {ValueKind:System.Text.Json.JsonValueKind.Object} surge){previousAge=-1;continue;}
                float age=surge.GetProperty("age").GetSingle();
                bool twin=surge.GetProperty("twin").GetBoolean();
                if(previousAge<0)surges.Add((surge.GetProperty("beacon").GetInt32(),twin));
                if(twin&&previousAge<LostAtSeaRules.WarningSeconds&&age>=LostAtSeaRules.WarningSeconds)
                    swellHits=state.GetProperty("players").EnumerateArray()
                        .Where(p=>p.GetProperty("knockdownReason").GetString()=="sea-surge")
                        .Select(p=>p.GetProperty("id").GetString()!).ToHashSet();
                previousAge=age;
            }
            Assert(surges.Count==5&&surges.Take(4).All(s=>!s.Twin)&&surges[4].Twin,
                $"Expected four single sectors before the first swell set: {string.Join(",",surges)}.");
            Assert(swellHits is not null,"The swell set never reached its impact.");
            // Corner seats 0, 1, 3 and 2 sit in exactly one sector each, clockwise from northwest.
            int[] seatByBeacon=[0,1,3,2];
            int first=surges[4].Beacon;
            var expected=State(match).GetProperty("players").EnumerateArray()
                .Where(p=>p.GetProperty("slot").GetInt32()==seatByBeacon[first]||p.GetProperty("slot").GetInt32()==seatByBeacon[LostAtSeaRules.Partner(first)])
                .Select(p=>p.GetProperty("id").GetString()!).ToHashSet();
            Assert(swellHits!.SetEquals(expected),$"The swell set knocked down {string.Join(",",swellHits!)} instead of {string.Join(",",expected)}.");
        });
        run("Lost at Sea Hurry swell set blasts both sectors and eliminates their overlap only once",()=>
        {
            var match=new LocalMatch(new MatchOptions{Stage=BlastStages.LostAtSea,HumanPlayers=5,BotPlayers=0,Seed=64,
                RoundSeconds=142,Advanced=new(){BlockPercent=0}});
            Fight(match);
            var warning=State(match).GetProperty("seaSurge");
            for(int tick=0;tick<2650;tick++)
            {
                match.Tick();
                warning=State(match).GetProperty("seaSurge");
                if(warning.ValueKind==System.Text.Json.JsonValueKind.Object&&warning.GetProperty("twin").GetBoolean()&&
                    warning.GetProperty("age").GetSingle()>=3)break;
            }
            Assert(warning.GetProperty("beacon").GetInt32()==0&&warning.GetProperty("twin").GetBoolean()&&
                !warning.GetProperty("brace").GetBoolean(),"The fifth warning should charge both northwest and southeast in Hurry.");
            var session=Session(match);
            string center=Player(match,4).GetProperty("id").GetString()!;
            session.AiTestPosition(center,10.5f,10.5f);
            session.AiTestPlayers.Single(p=>p.Id==center).InvincibleTimer=1;
            Step(match,12);
            var state=State(match);
            var outSlots=state.GetProperty("players").EnumerateArray().Where(p=>!p.GetProperty("alive").GetBoolean())
                .Select(p=>p.GetProperty("slot").GetInt32()).ToHashSet();
            Assert(outSlots.SetEquals([0,3,4]),"The opposing sectors must eliminate their corner seats and the protected player in their overlap.");
            var events=Events(match);
            Assert(events.Count(e=>Kind(e)=="sea-surge-blast")==2&&events.Count(e=>Kind(e)=="death"&&
                e.GetProperty("playerId").GetString()==center)==1,"Both sectors blast, but the player in the overlap is eliminated just once.");
        });
        run("Lost at Sea rubber treads brace players against ordinary surges but not Hurry",()=>
        {
            (bool Alive,bool Hit,bool Braced) TreadAtImpact(bool hurry)
            {
                var match=new LocalMatch(new MatchOptions{Stage=BlastStages.LostAtSea,HumanPlayers=3,BotPlayers=0,Seed=64,
                    RoundSeconds=hurry?60:180,SuddenDeath=hurry,Ghosts=false,Advanced=new(){BlockPercent=0}});
                for(int tick=0;tick<600&&State(match).GetProperty("seaSurge").ValueKind!=System.Text.Json.JsonValueKind.Object;tick++)match.Tick();
                var warning=State(match).GetProperty("seaSurge");
                Assert(warning.GetProperty("beacon").GetInt32()==0&&warning.GetProperty("brace").GetBoolean()==!hurry,
                    "Fixture expected the northwest warning with its published brace rule.");
                string id=Player(match).GetProperty("id").GetString()!;
                Session(match).AiTestPosition(id,5.5f,5f);
                bool hit=false,braced=false;
                for(int tick=0;tick<115;tick++)
                {
                    match.Tick();
                    var state=State(match);
                    hit|=Player(match).GetProperty("knockdownReason").GetString()=="sea-surge"||!Player(match).GetProperty("alive").GetBoolean();
                    braced|=state.GetProperty("events").EnumerateArray().Any(e=>
                        e.GetProperty("kind").GetString()=="sea-surge-brace"&&e.GetProperty("playerId").GetString()==id);
                }
                return (Player(match).GetProperty("alive").GetBoolean(),hit,braced);
            }
            var ordinary=TreadAtImpact(false);
            Assert(ordinary.Alive&&!ordinary.Hit&&ordinary.Braced,$"The rubber tread failed to brace a player against an ordinary surge: {ordinary}.");
            var hurry=TreadAtImpact(true);
            Assert(!hurry.Alive&&!hurry.Braced,$"A Hurry surge spared a player standing on the tread: {hurry}.");
        });
        run("Lost at Sea wash carries free glass bombs inward and leaves braced or dry bombs",()=>
        {
            var match=new LocalMatch(new MatchOptions{Stage=BlastStages.LostAtSea,HumanPlayers=2,BotPlayers=0,
                Seed=64,RoundSeconds=180,SuddenDeath=false,Advanced=new(){BlockPercent=0}});
            Fight(match);
            for(int tick=0;tick<600&&State(match).GetProperty("seaSurge").ValueKind!=System.Text.Json.JsonValueKind.Object;tick++)match.Tick();
            Assert(State(match).GetProperty("seaSurge").GetProperty("beacon").GetInt32()==0,"Fixture expected the northwest warning.");
            var session=Session(match);
            foreach(var (name,x,z) in new[]{("wash-glass",4.5f,7.5f),("wash-tread",5.5f,5f),("wash-dry",16.5f,12.5f)})
                session.AiTestAddBomb(new BlastBomb{Id=name,X=x,Z=z,CellX=(int)x,CellZ=(int)z,FuseTimer=30});
            for(int tick=0;tick<110;tick++)match.Tick();
            System.Text.Json.JsonElement Bomb(string name)=>State(match).GetProperty("bombs").EnumerateArray().Single(b=>b.GetProperty("id").GetString()==name);
            var carried=Bomb("wash-glass");
            Assert(carried.GetProperty("state").GetInt32()==(int)BombState.Rolling&&carried.GetProperty("x").GetSingle()>5&&carried.GetProperty("z").GetSingle()>8,
                "The wash did not carry the free glass bomb toward the middle of the court.");
            foreach(var (name,x,z) in new[]{("wash-tread",5.5f,5f),("wash-dry",16.5f,12.5f)})
            {
                var bomb=Bomb(name);
                Assert(bomb.GetProperty("state").GetInt32()==(int)BombState.Resting&&bomb.GetProperty("x").GetSingle()==x&&bomb.GetProperty("z").GetSingle()==z,
                    $"The wash moved {name}.");
            }
        });
    }

    private static BlastSession Session(LocalMatch match)=>
        (BlastSession)typeof(LocalMatch).GetField("_session",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(match)!;

    private static LocalMatch Practice()
    {
        var match=new LocalMatch(new MatchOptions{Stage=BlastStages.LostAtSea,HumanPlayers=1,BotPlayers=0,Practice=true});Fight(match);return match;
    }
}
