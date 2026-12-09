using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Online;
using Bomber.Game.Tutorial;
namespace BlastCircuit.UI.Menu;

/// <summary>Mode select, local roster, match setup and advanced-rule screens.</summary>
public partial class ArcadeMenu
{
    private void BuildModes()
    {
        var screen=Screen("Modes");
        // The wordmark is a tilted sticker, with a lit bomb hanging off "Blast" as its one moving part.
        var wordmark=new Control {Position=new(98,70),Rotation=-.045f,MouseFilter=MouseFilterEnum.Ignore};screen.AddChild(wordmark);
        var title=StudioTheme.Sticker(wordmark,"Blast\nCircuit",100);title.AddThemeConstantOverride("line_spacing",-30);
        float blastWidth=ArcadeTheme.Display.GetStringSize("Blast",HorizontalAlignment.Left,-1,100).X;
        wordmark.AddChild(new LitBomb {Position=new(blastWidth+8,-12),Size=new(116,116)});
        var menu=new VBoxContainer {Position=new(770,150),Size=new(580,560)};menu.AddThemeConstantOverride("separation",14);screen.AddChild(menu);
        var local=Mode(menu,"Local Battle","Up to eight bombers, one screen",()=>Navigation?.Invoke("Roster"),StudioTheme.Clay,PlaqueEmblem.Bomb);
        var online=Mode(menu,"Online Battle","Rooms, codes and quick play",()=>Navigation?.Invoke("Online"),StudioTheme.Teal,PlaqueEmblem.Globe);
        var tutorial=Mode(menu,"Tutorial",$"{TutorialCourse.Lessons.Count} short lessons",()=>Navigation?.Invoke("Tutorial"),StudioTheme.Slate,PlaqueEmblem.Star);
        var forge=Mode(menu,"Forge","Build arenas and make your own rules",()=>Navigation?.Invoke("Forge"),new Color("785274"),PlaqueEmblem.Star);forge.Name="OpenForge";
        // Secondary destinations share one row of small paper keys instead of a trailing list.
        var extras=StudioTheme.Row(menu,14);extras.Alignment=BoxContainer.AlignmentMode.Center;
        Button Extra(string text,string name,string page)
        {
            var button=StudioTheme.Button(extras,text,()=>Navigation?.Invoke(page));button.Name=name;
            button.CustomMinimumSize=new(150,50);button.AddThemeFontSizeOverride("font_size",17);return button;
        }
        var practice=Extra("Practice","OpenPractice","Practice");
        var controls=Extra("Controls","OpenControls","Controls");
        var settings=Extra("Settings","OpenSettings","Settings");
        var updates=StudioTheme.Button(extras,"",()=>Navigation?.Invoke("Updates"));
        updates.Name="OpenUpdates";updates.CustomMinimumSize=new(54,50);
        updates.AccessibilityName="Updates";updates.TooltipText="Updates";
        var glyph=new Control {MouseFilter=MouseFilterEnum.Ignore};
        updates.AddChild(glyph);glyph.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        glyph.Draw+=()=>ArcadeIcons.Download(glyph,glyph.Size*.5f,22);
        var badge=new PanelContainer {Name="UpdateBadge",Position=new(29,-9),Visible=false,MouseFilter=MouseFilterEnum.Ignore};
        var badgeStyle=StudioTheme.Panel(StudioTheme.Butter,StudioTheme.Ink,1,10,8);
        badgeStyle.ContentMarginTop=badgeStyle.ContentMarginBottom=2;
        badge.AddThemeStyleboxOverride("panel",badgeStyle);updates.AddChild(badge);
        StudioTheme.Text(badge,"NEW",13,StudioTheme.Ink).MouseFilter=MouseFilterEnum.Ignore;
        _updateBadge=badge;
        var quit=StudioTheme.Quiet(StudioTheme.Button(screen,"Quit",()=>Navigation?.Invoke("Quit")));quit.Name="OpenQuit";quit.Position=new(1215,62);quit.Size=new(140,48);
        RegisterNavigation("Modes",[quit],[practice,controls,settings,updates],[local,online,tutorial,forge]);
    }

    private void BuildControls()
    {
        var screen=Screen("Controls");var box=Card(screen,new(64,48),new(1312,760));
        var panel=new ControllerPanel();box.AddChild(panel);panel.BackRequested+=()=>BackRequested?.Invoke();
        panel.BindingsRequested+=()=>Navigation?.Invoke("Bindings");
        RegisterNavigation("Controls",Choices(panel),[]);
    }

    private void BuildBindings()
    {
        var screen=Screen("Bindings");var box=Card(screen,new(150,50),new(1140,770));
        _bindings=new BindingsPanel {SizeFlagsVertical=SizeFlags.ExpandFill};box.AddChild(_bindings);
        _bindings.BackRequested+=()=>BackRequested?.Invoke();
        _bindings.BindingsChanged+=()=>{SettingsChanged?.Invoke();UpdateInputFooter();};
        _bindings.SlotsChanged+=()=>{if(_screen=="Bindings")RefreshNavigation();};
        RegisterNavigation("Bindings",[_bindings.Profile],[_bindings.Reset,_bindings.Back],_bindings.SlotColumns);
    }
    internal BindingsPanel BindingsPage=>_bindings;

    private static ArcadeModeButton Mode(Node parent,string title,string subtitle,Action action,Color face,PlaqueEmblem emblem)
    {
        var button=new ArcadeModeButton {Text=title,Subtitle=subtitle,CustomMinimumSize=new(0,112),FaceColor=face,Emblem=emblem};
        button.Pressed+=action;parent.AddChild(button);return button;
    }

    private void BuildRoster()
    {
        var screen=Screen("Roster");var panel=new PanelContainer {Position=new(64,54),Size=new(1312,746)};panel.AddThemeStyleboxOverride("panel",StudioTheme.Panel(new Color(0,0,0,0),StudioTheme.Ink,0,0,12));screen.AddChild(panel);
        _localPlayers=new RosterSelection();panel.AddChild(_localPlayers);_localPlayers.DifficultyChanged+=level=>_difficulty.Select(level-1);_localPlayers.LivePose=_background.Pose;_localPlayers.LineupChanged+=(slot)=>_background.ConfigureRoster(_localPlayers.Roster,slot);_localPlayers.ContinueRequested+=()=>Navigation?.Invoke("Setup");_localPlayers.BackRequested+=()=>BackRequested?.Invoke();
        RegisterNavigation("Roster",[(Control)screen.FindChild("RosterBack",true,false)],[(Control)screen.FindChild("RosterContinue",true,false)],_localPlayers.FocusColumns);
    }

    public void ConfigureRosterSlot(int slot,RosterRole role,int appearance)=>_localPlayers.Configure(slot,role,appearance);

    private void BuildSetup()
    {
        var screen=Screen("Setup");
        _setupTitle=StudioTheme.Heading(screen,"Match Setup",46);_setupTitle.Position=new(80,52);
        var back=StudioTheme.Quiet(StudioTheme.Button(screen,"Back",()=>BackRequested?.Invoke()));back.Name="SetupBack";back.Position=new(1215,62);back.Size=new(140,48);
        // These native settings nodes remain the single source of truth for configure/API/harness callers.
        var state=new VBoxContainer {Name="SetupSettings",Visible=false};screen.AddChild(state);
        _stage=new OptionButton {Name="Stage"};foreach(var title in new[]{"Sunken Temple","Rock Garden","Up & Down","Top Rules","Blizzard Battle","Greedy Trap","Field of Grass","In the Gutter","Sea Sick","Lost at Sea"})_stage.AddItem(title);state.AddChild(_stage);
        _wins=new SpinBox {Name="Wins",MinValue=1,MaxValue=5,Value=2};state.AddChild(_wins);
        _bots=new SpinBox {Name="Bots",MinValue=0,MaxValue=7,Value=3};state.AddChild(_bots);
        _rounds=new SpinBox {Name="RoundSeconds",MinValue=60,MaxValue=300,Step=30,Value=120};state.AddChild(_rounds);
        _difficulty=new OptionButton {Name="Difficulty"};foreach(var title in new[]{"Easy","Medium","Hard"})_difficulty.AddItem(title);_difficulty.Select(1);state.AddChild(_difficulty);
        _sudden=new CheckButton {Name="SuddenDeath",ButtonPressed=true};state.AddChild(_sudden);
        _ghosts=new CheckButton {Name="Ghosts",ButtonPressed=true};state.AddChild(_ghosts);
        // The arena dial and its one-line pitch sit on a paper card under the turning miniature.
        var arena=Card(screen,new(64,612),new(660,160));arena.AddThemeConstantOverride("separation",4);
        _stageDial=new ArcadeRuleDial {Name="StageSelector",CustomMinimumSize=new(0,70),Caption="Arena",ValueWidth=300,ReadValue=()=>_stage.GetItemText(_stage.Selected),ChangeValue=direction=>{_stage.Select((_stage.Selected+direction+StageIds.Length)%StageIds.Length);UpdateStageDescription();RoomSettingsChanged?.Invoke();}};
        arena.AddChild(_stageDial);
        var pitch=Inset(arena,22);_stageDescription=StudioTheme.Text(pitch,"",16,StudioTheme.CreamSoft);
        _stage.ItemSelected+=_=>UpdateStageDescription();
        var rules=Card(screen,new(786,124),new(570,566));rules.AddThemeConstantOverride("separation",8);
        _rosterSummary=StudioTheme.Text(Inset(rules,22),"",16,StudioTheme.Muted);
        var rail=StudioTheme.Column(rules,2);
        Dial(rail,"Wins to victory",()=>((int)_wins.Value).ToString(),direction=>_wins.Value=Cycle((int)_wins.Value,direction,1,5));
        var roundTime=Dial(rail,"Normal + sudden",()=>_sudden.ButtonPressed?$@"{TimeSpan.FromSeconds(_rounds.Value-60):m\:ss} + 1:00":TimeSpan.FromSeconds(_rounds.Value).ToString(@"m\:ss"),direction=>_rounds.Value=Cycle((int)_rounds.Value,direction*30,60,300));
        roundTime.Name="Roundtime";_sudden.Toggled+=enabled=>roundTime.Caption=enabled?"Normal + sudden":"Round time";
        Dial(rail,"CPU level",()=>_difficulty.GetItemText(_difficulty.Selected),direction=>_difficulty.Select((_difficulty.Selected+direction+3)%3));
        var bots=Dial(rail,"CPU rivals",()=>((int)_bots.Value).ToString(),direction=>_bots.Value=Cycle((int)_bots.Value,direction,0,7));_hostBotBox=bots;
        Dial(rail,"Sudden death",()=>_sudden.ButtonPressed?"On":"Off",_=>_sudden.ButtonPressed=!_sudden.ButtonPressed);
        Dial(rail,"Ghost comeback",()=>_ghosts.ButtonPressed?"On":"Off",_=>_ghosts.ButtonPressed=!_ghosts.ButtonPressed);
        rail.AddChild(new Control {CustomMinimumSize=new(0,6)});
        // Secondary pages read as links at the foot of the rules rather than floating labels.
        _editPlayers=Link(rail,"Change players",()=>Navigation?.Invoke("Roster"));_editPlayers.Name="EditPlayers";
        var more = StudioTheme.Row(rail, 18);
        Link(more,"Advanced settings",()=>Navigation?.Invoke("Advanced")).Name="AdvancedSettings";
        _teamSettings = Link(more,"Team Battle · Off",()=>Navigation?.Invoke("Teams"));_teamSettings.Name="TeamBattleSettings";
        _notice=StudioTheme.Hint(Inset(rules,22),"",15);_notice.SizeFlagsVertical=SizeFlags.ExpandFill;_notice.VerticalAlignment=VerticalAlignment.Bottom;
        _launch=new ArcadeModeButton {Name="LaunchMatch",Text="Start Battle",Position=new(786,706),Size=new(570,90),FaceColor=StudioTheme.Clay};screen.AddChild(_launch);_launch.Pressed+=()=>LocalRequested?.Invoke();
        RegisterNavigation("Setup",[back],[_launch],[_stageDial],Choices(rail));
        UpdateStageDescription();
    }

    public void UpdateMapSelection(bool leader,PartyStatus party)
    {
        bool editable=leader&&party.Phase=="lobby"&&!party.PublicRoom;
        _stageDial.Disabled=!editable;
        _teamSettings.Disabled=!editable;
        foreach(var dial in _ruleDials)dial.Disabled=!editable;
        ((Button)_screens["Setup"].FindChild("AdvancedSettings",true,false)).Disabled=!editable;
        _launch.Disabled=!editable||!party.CanStart;
        _launch.Text=party.PublicRoom?"Starting automatically":leader?"Start Battle":"Waiting for host";
        if(party.PublicRoom)_launch.Disabled=true;
        _rosterSummary.Text=$"Same room • {party.Bots} CPU rivals";
        _teamSettings.Text=(_teams.Enabled ? "Team Battle · On" : "Team Battle · Off");
        _notice.Text=party.PublicRoom?"The next battle starts automatically when the room is ready.":leader?"Choose an arena and start the next battle with this room.":"The room host chooses the next arena. You stay in the same room.";
        if (party.Alert == RoomAlerts.ServerRestart)
        {
            _launch.Text = "Battle paused";
            _notice.Text = "New battles are paused for server maintenance.";
        }
        RefreshNavigation();
    }

    private void BuildAdvanced()
    {
        var screen=Screen("Advanced");var box=Card(screen,new(64,42),new(1312,758));
        StudioTheme.Heading(box,"Advanced match settings",38);
        Copy(box,"White particles warn that a block is about to return and crush anyone in its way.",18).Name="BlockRespawnHint";
        var columns=StudioTheme.Row(box,40);columns.SizeFlagsVertical=SizeFlags.ExpandFill;
        var rules=StudioTheme.Column(columns,4);rules.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var items=StudioTheme.Column(columns,10);items.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        void Rule(Node parent,string name,Func<string> read,Action<int> change)
        {parent.AddChild(new ArcadeRuleDial{Name=name.Replace(" ",""),Caption=name,ReadValue=read,ChangeValue=change,ValueWidth=125});}
        Rule(rules,"Item drop chance",()=>$"{_advanced.DropPercent}%",d=>_advanced=_advanced with{DropPercent=Cycle(_advanced.DropPercent,d*5,0,100)});
        Rule(rules,"Block amount",()=>$"{_advanced.BlockPercent}%",d=>_advanced=_advanced with{BlockPercent=Cycle(_advanced.BlockPercent,d*5,0,100)});
        Rule(rules,"Block respawn",() => _advanced.BlockRespawnSeconds == 0 ? "Off" : $"{_advanced.BlockRespawnSeconds}s",
            d => _advanced = _advanced with { BlockRespawnSeconds = Cycle(_advanced.BlockRespawnSeconds,
                d * AdvancedRules.BlockRespawnStepSeconds, 0, AdvancedRules.MaxBlockRespawnSeconds) });
        Rule(rules,"Item lifetime",()=>$"{_advanced.ItemSeconds}s",d=>_advanced=_advanced with{ItemSeconds=Cycle(_advanced.ItemSeconds,d*5,5,60)});
        Rule(rules,"Blast stack cap",()=>_advanced.MaxFire.ToString(),d=>_advanced=_advanced with{MaxFire=Cycle(_advanced.MaxFire,d,1,5)});
        Rule(rules,"Bomb stack cap",()=>_advanced.MaxBombs.ToString(),d=>_advanced=_advanced with{MaxBombs=Cycle(_advanced.MaxBombs,d,1,8)});
        Rule(rules,"Buff / debuff duration",()=>$"{_advanced.EffectSeconds}s",d=>_advanced=_advanced with{EffectSeconds=Cycle(_advanced.EffectSeconds,d*5,5,30)});
        // Notes line up with the dial captions, not the dial hit area.
        Hint(Inset(rules,22,12),"Tiny: smaller and faster. Big: larger and slower. Haste and Slow change movement speed only. A new effect replaces the previous one.");
        Section(items,"Allowed items");
        var grid=new GridContainer{Columns=2};grid.AddThemeConstantOverride("h_separation",14);grid.AddThemeConstantOverride("v_separation",10);items.AddChild(grid);
        foreach(var type in AdvancedRules.ItemTypes)
        {
            string label=type switch{"fire"=>"Blast up","bomb"=>"Bomb up","remote"=>"Remote","red"=>"Power bomb","bounce"=>"Bounce","heart"=>"Heart","focus"=>"Focus","tiny"=>"Tiny","big"=>"Big","haste"=>"Haste",_=>"Slow"};
            var toggle=new ArcadeToggle{Name="Allow_"+type,Text=label,CustomMinimumSize=new(0,52),SizeFlagsHorizontal=SizeFlags.ExpandFill,ButtonPressed=true};grid.AddChild(toggle);
            toggle.Toggled+=enabled=>{var disabled=AdvancedRules.ItemTypes.Where(t=>t==type?!enabled:!_advanced.Allows(t));_advanced=_advanced with{DisabledItems=string.Join(',',disabled)};};
        }
        Hint(Inset(items,0,4),"Disabled items cannot appear in blocks, training pickups or equipment drops. With every item off, blocks drop nothing.");
        var actions=StudioTheme.Row(box,18);
        var reset=StudioTheme.Quiet(StudioTheme.Button(actions,"Restore defaults",()=>{_advanced=new();foreach(string type in AdvancedRules.ItemTypes)((CheckButton)_screens["Advanced"].FindChild("Allow_"+type,true,false)).SetPressedNoSignal(true);}));
        reset.Name="ResetAdvanced";reset.CustomMinimumSize=new(240,52);
        actions.AddChild(new Control {SizeFlagsHorizontal=SizeFlags.ExpandFill});
        var back=StudioTheme.Button(actions,"Back to match settings",()=>BackRequested?.Invoke());back.Name="AdvancedBack";back.CustomMinimumSize=new(420,52);
        var itemChoices=Choices(grid);
        RegisterNavigation("Advanced",[],Choices(actions),Choices(rules),itemChoices.Where((_,i)=>i%2==0).ToArray(),itemChoices.Where((_,i)=>i%2==1).ToArray());
    }

    public void ShowAdvanced()
    {
        _advancedReturn=_page=="RematchSetup"?"RematchSetup":_practice?"Practice":_hostBotBox.Visible?"HostSetup":"Setup";
        ((Control)_screens["Advanced"].FindChild("Blockrespawn",true,false)).Visible=!_practice;
        ((Control)_screens["Advanced"].FindChild("BlockRespawnHint",true,false)).Visible=!_practice;
        ShowScreen("Advanced");
        foreach(string type in AdvancedRules.ItemTypes)
            ((CheckButton)_screens["Advanced"].FindChild("Allow_"+type,true,false)).SetPressedNoSignal(_advanced.Allows(type));
    }

    public void CloseAdvanced()=>ShowScreen(_advancedReturn,restoreFocus:true);

    private ArcadeRuleDial Dial(Node parent,string caption,Func<string> value,Action<int> change)
    {
        var dial=new ArcadeRuleDial {Name=caption.Replace(" ",""),Caption=caption,ReadValue=value,ChangeValue=direction=>{change(direction);RoomSettingsChanged?.Invoke();}};parent.AddChild(dial);_ruleDials.Add(dial);return dial;
    }

    /// <summary>A left-aligned text link for pages beyond the current one.</summary>
    private static Button Link(Node parent,string text,Action action)
    {
        var link=StudioTheme.Quiet(StudioTheme.Button(parent,text,action));link.CustomMinimumSize=new(0,44);
        link.AddThemeFontSizeOverride("font_size",16);link.Alignment=HorizontalAlignment.Left;link.SizeFlagsHorizontal=SizeFlags.ShrinkBegin;
        return link;
    }

    private static int Cycle(int value,int direction,int min,int max)=>value+direction>max?min:value+direction<min?max:value+direction;

    public void Configure(SessionSettings settings,int humans=1)
    {
        _advanced=settings.Advanced;
        _teams=settings.Teams;
        _hostingPreference=Math.Max(0,Array.IndexOf(new[]{"auto","server","peer"},settings.Hosting));
        _difficulty.Select(Array.IndexOf(new[]{"easy","normal","hard"},settings.BotDifficulty=="medium"?"normal":settings.BotDifficulty));_stage.Select(Math.Max(0,Array.IndexOf(StageIds,settings.Stage)));_bots.Value=settings.Bots;_wins.Value=settings.Wins;_rounds.Value=settings.RoundSeconds;_sudden.ButtonPressed=settings.SuddenDeath;_ghosts.ButtonPressed=settings.Ghosts;_localPlayers.ConfigureCounts(humans,settings.Bots);UpdateStageDescription();
    }

    private void UpdateStageDescription()
    {
        _background.SelectArena(StageIds[_stage.Selected]);
        if(_onlineStage!=null){_onlineStage.StageIndex=_stage.Selected;_onlineStage.QueueRedraw();}
        _stageDescription.Text=_stage.Selected switch {0=>"Climb the outer walkways. Send a pumped bomb\nover the ledge. Watch the water below.",1=>"An open arena with pillars and breakable blocks.\nFind an escape before lighting the fuse.",2=>"Battle over the sea on three suspended levels.\nUse purple stairs to reach the lower item decks.",4=>"Brave changing winds on a frozen snowfield.\nBreak ice cones. Escape the closing avalanches.",3=>"Rule the castle bridges or fight beneath them.\nFour corner staircases connect both floors.",6=>"Hide normal bombs in the swaying meadow.\nUse the side banks. Dodge falling fireballs.",7=>"Ride the shifting current through the lock.\nDrop when the eye marks your post.",8=>"Battle on a gently rocking pirate deck.\nUse the mast and barrels for cover.",9=>"Slide across glass or brake on rubber treads.\nWhen a beacon lights up, clear its sector.",_=>"Risk the recessed chamber for its eight blocks.\nOnly two stairways lead back to the upper court."};
    }
}
