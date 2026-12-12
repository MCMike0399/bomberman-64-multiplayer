using Godot;
using Bomber.Client.Sessions;
using Bomber.Game.Online;
using System.Text.Json;
using BlastCircuit.UI.Menu;
namespace BlastCircuit.Testing;

/// <summary>Visits dense menu pages and proves that copy, fields and standings stay inside their own boxes.</summary>
/// <remarks>Results use a presentation-only scoreboard fixture to stress eight long names; the separate
/// <c>results</c> journey covers the real match-to-Results path.</remarks>
public partial class PlaytestDriver
{
    private async Task UiLayout()
    {
        var menu=AuditDescendants(_root).OfType<ArcadeMenu>().Single();
        _root.Navigate("Online");await Frames(4);
        var server=(LineEdit)_root.FindChild("ServerUrl",true,false)!;string original=server.Text;
        server.Text="http://192.168.50.89:18496";await Frames(2);
        Check(GetViewport().GuiGetFocusOwner()?.Name=="OnlineAppearance","online page starts on the suit selector, not Back");
        AuditCards("online");
        await Capture("ui-online");
        server.Text=original;
        var rulesCard=(Control)_root.FindChild("MatchRulesCard",true,false)!;
        async Task CheckRulesFit(string page)
        {
            await Frames(3);
            Check(rulesCard.GetGlobalRect().End.Y<NamedButton("LaunchMatch").GetGlobalRect().Position.Y,
                $"{page} keeps the rules card clear of its primary action");
        }
        foreach(string page in new[]{"Practice","HostSetup","Setup"})
        {
            _root.Navigate(page);await CheckRulesFit(page);
        }
        var room=new PartyStatus("owner","lobby",1,true,3);
        foreach(var (leader,alert) in new[]{(true,(string?)null),(false,null),(true,RoomAlerts.ServerRestart)})
        {
            menu.ShowScreen("RematchSetup");
            menu.UpdateMapSelection(leader,room with {Alert=alert});await CheckRulesFit("Rematch");
        }
        menu.ShowScreen("Setup");await Frames(3);await ActivateNamed("AdvancedSettings");
        var big=(CheckButton)_root.FindChild("Allow_big",true,false)!;big.ButtonPressed=false;await Frames(12);
        AuditCards("advanced");
        await Capture("ui-advanced");
        big.ButtonPressed=true;await ActivateNamed("AdvancedBack");
        _root.Navigate("Settings");await Frames(4);AuditCards("settings");await Capture("ui-settings");
        // Presentation fixture: exercise the two update actions alongside the display controls.
        _root.SetProcess(false);
        try
        {
            await AuditUpdateMenu(menu);
            _root.Navigate("Settings");await Frames(4);
            menu.UpdateStatus("0.32.0","Ready to install",busy:false,ready:true,canInstall:true);
            await Frames(4);AuditCards("settings-update-ready");await Capture("ui-settings-update-ready");
        }
        finally {_root.SetProcess(true);}
        _root.Navigate("Modes");await Frames(3);
        // A full eight-seat room fixture: long names and a reconnecting seat at the widest status text.
        string[] seats=["Maximiliano Supreme","P2","Wobbly Bomber Deluxe","P4","Explosive Grandma","P6","Captain Kaboom","P8"];
        JsonElement Lobby(int count)=>JsonSerializer.SerializeToElement(new {state="open",joinCode="7F449R",
            players=seats.Take(count).Select((name,i)=>new {playerId="seat"+i,displayName=name,slot=i,connected=i!=5})});
        CharacterPreview[] Portraits()=>AuditDescendants(menu).OfType<CharacterPreview>().Where(p=>p.IsVisibleInTree()).ToArray();
        menu.ShowScreen("Lobby");menu.ShowLobby(Lobby(7),"7F449R","Connected");await Frames(12);
        var beforeJoin=Portraits().Select(p=>p.AnimationTime).ToArray();
        menu.ShowLobby(Lobby(8),"7F449R","Connected");await Frames(3);
        var joined=Portraits();
        Check(beforeJoin.Length==7&&joined.Length==8&&beforeJoin.Select((time,i)=>joined[i].AnimationTime>=time).All(ok=>ok),
            "joining an eighth player keeps the seven existing lobby animations running");
        AuditCards("lobby");
        await Capture("ui-lobby-8");
        menu.SetLobbyAppearance("seat1",6);
        menu.ShowLobby(Lobby(8),"7F449R","Connected");await Frames(3);
        var refreshed=Portraits();
        Check(refreshed[1].Appearance==6&&refreshed[1].AnimationTime>=beforeJoin[1],
            "a party status refresh preserves the chosen suit and animation");
        var changed=JsonSerializer.SerializeToElement(new {state="open",players=new[]{
            new {playerId="seat1",displayName="Returning",slot=0,connected=false},
            new {playerId="seat0",displayName="Leader",slot=1,connected=true}}});
        menu.ShowLobby(changed,"7F449R","Connected");await Frames(3);
        var remaining=Portraits();
        Check(remaining.Length==2&&remaining[0].Appearance==6&&!remaining[0].Selected&&remaining[1].Selected&&
            VisibleText(menu).Contains("Returning")&&!VisibleText(menu).Contains(seats[6]),
            "lobby departures, seat order, names and connection changes update the visible rows");
        menu.ResetLobby();_root.Navigate("Modes");await Frames(3);
        foreach(var names in new[]{new[]{"Bot 2","P1","Bot 1","Bot 3"},new[]{"Maximiliano Supreme","Bot 1","Wobbly Bomber Deluxe","Bot 3","P2","Bot 5","Explosive Grandma","Bot 7"}})
        {
            var rows=names.Select((name,i)=>new {name,slot=i,appearance=(i*3+2)%8,wins=Math.Max(0,3-i)}).ToArray();
            var result=JsonSerializer.SerializeToElement(new {reason="bot_won",details=new {scoreboard=rows}});
            menu.ShowResults(null,result);await Frames(20);
            AuditStandings(names.Length);
            await Capture($"ui-results-{names.Length}");
            if(names.Length==8)
            {
                menu.ShowResults(null,result,party:true);await Frames(3);
                var status=(Label)_root.FindChild("ResultsStatus",true,false)!;
                var board=(Control)_root.FindChild("StandingsBoard",true,false)!;
                Check(status.IsVisibleInTree()&&NamedButton("ResultsContinue").Disabled&&
                    !status.GetGlobalRect().Intersects(board.GetGlobalRect()),"online standings show the waiting message clear of the eight-player board");
                await Capture("ui-results-waiting");
            }
        }
        _root.Navigate("Modes");await Frames(3);
    }

    private async Task AuditUpdateMenu(ArcadeMenu menu)
    {
        _root.Navigate("Modes");await Frames(3);
        var opener=NamedButton("OpenUpdates");
        var badge=(Control)_root.FindChild("UpdateBadge",true,false)!;
        var check=NamedButton("MenuCheckUpdates");
        var install=NamedButton("MenuInstallUpdate");
        var status=(Label)_root.FindChild("MenuUpdateStatus",true,false)!;
        menu.UpdateStatus("0.51.0","You have the latest published version.",busy:false,ready:false,canInstall:true);
        Check(!badge.IsVisibleInTree(),"main menu hides the update badge when current");

        var settings=NamedButton("OpenSettings");
        var position=opener.GetGlobalRect().Position;var settingsBounds=settings.GetGlobalRect();
        Check(opener.Text==""&&opener.AccessibilityName=="Updates"&&position.X>=settingsBounds.End.X&&
            Mathf.IsEqualApprox(position.Y,settingsBounds.Position.Y),
            "the icon-only Updates control has an accessible name and sits beside Settings");
        settings.GrabFocus();await Frames(1);await KeyPress(Key.Right);
        Check(opener.HasFocus(),"right from Settings reaches Updates on the bottom row");
        await KeyPress(Key.Up);
        Check(NamedButton("OpenForge").HasFocus(),"up from a shortcut reaches the last mode");
        await KeyPress(Key.Down);
        Check(opener.HasFocus(),"down returns to the last shortcut without activating it");
        await KeyPress(Key.Enter);
        Check(_root.ScreenName=="Updates"&&check.IsVisibleInTree()&&!check.Disabled&&!install.IsVisibleInTree(),
            "Updates opens a manual check directly from the main menu");
        int checks=0,installs=0;
        void Checked()=>checks++;
        void Installed()=>installs++;
        menu.CheckUpdatesRequested+=Checked;menu.InstallUpdateRequested+=Installed;
        try
        {
            await ActivateNamed("MenuCheckUpdates");
            Check(checks==1&&installs==0,"Check now requests a check without requesting a restart");
            menu.UpdateStatus("0.51.0","Downloading and verifying v0.52.0…",busy:true,ready:false,canInstall:true);
            Check(check.Disabled&&!install.IsVisibleInTree(),"downloading disables actions while verification is pending");
            await KeyPress(Key.Escape);await Frames(2);
            Check(_root.ScreenName=="Modes"&&opener.HasFocus()&&!badge.IsVisibleInTree(),
                "Back restores Updates focus while the download is pending");

            menu.UpdateStatus("0.51.0","v0.52.0 is ready. Restart to update.",busy:false,ready:true,canInstall:true);
            await Frames(2);
            Check(badge.IsVisibleInTree(),"a verified update arriving in the main menu shows the notification badge");
            await Capture("ui-modes-update-ready");
            await KeyPress(Key.Enter);await Frames(2);
            Check(_root.ScreenName=="Updates"&&status.Text.Contains("v0.52.0")&&check.Disabled&&
                install.IsVisibleInTree()&&!install.Disabled&&installs==0,
                "the ready update shows its version and waits for a separate restart action");
            await Capture("ui-menu-update-ready");
            menu.UpdateStatus("0.51.0","v0.52.0 is ready.",busy:false,ready:true,canInstall:false);
            Check(install.Disabled,"the menu honors the install guard");
            menu.UpdateStatus("0.51.0","v0.52.0 is ready.",busy:false,ready:true,canInstall:true);
            await ActivateNamed("MenuInstallUpdate");
            Check(installs==1,"Restart to update requests installation through the shared action");
        }
        finally {menu.CheckUpdatesRequested-=Checked;menu.InstallUpdateRequested-=Installed;}
    }

    /// <summary>Every painted control lies inside its card (respecting real scroll clipping), and single-line fields show all their text.</summary>
    private void AuditCards(string page)
    {
        int audited=0;var problems=new List<string>();
        foreach(var control in AuditDescendants(_root).OfType<Control>().Where(c=>c.IsVisibleInTree()&&c.Size.X>0))
        {
            var card=Ancestors(control).OfType<PanelContainer>().FirstOrDefault();
            if(card==null)continue;
            audited++;
            var painted=control.GetGlobalRect();
            foreach(var scroll in Ancestors(control).OfType<ScrollContainer>())painted=painted.Intersection(scroll.GetGlobalRect());
            if(painted.HasArea()&&!card.GetGlobalRect().Grow(1).Encloses(painted))problems.Add($"{control.GetPath()} {painted} outside {card.GetGlobalRect()}");
            if(control is LineEdit field)
            {
                var font=field.GetThemeFont("font");int size=field.GetThemeFontSize("font_size");var style=field.GetThemeStylebox("normal");
                float room=field.Size.X-style.GetMargin(Side.Left)-style.GetMargin(Side.Right);
                if(font.GetStringSize(field.Text,HorizontalAlignment.Left,-1,size).X>room)problems.Add($"{field.Name} text '{field.Text}' wider than {room}");
            }
            if(control is Label {ClipText:false,AutowrapMode:TextServer.AutowrapMode.Off} label&&label.GetMinimumSize().X>label.Size.X+1)
                problems.Add($"{label.GetPath()} '{label.Text}' wider than its rect");
        }
        Event("layout-audit",new {page,audited,problems});
        Check(audited>10&&problems.Count==0,$"{page} controls stay inside their cards ({audited} audited): "+string.Join("; ",problems.Take(4)));
    }
    private void AuditStandings(int players)
    {
        var board=(Control)_root.FindChild("StandingsBoard",true,false)!;
        var backdrop=AuditDescendants(_root).OfType<ArcadeBackdrop>().Single();
        Check(backdrop.ResultsBoardFace() is {} face&&backdrop.GetGlobalTransform()*face.Position is var start&&new Rect2(start,face.Size*backdrop.GetGlobalTransform().Scale).Grow(1).Encloses(board.GetGlobalRect()),
            $"{players}-player standings sit inside the projected 3D board face");
        var rows=board.FindChildren("*","HBoxContainer",true,false).OfType<Control>().Where(r=>r.IsVisibleInTree()).ToArray();
        Event("standings-layout",new {players,face=backdrop.ResultsBoardFace()?.ToString(),board=board.GetGlobalRect().ToString(),rows=rows.Select(r=>r.GetGlobalRect().ToString()).ToArray()});
        var outside=rows.Where(r=>!board.GetGlobalRect().Grow(1).Encloses(r.GetGlobalRect())).Select(r=>r.GetGlobalRect().ToString()).ToArray();
        Check(rows.Length==players+1&&outside.Length==0,$"{players} standings rows and heading fit the board: "+string.Join("; ",outside));
    }
    private static IEnumerable<Node> Ancestors(Node node){for(var parent=node.GetParent();parent!=null;parent=parent.GetParent())yield return parent;}
}
