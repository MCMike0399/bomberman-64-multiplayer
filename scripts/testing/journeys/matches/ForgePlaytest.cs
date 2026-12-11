using BlastCircuit.Arena;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Forge;
using BlastCircuit.InputDevices;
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
            var option = ControlNamed<ForgeChoice>(name);
            if (option.Selected == index) return;
            var root = GetTree().Root;
            (int Focus, int Exit) Connections() => (root.GetSignalConnectionList(Window.SignalName.FocusEntered).Count,
                root.GetSignalConnectionList(Node.SignalName.TreeExited).Count);
            var before = Connections();
            Check(option.IsVisibleInTree(), name + " is visible");
            option.GrabFocus(); await Frames(1);
            int forwards = (index - option.Selected + option.ItemCount) % option.ItemCount;
            int backwards = option.ItemCount - forwards;
            for (int i = 0; i < Math.Min(forwards, backwards); i++)
                await KeyPress(forwards <= backwards ? Key.Right : Key.Left);
            Check(option.HasFocus() && option.Selected == index, name + " changes without leaving the control");
            Check(Connections() == before, name + " leaves the root window's focus and exit connections unchanged");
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
        async Task MouseAt(Control target, Vector2 point)
        {
            var canvasPoint = target.GetGlobalTransformWithCanvas() * point;
            target.GetViewport().WarpMouse(canvasPoint);
            await Frames(2); await Task.Delay(40);
            var at = target.GetViewport().GetScreenTransform() * canvasPoint;
            Godot.Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
            foreach (bool pressed in new[] { true, false })
                Godot.Input.ParseInputEvent(new InputEventMouseButton { Position = at, GlobalPosition = at, ButtonIndex = MouseButton.Left, Pressed = pressed });
            await Frames(3);
        }
        async Task PaintCrate()
        {
            if (_headless) { await Paint(6, 4); return; }
            const int width = 13, height = 11;
            float unit = Math.Min(board.Size.X / width, board.Size.Y / height);
            var center = (board.Size - new Vector2(width, height) * unit) / 2 + new Vector2(6.5f, 4.5f) * unit;
            await MouseAt(board, center);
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
        var help = ControlNamed<Control>("ForgeHelpCard");
        Check(!help.IsVisibleInTree(), "the editor opens on the canvas with help folded away");
        await KeyPress(Key.F1);
        Check(help.IsVisibleInTree() && NamedButton("ForgeHelpClose").HasFocus(), "keyboard help reveals the icon legend");
        await Capture("forge-icon-legend");
        await KeyPress(Key.Escape);
        Check(!help.IsVisibleInTree() && board.HasFocus(), "closing the legend returns to the canvas");
        await Write(ControlNamed<LineEdit>("ForgeMapName"), "Copper Court");
        await Write(ControlNamed<LineEdit>("ForgeRuleName"), "Copper Tally");
        board.GrabFocus(); await Frames(1); await KeyPress(Key.D);
        Check(board.CursorX == 2 && board.HasFocus(), "WASD moves the cursor without leaving the board");
        if (!_headless)
        {
            var palette = ControlNamed<ForgeChoice>("ForgeTool");
            var wallTile = new Vector2(palette.Size.X * 5 / 6, palette.Size.Y / 8);
            Check(palette._GetTooltip(wallTile).Contains("Wall", StringComparison.OrdinalIgnoreCase),
                "hover identifies the wall pictogram");
            await MouseAt(palette, wallTile);
            Check(palette.Selected == 2 && palette.AccessibilityName.Contains("Wall", StringComparison.OrdinalIgnoreCase),
                "clicking the wall pictogram selects and names it");
        }
        await Pick("ForgeTool", 5); // Crate.
        var hub = ControllerHub.Current;
        try
        {
            CtlReleaseAll(); hub.OverrideDevicesForPlaytest([QaPads[0]]);
            board.GrabFocus(); await ControllerFrames(2);
            async Task PadTap(JoyButton key)
            {
                CtlButton(QaPads[0].RuntimeId, key, true); await ControllerFrames(2);
                CtlButton(QaPads[0].RuntimeId, key, false); await ControllerFrames(3);
            }
            await PadTap(JoyButton.DpadRight);
            Check(board.CursorX == 3 && board.HasFocus(), "mapped D-pad moves the editor cursor one cell");
            CtlButton(QaPads[0].RuntimeId, JoyButton.A, true); await ControllerFrames(2);
            await PadTap(JoyButton.DpadRight);
            CtlButton(QaPads[0].RuntimeId, JoyButton.A, false); await ControllerFrames(2);
            Check(board.Document!.Map.Cells[16].Prop == ForgeProp.Crate && board.Document.Map.Cells[17].Prop == ForgeProp.Crate,
                "held controller confirm paints consecutive cells");
            await PadTap(JoyButton.Y);
            Check(board.Document.Map.Cells[16].Prop == ForgeProp.None && board.Document.Map.Cells[17].Prop == ForgeProp.None,
                "one controller undo clears the whole stroke");
            await PadTap(JoyButton.DpadLeft);
            await PadTap(JoyButton.A);
            Check(board.Document.Map.Cells[16].Prop == ForgeProp.Crate, "mapped confirm paints the current tile");
            await PadTap(JoyButton.Y);
            Check(board.Document.Map.Cells[16].Prop == ForgeProp.None, "controller undo removes the crate");
            await PadTap(JoyButton.X);
            Check(board.Document.Map.Cells[16].Prop == ForgeProp.Crate, "controller redo restores the crate");
            await PadTap(JoyButton.RightShoulder);
            Check(NamedButton("ForgeTool").HasFocus(), "a controller can leave the board for the palette");
            var caption = ControlNamed<Label>("ForgeFocusCaption");
            Check(caption.Text.Contains("Crate", StringComparison.Ordinal), "controller focus identifies the active paint tool");
            await PadTap(JoyButton.RightShoulder);
            Check(caption.Text.Contains("Survival", StringComparison.Ordinal), "controller focus identifies the mode icon");
            await PadTap(JoyButton.LeftShoulder);
            await PadTap(JoyButton.DpadLeft);
            Check(ControlNamed<ForgeChoice>("ForgeTool").Selected == 4, "mapped D-pad adjusts the inline palette choice");
            await PadTap(JoyButton.DpadRight);
            await PadTap(JoyButton.LeftShoulder);
            Check(board.HasFocus(), "a controller can return to the board");
        }
        finally { CtlReleaseAll(); hub.RestorePhysicalDevicesForPlaytest(); }
        await ActivateNamed("ForgeUndo");
        Check(board.Document!.Map.Cells[16].Prop == ForgeProp.None, "undo removes the controller-painted crate");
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
        await Paint(4, 1);
        Check(board.Document!.Map.Cells[17].Terrain == ForgeTerrain.Wall && Status().Contains("flat floor", StringComparison.Ordinal),
            "placing props on a wall cannot replace the terrain");
        await Pick("ForgeTool", 0);
        if (!_headless)
        {
            var tier = ControlNamed<ForgeChoice>("ForgeTier");
            await MouseAt(tier, new Vector2(tier.Size.X * .8f, tier.Size.Y * .5f));
            Check(tier.Selected == 1, "clicking the right half advances an inline choice");
            await MouseAt(tier, new Vector2(tier.Size.X * .2f, tier.Size.Y * .5f));
            Check(tier.Selected == 0, "clicking the left half reverses an inline choice");
        }
        await Pick("ForgeTier", 1); await Paint(3, 2);
        await Pick("ForgeTier", 0); await Pick("ForgeTool", 5); await Paint(3, 2);
        Check(board.Document!.Map.Cells[29] is { Tier: 1, Prop: ForgeProp.Crate }, "placing a crate does not flatten a raised floor");
        await ActivateNamed("ForgeUndo"); await ActivateNamed("ForgeUndo");
        await PaintCrate();
        await ActivateNamed("ForgeSave");
        await Pick("ForgeTool", 0);
        await Paint(6, 4);
        await Pick("ForgeTool", 5);
        await Paint(6, 4);
        Check(!ControlNamed<ForgeEditor>("ForgeEditor").HasUnsavedChanges, "repainting the saved crate clears the unsaved state");
        Check(NamedButton("ForgeSave").Disabled && !NamedButton("ForgeUndo").Disabled && NamedButton("ForgeRedo").Disabled,
            "matching the saved draft disables Save while preserving history");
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
        var tallySession = _root.ActiveSession;
        await KeyPress(Key.Escape); await ActivateNamed("PauseQuit");
        Check(_root.ScreenName == "Quit" && ControlNamed<Label>("QuitHint").Text.Contains("Forge draft has unsaved", StringComparison.Ordinal),
            "quitting from a playtest warns about its unsaved draft");
        await ActivateNamed("QuitCancel"); await ActivateNamed("ResumeGame");
        Check(ReferenceEquals(_root.ActiveSession, tallySession), "canceling Quit preserves the live playtest");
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
        GetWindow().EmitSignal(Window.SignalName.CloseRequested);
        GetWindow().EmitSignal(Window.SignalName.CloseRequested);
        await Frames(3);
        Check(_root.ScreenName == "Quit" && NamedButton("QuitCancel").HasFocus()
            && ControlNamed<Label>("QuitHint").Text.Contains("Forge draft has unsaved", StringComparison.Ordinal),
            "closing the window opens the real quit dialog and a second close cannot bypass it");
        await ActivateNamed("QuitCancel");
        Check(_root.ScreenName == "Forge" && board.Document!.Rules.ScoreTarget == 2,
            "canceling a window close returns to the dirty creation");
        await ActivateNamed("ForgeUndo");
        Check(board.Document!.Rules.ScoreTarget == 3, "edit history survives a completed playtest");
        Check(library.Load(saved.Id).Rules.Mode == ForgeMode.Survival, "playtest does not overwrite the saved version");
        await ActivateNamed("ForgeEditorBack");
        Check(NamedButton("ForgeKeep").HasFocus(), "leaving unsaved edits defaults to keeping them");
        await KeyPress(Key.Escape);
        Check(board.IsVisibleInTree() && board.HasFocus(), "Escape dismisses discard without leaving the draft");
        await ActivateNamed("ForgeEditorBack");
        await ActivateNamed("ForgeDiscard");
        await Pick("ForgeLayout", (int)ForgeLayout.Courtyard);
        await ActivateNamed("ForgeNew");
        Check(board.Document!.Map.Cells.Count(cell => cell.Terrain == ForgeTerrain.Ramp) == 4, "Courtyard starts with four editable ramps");
        await Pick("ForgeTool", 2);
        await Pick("ForgeSymmetry", (int)ForgeSymmetry.LeftRight);
        var beforeCorner = board.Document.Map;
        await Paint(1, 1);
        Check(board.Document.Map == beforeCorner && Status().Contains("seat 3", StringComparison.OrdinalIgnoreCase),
            "mirrored corner paint protects both spawns and identifies the reflected seat");
        if (!_headless)
        {
            var map = board.Document.Map;
            float unit = Math.Min(board.Size.X / map.Width, board.Size.Y / map.Height);
            var origin = (board.Size - new Vector2(map.Width, map.Height) * unit) / 2;
            var screen = board.GetViewport().GetScreenTransform() * board.GetGlobalTransformWithCanvas();
            Vector2 At(int x) => screen * (origin + new Vector2(x + .5f, 2.5f) * unit);
            Godot.Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = At(2) });
            await Frames(2);
            Godot.Input.ParseInputEvent(new InputEventMouseMotion { Position = At(5), ButtonMask = MouseButtonMask.Left });
            await Frames(2);
            Godot.Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = At(5) });
            await Frames(2);
            Check(Enumerable.Range(2, 4).All(x => board.Document.Map.Cells[2 * map.Width + x].Terrain == ForgeTerrain.Wall),
                "a fast drag fills the cells between mouse events");
            await ActivateNamed("ForgeUndo");
            Check(board.Document.Map == map, "undo restores the whole mirrored drag");
        }
        await Paint(2, 2);
        int width = board.Document.Map.Width;
        int left = 2 * width + 2, right = 2 * width + width - 3;
        Check(board.Document.Map.Cells[left].Terrain == ForgeTerrain.Wall && board.Document.Map.Cells[right].Terrain == ForgeTerrain.Wall,
            "one brush stroke builds matching walls");
        await ActivateNamed("ForgeUndo");
        Check(board.Document.Map.Cells[left].Terrain == ForgeTerrain.Floor && board.Document.Map.Cells[right].Terrain == ForgeTerrain.Floor,
            "one undo removes both walls");
        await ActivateNamed("ForgeRedo");
        await Capture("forge-courtyard-mirror");
        await BeginPlaytest();
        Check(Presented().IsHardCell(2, 2) && Presented().IsHardCell(width - 3, 2),
            "playtest loads both mirrored walls on the starter arena");
        await PauseReturn();
        await ActivateNamed("ForgeEditorBack");
        await ActivateNamed("ForgeDiscard");
        await ActivateNamed("ForgeBack");
        Check(_root.ScreenName == "Modes" && NamedButton("OpenForge").HasFocus(), "leaving the library restores its Mode Select opener");
        await Frames(20);
    }
}
