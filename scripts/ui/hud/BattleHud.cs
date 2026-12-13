using Godot;
using Bomber.Client.Controls;
using System.Text.Json;
using BlastCircuit.InputDevices;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.State;
namespace BlastCircuit.UI.Hud;

/// <summary>Fuse clock flanked by participant tokens; game state remains owned by the session.</summary>
public partial class BattleHud : Control
{
    public event Action? LeaveRequested;
    public event Action? RestartRequested;
    private Button _restart=null!;
    public bool Practice {get;set;}
    internal string? ForgeTitle {get;set;}
    private HBoxContainer _leftTeam=null!,_rightTeam=null!;
    private FuseClock _clock=null!;
    private Label _phase=null!,_phaseDetail=null!,_connection=null!,_recovery=null!;
    private PanelContainer _hint=null!;
    private PromptBar _controls=null!;
    private TouchControls? _touch;
    private Control _escapeHint=null!;
    private readonly Dictionary<int,PlayerToken> _tokens=[];
    private string _signature="";
    private bool _connectionWarning,_latchedBombCarry;
    private float _hurryAge,_bannerAge;
    private RoundPhase? _roundPhase;
    private int _winsTarget=2;
    private float _roundSeconds;
    public override void _Ready()
    {
        Theme=ArcadeTheme.Create();MouseFilter=MouseFilterEnum.Ignore;SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _clock=new FuseClock {AnchorLeft=.5f,AnchorRight=.5f,OffsetLeft=-112,OffsetRight=112,OffsetTop=6,OffsetBottom=112};AddChild(_clock);
        _leftTeam=new HBoxContainer {AnchorLeft=.5f,AnchorRight=.5f,OffsetLeft=-720,OffsetRight=-120,OffsetTop=10,OffsetBottom=110,Alignment=BoxContainer.AlignmentMode.End,MouseFilter=MouseFilterEnum.Ignore};
        _rightTeam=new HBoxContainer {AnchorLeft=.5f,AnchorRight=.5f,OffsetLeft=120,OffsetRight=720,OffsetTop=10,OffsetBottom=110,Alignment=BoxContainer.AlignmentMode.Begin,MouseFilter=MouseFilterEnum.Ignore};
        foreach(var team in new[]{_leftTeam,_rightTeam}){team.AddThemeConstantOverride("separation",8);AddChild(team);}
        _phase=new Label {Name="RoundAnnouncement",AnchorLeft=.1f,AnchorRight=.9f,OffsetTop=150,OffsetBottom=240,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
        _phase.AddThemeFontOverride("font",ArcadeTheme.Display);_phase.AddThemeFontSizeOverride("font_size",60);_phase.AddThemeColorOverride("font_color",ArcadeTheme.Gold);
        _phase.AddThemeColorOverride("font_outline_color",ArcadeTheme.Ink);_phase.AddThemeConstantOverride("outline_size",14);
        _phase.AddThemeColorOverride("font_shadow_color",ArcadeTheme.Ink);_phase.AddThemeConstantOverride("shadow_outline_size",14);_phase.AddThemeConstantOverride("shadow_offset_y",7);_phase.AddThemeConstantOverride("shadow_offset_x",0);
        AddChild(_phase);
        _phaseDetail=new Label {Name="RoundAnnouncementDetail",AnchorLeft=.1f,AnchorRight=.9f,OffsetTop=236,OffsetBottom=272,HorizontalAlignment=HorizontalAlignment.Center,ClipText=true,TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis};
        _phaseDetail.AddThemeFontSizeOverride("font_size",24);_phaseDetail.AddThemeConstantOverride("outline_size",7);_phaseDetail.AddThemeColorOverride("font_outline_color",ArcadeTheme.Ink);AddChild(_phaseDetail);
        _hint=new PanelContainer {AnchorLeft=.5f,AnchorRight=.5f,AnchorTop=1,AnchorBottom=1,OffsetLeft=-560,OffsetRight=560,OffsetTop=-116,OffsetBottom=-76,GrowHorizontal=GrowDirection.Both,MouseFilter=MouseFilterEnum.Ignore};
        var hintStyle=ArcadeTheme.Panel(new Color(ArcadeTheme.Night,.86f),new Color("4a403c"),2,20,0);hintStyle.ContentMarginLeft=hintStyle.ContentMarginRight=20;hintStyle.ContentMarginTop=5;hintStyle.ContentMarginBottom=7;
        _hint.AddThemeStyleboxOverride("panel",new StyleBoxEmpty());AddChild(_hint);
        var hintCenter=new CenterContainer {MouseFilter=MouseFilterEnum.Ignore};_hint.AddChild(hintCenter);
        var hintPlate=new PanelContainer {MouseFilter=MouseFilterEnum.Ignore};hintPlate.AddThemeStyleboxOverride("panel",hintStyle);hintCenter.AddChild(hintPlate);
        _recovery=ArcadeTheme.Text(hintPlate,"",18,ArcadeTheme.Gold);_recovery.HorizontalAlignment=HorizontalAlignment.Center;
        var footer=new PanelContainer {AnchorTop=1,AnchorBottom=1,AnchorRight=1,OffsetLeft=24,OffsetRight=-24,OffsetTop=-66,OffsetBottom=-12};
        // Snow, sea foam and bright stone can sit directly beneath these small
        // labels. Keep their existing layout on a quiet translucent ink backing.
        var footerStyle=new StyleBoxFlat {BgColor=new Color(ArcadeTheme.Ink,.72f),CornerRadiusTopLeft=12,CornerRadiusTopRight=12,CornerRadiusBottomLeft=12,CornerRadiusBottomRight=12,
            ContentMarginLeft=8,ContentMarginRight=8,ContentMarginTop=6,ContentMarginBottom=6};
        footer.AddThemeStyleboxOverride("panel",footerStyle);AddChild(footer);
        var row=ArcadeTheme.Row(footer,18);_connection=ArcadeTheme.Text(row,"Local battle",15,ArcadeTheme.Muted);_connection.Name="ConnectionStatus";_connection.SizeFlagsHorizontal=SizeFlags.ExpandFill;_connection.VerticalAlignment=VerticalAlignment.Center;_connection.ClipText=true;_connection.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        _controls=new PromptBar {KeySize=13};row.AddChild(_controls);
        _restart=ArcadeTheme.Quiet(ArcadeTheme.Button(row,"Reset practice",()=>RestartRequested?.Invoke()));_restart.Visible=false;
        var escape=new HBoxContainer {MouseFilter=MouseFilterEnum.Ignore};escape.AddThemeConstantOverride("separation",0);row.AddChild(escape);
        if(OS.HasFeature("ios"))
        {
            _touch=new TouchControls();AddChild(_touch);
            _leftTeam.AnchorLeft=0;_leftTeam.Alignment=BoxContainer.AlignmentMode.Begin;
            _rightTeam.AnchorRight=1;_rightTeam.Alignment=BoxContainer.AlignmentMode.End;
            void LayoutMobile()
            {
                var safe=DisplayServer.GetDisplaySafeArea();
                var pixels=GetWindow().Size;
                float scale=GetViewport().GetScreenTransform().X.Length();
                if(scale<=0||pixels.X<=0)return;
                // Keep the clock centered even when only one side has a cutout.
                float inset=safe.HasArea()?Math.Max(safe.Position.X,pixels.X-safe.End.X)/scale:0;
                float margin=Math.Max(24,inset);
                _leftTeam.OffsetLeft=margin;_rightTeam.OffsetRight=-margin;
                footer.OffsetLeft=margin;footer.OffsetRight=-margin;
                _touch.SetInset(margin);
            }
            Resized+=LayoutMobile;
            LayoutMobile();
            footer.OffsetTop=-100;footer.OffsetBottom=-46;
        }
        _escapeHint=PromptBar.Keycap("Esc",13);escape.AddChild(_escapeHint);
        UpdateControls();ControllerHub.Current.PromptChanged+=UpdateControls;
        var leave=ArcadeTheme.Quiet(ArcadeTheme.Button(escape,"Menu",()=>LeaveRequested?.Invoke()));
        foreach(var button in new[]{_restart,leave}){button.CustomMinimumSize=new(0,40);button.AddThemeFontSizeOverride("font_size",15);button.FocusMode=FocusModeEnum.None;}
    }
    private void UpdateControls()
    {
        var hub=ControllerHub.Current;
        _controls.Visible=_escapeHint.Visible=!hub.TouchMode;
        _controls.SetPrompt(ControlPrompts.Actions(hub.ActiveFamily,hub.ActiveKeyboardSeat,_latchedBombCarry));
    }
    public override void _ExitTree(){ControllerHub.Current.PromptChanged-=UpdateControls;}
    /// <summary>Round length and win target arrive with each stage snapshot.</summary>
    public void Stage(JsonElement stage,bool latchedBombCarry)
    {
        _latchedBombCarry=latchedBombCarry;UpdateControls();
        if(stage.TryGetProperty("winsTarget",out var wins))_winsTarget=wins.GetInt32();
        if(stage.TryGetProperty("roundSeconds",out var seconds))_roundSeconds=seconds.GetSingle();
    }
    public void State(JsonElement state, string? onlinePlayerId)
    {
        var players=state.GetProperty("players").EnumerateArray().OrderBy(p=>p.GetProperty("slot").GetInt32()).ToArray();
        bool tally=state.TryGetProperty("tally",out var tallyState);
        int tallyTarget=tally?tallyState.GetProperty("target").GetInt32():0;
        var tallyScores=tally?tallyState.GetProperty("scores").EnumerateArray().ToDictionary(s=>s.GetProperty("slot").GetInt32()):null;
        var signature=string.Join(',',players.Select(p=>p.GetProperty("slot").GetInt32()));
        if(signature!=_signature){_signature=signature;BuildTokens(players);}
        foreach(var p in players)
        {
            var slot=p.GetProperty("slot").GetInt32();if(!_tokens.TryGetValue(slot,out var token))continue;
            var alive=p.GetProperty("alive").GetBoolean();var ghost=p.GetProperty("ghost").GetBoolean();
            bool held=p.TryGetProperty("carriedBy",out var carrier)&&carrier.ValueKind==JsonValueKind.String;
            int appearance=p.TryGetProperty("appearance",out var suit)?suit.GetInt32():slot;
            token.Suit=BlastCircuit.Rendering.ArtMaterials.PlayerColors[Math.Clamp(appearance,0,7)];
            token.Team=TeamIdentity.Read(p);
            token.Tag=PlayerNames.Display(p.GetProperty("name").GetString(),slot);
            token.PlayerName=p.GetProperty("bot").GetBoolean()?"CPU":"";
            if(p.TryGetProperty("statusEffect",out var status)&&status.GetString() is {} effect&&effect!="none")token.PlayerName=$"{effect} {Math.Ceiling(p.GetProperty("statusRemaining").GetSingle())}s";
            token.Status=ghost?TokenStatus.Ghost:!alive?TokenStatus.Out:held?TokenStatus.Held:p.GetProperty("stunned").GetBoolean()?TokenStatus.Dizzy:TokenStatus.Alive;
            token.Bombs=Math.Max(0,p.GetProperty("bombs").GetInt32()-Bomber.Game.Simulation.Rules.PowerUpRules.StartingBombs);token.Fire=Math.Max(0,p.GetProperty("fire").GetInt32()-1);
            token.Red=p.GetProperty("red").GetBoolean();token.Remote=p.GetProperty("remote").GetBoolean();token.Heart=p.GetProperty("heart").GetBoolean();
            token.BombType=p.TryGetProperty("bombType",out var type)?type.GetString()!:"normal";
            token.Focus=p.TryGetProperty("ability",out var ability)&&ability.GetString()=="focus";
            token.WinTarget=_winsTarget;token.Wins=p.GetProperty("wins").GetInt32();
            var score=tallyScores?.GetValueOrDefault(slot)??default;
            token.TallyTarget=tallyTarget;
            token.TallyPoints=score.ValueKind==JsonValueKind.Object?score.GetProperty("points").GetInt32():0;
            token.RespawnSeconds=score.ValueKind==JsonValueKind.Object?(int)Math.Ceiling(score.GetProperty("respawnSeconds").GetSingle()):0;
            token.Refresh();
        }
        var phase=(RoundPhase)state.GetProperty("phase").GetInt32();
        int round=state.GetProperty("round").GetInt32();
        if(phase!=_roundPhase){_hurryAge=0;_bannerAge=0;_roundPhase=phase;}
        bool hurry=phase==RoundPhase.Hurry;
        bool flood=state.TryGetProperty("hurryMode",out var mode)&&mode.GetString()=="water";
        int waterDelay=state.TryGetProperty("waterStartsIn",out var delay)?(int)Math.Ceiling(delay.GetSingle()):0;
        bool meteors=state.TryGetProperty("hurryMode",out var hazardMode)&&hazardMode.GetString()=="meteors";
        bool avalanche=state.TryGetProperty("hurryMode",out var snowMode)&&snowMode.GetString()=="avalanche";
        bool surge=state.TryGetProperty("hurryMode",out var waveMode)&&waveMode.GetString()=="sea-surge";
        _clock.Caption=tally?$"First to {tallyTarget}":Practice?"Practice":hurry&&flood?(waterDelay>0?$"Flood in {waterDelay}":"Water rising"):hurry&&meteors?"Fireballs falling":hurry&&avalanche?"Avalanche closing":hurry&&surge?"Beacon blasts":"Round "+round;
        // Accepted outcome, rather than score order: the leader may have lost this round.
        var ending=state.GetProperty("events").EnumerateArray().LastOrDefault(e=>e.GetProperty("round").GetInt32()==round&&e.GetProperty("kind").GetString()=="round-over");
        string? winnerId=ending.ValueKind==JsonValueKind.Object?ending.GetProperty("playerId").GetString():null;
        string? reason=ending.ValueKind==JsonValueKind.Object?ending.GetProperty("reason").GetString():null;
        _clock.Infinite=Practice;
        _clock.SetCountdown(round,phase,state.GetProperty("timeLeft").GetSingle(),_roundSeconds,timedOut:reason is "time_up" or "score_time" or "score_draw");
        var winner=players.FirstOrDefault(p=>p.GetProperty("id").GetString()==winnerId);
        var winningTeam=TeamIdentity.Read(ending);
        string banner=phase switch{RoundPhase.Ready=>"Get Ready!",RoundPhase.Hurry when _hurryAge<3=>"Hurry Up!",RoundPhase.Over when reason=="time_up"=>"Time's Up!",RoundPhase.Over when winnerId is null&&winningTeam==BattleTeam.None=>"Draw!",RoundPhase.Over=>"Game!",_=>""};
        _phase.Text=banner;_phase.AddThemeColorOverride("font_color",hurry?ArcadeTheme.Red:ArcadeTheme.Gold);
        _phaseDetail.Text=hurry&&_hurryAge<3&&flood?"Get to high ground":hurry&&_hurryAge<3&&avalanche?"Move away from the side walls":"";
        if(phase==RoundPhase.Over)
            _phaseDetail.Text=winningTeam != BattleTeam.None
                ? $"{winningTeam} Team wins the {(ending.TryGetProperty("matchWon",out var matchWon) && matchWon.ValueKind==JsonValueKind.True?"match":"round")}!"
                : winner.ValueKind==JsonValueKind.Object
                ? $"{PlayerNames.Display(winner.GetProperty("name").GetString(),winner.GetProperty("slot").GetInt32())} wins the {(tally||winner.GetProperty("wins").GetInt32()>=_winsTarget?"match":"round")}!"
                : reason=="score_draw"?"Even scores at the time limit":reason=="time_up"?"Draw · No point awarded":"No survivors · No point awarded";
        if (phase == RoundPhase.Over && winningTeam != BattleTeam.None) _phaseDetail.AddThemeColorOverride("font_color", TeamIdentity.Color(winningTeam));
        else _phaseDetail.RemoveThemeColorOverride("font_color");
        _recovery.Text=phase==RoundPhase.Over?"":Hint(state,players,onlinePlayerId);_hint.Visible=_recovery.Text.Length>0;
    }
    private static string Hint(JsonElement state,JsonElement[] players,string? onlinePlayerId)
    {
        var recovering=players.Where(p=>p.GetProperty("alive").GetBoolean()&&!p.GetProperty("ghost").GetBoolean()&&p.GetProperty("stunned").GetBoolean()).ToArray();
        if(recovering.Length>0)return string.Join(", ",recovering.Select(p=>Bomber.Game.Matches.PlayerNames.Display(p.GetProperty("name").GetString(),p.GetProperty("slot").GetInt32())))+" dizzy · wiggle the stick and tap buttons";
        var family=ControllerHub.Current.ActiveFamily;
        string ghostHint="";
        foreach(var p in players.Where(p=>!p.GetProperty("bot").GetBoolean()&&p.GetProperty("alive").GetBoolean()))
        {
            int seat=p.GetProperty("slot").GetInt32();
            bool ghost=p.GetProperty("ghost").GetBoolean();
            if(ghost && onlinePlayerId is not null && p.GetProperty("id").GetString()!=onlinePlayerId)continue;
            // Keyboard hints name the seat's own keys; a gamepad hint names the active pad family's buttons.
            var scheme=ControlPrompts.Scheme(family,ghost&&onlinePlayerId is not null?0:seat);bool keys=family==ControllerFamily.Keyboard;
            string primary=ControlPrompts.Names(scheme,BindingAction.Bomb,seat==1&&keys?1:2);
            string who=Bomber.Game.Matches.PlayerNames.Display(p.GetProperty("name").GetString(),seat);
            if (ghost)
            {
                if (ghostHint.Length==0 && p.TryGetProperty("latchedTo", out var host) && host.ValueKind == JsonValueKind.String)
                    ghostHint=$"{who} · Pull with {ControlPrompts.Move(scheme)} · Let go with {PromptBar.Spoken(primary)}";
                continue;
            }
            if(p.GetProperty("carrying").GetString()=="bomb")
            {
                bool latched=p.TryGetProperty("latchedBombCarry",out var mode)&&mode.GetBoolean();
                bool primaryPickup=p.TryGetProperty("carryFromPrimary",out var primaryCarry)&&primaryCarry.GetBoolean();
                string carry=PromptBar.Spoken(ControlPrompts.Names(scheme,BindingAction.Carry,seat==1&&keys?1:2));
                string primaryButton=PromptBar.Spoken(primary);
                string release=latched?$"{primaryButton} throws":primaryPickup?$"{carry} throws":$"release {carry} to throw";
                string pump=latched?carry:primaryButton;
                var held=state.GetProperty("bombs").EnumerateArray().FirstOrDefault(b=>b.TryGetProperty("carrierId",out var id)&&id.GetString()==p.GetProperty("id").GetString());
                if(held.ValueKind!=JsonValueKind.Undefined&&held.TryGetProperty("charging",out var charging)&&charging.GetBoolean())
                    return $"{who} · charge {held.GetProperty("pumps").GetInt32()+1}/3 · {held.GetProperty("charge").GetSingle():P0} · {release}";
                string pointer=ControlPrompts.Pointer(scheme);
                string aim=pointer.Length==0?"":$" · aim with {pointer}";
                return $"{who} · {pump} pumps{aim} · {release}";
            }
            if(state.GetProperty("bombs").EnumerateArray().Any(b=>b.GetProperty("remote").GetBoolean()&&b.GetProperty("ownerId").GetString()==p.GetProperty("id").GetString()))
            {
                string remote=ControlPrompts.Names(scheme,BindingAction.Remote,2);
                return $"{who} · {PromptBar.Spoken(remote)} detonates remote bombs";
            }
        }
        return ghostHint;
    }
    private void BuildTokens(JsonElement[] players)
    {
        foreach(var team in new[]{_leftTeam,_rightTeam})foreach(var child in team.GetChildren()){team.RemoveChild(child);child.QueueFree();}
        _tokens.Clear();
        int leftCount=(players.Length+1)/2;
        for(int i=0;i<players.Length;i++)
        {
            int slot=players[i].GetProperty("slot").GetInt32();
            var token=new PlayerToken {Suit=ArcadeTheme.Players[slot%8]};(i<leftCount?_leftTeam:_rightTeam).AddChild(token);_tokens[slot]=token;
        }
    }
    public void Connection(string status,string? code,bool practice)
    {
        _restart.Visible=practice;
        _connection.Text=ForgeTitle??((practice?"Practice, ":"")+status+(code is null?"":", room "+code));
        bool warning=status.StartsWith("Connection interrupted",StringComparison.Ordinal)||status.StartsWith("Connection unstable",StringComparison.Ordinal)||status.StartsWith("Reconnecting",StringComparison.Ordinal);
        if(warning!=_connectionWarning)
        {_connectionWarning=warning;_connection.AddThemeColorOverride("font_color",warning?ArcadeTheme.Gold:ArcadeTheme.Muted);}
    }
    public override void _Process(double delta)
    {
        if(_roundPhase==RoundPhase.Hurry)_hurryAge+=(float)delta;
        _bannerAge+=(float)delta;
        _clock.PivotOffset=_clock.Size/2;
        _clock.Scale=Vector2.One*(_roundPhase==RoundPhase.Hurry?1+Mathf.Sin(_hurryAge*8)*.035f:1);
        // The banner slams in once per phase change rather than breathing constantly.
        _phase.PivotOffset=_phase.Size/2;
        float slam=Mathf.Clamp(_bannerAge/.28f,0,1);
        _phase.Scale=Vector2.One*(1+(1-slam)*(1-slam)*.6f);
        _phase.Modulate=new Color(1,1,1,Mathf.Clamp(_bannerAge/.12f,0,1));
    }
    public void Reset(){_signature="";_hurryAge=0;_roundPhase=null;_roundSeconds=0;ForgeTitle=null;_clock.ResetCountdown();}
}

public enum TokenStatus {Alive,Dizzy,Held,Ghost,Out}
