using Godot;
using Bomber.Game.Matches;
using Bomber.Game.Online;
using Bomber.Client.Sessions;
using System.Text.Json;
namespace BlastCircuit.UI.Menu;

/// <summary>Online connection, lobby and party screens driven by actual server events.</summary>
public partial class ArcadeMenu
{
    public void SetOnlineAppearance(int appearance)
    {
        if(appearance is <0 or >7)throw new ArgumentOutOfRangeException(nameof(appearance));
        _onlineAppearance=appearance;_onlinePreview.SetAppearance(appearance);
        AppearanceChanged?.Invoke(appearance);
    }

    private void BuildOnline()
    {
        var screen=Screen("Online");var box=Card(screen,new(74,62),new(1292,724));
        var header=StudioTheme.Row(box);StudioTheme.Heading(header,"Online Battle",40).SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var back=StudioTheme.Quiet(StudioTheme.Button(header,"Back",()=>BackRequested?.Invoke()));back.Name="OnlineBack";back.SizeFlagsVertical=SizeFlags.ShrinkCenter;back.CustomMinimumSize=new(120,48);
        if(OperatingSystem.IsWindows())
        {
            var firewall=Copy(box,"Windows may ask for network access. Allow networks you trust for direct peer connections. Administrator approval may be needed; server relay remains available when direct connections are blocked. See the README firewall help to remove an old block rule.",15);
            firewall.Name="WindowsNetworkNotice";
        }
        var columns=StudioTheme.Row(box,36);columns.SizeFlagsVertical=SizeFlags.ExpandFill;
        var identity=StudioTheme.Column(columns,8);identity.CustomMinimumSize=new(330,0);
        Section(identity,"Your bomber");
        _onlinePreview=new CharacterPreview {CustomMinimumSize=new(300,196),Selected=true,UseTheatreLighting=true};identity.AddChild(_onlinePreview);
        // A dial like the setup rules: left/right walks the suits both ways, confirm steps forward.
        _onlineAppearanceButton=new ArcadeRuleDial {Name="OnlineAppearance",Caption="Suit",ValueWidth=150,
            ReadValue=()=>ArcadeTheme.Word(RosterSelection.AppearanceNames[_onlineAppearance]),ChangeValue=direction=>SetOnlineAppearance((_onlineAppearance+direction+8)%8)};
        identity.AddChild(_onlineAppearanceButton);
        _name=StudioTheme.Field(identity,"Your name — click to edit","","Type your name");_name.Name="PlayerName";_name.MaxLength=24;
        _name.TextChanged+=_=>IdentityChanged?.Invoke();
        _server=StudioTheme.Field(identity,"Server address",NetworkSession.DefaultServerUrl);_server.Name="ServerUrl";
        // Full LAN URLs ("http://192.168.x.y:port") fit the column; longer hosts scroll and show in the tooltip.
        _server.AddThemeFontSizeOverride("font_size",16);_server.TooltipText=_server.Text;
        _server.TextChanged+=text=>{_server.TooltipText=text;IdentityChanged?.Invoke();};
        var host=StudioTheme.Column(columns,14);host.CustomMinimumSize=new(400,0);
        Section(host,"Play with friends");
        Hint(host,"Pick the rules, share the code. Your room stays together between matches.",15);
        _onlineStage=new StagePreview {CustomMinimumSize=new(400,150),Layout=NewRoomLayout()};host.AddChild(_onlineStage);
        StudioTheme.Button(host,"Room settings",()=>Navigation?.Invoke("HostSetup")).Name="RoomSettings";
        host.AddChild(new ArcadeRuleDial {Name="PrivateHosting",Caption="Private hosting",ValueWidth=180,
            ReadValue=()=>new[]{"Automatic","Server only","Player hosted"}[_hostingPreference],
            ChangeValue=direction=>_hostingPreference=(_hostingPreference+direction+3)%3});
        _onlineButtons.Add(StudioTheme.Button(host,"Create private room",()=>OnlineRequested?.Invoke(NetworkMode.CreatePrivate),true));
        _onlineButtons[0].Name="CreatePrivateRoom";
        var join=StudioTheme.Column(columns,14);join.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        Section(join,"Join a friend");
        _code=StudioTheme.Field(join,"Room code","","Enter code");_code.Name="RoomCode";_code.MaxLength=16;
        _onlineButtons.Add(StudioTheme.Button(join,"Join with code",()=>OnlineRequested?.Invoke(NetworkMode.JoinCode),true));
        _onlineButtons[1].Name="JoinWithCode";
        join.AddChild(new Control {CustomMinimumSize=new(0,10)});
        Section(join,"Find players");
        Hint(join,"A one-minute countdown starts once two players are in; new arrivals restart it.",15);
        _onlineButtons.Add(StudioTheme.Button(join,"Play online",()=>OnlineRequested?.Invoke(NetworkMode.QuickPlay)));
        _onlineButtons[2].Name="PlayOnline";
        Hint(join,"Private rooms with direct peer connections share connection addresses between players.",14);
        var download=StudioTheme.Quiet(StudioTheme.Button(join,"Get latest release",()=>OS.ShellOpen("https://github.com/MCMike0399/bomberman-64-multiplayer/releases/latest")));
        download.Name="ManualDownload";
        var status=Copy(box,"Choose a room or find other players.",15);status.Name="OnlineNotice";status.AddThemeColorOverride("font_color",StudioTheme.Clay);
        var cancel=StudioTheme.Button(box,"Cancel connection",()=>BackRequested?.Invoke());cancel.Name="CancelConnect";cancel.Visible=false;cancel.SizeFlagsHorizontal=SizeFlags.ShrinkBegin;
        RegisterNavigation("Online",[back],[cancel],Choices(identity),Choices(host),Choices(join));
    }

    private void BuildLobby()
    {
        var screen=Screen("Lobby");var box=Card(screen,new(220,48),new(1000,744));
        var header=StudioTheme.Row(box);StudioTheme.Heading(header,"Battle Room",40).SizeFlagsHorizontal=SizeFlags.ExpandFill;var leave=StudioTheme.Button(header,"Leave room",()=>BackRequested?.Invoke());
        var code=StudioTheme.Row(box,16);
        var codeCaption=StudioTheme.Text(code,"Room code",18,StudioTheme.Muted);codeCaption.VerticalAlignment=VerticalAlignment.Center;
        var codePlate=new PanelContainer();var codeStyle=StudioTheme.Key(StudioTheme.ButterSoft,false,false,12,18);codePlate.AddThemeStyleboxOverride("panel",codeStyle);code.AddChild(codePlate);
        _joinCode=new Label {Text="..."};_joinCode.AddThemeFontOverride("font",ArcadeTheme.Display);_joinCode.AddThemeFontSizeOverride("font_size",36);_joinCode.AddThemeColorOverride("font_color",StudioTheme.Ink);codePlate.AddChild(_joinCode);
        _copyCode=StudioTheme.Button(code,"Copy code",()=>{if(_roomCode is {} room){DisplayServer.ClipboardSet(room);_copyCode.Text="Copied!";}});_copyCode.Name="CopyRoomCode";_copyCode.Disabled=true;_copyCode.FocusMode=FocusModeEnum.None;
        _lobbyStatus=StudioTheme.Text(box,"Connecting to your room...",24);
        _roster=new GridContainer {Columns=2,CustomMinimumSize=new(900,255)};_roster.AddThemeConstantOverride("h_separation",16);_roster.AddThemeConstantOverride("v_separation",10);box.AddChild(_roster);
        _partyHint=Copy(box,"Share the room code with friends. The leader starts each battle.",17);_partyHint.AddThemeColorOverride("font_color",StudioTheme.Muted);
        var actions=StudioTheme.Row(box,18);
        _startRoom=StudioTheme.Button(actions,"Start game",()=>StartRoomRequested?.Invoke(),true);_startRoom.Name="StartRoom";_startRoom.Disabled=true;
        _roomRules=StudioTheme.Button(actions,"Room settings",()=>Navigation?.Invoke("HostSetup"));_roomRules.Name="EditRoomSettings";_roomRules.Visible=false;
        StudioTheme.Button(actions,"Settings",()=>Navigation?.Invoke("Settings")).Name="LobbySettings";
        RegisterNavigation("Lobby",[leave],Choices(actions),[_copyCode]);
    }

    private LobbyRow CreateLobbyRow()
    {
        var style=StudioTheme.Well(6);style.ContentMarginLeft=8;style.ContentMarginRight=16;
        var panel=new PanelContainer {CustomMinimumSize=new(440,70)};
        panel.AddThemeStyleboxOverride("panel",style);_roster.AddChild(panel);
        var row=StudioTheme.Row(panel,12);
        var preview=new CharacterPreview {CustomMinimumSize=new(60,66)};row.AddChild(preview);
        var seat=StudioTheme.Text(row,"",18,StudioTheme.Clay,true);
        var name=StudioTheme.Text(row,"",18);name.SizeFlagsHorizontal=SizeFlags.ExpandFill;name.ClipText=true;
        var team=StudioTheme.Text(row,"",15);
        var state=StudioTheme.Text(row,"",14);
        seat.VerticalAlignment=name.VerticalAlignment=team.VerticalAlignment=state.VerticalAlignment=VerticalAlignment.Center;
        return new(panel,preview,seat,name,team,state);
    }

    public void ShowLobby(JsonElement? lobby,string? code,string connection)
    {
        _roomCode=string.IsNullOrWhiteSpace(code)?null:code;_joinCode.Text=_roomCode??"Matchmaking";
        _copyCode.Disabled=_roomCode is null;_copyCode.FocusMode=_roomCode is null?FocusModeEnum.None:FocusModeEnum.All;_copyCode.Text="Copy code";
        _lobbyStatus.Text=connection;
        if(lobby is not { } data)return;
        var status=LobbyStatus.Parse(data);
        if(status.JoinCode is { } roomCode){_roomCode=roomCode;_joinCode.Text=roomCode;_copyCode.Disabled=false;_copyCode.FocusMode=FocusModeEnum.All;}
        // Each portrait owns a 3D world. Keep it across lobby and party messages.
        foreach(string id in _lobbyRows.Keys.Except(status.Players.Select(p=>p.Id)).ToArray())
        {
            var panel=_lobbyRows[id].Panel;
            _lobbyRows.Remove(id);_roster.RemoveChild(panel);panel.QueueFree();
        }
        var rules = _party is { } partyData ? PartyStatus.Parse(partyData) : null;
        var members = TeamMembers(_party);
        var slots = members.Select(p => p.Slot).ToArray();
        var teams = rules?.Settings is { } settings ? TeamRules.FromSettings(settings) : new();
        var sides = teams.Assign(slots.Concat(TeamRules.BotSlots(slots, rules?.Bots ?? 0)));
        for(int index=0;index<status.Players.Count;index++)
        {
            var member=status.Players[index];
            if(!_lobbyRows.TryGetValue(member.Id,out var row))
                _lobbyRows.Add(member.Id,row=CreateLobbyRow());
            if(row.Panel.GetIndex()!=index)_roster.MoveChild(row.Panel,index);
            row.Preview.Selected=member.Connected;
            row.Preview.SetAppearance(_lobbyAppearances.GetValueOrDefault(member.Id,member.Slot%8));
            row.Seat.Text=$"P{member.Slot+1}";
            row.Name.Text=member.Name;
            var side=sides.GetValueOrDefault(member.Slot);
            row.Team.Visible=side!=BattleTeam.None;
            if(row.Team.Visible)
            {
                row.Team.Text=TeamIdentity.Name(side);
                row.Team.AddThemeColorOverride("font_color",TeamIdentity.Color(side));
            }
            row.State.Text=member.Connected?"Connected":"Reconnecting";
            row.State.AddThemeColorOverride("font_color",member.Connected?StudioTheme.Teal:StudioTheme.Clay);
        }
        _countdown=_party is null?status.CountdownEndsAt:null;
        _lobbyStatus.Text=status.State switch {"countdown"=>"The battle is about to begin!","running"=>"Entering the arena...",_=>"Waiting for players..."};
        ApplyParty();
        if(_screen=="Lobby")
        {
            RefreshNavigation();
            if(!CanFocus(GetViewport().GuiGetFocusOwner()))FocusScreen(restore:true);
        }
    }

    public void ResetLobby()
    {
        _party=null;_localPlayer=null;_countdown=null;_roomCode=null;_copyCode.Disabled=true;_copyCode.FocusMode=FocusModeEnum.None;_startRoom.Disabled=true;_startRoom.Visible=false;_roomRules.Visible=false;
        _lobbyAppearances.Clear();_lobbyRows.Clear();
        foreach(var child in _roster.GetChildren()){_roster.RemoveChild(child);child.QueueFree();}
    }

    public void SetLobbyAppearance(string playerId,int appearance)
    {
        if(appearance is <0 or >7)return;
        _lobbyAppearances[playerId]=appearance;
        if(_lobbyRows.TryGetValue(playerId,out var row))row.Preview.SetAppearance(appearance);
    }

    public void UpdateConnection(string connection)
    {
        if(connection.StartsWith("Reconnecting")||connection.StartsWith("Error"))_lobbyStatus.Text=connection;
        else if(_countdown is { } end)
        {
            int seconds=Math.Max(0,(int)Math.Ceiling((end-DateTimeOffset.UtcNow).TotalSeconds));
            _lobbyStatus.Text=seconds>0?$"Battle begins in {seconds / 60}:{seconds % 60:00}":"Finding an available host...";
        }
    }

    private bool _partyRefreshQueued;
    public void ShowParty(JsonElement data,string? localPlayer)
    {
        _party=data.Clone();_localPlayer=localPlayer;_countdown=null;
        // Several statuses can arrive in one frame. Apply only the latest one.
        if(_partyRefreshQueued)return;
        _partyRefreshQueued=true;Callable.From(RefreshParty).CallDeferred();
    }
    private void RefreshParty()
    {
        _partyRefreshQueued=false;
        if(_party is not {} data)return;
        var lobby=JsonSerializer.SerializeToElement(new {state="open",players=data.GetProperty("players")});
        ShowLobby(lobby,_roomCode,"Connected");
        if(_screen=="Setup" && _hostBotBox.Visible)UpdateStageDescription();
    }

    private void ApplyParty()
    {
        if(_party is not {} data){_startRoom.Visible=_roomRules.Visible=false;return;}
        var status=PartyStatus.Parse(data);bool leader=status.LeaderId==_localPlayer;
        _startRoom.Visible=_roomRules.Visible=!status.PublicRoom;
        _countdown=status.PublicRoom&&status.Phase=="lobby"&&status.StartAt is {} start?DateTimeOffset.FromUnixTimeMilliseconds(start):null;
        _startRoom.Disabled=!leader||!status.CanStart;_roomRules.Disabled=!leader||status.Phase!="lobby"||status.PublicRoom&&status.StartAt is not null;
        string leaderName=data.GetProperty("players").EnumerateArray().FirstOrDefault(p=>p.GetProperty("playerId").GetString()==status.LeaderId) is var player&&player.ValueKind==JsonValueKind.Object?player.GetProperty("displayName").GetString()??"Leader":"Leader";
        _lobbyStatus.Text=status.Phase switch {"starting"=>"Starting the battle...","results"=>"Battle complete — returning to the room...","playing"=>"Battle in progress",_=>leader?status.CanStart?"You are the host. Start when everyone is here.":status.MinimumHumans>=2?"Waiting for a second connected player.":"Waiting for another player or CPU rival.":$"Waiting for {leaderName} to start."};
        if(status.PublicRoom&&status.Phase=="lobby")_lobbyStatus.Text=status.StartAt is not null?"The battle starts shortly...":"Waiting for a second player.";
        else if(status.Adaptive&&leader&&status.Phase=="lobby"&&status.CanStart)_lobbyStatus.Text="You own this room. Start when everyone is here.";
        _partyHint.Text=status.PublicRoom?"Quick Play • Shared rules • Automatic start\n"+
            "At least two players are needed. Player changes restart the one-minute countdown.":$"Room owner: {leaderName}  •  CPU rivals: {status.Bots}\n"+
            (status.Notice.Length>0?status.Notice:status.Adaptive?"The owner starts each match. Your hosting preference is checked before play.":status.Hosting=="peer"?"If the host leaves, the next player hosts and everyone returns here.":"The host starts each match. Leadership transfers if they leave.");
        if(status.PublicRoom&&status.Notice.Length>0)_partyHint.Text+="\n"+status.Notice;
        if (!status.PublicRoom && status.Settings is { } settings && TeamRules.FromSettings(settings) is { Enabled: true } teams)
        {
            _partyHint.Text += teams.TeamAttack ? "\nTeam Battle · Team Attack On" : "\nTeam Battle · Team Attack Off";
            if (!status.TeamsReady && status.Phase == "lobby") _lobbyStatus.Text = "Two occupied teams are needed to start.";
        }
        if (status.Alert == RoomAlerts.ServerRestart && status.Phase == "lobby")
            _lobbyStatus.Text = "New battles are paused for server maintenance.";
        if (_screen=="Teams" && _teamReturn is ("HostSetup" or "RematchSetup")) RefreshTeams();
        if(status.PublicRoom)UpdateConnection("Connected");
    }
}
