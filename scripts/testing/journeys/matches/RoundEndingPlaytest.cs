using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using BlastCircuit.Arena.Models;
using BlastCircuit.UI.Hud;
using System.Text.Json;
namespace BlastCircuit.Testing;

/// <summary>Ordinary bombs and timeout exercise the actual HUD, audio and result transition.</summary>
public partial class PlaytestDriver
{
    private async Task RoundEnding()
    {
        _root.StartLocal(new SessionSettings(Bots:0,Wins:2,Ghosts:false,SuddenDeath:false),2);
        Input(1,default);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"round announcement fixture reaches fight",150);
        await SelfBomb(false,"round-win");
        await WaitState(s=>s.GetProperty("round").GetInt32()==2,"nonfinal announcement advances to next round",150);
        Check(Announcement().Text=="Get Ready!"&&!Detail().Text.Contains("wins",StringComparison.Ordinal),"new round clears the previous winning announcement");
        await CheckGroundedForTwentyFrames("next-round Ready stays grounded without replaying the celebration");
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"second round reaches fight",150);
        await SelfBomb(true,"match-win");
        for(int i=0;i<150&&_root.ScreenName!="Results";i++)await Frames(1);
        Check(_root.ScreenName=="Results","final announcement eventually opens Results");
        Check((_root.FindChild("Standings",true,false) as Label)!.Text.Contains("2 WINS",StringComparison.Ordinal),"Results retains both winning points");
        await Capture("finish-match-results");
        var preview=_root.FindChild("WinnerPreview",true,false)!;
        var champion=preview.FindChildren("*","",true,false).OfType<BomberModel>().Single();
        int hops=0;bool planted=true,rootStayedOnDais=true;
        for(int i=0;i<110;i++)
        {
            await Frames(1);
            rootStayedOnDais&=champion.Position.IsZeroApprox();
            if(planted&&BootsLifted(champion))
            {
                hops++;
                planted=false;
                if(hops<=2)await Capture(hops==1?"finish-results-hop":"finish-results-next-hop",0);
            }
            if(!planted&&BootsPlanted(champion))
            {
                planted=true;
                if(hops==1)await Capture("finish-results-landing",0);
            }
        }
        Check(hops>=4&&rootStayedOnDais,$"Results keeps hopping from the same dais anchor ({hops} hops)");
        _root.Back();await Frames(3);

        _root.StartLocal(new SessionSettings(Bots:0,Wins:1,Ghosts:false,SuddenDeath:false),2);
        Input(1,default);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"draw fixture reaches fight",150);
        int wins=_root.BattleAudio.Counts.GetValueOrDefault("round-win"),draws=_root.BattleAudio.Counts.GetValueOrDefault("round-draw");
        Input(0,new PlayerInput(0,0,A:true));Input(1,new PlayerInput(0,0,A:true));await Frames(4);Input(0,default);Input(1,default);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==3,"simultaneous real bombs end in a draw",200);
        Check(Announcement().Text=="Draw!"&&Detail().Text=="No survivors · No point awarded","simultaneous deaths announce Draw without a winner");
        Check(_root.ScreenName=="Match"&&State.GetProperty("players").EnumerateArray().All(p=>p.GetProperty("wins").GetInt32()==0),"draw keeps arena visible and awards no point");
        Check(_root.BattleAudio.Counts.GetValueOrDefault("round-draw")==draws+1&&_root.BattleAudio.Counts.GetValueOrDefault("round-win")==wins,"draw plays its own cue once, without a victory fanfare");
        await Frames(12);await Capture("finish-no-survivors-draw");
        await WaitState(s=>s.GetProperty("round").GetInt32()==2,"draw restarts after its announcement",150);
        _root.Back();await Frames(3);

        _root.StartLocal(new SessionSettings(Bots:0,Wins:1,Ghosts:false,SuddenDeath:false,RoundSeconds:60),2);
        Input(1,default);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==0,"timed round shows Ready",150);
        var clock=_root.FindChildren("*","",true,false).OfType<FuseClock>().Single();
        Check(clock.Fuse==1&&clock.Time=="1:00"&&!clock.BurstVisible,"Ready starts with a full fuse for the configured minute");
        await Capture("fuse-clock-full",0);
        await WaitState(s=>s.GetProperty("timeLeft").GetSingle()<=30,"timed round reaches halfway",1100);
        CheckFuse("halfway");
        Check(Math.Abs(clock.Fuse-.5f)<.002f&&clock.Time=="0:30","thirty seconds leave half of the fuse and the matching digits");
        await Capture("fuse-clock-half",0);
        await WaitState(s=>s.GetProperty("timeLeft").GetSingle()<=1,"timed round reaches its final second",1000);
        CheckFuse("final second");
        Check(clock.Fuse>0&&clock.Fuse<=1f/60&&clock.Time=="0:01","a final sliver stays lit with one second remaining");
        await Capture("fuse-clock-last-second",0);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==3,"ordinary clock expiry reaches announcement",45);
        Check(clock.Fuse==0&&clock.Time=="0:00"&&clock.BurstVisible,"the HUD bomb bursts with the accepted timeout at zero");
        Check(Announcement().Text=="Time's Up!"&&Detail().Text=="Draw · No point awarded","timeout announces Time's Up and the draw");
        Check(_root.ScreenName=="Match"&&State.GetProperty("players").EnumerateArray().All(p=>p.GetProperty("alive").GetBoolean()&&p.GetProperty("wins").GetInt32()==0),"timeout keeps living players and unchanged scores in arena");
        Check(Presentation.GetProperty("explosions").GetArrayLength()==0,"the clock explosion does not create an arena blast");
        await CheckGroundedForTwentyFrames("timeout leaves both surviving bombers grounded without a victory hop","fuse-clock-burst");
        await Capture("finish-time-up-draw",0);
        int expiredSnapshots=_root.SnapshotCount;
        await Frames(24);
        Check(_root.SnapshotCount>expiredSnapshots&&clock.Time=="0:00"&&!clock.BurstVisible,"new timeout snapshots do not replay the burst");
        await Capture("fuse-clock-spent",0);
        await WaitState(s=>s.GetProperty("round").GetInt32()==2,"timeout resets for the next round",150);
        Check(clock.Fuse==1&&clock.Time=="1:00"&&!clock.BurstVisible,"next Ready restores an intact fuse after the blast");
        _root.Back();await Frames(3);

        _root.StartLocal(new SessionSettings(Bots:0),1,practice:true);
        await WaitState(s=>s.GetProperty("phase").GetInt32()==1,"untimed practice reaches fight",150);
        await Frames(30);
        Check(clock.Fuse==1&&clock.Time=="∞"&&!clock.BurstVisible,"practice keeps an unlit full fuse and an unlimited clock");
        _root.Back();await Frames(3);

        void CheckFuse(string sample)
        {
            float remaining=State.GetProperty("timeLeft").GetSingle();
            Check(State.GetProperty("phase").GetInt32()==1&&Math.Abs(clock.Fuse-remaining/60)<.0001f&&!clock.BurstVisible,
                $"fuse length matches the accepted round time at {sample}");
        }

        async Task CheckGroundedForTwentyFrames(string description,string? capture=null)
        {
            var actors=ArenaBombers().Where(model=>model.DisplayName.Length>0).ToArray();
            bool grounded=actors.Length==2;
            // The fixed 30 FPS journey observes the full takeoff and landing window.
            for(int frame=0;frame<20;frame++)
            {
                grounded&=actors.All(BootsPlanted);
                if(frame==2&&capture!=null)await Capture(capture,0);
                await Frames(1);
            }
            Check(grounded,description);
        }

        async Task SelfBomb(bool final,string label)
        {
            int cues=_root.BattleAudio.Counts.GetValueOrDefault("round-win");
            int blastEffects=BlastEffects();
            Input(0,new PlayerInput(0,0,A:true));await Frames(4);Input(0,default);
            await WaitState(s=>s.GetProperty("phase").GetInt32()==3,"real self-elimination reaches "+label,200);
            Check(BlastEffects()==blastEffects+1&&Presentation.GetProperty("explosions").GetArrayLength()==1,"deciding bomb starts one visible blast for "+label);
            Check(_root.ScreenName=="Match","finish stays in the arena before "+label+" results");
            var finishedClock=_root.FindChildren("*","",true,false).OfType<FuseClock>().Single();
            float remaining=State.GetProperty("timeLeft").GetSingle();
            float roundDuration=_root.LatestStage!.Value.GetProperty("roundSeconds").GetSingle();
            Check(remaining>0&&Math.Abs(finishedClock.Fuse-remaining/roundDuration)<.0001f&&!finishedClock.BurstVisible,
                "early finish keeps the exact remaining HUD fuse and does not detonate for "+label);
            var winner=State.GetProperty("players").EnumerateArray().Single(p=>p.GetProperty("alive").GetBoolean());
            var name=PlayerNames.Display(winner.GetProperty("name").GetString(),winner.GetProperty("slot").GetInt32());
            Check(Announcement().Text=="Game!"&&Detail().Text==$"{name} wins the {(final?"match":"round")}!","HUD names the accepted "+label+" winner");
            Check(_root.FindChildren("*","",true,false).OfType<BlastCircuit.UI.Hud.BattleHud>().Single().Visible,"finish HUD remains visible for "+label);
            var actor=ArenaBombers().Single(model=>model.DisplayName==name);
            var anchor=actor.Position;
            await Frames(3);
            Check(actor.WalkCompression>.08f&&BootsPlanted(actor),"winner crouches on planted boots for "+label);
            await Frames(8);
            Check(BootsLifted(actor)&&actor.Position.IsEqualApprox(anchor),"winner hops without moving the arena anchor for "+label);
            await Capture("finish-"+label,0);
            Input(1,new PlayerInput(1,0,A:true));
            await Frames(7);
            Check(actor.WalkCompression>.06f&&BootsPlanted(actor),"winner lands into a squash for "+label);
            await Capture("finish-"+label+"-after-blast",0);
            int moreHops=0;bool planted=true,sameAnchor=true;
            for(int frame=0;frame<45;frame++)
            {
                await Frames(1);
                sameAnchor&=actor.Position.IsEqualApprox(anchor);
                if(planted&&BootsLifted(actor))
                {
                    moreHops++;planted=false;
                    if(moreHops==1)await Capture("finish-"+label+"-next-hop",0);
                }
                if(BootsPlanted(actor))planted=true;
            }
            Input(1,default);
            Check(_root.ScreenName=="Match"&&State.GetProperty("phase").GetInt32()==3,"finish remains visible through the repeated hops for "+label);
            Check(moreHops>=2&&sameAnchor,$"arena winner keeps hopping at the same anchor for {label} ({moreHops} more hops)");
            Check(Math.Abs(finishedClock.Fuse-remaining/roundDuration)<.0001f&&!finishedClock.BurstVisible,
                "the frozen HUD fuse stays unchanged through the finish announcement for "+label);
            var still=State.GetProperty("players").EnumerateArray().Single(p=>p.GetProperty("id").GetString()==winner.GetProperty("id").GetString());
            Check(still.GetProperty("x").GetSingle()==winner.GetProperty("x").GetSingle()&&State.GetProperty("bombs").GetArrayLength()==0,"movement and bomb inputs cannot alter finished "+label);
            Check(_root.BattleAudio.Counts.GetValueOrDefault("round-win")==cues+1,"repeated finish snapshots play one fanfare for "+label);
            int played=BlastEffects()-blastEffects;
            Check(played==1&&Presentation.GetProperty("explosions").GetArrayLength()==0,$"deciding blast expires without replay during {label} (played {played} times)");
        }
        int BlastEffects()=>Presentation.GetProperty("effects").EnumerateObject()
            .Where(effect=>effect.Name.StartsWith("blast-",StringComparison.Ordinal)).Sum(effect=>effect.Value.GetInt32());
        IEnumerable<BomberModel> ArenaBombers()=>LightingArena.FindChildren("*","",true,false).OfType<BomberModel>()
            .Where(model=>model.IsVisibleInTree()&&!model.IsQueuedForDeletion());
        static bool BootsPlanted(BomberModel model)=>Mathf.Abs(model.LeftFootLift)<.055f&&Mathf.Abs(model.RightFootLift)<.055f;
        static bool BootsLifted(BomberModel model)=>model.LeftFootLift>.16f&&model.RightFootLift>.16f;
        Label Announcement()=>(Label)_root.FindChild("RoundAnnouncement",true,false)!;
        Label Detail()=>(Label)_root.FindChild("RoundAnnouncementDetail",true,false)!;
    }
}
