using Bomber.Game.Matches;
using Bomber.Game.Simulation.Ai;
using Bomber.Game.Simulation.Rules;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Simulation.State;

// Declared authority fixtures isolate tactics; movement, placements and blasts use real ticks.
internal static class ProactiveTacticsChecks
{
    public static int Run()
    {
        int checks=0;var failures=new List<string>();
        foreach(string id in new[]{"rock-garden","sunken-temple","up-and-down","top-rules"})
        {
            var graph=NavigationGraph.For(BlastStages.Get(id));
            int expected=0;
            for(int node=0;node<graph.Count;node++)
            {
                for(int d=0;d<4;d++)
                {
                    int next=graph.Edges[node*4+d];if(next<0)continue;
                    expected++;
                    var incoming=graph.IncomingEdges.AsSpan(graph.IncomingStarts[next],graph.IncomingStarts[next+1]-graph.IncomingStarts[next]);
                    if(!incoming.Contains(node))throw new Exception("Reverse pursuit lost a directed walk edge on "+id);
                }
                for(int edge=graph.IncomingStarts[node];edge<graph.IncomingStarts[node+1];edge++)
                    if(!graph.Edges.AsSpan(graph.IncomingEdges[edge]*4,4).Contains(node))
                        throw new Exception("Reverse pursuit invented an ascent or changed a navigation layer on "+id);
            }
            if(expected!=graph.IncomingEdges.Length)throw new Exception("Reverse pursuit duplicated walk edges on "+id);
            Console.WriteLine("PASS reverse pursuit preserves every directed edge and navigation layer on "+id);checks++;
        }
        // A rival behind a long wall: within throw reach any route counts, walking round
        // or lobbing over (2026-11-29 throws). Beyond throw reach (x=20.5, 12 cells) only
        // the reverse-pursuit detour can reach it, which keeps that navigation guarded.
        foreach(var (targetX,mustCross) in new[]{(12.5f,false),(20.5f,true)})
        foreach(string difficulty in new[]{"easy","medium","hard"})
        {
            var stage=Fixture.Flat(23,17,[(8,3),((int)targetX,3)]);
            for(int z=1;z<13;z++)stage.Cells[10,z]=CellDef.Pillar;
            var f=new Fixture(stage,2,difficulty:difficulty);
            f.Session.AiTestAddHuman("cpu-1",1);f.Session.AiTestPosition("cpu-1",targetX,3.5f);f.Step(61);
            var bot=f.Session.AiTestPlayers.First(p=>p.Id=="cpu-0");
            var target=f.Session.AiTestPlayers.First(p=>p.Id=="cpu-1");
            bool crossed=false,pressure=false;
            var soft=new SoftBlockGrid(stage.Width,stage.Height);var known=new HashSet<string>();
            for(int tick=0;tick<750;tick++)
            {
                target.InvincibleTimer=2;f.Step();crossed|=bot.X>11;
                pressure|=f.Session.AiTestBombs.Any(b=>PressureBombs.NewlyGrounded(b,bot.Id,known)&&BlastGeometry.Contains(stage,soft,b.X,b.Tier,b.Z,b.BlastRadius,target.X,target.Y,target.Z,b.IsRed));
                if(pressure)break;
            }
            Console.WriteLine($"detour {difficulty} target x={targetX}: crossed={crossed} pressure={pressure} alive={bot.Alive} end=({bot.X:F2},{bot.Z:F2})");
            if(mustCross&&!crossed||!pressure||!bot.Alive)failures.Add(difficulty+(mustCross?" CPU must take a long wall detour to a rival beyond throw reach and threaten it within 25 seconds":" CPU must threaten a rival behind a long wall within 25 seconds"));
            checks++;
        }
        foreach(string difficulty in new[]{"easy","medium","hard"})
        {
            var stage=Fixture.Flat(19,13,[(2,5),(15,5)]);
            var f=new Fixture(stage,2,difficulty:difficulty);
            f.Session.AiTestAddHuman("cpu-1",1);f.Session.AiTestPosition("cpu-1",15.5f,5.5f);f.Step(61);
            for(int z=1;z<stage.Height-1;z++)f.Session.AiTestSetSoft(9,z,true);
            var bot=f.Session.AiTestPlayers.First(p=>p.Id=="cpu-0");
            var target=f.Session.AiTestPlayers.First(p=>p.Id=="cpu-1");
            bool crossed=false;
            for(int tick=0;tick<900;tick++)
            {
                target.InvincibleTimer=2;f.Step();crossed|=bot.X>10;
                if(crossed)break;
            }
            Console.WriteLine($"breach {difficulty}: crossed={crossed} alive={bot.Alive} end=({bot.X:F2},{bot.Z:F2})");
            if(!crossed||!bot.Alive)failures.Add(difficulty+" CPU must clear blocking cover and advance instead of circling it after its engagement deadline");
            checks++;
        }
        var chain=new Fixture(Fixture.Flat(spawns:[(3,5),(7,5)]),2);
        chain.Session.AiTestPosition("cpu-0",3.5f,5.5f);chain.Session.AiTestPosition("cpu-1",7.5f,5.5f);
        chain.Session.AiTestAddBomb(new BlastBomb{Id="remote",OwnerId="cpu-0",IsRemote=true,X=6.5f,Z=5.5f,CellX=6,CellZ=5});
        chain.Session.AiTestAddBomb(new BlastBomb{Id="chain",OwnerId="cpu-1",X=4.8f,Z=5.5f,CellX=4,CellZ=5,FuseTimer=2.5f});
        if(chain.Session.AiTestRemoteOpportunity("cpu-0"))failures.Add("CPU must refuse a remote attack whose visible chain reaches its owner");
        chain.Session.AiTestPosition("cpu-0",2.5f,5.5f);
        if(!chain.Session.AiTestRemoteOpportunity("cpu-0"))failures.Add("CPU must retain a useful remote chain attack after its owner reaches safety");
        if(failures.Count>0)throw new Exception(string.Join("; ",failures));
        Console.WriteLine("PASS remote trigger rejects a lethal visible chain outside its direct blast");checks++;
        checks+=RemoteCoverChain();
        checks+=TeamThrowTargets();
        checks+=LeadThrow();
        checks+=RunningInterception();
        checks+=GlassInterception();
        Console.WriteLine($"PASS {checks} proactive tactics checks");return checks;
    }

    private static int RunningInterception()
    {
        foreach(var (level,followUp,shortFuse,expectDrop) in new[]{
            ("medium",false,false,true),("medium",true,false,false),("hard",true,false,true),("medium",false,true,false)})
        {
            var f=new Fixture(Fixture.Flat(spawns:[(5,5),(5,6)]),2,difficulty:level);
            f.Session.AiTestAddHuman("cpu-1",1);
            f.Session.AiTestPosition("cpu-1",5.38f,6.6f);
            f.Step(60);
            var bot=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-0");
            var runner=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-1");
            // Build a visible eastbound run before the CPU gets a free slot.
            bot.BombCapacity=0;
            for(int i=0;i<6;i++)
            {
                f.Session.AiTestPosition(bot.Id,5.5f,5.5f);
                bot.BotThinkTimer=0;
                runner.Input=new(1,0,false,false,false);
                f.Step();
            }
            bot.BombCapacity=2;
            bot.InvincibleTimer=0;
            bot.BotThinkTimer=0;
            bot.FacingX=1;bot.FacingZ=0;
            f.Session.AiTestPosition(bot.Id,6.1f,5.5f);
            // The original blast misses the bot. Its chain can reach the
            // east-facing drop before the bot gets its first retreat step.
            var fuse=new BlastBomb{Id="nearby",OwnerId=followUp?bot.Id:runner.Id,X=8,Z=5.5f,CellX=8,CellZ=5,FuseTimer=shortFuse?.02f:2.5f};
            f.Session.AiTestAddBomb(fuse);
            if(followUp)bot.ActiveBombs=1;
            f.Step();
            bool dropped=f.Session.AiTestBombs.Any(b=>b!=fuse&&b.OwnerId==bot.Id)||f.Session.AiTestHazards.Any(h=>h.OwnerId==bot.Id);
            Console.WriteLine($"{level} crossing: followUp={followUp}, shortFuse={shortFuse}, dropped={dropped}, alive={bot.Alive}, runner=({runner.X},{runner.Z})");
            if(fuse.Exploded!=shortFuse||dropped!=expectDrop||!bot.Alive)throw new Exception("CPU must distinguish a safe running interception from an immediate chain and reserve follow-ups for Hard");
        }
        return 4;
    }

    private static int GlassInterception()
    {
        // A neutral tap coasts before placement. The stationary drop at
        // x=10.15 clears the chain, but a sliding drop at x=10.23 does not.
        foreach(float slide in new[]{0f,2.4f})
        {
            var f=new Fixture(BlastStages.Get(BlastStages.LostAtSea),2,difficulty:"medium");
            f.Session.AiTestAddHuman("cpu-1",1);
            f.Step(60);
            var bot=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-0");
            var runner=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-1");
            for(int x=8;x<=13;x++)for(int z=8;z<=13;z++)f.Session.AiTestSetSoft(x,z,false);
            f.Session.AiTestPosition(runner.Id,9.4f,11.6f);
            runner.SlideVX=4.5f;
            bot.BombCapacity=0;
            for(int i=0;i<6;i++)
            {
                f.Session.AiTestPosition(bot.Id,9.5f,10.5f);
                bot.BotThinkTimer=0;
                runner.Input=new(1,0,false,false,false);
                f.Step();
            }
            f.Session.AiTestPosition(bot.Id,9.97f,10.5f);
            bot.BombCapacity=2;bot.InvincibleTimer=0;bot.BotThinkTimer=0;
            bot.FacingX=1;bot.FacingZ=0;bot.SlideVX=slide;bot.SlideVZ=0;
            var fuse=new BlastBomb{Id="glass",OwnerId=runner.Id,X=12,Z=10.5f,CellX=12,CellZ=10,FuseTimer=.02f};
            f.Session.AiTestAddBomb(fuse);
            f.Step();
            bool dropped=f.Session.AiTestBombs.Any(b=>b.OwnerId==bot.Id)||f.Session.AiTestHazards.Any(h=>h.OwnerId==bot.Id);
            Console.WriteLine($"glass interception: slide={slide}, x={bot.X}, dropped={dropped}, alive={bot.Alive}");
            if(!fuse.Exploded||!bot.Alive||dropped!=(slide==0))throw new Exception("CPU must account for movement before the glass drop");
        }
        return 2;
    }

    private static int LeadThrow()
    {
        foreach(bool dodge in new[]{false,true})
        {
            var stage=Fixture.Flat(23,23,[(8,6),(12,6)]);
            for(int z=1;z<19;z++)stage.Cells[10,z]=CellDef.Pillar;
            var f=new Fixture(stage,2,difficulty:"hard");
            f.Session.AiTestAddHuman("cpu-1",1);
            f.Session.AiTestPosition("cpu-1",12.5f,6.5f);
            var human=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-1");
            BlastBomb? lob=null;
            bool released=false,hit=false;
            for(int tick=0;tick<240;tick++)
            {
                if(lob is not null)human.Input=new(0,dodge&&released?-.5f:.5f,false,false,false);
                f.Step();
                lob??=f.Session.AiTestBombs.FirstOrDefault(b=>b.State==BombState.Carried);
                if(lob is null)continue;
                released|=lob.State==BombState.Flying;
                hit|=lob.HeadImpactPlayerId==human.Id;
                if(released&&lob.State==BombState.Resting)break;
            }
            Console.WriteLine($"Hard throw at walking rival: dodge={dodge} released={released} hit={hit} landing={lob?.Z} player={human.Z}");
            if(!released||lob?.State!=BombState.Resting||hit==dodge)throw new Exception("Hard should lead a steady walker but miss a reversal after release");
        }
        return 2;
    }

    private static int TeamThrowTargets()
    {
        // The same visible player across the wall changes sides. The third seat
        // keeps both teams in the round and is too far away to attract a throw.
        foreach(bool ally in new[]{false,true})
        {
            var stage=Fixture.Flat(25,17,[(8,3),(12,3),(21,12)]);
            for(int z=1;z<13;z++)stage.Cells[10,z]=CellDef.Pillar;
            var teams=new TeamRules {Enabled=true,TeamAttack=true}
                .WithSeat(0,BattleTeam.Red).WithSeat(1,ally?BattleTeam.Red:BattleTeam.Blue).WithSeat(2,BattleTeam.Blue);
            var f=new Fixture(stage,3,difficulty:"hard",teams:teams);
            f.Session.AiTestAddHuman("cpu-1",1);
            f.Session.AiTestPosition("cpu-1",12.5f,3.5f);
            f.Session.AiTestAddHuman("cpu-2",2);
            f.Session.AiTestPosition("cpu-2",21.5f,12.5f);
            bool threw=false;
            for(int tick=0;tick<180;tick++)
            {
                f.Step();
                threw|=f.Session.AiTestBombs.Any(b=>b.OwnerId=="cpu-0"&&b.State==BombState.Flying);
            }
            if(threw==ally)throw new Exception($"Team Battle throw across wall: ally={ally}, threw={threw}");
        }
        Console.WriteLine("PASS Hard CPU lobs across cover only at the rival with Team Attack on");
        return 2;
    }

    private static int RemoteCoverChain()
    {
        foreach(bool hardCover in new[]{false,true})
        {
            var stage=Fixture.Flat();if(hardCover)stage.Cells[6,6]=CellDef.Pillar;
            var f=new Fixture(stage,2);
            f.Session.AiTestAddHuman("cpu-0",0);f.Session.AiTestAddHuman("cpu-1",1);f.Step(61);
            f.Session.AiTestPosition("cpu-0",6.5f,7.5f);f.Session.AiTestPosition("cpu-1",4,5.5f);
            var owner=f.Session.AiTestPlayers.Single(p=>p.Id=="cpu-0");
            owner.HasRemote=true;owner.InvincibleTimer=0;
            if(!hardCover)f.Session.AiTestSetSoft(6,6,true);
            var remote=new BlastBomb{Id="cover-remote",OwnerId=owner.Id,IsRemote=true,X=5,Z=5.5f,CellX=5,CellZ=5,FireLevel=2};
            var chained=new BlastBomb{Id="cover-chain",OwnerId="cpu-1",X=6.5f,Z=5.5f,CellX=6,CellZ=5,FireLevel=2,FuseTimer=2.5f};
            f.Session.AiTestAddBomb(remote);f.Session.AiTestAddBomb(chained);
            bool approved=f.Session.AiTestRemoteOpportunity(owner.Id);
            // Declared authority fixture: execute the candidate remote command even
            // when rejected, to prove that the cover really disappears before the chain.
            owner.Input=new InputState(0,0,false,false,true);f.Step();
            if(!remote.Exploded||!chained.Exploded)
                throw new Exception("Remote and chained bomb must both detonate on the command tick");
            f.Step(4); // The chain detonates immediately, but its fireball takes time to reach the owner.
            Console.WriteLine($"remote cover chain: hard={hardCover}, approved={approved}, remote={remote.Exploded}, chain={chained.Exploded}, ownerAlive={owner.Alive}");
            if(owner.Alive!=hardCover)
                throw new Exception("Remote cover fixture must kill through destroyed cover and retain protection behind permanent terrain");
            if(approved!=hardCover)throw new Exception("CPU must reject a remote chain through destroyed soft cover while retaining safe attacks behind permanent terrain");
        }
        Console.WriteLine("PASS remote forecast handles destroyed cover and permanent terrain in actual chains");return 2;
    }
}
