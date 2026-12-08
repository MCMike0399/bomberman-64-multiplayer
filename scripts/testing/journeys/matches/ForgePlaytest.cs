using BlastCircuit.Arena;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Forge;
using Bomber.Client.Forge;
using Bomber.Client.Sessions;
using Bomber.Game.Forge;
using Bomber.Game.Matches;
using Bomber.Game.Simulation.Stages;
using Godot;
using System.Text.Json;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task ForgeWorkshop()
    {
        T ControlNamed<T>(string name) where T : Control =>
            _root.FindChild(name, true, false) as T ?? throw new InvalidOperationException("Missing " + name);
        string Status() => ControlNamed<Label>("ForgeStatus").Text;
        var library = new ForgeLibrary(Path.Combine(_output, "forge-library"));
        ForgeBoard board = null!;
        async Task Pick(string name, int index)
        {
            var option = ControlNamed<OptionButton>(name);
            if (option.Selected == index) return;
            await ActivateNamed(name);
            var popup = option.GetPopup();
            await PopupReady(popup, name);
            for (int i = 0; i < option.ItemCount && popup.GetFocusedItem() != index; i++)
                await KeyPress(popup.GetFocusedItem() < index ? Key.Down : Key.Up);
            Check(popup.GetFocusedItem() == index, name + " focuses the intended option");
            await KeyPress(Key.Enter);
            Check(!popup.Visible && option.Selected == index, name + " commits the option through the popup");
        }
        async Task Write(LineEdit field, string value)
        {
            field.GrabFocus(); await Frames(1);
            field.SelectAll();
            foreach (char letter in value)
            {
                Godot.Input.ParseInputEvent(new InputEventKey { Keycode = (Key)char.ToUpperInvariant(letter), Unicode = letter, Pressed = true });
                await Frames(1);
                Godot.Input.ParseInputEvent(new InputEventKey { Keycode = (Key)char.ToUpperInvariant(letter), Pressed = false });
            }
            await KeyPress(Key.Enter);
            Check(field.Text == value, "typing changes " + field.Name);
        }
        async Task Paint(int x, int z)
        {
            board.GrabFocus(); await Frames(1);
            while (board.CursorX != x) await KeyPress(board.CursorX < x ? Key.Right : Key.Left);
            while (board.CursorZ != z) await KeyPress(board.CursorZ < z ? Key.Down : Key.Up);
            await KeyPress(Key.Enter);
            Check(board.CursorX == x && board.CursorZ == z, $"focused board paints {x},{z}");
        }
        async Task PaintCrate()
        {
            if (_headless) { await Paint(6, 4); return; }
            const int width = 13, height = 11;
            float unit = Math.Min(board.Size.X / width, board.Size.Y / height);
            var center = (board.Size - new Vector2(width, height) * unit) / 2 + new Vector2(6.5f, 4.5f) * unit;
            var canvasPoint = board.GetGlobalTransformWithCanvas() * center;
            board.GetViewport().WarpMouse(canvasPoint);
            await Frames(2);
            var at = board.GetViewport().GetScreenTransform() * canvasPoint;
            Godot.Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
            foreach (bool pressed in new[] { true, false })
                Godot.Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = pressed });
            await Frames(3);
            Check(board.CursorX == 6 && board.CursorZ == 4 && board.Document!.Map.Cells[58].Prop == ForgeProp.Crate,
                "windowed mouse hit testing paints the intended grid cell");
        }
        async Task BeginPlaytest()
        {
            await ActivateNamed("ForgePlay");
            await WaitState(s => s.GetProperty("phase").GetInt32() == 1, "a real Forge local match reaches Fight", 600);
            Check(_root.ScreenName == "Match" && _root.ActiveSession is LocalSession && _root.ActiveSession.LocalPlayerCount == 1,
                "playtest uses the ordinary single-human local session");
        }
        async Task PauseReturn()
        {
            Input(0, default);
            await KeyPress(Key.Escape);
            Check(_root.ScreenName == "Pause" && NamedButton("LeaveGame").Text == "Back to Forge", "Pause identifies the Forge return route");
            await ActivateNamed("LeaveGame");
            await Frames(3);
            Check(_root.ScreenName == "Forge" && _root.ActiveSession is null && board.HasFocus(), "return disposes the match and restores the drafting board");
        }
        StageLayout Presented() => _root.GetChildren().OfType<ArenaView>().Single()
            .FindChildren("*", "", true, false).OfType<TempleStageView>()
            .Single(stage => !stage.IsQueuedForDeletion()).Layout;

        _root.Navigate("Modes"); await Frames(3);
        await ActivateNamed("OpenForge");
        Check(_root.ScreenName == "Forge" && NamedButton("ForgeNew").HasFocus(), "Mode Select opens an empty Forge library");
        await Capture("forge-library");
        await ActivateNamed("ForgeNew");
        board = ControlNamed<ForgeBoard>("ForgeBoard");
        await Write(ControlNamed<LineEdit>("ForgeMapName"), "Copper Court");
        await Write(ControlNamed<LineEdit>("ForgeRuleName"), "Copper Tally");
        await Pick("ForgeTool", 2); // Wall.
        await Paint(1, 1);
        await ActivateNamed("ForgePlay");
        Check(_root.ActiveSession is null && Status().Contains("Spawn", StringComparison.Ordinal), "invalid draft keeps the editor open and explains the missing spawn");
        await ActivateNamed("ForgeUndo");
        Check(board.Document!.Map.Cells[14].Spawn == 1, "undo restores the opening spawn");
        await ActivateNamed("ForgeRedo");
        Check(board.Document!.Map.Cells[14].Terrain == ForgeTerrain.Wall, "redo reapplies the wall");
        await ActivateNamed("ForgeUndo");

        await Paint(4, 1);
        await Pick("ForgeTool", 6); // Fire.
        await Paint(2, 1);
        await Pick("ForgeTool", 5); // Crate.
        await PaintCrate();
        await ActivateNamed("ForgeSave");
        var saved = library.Load(library.List().Single().Id);
        Check(saved.Map.Name == "Copper Court" && saved.Rules.Name == "Copper Tally" && saved.Map.Cells[15].Prop == ForgeProp.Fire
            && saved.Map.Cells[58].Prop == ForgeProp.Crate, "the local file contains both named rules and painted objects");
        await ActivateNamed("ForgeEditorBack");
        var list = ControlNamed<ItemList>("ForgeEntryList");
        list.GrabFocus(); await KeyPress(Key.Down);
        Check(list.GetSelectedItems().SequenceEqual(new[] { 0 }), "the saved creation can be selected from the library");
        await ActivateNamed("ForgeOpen");
        Check(board.Document!.Id == saved.Id && board.Document.Map.Cells.SequenceEqual(saved.Map.Cells), "reopening actually reloads the saved board");
        await Capture("forge-authored-board");

        await BeginPlaytest();
        var first = Presented();
        Check(_root.LatestStage?.GetProperty("name").GetString() == "Copper Court" && first.IsHardCell(4, 1),
            "authority names the creation and the rendered arena decodes the authored wall");
        Check(!State.TryGetProperty("tally", out _) && State.GetProperty("players")[1].GetProperty("bot").GetBoolean(),
            "Survival starts a real CPU opponent without Tally state");
        Input(0, new PlayerInput(1, 0));
        await WaitState(s => s.GetProperty("players")[0].GetProperty("fire").GetInt32() == 2, "ordinary battle motion collects the painted fire power-up", 120);
        await WaitState(s => s.GetProperty("players")[0].GetProperty("x").GetSingle() > 3.5f, "bomber walks to the painted wall", 120);
        await Frames(15);
        Check(Player.GetProperty("x").GetSingle() < 4, "authored solid wall blocks movement");
        await Capture("forge-survival-arena");
        await PauseReturn();
        Check(board.CursorX == 6 && board.CursorZ == 4 && board.Document!.Map.Cells.SequenceEqual(saved.Map.Cells), "return preserves the edit cursor and exact map");

        await Pick("ForgeTool", 0); // Floor replaces the old hard wall.
        await Paint(4, 1);
        await Pick("ForgeMode", 1);
        await Write(ControlNamed<SpinBox>("ForgeTarget").GetLineEdit(), "2");
        await Capture("forge-tally-rules");
        await BeginPlaytest();
        var changed = Presented();
        Check(first.Id != changed.Id && !changed.IsHardCell(4, 1), "replaying an edited map rebuilds its rendered geometry");
        Check(State.GetProperty("tally").GetProperty("target").GetInt32() == 2, "the authored score target reaches the authority");
        Check(ControlNamed<Label>("ConnectionStatus").Text == "Copper Tally · Copper Court", "playtest displays the authored arena and rules names");
        await WaitState(s => s.GetProperty("tally").GetProperty("scores")[1].GetProperty("points").GetInt32() == 1
            && !s.GetProperty("players")[0].GetProperty("alive").GetBoolean()
            && s.GetProperty("events").EnumerateArray().Any(e=>e.GetProperty("kind").GetString()=="death"
                && e.GetProperty("causedBy").GetString()=="bot-0" && e.GetProperty("playerId").GetString()=="local-0"),
            "a real credited CPU bomb earns the first point", 1200);
        await WaitState(s => s.GetProperty("players")[0].GetProperty("alive").GetBoolean()
            && s.GetProperty("tally").GetProperty("scores")[1].GetProperty("points").GetInt32() == 1, "Tally respawns the human and retains the opponent point", 180);
        await Capture("forge-tally-match");
        await WaitState(s => s.GetProperty("events").EnumerateArray().Any(e =>
            e.GetProperty("kind").GetString() == "round-over" && e.GetProperty("reason").GetString() == "score_limit"), "the second credited CPU elimination finishes Tally", 1400);
        for (int i = 0; i < 240 && _root.ScreenName != "Results"; i++) await Frames(1);
        Check(_root.ScreenName == "Results" && NamedButton("ResultsContinue").Text == "Back to Forge", "a completed playtest offers its editor return from Results");
        await Capture("forge-results");
        await ActivateNamed("ResultsContinue");
        Check(_root.ScreenName == "Forge" && _root.ActiveSession is null && board.Document!.Rules.Mode == ForgeMode.Tally,
            "Results return preserves the unsaved custom mode");
        await ActivateNamed("ForgeUndo");
        Check(board.Document!.Rules.ScoreTarget == 3, "edit history survives a completed playtest");
        Check(library.Load(saved.Id).Rules.Mode == ForgeMode.Survival, "playtest does not overwrite the saved version");
        await ActivateNamed("ForgeEditorBack");
        Check(NamedButton("ForgeKeep").HasFocus(), "leaving unsaved edits defaults to keeping them");
        await KeyPress(Key.Escape);
        Check(board.IsVisibleInTree() && board.HasFocus(), "Escape dismisses discard without leaving the draft");
        await ActivateNamed("ForgeEditorBack");
        await ActivateNamed("ForgeDiscard");
        await ActivateNamed("ForgeBack");
        Check(_root.ScreenName == "Modes" && NamedButton("OpenForge").HasFocus(), "leaving the library restores its Mode Select opener");
        await Frames(20);
    }
}
