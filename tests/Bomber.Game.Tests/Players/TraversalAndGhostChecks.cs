using System.Text.Json;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;

internal static class TraversalAndGhostChecks
{
    public static int Run()
    {
        int n=0;void Check(string name,Action action){action();n++;Console.WriteLine("PASS "+name);}
        Check("a light stick input clears pillar grazes in every direction within the walking budget", () =>
        {
            foreach (bool alongX in new[] { false, true })
            foreach (int forward in new[] { -1, 1 })
            foreach (int side in new[] { -1, 1 })
            {
                var arena = GameFixtures.FlatArena([(4, 4)]);
                if (alongX) arena.Cells[4 + forward, 4 + side] = CellDef.Pillar;
                else arena.Cells[4 + side, 4 + forward] = CellDef.Pillar;
                var match = new LocalMatch(new MatchOptions { HumanPlayers = 1, BotPlayers = 0, Practice = true }, arena);
                GameFixtures.Fight(match);
                string axis = alongX ? "x" : "z", lateral = alongX ? "z" : "x";
                float align = side * .13f / .30f;
                match.SetInput(0, alongX ? new PlayerInput(0, align) : new PlayerInput(align, 0));
                Step(match, 2);
                float start = F(P(match), axis), startSide = F(P(match), lateral);
                float push = forward * .12f;
                match.SetInput(0, alongX ? new PlayerInput(push, 0) : new PlayerInput(0, push));
                for (int sample = 0; sample < 60; sample++)
                {
                    var before = P(match);
                    Step(match, 2);
                    var after = P(match);
                    float advance = F(after, axis) - F(before, axis);
                    float shift = F(after, lateral) - F(before, lateral);
                    Assert(advance * forward > 0 && advance * advance + shift * shift <= .049f * .049f,
                        $"Light input stopped or jumped on {axis}, direction {forward}, obstacle side {side}: {after}");
                }
                var end = P(match);
                float endSide = F(end, lateral);
                float correction = (startSide - endSide) * side;
                Assert((F(end, axis) - start) * forward > 1.9f && correction > .02f && correction < .08f,
                    "The player did not gently clear the pillar under the same held input.");
                match.SetInput(0, default);
                Step(match, 10);
                Assert(F(P(match), lateral) == endSide && F(P(match), axis) == F(end, axis), "Releasing input caused corner drift.");
            }
        });
        Check("head-on pillar and mirrored closed seams stay solid at Haste speed", () =>
        {
            foreach (int side in new[] { 0, -1, 1 })
            {
                var arena = GameFixtures.FlatArena([(4, 3), (7, 7)]);
                arena.Cells[4, 4] = CellDef.Pillar;
                if (side != 0) arena.Cells[4 + side, 4] = CellDef.Pillar;
                var stage = new StageLayout
                {
                    Id = arena.Id, Width = arena.Width, Height = arena.Height, Cells = arena.Cells, Spawns = arena.Spawns,
                    SoftBlockDensity = 0, InitialItems = [(4, 3, "haste")]
                };
                var match = new LocalMatch(new MatchOptions { HumanPlayers = 2, BotPlayers = 0 }, stage);
                GameFixtures.Fight(match);
                Assert(P(match).GetProperty("statusEffect").GetString() == "haste", "The seam fixture failed to collect Haste.");
                match.SetInput(0, new PlayerInput(side * .16f / .45f, 0));
                Step(match, 2);
                match.SetInput(0, new PlayerInput(0, .09f / .45f));
                Step(match, 2);
                float x = F(P(match), "x");
                match.SetInput(0, new PlayerInput(0, 1));
                Step(match, 10);
                Assert(F(P(match), "x") == x && F(P(match), "z") <= 3.61f,
                    "The player steered sideways or passed through a solid face: " + P(match));
            }
        });
        Check("a nearly straight stick direction clears a pillar without perfect axis alignment", () =>
        {
            foreach (float cross in new[] { -.04f, .04f })
            {
                var arena = GameFixtures.FlatArena([(3, 3)]);
                arena.Cells[4, 4] = CellDef.Pillar;
                var match = new LocalMatch(new MatchOptions { HumanPlayers = 1, BotPlayers = 0, Practice = true }, arena);
                GameFixtures.Fight(match);
                match.SetInput(0, new PlayerInput(.13f / .30f, 0));
                Step(match, 2);
                match.SetInput(0, new PlayerInput(cross, 1));
                Step(match, 4);
                Assert(F(P(match), "z") > 4f, "Small cross-axis stick input stalled the player at the corner: " + P(match));
                Step(match, 12);
                Assert(F(P(match), "z") > 5.5f, "Small cross-axis stick input stopped the player passing the pillar: " + P(match));
            }
        });
        Check("walking off an upper ledge falls continuously and lands without stun",()=>{
            var m=Match(ledge:true);m.SetInput(0,new PlayerInput(-1,0));Step(m,5);var p=P(m);
            Assert(F(p,"x")<4,"Invisible boundary stopped the player walking down off a ledge.");
            Assert(F(p,"y")>0&&F(p,"y")<2&&p.GetProperty("airborne").GetBoolean(),"Downward ledge traversal teleported instead of falling.");
            m.SetInput(0,default);Step(m,25);p=P(m);
            Assert(F(p,"y")==0&&!p.GetProperty("airborne").GetBoolean()&&!p.GetProperty("stunned").GetBoolean(),"Ordinary falling did not land freely on the lower floor.");
            float x=F(p,"x");m.SetInput(0,new PlayerInput(-1,0));Step(m,6);
            Assert(F(P(m),"x")<x-.5f,"Landing beside the cliff trapped the player inside its side.");
        });
        Check("falling permits limited air correction and upper faces remain solid",()=>{
            var m=Match(ledge:true);m.SetInput(0,new PlayerInput(-1,0));Step(m,5);
            float z=F(P(m),"z");m.SetInput(0,new PlayerInput(0,1));Step(m,5);
            float correction=F(P(m),"z")-z;
            Assert(correction>.04f&&correction<.4f,"Falling correction must stay useful without full ground-speed steering. "+P(m));
            m.SetInput(0,new PlayerInput(1,0));Step(m,6);
            Assert(F(P(m),"x")<4,"Falling player climbed back through the upper cliff face.");
        });
        Check("AI walk edges allow dropping down and forbid climbing the same cliff",()=>{
            var cells=new CellDef[2,1];cells[0,0]=CellDef.Floor0;cells[1,0]=CellDef.Floor2;
            var stage=new StageLayout {Id="fixture",Width=2,Height=1,Cells=cells,Spawns=[(0,0)]};
            Assert(stage.CanWalk(1,0,0,0)&&!stage.CanWalk(0,0,1,0),"Cliff movement graph is not directed downwards.");
        });
        Check("falling into water eliminates at water height and stone still blocks",()=>{
            var water=Match(ledge:true,water:true);water.SetInput(0,new PlayerInput(-1,0));Step(water,5);
            Assert(!P(water).GetProperty("ghost").GetBoolean()&&F(P(water),"y")>0,"Water killed the falling player at the upper lip.");
            water.SetInput(0,default);Step(water,25);
            Assert(P(water).GetProperty("ghost").GetBoolean(),"Falling into water failed to eliminate at its surface.");
            var stone=Match(ledge:true,stone:true);stone.SetInput(0,new PlayerInput(-1,0));Step(stone,20);
            Assert(F(P(stone),"x")>=3.39f,"Falling player passed through a stone pillar.");
        });
        Check("low shoreline crossing falls to the published water surface before drowning",()=>{
            var m=Match(water:true);m.SetInput(0,new PlayerInput(-1,0));Step(m,5);var p=P(m);
            Assert(!p.GetProperty("ghost").GetBoolean()&&p.GetProperty("airborne").GetBoolean(),
                "Crossing a low shoreline killed the player before reaching water: "+p);
            Assert(F(p,"y")>State(m).GetProperty("waterLevel").GetSingle(),"Fixture was already submerged.");
            m.SetInput(0,default);Step(m,25);
            Assert(P(m).GetProperty("ghost").GetBoolean(),"Actual water contact failed to drown.");
        });
        Check("shoreline edge and corner grazing keep grounded feet alive",()=>{
            foreach(bool corner in new[]{false,true})
            {
                var m=Match(water:true,corner:corner);
                m.SetInput(0,new PlayerInput(-.3f,0));Step(m,10);
                if(corner){m.SetInput(0,new PlayerInput(0,-1));Step(m,9);}
                m.SetInput(0,new PlayerInput(0,.1f));Step(m,12);
                m.SetInput(0,default);Step(m,60);var p=P(m);
                Assert(F(p,"x")>2&&F(p,"x")<2.4f&&!p.GetProperty("ghost").GetBoolean()&&
                    !p.GetProperty("airborne").GetBoolean()&&F(p,"y")==0,
                    "Collision-radius grazing drowned a center still supported by land: "+p);
            }
        });
        Check("upper shoreline fall survives below tier zero and ends exactly at water height",()=>{
            var m=Match(ledge:true,water:true);m.SetInput(0,new PlayerInput(-1,0));Step(m,5);m.SetInput(0,default);
            bool belowFloor=false;for(int i=0;i<30&&!P(m).GetProperty("ghost").GetBoolean();i++)
            {
                var p=P(m);if(F(p,"y")<0)belowFloor=true;
                Step(m,2);
            }
            Assert(belowFloor,"Upper shoreline fall drowned at the water cell's fictitious tier-zero floor.");
            Assert(P(m).GetProperty("ghost").GetBoolean()&&State(m).GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="death"&&F(e,"y")==State(m).GetProperty("waterLevel").GetSingle()),
                "Water elimination did not occur on the published water plane.");
        });
        Check("void crossing falls below ground and remains lethal",()=>{
            var m=Match(water:true,voidEdge:true);m.SetInput(0,new PlayerInput(-1,0));Step(m,5);
            Assert(P(m).GetProperty("airborne").GetBoolean()&&!P(m).GetProperty("ghost").GetBoolean(),"Void killed at an imaginary floor.");
            m.SetInput(0,default);Step(m,25);
            Assert(P(m).GetProperty("ghost").GetBoolean()&&State(m).GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="death"&&F(e,"y")<0),"Void no longer eliminates a real fall.");
        });
        Check("rising water stays below feet until contact and still drowns grounded players",()=>{
            var cells=new CellDef[11,11];for(int x=0;x<11;x++)for(int z=0;z<11;z++)cells[x,z]=x>=4?CellDef.Floor2:CellDef.Floor0;
            var m=new LocalMatch(new MatchOptions {HumanPlayers=3,BotPlayers=0,RoundSeconds=60},
                new StageLayout {Id=BlastStages.SunkenTemple,RisingWater=true,Width=11,Height=11,Cells=cells,Spawns=[(2,3),(8,7),(9,9)],SoftBlockDensity=0});
            Step(m,214);
            Assert(State(m).GetProperty("waterLevel").GetSingle()<0&&!P(m).GetProperty("ghost").GetBoolean()&&P(m).GetProperty("alive").GetBoolean(),"Flood drowned dry feet.");
            Step(m,180);
            Assert(!P(m).GetProperty("alive").GetBoolean()&&State(m).GetProperty("waterLevel").GetSingle()>=0,"Flood contact stopped being lethal.");
            Assert(P(m,1).GetProperty("alive").GetBoolean(),"Flood incorrectly drowned the higher terrace.");
        });
        Check("a fully opposed host keeps 75% of normal movement and the ghost follows",()=>{
            var control=Match();
            float start=F(P(control,1),"x");
            control.SetInput(1,new PlayerInput(1,0));Step(control,6);
            float normal=F(P(control,1),"x")-start;
            var m=Ghost();
            start=F(P(m,1),"x");m.SetInput(0,new PlayerInput(-1,0));m.SetInput(1,new PlayerInput(1,0));Step(m,6);
            float opposed=F(P(m,1),"x")-start;
            Assert(Math.Abs(opposed/normal-.75f)<.02f,$"The host retained {opposed/normal:P0} of normal movement under a full opposing tug.");
            Assert(Math.Abs(F(P(m),"x")-F(P(m,1),"x"))<.02f&&Math.Abs(F(P(m),"z")-F(P(m,1),"z"))<.02f,"Latched ghost moved independently instead of following victim.");
        });
        Check("free ghosts cross intact boulders, ice cover and pillars without crossing arena boundaries", () =>
        {
            foreach (var kind in new[] { CellKind.Pillar, CellKind.Water, CellKind.Void })
            {
                bool ice = kind != CellKind.Pillar;
                var arena = PhaseArena(ice, kind);
                var living = StartPhaseMatch(arena);
                living.SetInput(0, new PlayerInput(1, 0));
                Step(living, 60);
                Assert(F(P(living), "x") < 5, "Intact cover stopped blocking the living player.");

                var match = StartPhaseMatch(arena);
                string cover = State(match).GetProperty("softBlocks").GetString()!;
                Assert(Convert.FromBase64String(cover).Any(b => b != 0), "The traversal fixture has no cover.");
                MakeGhost(match);
                // Keep the last step short of the snapshot's two-decimal rounding seam.
                match.SetInput(0, new PlayerInput(.93f, 0));
                bool inCover = false, inPillar = false;
                for (int i = 0; i < 85; i++)
                {
                    match.Tick();
                    var ghost = P(match);
                    float x = F(ghost, "x");
                    inCover |= x >= 5 && x < 6;
                    inPillar |= x >= 7 && x < 8;
                    Assert(ghost.GetProperty("alive").GetBoolean() && ghost.GetProperty("ghost").GetBoolean() &&
                        ghost.GetProperty("latchedTo").ValueKind == JsonValueKind.Null &&
                        F(ghost, "y") == 0 && !ghost.GetProperty("airborne").GetBoolean(),
                        "Phasing lifted, dropped, latched, or eliminated the free ghost.");
                }
                Assert(inCover && inPillar && F(P(match), "x") > 8, "The ghost did not walk through both obstacles.");
                Assert(F(P(match), "x") < 10, $"The ghost entered the {kind} boundary.");
                Assert(State(match).GetProperty("softBlocks").GetString() == cover, "Ghost contact destroyed intact cover.");
            }
        });
        Check("a latched ghost cannot pull a living host through cover", () =>
        {
            var match = StartPhaseMatch(PhaseArena(false, CellKind.Pillar, nearbyHost: true));
            MakeGhost(match);
            match.SetInput(0, new PlayerInput(1, 0));
            Step(match, 12);
            Assert(P(match).GetProperty("latchedTo").GetString() == "local-1", "The ghost did not reach its host.");
            match.SetInput(1, new PlayerInput(1, 0));
            Step(match, 20);
            Assert(F(P(match, 1), "x") < 5 && F(P(match), "x") == F(P(match, 1), "x"),
                "A ghost grip let the host bypass its own collision.");
            match.SetInput(0, new PlayerInput(1, 0, A: true));
            Step(match, 20);
            Assert(P(match).GetProperty("latchedTo").ValueKind == JsonValueKind.Null && F(P(match), "x") >= 6 &&
                F(P(match, 1), "x") < 5, "Only the released ghost should be able to cross the cover.");
        });
        Check("a falling ghost can enter a pillar tile and land at its base", () =>
        {
            var arena = GameFixtures.FlatArena([(4, 3), (7, 7), (8, 8)]);
            arena.Cells[4, 3] = CellDef.Floor2;
            arena.Cells[3, 3] = CellDef.Pillar;
            var match = StartPhaseMatch(arena);
            MakeGhost(match);
            match.SetInput(0, new PlayerInput(-1, 0));
            for (int i = 0; i < 16 && !P(match).GetProperty("falling").GetBoolean(); i++) match.Tick();
            Assert(P(match).GetProperty("falling").GetBoolean() && F(P(match), "x") < 4,
                "The ghost could not begin a ledge fall over the pillar's footprint.");
            match.SetInput(0, default);
            Step(match, 25);
            var ghost = P(match);
            Assert(ghost.GetProperty("alive").GetBoolean() && !ghost.GetProperty("airborne").GetBoolean() &&
                F(ghost, "x") is >= 3 and < 4 && F(ghost, "y") == 0,
                "The ghost did not settle at the pillar's base.");
        });
        Check("ghosts pass through a stage item and leave it for living players",()=>{
            var m=Match(withPickup:true);
            MakeGhost(m);
            Assert(State(m).GetProperty("items").GetArrayLength()==1,"The fixture pickup did not survive the blast.");
            int ghostFire=P(m).GetProperty("fire").GetInt32();
            m.SetInput(0,new PlayerInput(0,1));Step(m,24);m.SetInput(0,default);
            Assert(F(P(m),"z")>6.5f&&P(m).GetProperty("latchedTo").ValueKind==JsonValueKind.Null,"The free ghost did not walk across the pickup.");
            Assert(State(m).GetProperty("items").GetArrayLength()==1&&P(m).GetProperty("fire").GetInt32()==ghostFire,
                "Ghost contact removed or collected the fire pickup.");

            int livingFire=P(m,1).GetProperty("fire").GetInt32();
            m.SetInput(1,new PlayerInput(0,1));Step(m,20);
            m.SetInput(1,new PlayerInput(-1,0));Step(m,14);
            Assert(State(m).GetProperty("items").GetArrayLength()==0&&P(m,1).GetProperty("fire").GetInt32()==livingFire+1,
                "A living player could not collect the fire pickup left by the ghost.");
        });
        Check("a ghost automatically releases after 2.5 seconds and cannot immediately reattach",()=>{
            var m=Ghost();
            var latch=GameFixtures.Events(m).Single(e=>GameFixtures.Kind(e)=="ghost-latch");
            m.SetInput(0,default);
            Step(m,73);
            Assert(P(m).GetProperty("latchedTo").GetString()=="local-1","The grip expired before 2.5 seconds.");
            Step(m,4);
            Assert(P(m).GetProperty("latchedTo").ValueKind==JsonValueKind.Null,"The grip did not expire after 2.5 seconds.");
            var detach=GameFixtures.Events(m).Single(e=>GameFixtures.Kind(e)=="ghost-detach");
            int duration=detach.GetProperty("tick").GetInt32()-latch.GetProperty("tick").GetInt32();
            Assert(detach.GetProperty("reason").GetString()=="expired"&&duration==75,
                $"Expected automatic release at 2.5 seconds, got {duration} ticks.");
            Step(m,24);
            Assert(P(m).GetProperty("latchedTo").ValueKind==JsonValueKind.Null,"An expired ghost grabbed the same host without a new approach.");
        });
        Check("victim direction reversals shake off the ghost before timeout",()=>{
            var m=Ghost();m.SetInput(0,default);
            for(int i=0;i<7;i++){m.SetInput(1,new PlayerInput(i%2==0?1:-1,0));Step(m,6);}
            Assert(P(m).GetProperty("latchedTo").ValueKind==JsonValueKind.Null&&
                GameFixtures.Events(m).Any(e=>GameFixtures.Kind(e)=="ghost-detach"&&e.GetProperty("reason").GetString()=="shaken-off"),
                "Victim reversals failed to shake off the ghost.");
        });
        Check("a ghost can pull sideways and release its grip without immediately reattaching",()=>{
            var m=Ghost();
            float x=F(P(m,1),"x"),z=F(P(m,1),"z");
            m.SetInput(0,new PlayerInput(0,1));m.SetInput(1,new PlayerInput(1,0,Aim:true));Step(m,8);
            Assert(F(P(m,1),"x")>x+1.1f&&F(P(m,1),"z")>z+.25f,"The ghost could not gently pull a moving host sideways.");

            m.SetInput(0,new PlayerInput(0,0,A:true));m.SetInput(1,default);Step(m,2);
            Assert(GameFixtures.Events(m).Any(e=>GameFixtures.Kind(e)=="ghost-detach"&&e.GetProperty("reason").GetString()=="released"),
                "Pressing primary did not let go.");
            Step(m,24);
            Assert(P(m).GetProperty("latchedTo").ValueKind==JsonValueKind.Null,"A released ghost grabbed the same host without a new approach.");

            m.SetInput(0,new PlayerInput(0,-1));Step(m,12);
            m.SetInput(0,new PlayerInput(0,1));Step(m,10);
            Assert(P(m).GetProperty("latchedTo").GetString()=="local-1","A fresh approach could not latch the old host again.");
        });
        return n;
    }
    static StageLayout PhaseArena(bool ice, CellKind boundary, bool nearbyHost = false)
    {
        var arena = GameFixtures.FlatArena([(2, 3), nearbyHost ? (4, 3) : (2, 7), (8, 8)], size: 11);
        var stage = BlastStages.Get(ice ? BlastStages.BlizzardBattle : BlastStages.RockGarden);
        arena.Cells[7, 3] = CellDef.Pillar;
        arena.Cells[arena.Width - 1, 3] = new CellDef { Kind = boundary };
        return new StageLayout
        {
            Id = arena.Id, Width = arena.Width, Height = arena.Height, Cells = arena.Cells, Spawns = arena.Spawns,
            SoftBlockHeight = stage.SoftBlockHeight, FixedSoftBlocks = new HashSet<(int, int)> { (5, 3) }
        };
    }
    static LocalMatch StartPhaseMatch(StageLayout arena)
    {
        var match = new LocalMatch(new MatchOptions { HumanPlayers = 3, BotPlayers = 0, SuddenDeath = false }, arena);
        GameFixtures.Fight(match);
        return match;
    }
    static LocalMatch Match(bool ledge=false,bool water=false,bool stone=false,bool corner=false,bool voidEdge=false,bool withPickup=false)
    {
        var cells=new CellDef[11,11];for(int x=0;x<11;x++)for(int z=0;z<11;z++)cells[x,z]=ledge&&x>=4?CellDef.Floor2:CellDef.Floor0;
        if(water)for(int x=0;x<11;x++)for(int z=0;z<11;z++)
            if(x<(ledge?4:2)||corner&&z<2)cells[x,z]=voidEdge?CellDef.Void:CellDef.Water;
        if(stone)cells[2,3]=CellDef.Pillar;
        var m=new LocalMatch(new MatchOptions {HumanPlayers=3,BotPlayers=0},new StageLayout {Id="fixture",Width=11,Height=11,Cells=cells,Spawns=ledge?[(4,3),(8,7),(9,9)]:[(2,3),(4,3),(9,9)],SoftBlockDensity=0,InitialItems=withPickup?[(2,6,"fire")]:[]});Step(m,64);return m;
    }
    static void MakeGhost(LocalMatch m)
    {
        m.SetInput(0,new PlayerInput(0,0,true));Step(m,2);m.SetInput(0,default);Step(m,90);
        Assert(P(m).GetProperty("ghost").GetBoolean(),"Fixture failed to create a real ghost through explosion.");
    }
    static LocalMatch Ghost()
    {
        var m=Match();MakeGhost(m);
        m.SetInput(0,new PlayerInput(1,0));
        for(int i=0;i<20&&P(m).GetProperty("latchedTo").ValueKind==JsonValueKind.Null;i++)m.Tick();
        Assert(P(m).GetProperty("latchedTo").GetString()=="local-1","Fixture failed to latch a living player.");return m;
    }
    static void Step(LocalMatch m,int n){for(int i=0;i<n;i++)m.Tick();}
    static JsonElement State(LocalMatch m){using var d=JsonDocument.Parse(m.StateJson!);return d.RootElement.GetProperty("d").Clone();}
    static JsonElement P(LocalMatch m,int i=0)=>State(m).GetProperty("players")[i];
    static float F(JsonElement e,string k)=>e.GetProperty(k).GetSingle();
    static void Assert(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
}
