using Godot;
using BlastCircuit.Rendering;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using Bomber.Game.Online;
using Bomber.Game.Tutorial;
namespace BlastCircuit.UI.Menu;

/// <summary>Mode select, local roster, match setup and advanced-rule screens.</summary>
public partial class ArcadeMenu
{
    private void BuildModes()
    {
        var screen=Screen("Modes");
        if(RendererBackend.State=="compatibility-reduced")
        {
            var notice=new Label {Name="CompatibilityNotice",Text="Compatibility renderer: reduced graphics",HorizontalAlignment=HorizontalAlignment.Center,MouseFilter=Control.MouseFilterEnum.Ignore};
            screen.AddChild(notice);notice.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide);notice.OffsetTop=8;notice.OffsetBottom=44;
            notice.AddThemeFontSizeOverride("font_size",22);notice.AddThemeColorOverride("font_color",new Color("ffdb72"));
            notice.AddThemeColorOverride("font_outline_color",new Color("141426"));notice.AddThemeConstantOverride("outline_size",5);
        }
        // The wordmark is a tilted sticker, with a lit bomb hanging off "Blast" as its one moving part.
        var wordmark=new Control {Position=new(98,70),Rotation=-.045f,MouseFilter=MouseFilterEnum.Ignore};screen.AddChild(wordmark);
        var title=StudioTheme.Sticker(wordmark,"Blast\nCircuit",100);title.AddThemeConstantOverride("line_spacing",-30);
        float blastWidth=ArcadeTheme.Display.GetStringSize("Blast",HorizontalAlignment.Left,-1,100).X;
        wordmark.AddChild(new LitBomb {Position=new(blastWidth+8,-12),Size=new(116,116)});
        var menu=new VBoxContainer {Position=new(770,150),Size=new(580,560)};menu.AddThemeConstantOverride("separation",14);screen.AddChild(menu);
        var local=Mode(menu,"Local Battle","Up to eight on one screen",()=>Navigation?.Invoke("Roster"),StudioTheme.Clay,PlaqueEmblem.Bomb);
        var online=Mode(menu,"Online Battle","Rooms, codes and quick play",()=>Navigation?.Invoke("Online"),new Color("22756f"),PlaqueEmblem.Globe);
        var tutorial=Mode(menu,"Tutorial",$"{TutorialCourse.Lessons.Count} short lessons",()=>Navigation?.Invoke("Tutorial"),new Color("406397"),PlaqueEmblem.Star);
        var forge=Mode(menu,"Forge","Build arenas and set the rules",()=>Navigation?.Invoke("Forge"),new Color("734668"),PlaqueEmblem.Mallet);forge.Name="OpenForge";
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
        if(OS.HasFeature("ios"))quit.Visible=updates.Visible=false;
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
        _localPlayers=new RosterSelection();panel.AddChild(_localPlayers);_localPlayers.LivePose=_background.Pose;_localPlayers.LineupChanged+=(slot)=>_background.ConfigureRoster(_localPlayers.Roster,slot);_localPlayers.ContinueRequested+=()=>Navigation?.Invoke("Setup");_localPlayers.BackRequested+=()=>BackRequested?.Invoke();
        RegisterNavigation("Roster",[(Control)screen.FindChild("RosterBack",true,false)],[(Control)screen.FindChild("RosterContinue",true,false)],_localPlayers.FocusColumns);
    }

    public void ConfigureRosterSlot(int slot,RosterRole role,int appearance)=>_localPlayers.Configure(slot,role,appearance);

    private void BuildSetup()
    {
        var screen=Screen("Setup");
        _setupTitle=StudioTheme.Heading(screen,"Match Setup",46);_setupTitle.Position=new(80,52);
        _rosterSummary=StudioTheme.Text(screen,"",17,StudioTheme.CreamSoft);_rosterSummary.Position=new(84,118);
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
        // The arena is the page's subject: its dial and pitch sit on a card under the turning miniature.
        var arena=Card(screen,new(64,612),new(660,160));arena.AddThemeConstantOverride("separation",4);
        _stageDial=new ArcadeRuleDial {Name="StageSelector",CustomMinimumSize=new(0,70),Caption="Arena",ValueWidth=300,ReadValue=()=>_stage.GetItemText(_stage.Selected),ChangeValue=direction=>{_stage.Select((_stage.Selected+direction+StageIds.Length)%StageIds.Length);UpdateStageDescription();RoomSettingsChanged?.Invoke();}};
        arena.AddChild(_stageDial);
        var pitch=Inset(arena,22);_stageDescription=StudioTheme.Text(pitch,"",16,StudioTheme.CreamSoft);
        _stage.ItemSelected+=_=>UpdateStageDescription();
        // Rules read top to bottom: how a match is won, then who the computer rivals are, then deeper pages.
        var rules=Card(screen,new(786,112),new(570,578));rules.AddThemeConstantOverride("separation",8);
        rules.GetParent().Name="MatchRulesCard";
        var rail=StudioTheme.Column(rules,2);
        var wins=Dial(rail,"Wins to victory",()=>((int)_wins.Value).ToString(),direction=>_wins.Value=Cycle((int)_wins.Value,direction,1,5));
        var roundTime=Dial(rail,"Normal + sudden",()=>_sudden.ButtonPressed?$@"{TimeSpan.FromSeconds(_rounds.Value-60):m\:ss} + 1:00":TimeSpan.FromSeconds(_rounds.Value).ToString(@"m\:ss"),direction=>_rounds.Value=Cycle((int)_rounds.Value,direction*30,60,300));
        roundTime.Name="Roundtime";_sudden.Toggled+=enabled=>roundTime.Caption=enabled?"Normal + sudden":"Round time";
        var sudden=Dial(rail,"Sudden death",()=>_sudden.ButtonPressed?"On":"Off",_=>_sudden.ButtonPressed=!_sudden.ButtonPressed);
        var ghosts=Dial(rail,"Ghost comeback",()=>_ghosts.ButtonPressed?"On":"Off",_=>_ghosts.ButtonPressed=!_ghosts.ButtonPressed);
        // One CPU level applies to every computer rival; the group only appears when rivals can exist.
        var cpu=StudioTheme.Column(rail,2);_cpuGroup=cpu;
        cpu.AddChild(new Control {CustomMinimumSize=new(0,6),MouseFilter=MouseFilterEnum.Ignore});
        GroupLabel(cpu,"Computer rivals");
        var bots=Dial(cpu,"CPU rivals",()=>((int)_bots.Value).ToString(),direction=>{_bots.Value=Cycle((int)_bots.Value,direction,0,7);RefreshCpuLevel();UpdateStageDescription();});_hostBotBox=bots;
        _cpuLevel=Dial(cpu,"CPU level",()=>_difficulty.GetItemText(_difficulty.Selected),direction=>_difficulty.Select((_difficulty.Selected+direction+3)%3));
        rail.AddChild(new Control {CustomMinimumSize=new(0,6),MouseFilter=MouseFilterEnum.Ignore});
        // Secondary pages read as one row of links at the foot of the rules.
        var more=new HFlowContainer();more.AddThemeConstantOverride("h_separation",8);rail.AddChild(more);
        _editPlayers=Link(more,"Players",()=>Navigation?.Invoke("Roster"));_editPlayers.Name="EditPlayers";
        _teamSettings=Link(more,"Teams · Off",()=>Navigation?.Invoke("Teams"));_teamSettings.Name="TeamBattleSettings";
        var advanced=Link(more,"Advanced",()=>Navigation?.Invoke("Advanced"));advanced.Name="AdvancedSettings";
        rules.AddChild(new Control {SizeFlagsVertical=SizeFlags.ExpandFill,MouseFilter=MouseFilterEnum.Ignore});
        _setupHint=HintLine(Inset(rules,22),()=>"",1);
        _notice=StudioTheme.Hint(Inset(rules,22),"",15);
        Explain(_setupHint,_stageDial,()=>_page=="Setup"?"Confirm to start on this arena.":"Choose the arena.");
        Explain(_setupHint,wins,"Round wins needed to take the match.");
        Explain(_setupHint,roundTime,()=>_sudden.ButtonPressed?"Total round length. The final minute is sudden death.":"Total round length. Time's up ends the round in a draw.");
        Explain(_setupHint,sudden,"The final minute unleashes each arena's own hazard.");
        Explain(_setupHint,ghosts,"Ghosts can grab a rival for a comeback.");
        Explain(_setupHint,bots,"Computer players added to the room.");
        Explain(_setupHint,_cpuLevel,"Applies to every computer rival.");
        Explain(_setupHint,_editPlayers,"Seats, suits and devices.");
        Explain(_setupHint,_teamSettings,"Team format, Team Attack and seat colours.");
        Explain(_setupHint,advanced,"Items, blocks and stack caps.");
        _launch=new ArcadeModeButton {Name="LaunchMatch",Text="Start Battle",Position=new(786,706),Size=new(570,90),FaceColor=StudioTheme.Clay};screen.AddChild(_launch);_launch.Pressed+=()=>LocalRequested?.Invoke();
        RegisterNavigation("Setup",[back],[_launch],[_stageDial],Choices(rail));
        UpdateStageDescription();
    }

    /// <summary>A small muted heading that groups the rule dials below it.</summary>
    private static Label GroupLabel(Node parent,string text)
    {
        var label=StudioTheme.Text(Inset(parent,22,4),text,14,StudioTheme.Muted,true);label.MouseFilter=MouseFilterEnum.Ignore;return label;
    }

    /// <summary>CPU level is shared by every computer rival, so it is shown only where rivals exist.</summary>
    private void RefreshCpuLevel()
    {
        bool host=_hostBotBox.Visible;
        int rivals=_practice?0:host?(int)_bots.Value:_localPlayers.Roster.CpuPlayers;
        _cpuLevel.Visible=rivals>0;
        _cpuGroup.Visible=!_practice&&(host||rivals>0);
        RefreshNavigation();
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
        _rosterSummary.Text=$"Same room  ·  {party.Bots} CPU {(party.Bots==1?"rival":"rivals")}";
        _teamSettings.Text=(_teams.Enabled ? "Teams · On" : "Teams · Off");
        _notice.Text=party.PublicRoom?"The next battle starts automatically.":leader?"Choose the next arena for this room.":"The host chooses the next arena.";
        if (party.Alert == RoomAlerts.ServerRestart)
        {
            _launch.Text = "Battle paused";
            _notice.Text = "New battles are paused for server maintenance.";
        }
        RefreshNavigation();
    }

    private void BuildAdvanced()
    {
        var screen=Screen("Advanced");var box=Card(screen,new(64,42),new(1312,758));box.AddThemeConstantOverride("separation",14);
        StudioTheme.Heading(box,"Advanced Rules",38);
        var columns=StudioTheme.Row(box,48);columns.SizeFlagsVertical=SizeFlags.ExpandFill;
        var rules=StudioTheme.Column(columns,2);rules.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var items=StudioTheme.Column(columns,10);items.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var dials=new List<(ArcadeRuleDial Dial,string Hint)>();
        void Rule(string name,string hint,Func<string> read,Action<int> change)
        {
            var dial=new ArcadeRuleDial{Name=name.Replace(" ",""),Caption=name,ReadValue=read,ChangeValue=change,ValueWidth=125};rules.AddChild(dial);dials.Add((dial,hint));
        }
        GroupLabel(rules,"Arena");
        Rule("Item drop chance","Chance that a broken block drops an item.",()=>$"{_advanced.DropPercent}%",d=>_advanced=_advanced with{DropPercent=Cycle(_advanced.DropPercent,d*5,0,100)});
        Rule("Block amount","Share of breakable blocks placed when a round starts.",()=>$"{_advanced.BlockPercent}%",d=>_advanced=_advanced with{BlockPercent=Cycle(_advanced.BlockPercent,d*5,0,100)});
        Rule("Block respawn","Broken blocks return after this delay. White particles warn before one lands and crushes anyone beneath.",() => _advanced.BlockRespawnSeconds == 0 ? "Off" : $"{_advanced.BlockRespawnSeconds}s",
            d => _advanced = _advanced with { BlockRespawnSeconds = Cycle(_advanced.BlockRespawnSeconds,
                d * AdvancedRules.BlockRespawnStepSeconds, 0, AdvancedRules.MaxBlockRespawnSeconds) });
        Rule("Item lifetime","How long a dropped item waits. It blinks for its final three seconds.",()=>$"{_advanced.ItemSeconds}s",d=>_advanced=_advanced with{ItemSeconds=Cycle(_advanced.ItemSeconds,d*5,5,60)});
        rules.AddChild(new Control {CustomMinimumSize=new(0,4),MouseFilter=MouseFilterEnum.Ignore});
        GroupLabel(rules,"Power limits");
        Rule("Blast stack cap","Most Blast up power one bomber can hold.",()=>_advanced.MaxFire.ToString(),d=>_advanced=_advanced with{MaxFire=Cycle(_advanced.MaxFire,d,1,5)});
        Rule("Bomb stack cap","Most bombs one bomber can have out at once.",()=>_advanced.MaxBombs.ToString(),d=>_advanced=_advanced with{MaxBombs=Cycle(_advanced.MaxBombs,d,1,8)});
        Rule("Buff / debuff duration","How long Tiny, Big, Haste and Slow last. A new effect replaces the previous one.",()=>$"{_advanced.EffectSeconds}s",d=>_advanced=_advanced with{EffectSeconds=Cycle(_advanced.EffectSeconds,d*5,5,30)});
        var heading=StudioTheme.Row(items,12);
        GroupLabel(heading,"Allowed items").SizeFlagsHorizontal=SizeFlags.ExpandFill;
        _itemCount=StudioTheme.Text(heading,"",14,StudioTheme.Muted,true);_itemCount.VerticalAlignment=VerticalAlignment.Bottom;
        var grid=new GridContainer{Columns=2};grid.AddThemeConstantOverride("h_separation",14);grid.AddThemeConstantOverride("v_separation",10);items.AddChild(grid);
        var toggles=new List<(ArcadeToggle Toggle,string Hint)>();
        foreach(var type in AdvancedRules.ItemTypes)
        {
            var (label,hint)=type switch
            {
                "fire"=>("Blast up","Longer blasts."),"bomb"=>("Bomb up","One more bomb at a time."),"remote"=>("Remote","Bombs wait for their owner's detonation."),
                "red"=>("Power bomb","Larger blasts that pierce breakable cover."),"bounce"=>("Bounce","Bombs ricochet and rebound after charged throws."),"heart"=>("Heart","Absorbs one blast. Water stays lethal."),
                "focus"=>("Focus","Faster charging."),"tiny"=>("Tiny","Smaller and faster."),"big"=>("Big","Larger and slower."),
                "haste"=>("Haste","Faster movement only."),_=>("Slow","Slower movement only."),
            };
            var toggle=new ArcadeToggle{Name="Allow_"+type,Text=label,CustomMinimumSize=new(0,52),SizeFlagsHorizontal=SizeFlags.ExpandFill,ButtonPressed=true};grid.AddChild(toggle);
            toggle.Toggled+=enabled=>{var disabled=AdvancedRules.ItemTypes.Where(t=>t==type?!enabled:!_advanced.Allows(t));_advanced=_advanced with{DisabledItems=string.Join(',',disabled)};RefreshItemCount();};
            toggles.Add((toggle,hint));
        }
        // One shared help line explains whichever rule or item is focused or under the pointer.
        var help=new PanelContainer {MouseFilter=MouseFilterEnum.Ignore};help.AddThemeStyleboxOverride("panel",StudioTheme.Well(14));box.AddChild(help);
        _advancedHint=HintLine(help,()=>"Only enabled items can drop.");
        foreach(var (dial,hint) in dials)Explain(_advancedHint,dial,hint);
        foreach(var (toggle,hint) in toggles)Explain(_advancedHint,toggle,hint);
        var actions=StudioTheme.Row(box,18);
        var reset=StudioTheme.Quiet(StudioTheme.Button(actions,"Restore defaults",()=>{_advanced=new();foreach(string type in AdvancedRules.ItemTypes)((CheckButton)_screens["Advanced"].FindChild("Allow_"+type,true,false)).SetPressedNoSignal(true);RefreshItemCount();}));
        reset.Name="ResetAdvanced";reset.CustomMinimumSize=new(240,52);
        Explain(_advancedHint,reset,"Every rule and item returns to its default.");
        actions.AddChild(new Control {SizeFlagsHorizontal=SizeFlags.ExpandFill});
        var back=StudioTheme.Button(actions,"Back to match settings",()=>BackRequested?.Invoke(),true);back.Name="AdvancedBack";back.CustomMinimumSize=new(420,52);
        var itemChoices=Choices(grid);
        RegisterNavigation("Advanced",[],Choices(actions),Choices(rules),itemChoices.Where((_,i)=>i%2==0).ToArray(),itemChoices.Where((_,i)=>i%2==1).ToArray());
        RefreshItemCount();
    }

    private void RefreshItemCount()
    {
        int allowed=AdvancedRules.ItemTypes.Count(_advanced.Allows);
        _itemCount.Text=$"{allowed} of {AdvancedRules.ItemTypes.Length} on";
    }

    public void ShowAdvanced()
    {
        _advancedReturn=_page=="RematchSetup"?"RematchSetup":_practice?"Practice":_hostBotBox.Visible?"HostSetup":"Setup";
        ((Control)_screens["Advanced"].FindChild("Blockrespawn",true,false)).Visible=!_practice;
        ShowScreen("Advanced");
        foreach(string type in AdvancedRules.ItemTypes)
            ((CheckButton)_screens["Advanced"].FindChild("Allow_"+type,true,false)).SetPressedNoSignal(_advanced.Allows(type));
        RefreshItemCount();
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
        link.AddThemeStyleboxOverride("normal",StudioTheme.Well(10));
        link.AddThemeFontSizeOverride("font_size",16);link.Alignment=HorizontalAlignment.Left;link.SizeFlagsHorizontal=SizeFlags.ShrinkBegin;
        return link;
    }

    private static int Cycle(int value,int direction,int min,int max)=>value+direction>max?min:value+direction<min?max:value+direction;

    public void Configure(SessionSettings settings,int humans=1)
    {
        _advanced=settings.Advanced;
        _teams=settings.Teams;
        _hostingPreference=Math.Max(0,Array.IndexOf(new[]{"auto","server","peer"},settings.Hosting));
        _difficulty.Select(Array.IndexOf(new[]{"easy","normal","hard"},settings.BotDifficulty=="medium"?"normal":settings.BotDifficulty));_stage.Select(Math.Max(0,Array.IndexOf(StageIds,settings.Stage)));_bots.Value=settings.Bots;_wins.Value=settings.Wins;_rounds.Value=settings.RoundSeconds;_sudden.ButtonPressed=settings.SuddenDeath;_ghosts.ButtonPressed=settings.Ghosts;_localPlayers.ConfigureCounts(humans,settings.Bots);UpdateStageDescription();RefreshCpuLevel();
    }

    private StageLayout NewRoomLayout()=>BlastStages.Get(StageIds[_stage.Selected],1+(int)_bots.Value);

    private void UpdateStageDescription()
    {
        string id=StageIds[_stage.Selected];
        int seats=_hostBotBox.Visible ? Math.Max(1,TeamMembers(_party).Length)+(int)_bots.Value :
            _practice ? 1 : _localPlayers.Roster.Participants;
        _background.SelectArena(BlastStages.Get(id,Math.Min(seats,8)));
        if(_onlineStage!=null){_onlineStage.Layout=NewRoomLayout();_onlineStage.QueueRedraw();}
        _stageDescription.Text=_stage.Selected switch
        {
            0=>"Throw bombs from the walkways above the rising water.",
            1=>"Break cover to open routes between the pillars.",
            2=>"Purple stairs connect three decks over the sea.",
            3=>"Four corner staircases lead up to the castle bridges.",
            4=>"Watch the wind and escape the closing avalanches.",
            5=>"Two stairways lead out of the sunken chamber.",
            6=>"The tall grass hides bombs.",
            7=>"Drop from your post as the canal current shifts.",
            8=>"Take cover behind barrels on the rocking deck.",
            _=>"Brake on rubber and clear the beacon’s sector.",
        };
    }
}
