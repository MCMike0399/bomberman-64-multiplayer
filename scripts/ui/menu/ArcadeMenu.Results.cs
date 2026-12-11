using Godot;
using Bomber.Game.Online;
using Bomber.Game.Matches;
using System.Text.Json;
namespace BlastCircuit.UI.Menu;

/// <summary>Results standings board, medals and winner preview.</summary>
public partial class ArcadeMenu
{
    private Label _championCaption = null!;
    private Label _resultScoreCaption = null!;
    private ArcadeModeButton _resultModes = null!;
    private Label _resultStatus = null!;
    private bool _resultForge;

    private void BuildResults()
    {
        var screen=Screen("Results");

        _results=new VBoxContainer {Position=new(100,170),Size=new(1215,585)};screen.AddChild(_results);
        _resultTitle=StudioTheme.Sticker(screen,"Battle Complete!",58);
        _resultTitle.Position=new(100,48);_resultTitle.Size=new(1240,80);
        _resultTitle.HorizontalAlignment=HorizontalAlignment.Center;
        _resultTitle.ClipText=true;_resultTitle.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        // Room closures and lost connections explain why Map Select is unavailable; they stay visible regardless of focus.
        _resultStatus=StudioTheme.Text(screen,"",19,StudioTheme.Butter);_resultStatus.Name="ResultsStatus";
        _resultStatus.Position=new(625,558);_resultStatus.Size=new(690,80);_resultStatus.HorizontalAlignment=HorizontalAlignment.Center;
        _resultStatus.MaxLinesVisible=2;_resultStatus.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        _resultStatus.AutowrapMode=TextServer.AutowrapMode.WordSmart;_resultStatus.VerticalAlignment=VerticalAlignment.Center;_resultStatus.Visible=false;
        var body=StudioTheme.Row(_results,55);body.SizeFlagsVertical=SizeFlags.ExpandFill;
        var champion=StudioTheme.Column(body,0);champion.CustomMinimumSize=new(475,0);
        _winnerPreview=new CharacterPreview {Name="WinnerPreview",Platform=false,ResultsPresentation=true,UseTheatreLighting=true,CustomMinimumSize=new(475,440),SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ExpandFill};champion.AddChild(_winnerPreview);
        _championCaption=StudioTheme.Text(champion,"Last one standing",19,StudioTheme.Clay);
        _championCaption.HorizontalAlignment=HorizontalAlignment.Center;
        // The standings are printed onto the 3D board: FitStandings keeps them inside its projected face.
        _standingsBoard=StudioTheme.Column(screen,6);_standingsBoard.Name="StandingsBoard";_standingsBoard.Position=new(660,200);_standingsBoard.Size=new(600,400);
        var heading=StudioTheme.Row(_standingsBoard);StudioTheme.Heading(heading,"Final standings",28).SizeFlagsHorizontal=SizeFlags.ExpandFill;
        _resultScoreCaption=StudioTheme.Text(heading,"Round wins",16,StudioTheme.Muted);_resultScoreCaption.VerticalAlignment=VerticalAlignment.Center;_resultScoreCaption.SizeFlagsVertical=SizeFlags.Fill;
        _resultRows=StudioTheme.Column(_standingsBoard,4);_resultRows.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        var scores=StudioTheme.Text(_results,"",1);scores.Name="Standings";scores.Visible=false;
        var row=StudioTheme.Row(_results,25);
        var replay=new ArcadeModeButton {Name="ResultsContinue",Text="Map Select",CustomMinimumSize=new(590,88),FaceColor=StudioTheme.Clay,SizeFlagsHorizontal=SizeFlags.ExpandFill};replay.Pressed+=()=>ReplayRequested?.Invoke();row.AddChild(replay);_replay=replay;
        _resultModes=new ArcadeModeButton {Text="Mode Select",CustomMinimumSize=new(590,88),FaceColor=StudioTheme.Slate,SizeFlagsHorizontal=SizeFlags.ExpandFill};_resultModes.Pressed+=()=>Navigation?.Invoke("Modes");row.AddChild(_resultModes);
        var help=HintLine(screen,()=>"",1);help.Name="ResultsHelp";
        help.Position=new(100,762);help.Size=new(1215,26);help.HorizontalAlignment=HorizontalAlignment.Center;
        Explain(help,_replay,()=>_resultForge?"Your draft stays in Forge.":"Keep this lineup for the next arena.");
        Explain(help,_resultModes,"End the session.");
        RegisterNavigation("Results",[],Choices(row));
    }

    /// <summary>Places the standings inside the board's velvet face as the parallax camera moves, and sizes rows to the player count.</summary>
    private void FitStandings()
    {
        if(_background.ResultsBoardFace() is not {} face)return;
        var toScreen=_screens["Results"].GetGlobalTransform().AffineInverse()*_background.GetGlobalTransform();
        var topLeft=toScreen*face.Position;var bottomRight=toScreen*face.End;
        var inner=new Rect2(topLeft,bottomRight-topLeft).GrowIndividual(-28,-16,-30,-18);
        _standingsBoard.Position=inner.Position.Round();_standingsBoard.Size=inner.Size.Round();
        int count=Math.Max(1,_resultRows.GetChildCount());
        float row=Mathf.Floor(Math.Clamp((inner.Size.Y-46-4*(count-1))/count,26,52));
        if(Mathf.IsEqualApprox(row,_standingsRowHeight))return;
        _standingsRowHeight=row;
        foreach(var child in _resultRows.GetChildren())SizeResultRow((Control)child,row);
    }

    private static void SizeResultRow(Control row,float height)
    {
        row.CustomMinimumSize=new(0,height);
        foreach(var part in row.GetChildren().OfType<Control>())
        {
            if(part is RankBadge)part.CustomMinimumSize=new(height-6,height-6);
            else if(part is BomberPortrait)part.CustomMinimumSize=new(height-4,height);
            else if(part is ResultMedals)part.CustomMinimumSize=new(170,Math.Min(44,height));
            // Text shrinks with dense eight-player boards so the row, not its glyphs, sets the height.
            else if(part is Label label)
            {
                bool score=label.GetThemeFont("font")==ArcadeTheme.Display;
                label.AddThemeFontSizeOverride("font_size",(int)Math.Min(score?26:22,height*(score?.6f:.58f)));
            }
        }
    }

    public void ShowResults(JsonElement? state,JsonElement? result,bool party=false,bool forgePlaytest=false)
    {
        _replay.Text=forgePlaytest?"Back to Forge":"Map Select";
        _replay.Disabled=party;
        _resultModes.Visible=!forgePlaytest;
        var text="The battle has ended.";
        JsonElement? rows=null;
        BattleTeam winnerTeam = BattleTeam.None;
        string? tallyEnding=null;
        if(result is { } final && final.TryGetProperty("details",out var details) && details.ValueKind==JsonValueKind.Object && details.TryGetProperty("scoreboard",out var scoreboard))
        {
            rows=scoreboard; winnerTeam=TeamIdentity.Read(details,"winningTeam");
            if(forgePlaytest&&details.TryGetProperty("reason",out var ending))
            {
                string? reasonText=ending.GetString();
                if(reasonText is "score_limit" or "score_time" or "score_draw")tallyEnding=reasonText;
            }
        }
        else if(state is { } data && data.TryGetProperty("players",out var players)) rows=players;
        _winnerPreview.Visible=false;_resultTitle.Text="Battle Complete!";
        string? warning=null;
        bool tally=tallyEnding is not null;
        _resultScoreCaption.Text=tally?"Eliminations":"Round wins";
        _championCaption.Text=tallyEnding switch
        {
            "score_limit"=>"Elimination target reached",
            "score_time"=>"Most eliminations when time ran out",
            "score_draw"=>"Even scores when time ran out",
            _=>winnerTeam==BattleTeam.None?"":TeamIdentity.Name(winnerTeam)
        };
        if(tallyEnding=="score_draw")_resultTitle.Text="Draw!";
        if(rows is { } scores)
        {
            var ordered=scores.EnumerateArray().OrderByDescending(p=>winnerTeam!=BattleTeam.None&&TeamIdentity.Read(p)==winnerTeam)
                .ThenByDescending(p=>p.GetProperty(tally?"points":"wins").GetInt32()).ThenBy(p=>TeamIdentity.Read(p)).ToArray();
            foreach(var child in _resultRows.GetChildren()){_resultRows.RemoveChild(child);child.QueueFree();}
            _background.SetResultCount(ordered.Length);_standingsRowHeight=0;
            int teamRank=-1;
            var lastTeam=BattleTeam.None;
            foreach(var (player,rank) in ordered.Select((p,i)=>(p,i)))
            {
                var side=TeamIdentity.Read(player);
                bool first=side==BattleTeam.None||side!=lastTeam;
                if(first)teamRank++;
                AddResultRow(player,side==BattleTeam.None?rank:teamRank,first,tally);
                lastTeam=side;
            }
            text=string.Join("\n",ordered.Select((p,i)=>
            {
                int value=p.GetProperty(tally?"points":"wins").GetInt32();
                return $"{i+1:00}    {p.GetProperty("name").GetString()}     {value} "+(tally?"KO":value==1?"WIN":"WINS");
            }));
            if(ordered.Length>0&&result is {} completed&&completed.TryGetProperty("reason",out var won)&&won.GetString() is "won" or "bot_won")
            {
                var leader=ordered[0];int appearance=leader.TryGetProperty("appearance",out var suit)?suit.GetInt32():leader.GetProperty("slot").GetInt32();
                _winnerPreview.SetAppearance(appearance);_winnerPreview.Celebrate();_winnerPreview.Visible=true;
                _resultTitle.Text=(winnerTeam==BattleTeam.None?leader.GetProperty("name").GetString()??"Player":$"{winnerTeam} Team")+" Wins!";
            }
        }
        if(result is { } r && r.TryGetProperty("reason",out var reason))
        {
            string? cause=reason.GetString();
            if(cause?.Contains("Connection lost",StringComparison.Ordinal)==true){_resultTitle.Text="Connection lost";warning=cause;}
            else if(cause?.StartsWith("Error",StringComparison.Ordinal)==true)warning=cause;
            if (cause == RoomAlerts.RestartResult)
            {
                _resultTitle.Text = "Server restarting";
                _championCaption.Text = "";
                _replay.Disabled = true;
                cause = "The room closed for a server update. Return to Online after the update.";
                warning = cause;
            }
            else if (cause is "closed_by_operator" or "Ended: closed_by_operator")
            {
                _resultTitle.Text = "Room closed";
                _championCaption.Text = "";
                _replay.Disabled = true;
                cause = "The server closed this room.";
                warning = cause;
            }
            text+="\n\n"+(cause switch {"bot_won"=>"A CPU rival takes the match!","won"=>"Thanks for playing!","draw" when tally=>"No one led at the time limit.",_=>cause});
        }
        _results.GetNode<Label>("Standings").Text=text;
        // A disabled Map Select cannot take focus or show help, so the status line says why it is waiting.
        string? status=warning??(party?"The next arena picker opens after the standings.":null);
        _resultStatus.TooltipText=status??"";_resultStatus.Text=status??"";_resultStatus.Visible=status is not null;
        _resultStatus.AddThemeColorOverride("font_color",warning is null?StudioTheme.CreamSoft:StudioTheme.Butter);
        _resultForge=forgePlaytest;
        ShowScreen("Results");
    }

    private void AddResultRow(JsonElement player,int rank,bool showScore,bool tally)
    {
        int slot=player.GetProperty("slot").GetInt32();
        int appearance=player.TryGetProperty("appearance",out var suit)?suit.GetInt32():slot;
        var row=StudioTheme.Row(_resultRows,12);
        row.AddChild(new RankBadge {Rank=rank+1,SizeFlagsVertical=SizeFlags.ShrinkCenter});
        var character=new BomberPortrait {Suit=ArcadeTheme.Players[Math.Clamp(appearance,0,7)],SizeFlagsVertical=SizeFlags.ShrinkCenter};row.AddChild(character);
        var team = TeamIdentity.Read(player);
        var display = player.GetProperty("name").GetString() ?? "Player";
        var name=StudioTheme.Text(row,team==BattleTeam.None?display:$"{TeamIdentity.Mark(team)} {display}",22,
            team==BattleTeam.None?(rank==0?StudioTheme.Butter:StudioTheme.Cream):TeamIdentity.Color(team));name.SizeFlagsHorizontal=SizeFlags.ExpandFill;name.VerticalAlignment=VerticalAlignment.Center;
        name.ClipText=true;name.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        int wins=player.GetProperty(tally?"points":"wins").GetInt32();
        if(!tally)row.AddChild(new ResultMedals {Visible=showScore,Wins=wins,SizeFlagsVertical=SizeFlags.ShrinkCenter});
        // A zero recedes so the eye lands on actual round wins.
        var count=StudioTheme.Text(row,showScore?wins.ToString():"",26,wins>0?StudioTheme.Clay:StudioTheme.Muted,true);count.CustomMinimumSize=new(38,0);count.HorizontalAlignment=HorizontalAlignment.Right;count.VerticalAlignment=VerticalAlignment.Center;
        SizeResultRow(row,_standingsRowHeight>0?_standingsRowHeight:48);
    }
}
