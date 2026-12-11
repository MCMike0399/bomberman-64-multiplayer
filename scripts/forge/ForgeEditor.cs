using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Bomber.Client.Forge;
using Bomber.Game.Forge;
using BlastCircuit.InputDevices;
using BlastCircuit.UI;

namespace BlastCircuit.Forge;

public partial class ForgeEditor : Control
{
    public event Action? LeaveRequested;
    public event Action<ForgeDocument>? PlaytestRequested;
    private ForgeLibrary? _library;
    private ForgeDocument? _draft, _saved;
    private const int HistoryLimit = 120;
    private readonly List<ForgeDocument> _undo = new(), _redo = new();
    private Control _libraryPane = null!, _editorPane = null!, _confirm = null!, _survivalRules = null!, _tallyRules = null!;
    private ItemList _entries = null!;
    private readonly List<ForgeLibraryEntry> _listed = new();
    private ForgeBoard _board = null!;
    private Label _status = null!, _libraryStatus = null!, _inspect = null!, _modeDescription = null!, _emptyLibrary = null!;
    private Label _saveState = null!, _hint = null!, _toolHint = null!, _layoutHint = null!;
    private Label _symmetryCaption = null!, _tierCaption = null!, _directionCaption = null!, _seatCaption = null!;
    private Panel _boardPlate = null!, _palettePlate = null!, _rulesPlate = null!;
    private ForgeChoice _layout = null!;
    private Button _keep = null!, _open = null!, _play = null!, _undoButton = null!, _redoButton = null!, _saveButton = null!;
    private bool _inStroke, _strokeCommitted, _hooked;
    private SpinBox _width = null!, _height = null!;
    private LineEdit _mapName = null!, _ruleName = null!;
    private ForgeChoice _tool = null!, _symmetry = null!, _tier = null!, _direction = null!, _seat = null!, _mode = null!, _difficulty = null!;
    private SpinBox _bots = null!, _wins = null!, _time = null!, _target = null!, _respawn = null!;
    private CheckButton _sudden = null!, _ghosts = null!;
    private bool _syncing;
    private Action? _afterDiscard;
    public bool HasUnsavedChanges => _draft is not null && !Equals(_draft, _saved);

    public void Configure(ForgeLibrary library)
    {
        _library = library;
    }
    public void ShowWorkshop(bool restoreFocus)
    {
        var libraryPane = _libraryPane ?? Build();
        Visible = true;
        if (_draft == null)
        {
            libraryPane.Visible = true; _editorPane.Visible = false; RefreshLibrary();
            FocusLibrary();
        }
        else { libraryPane.Visible = false; _editorPane.Visible = true; if (restoreFocus) _board.GrabFocus(); }
    }
    public void Notice(string message) { if (_status != null) _status.Text = message; if (_libraryStatus != null) _libraryStatus.Text = message; }
    public void RequestBack()
    {
        if (_libraryPane == null) { LeaveRequested?.Invoke(); return; }
        if (_confirm.Visible) { _confirm.Visible = false; _afterDiscard = null; _board.GrabFocus(); return; }
        if (_draft != null) ConfirmDiscard(() => { _draft = null; _libraryPane.Visible = true; _editorPane.Visible = false; RefreshLibrary(); FocusLibrary(); });
        else LeaveRequested?.Invoke();
    }
    private static void Place(Control c, float x, float y, float w, float h) { c.Position = new(x, y); c.Size = new(w, h); }
    private Button ButtonAt(Node parent, string name, string text, Action action)
    {
        var b = new Button { Name = name, Text = text, CustomMinimumSize = new(0, 38) }; parent.AddChild(b); b.Pressed += action; return b;
    }
    private static Label LabelAt(Node parent, string text, int size = 17) => StudioTheme.Text(parent, text, size, StudioTheme.CreamSoft);
    private static Panel Backplate(Node parent, float x, float y, float width, float height)
    {
        var panel = new Panel { MouseFilter = MouseFilterEnum.Ignore };
        Highlight(panel, false);
        parent.AddChild(panel);
        Place(panel, x, y, width, height);
        return panel;
    }
    /// <summary>The panel holding focus gets a clay edge so a controller player can see where LB/RB landed.</summary>
    private static void Highlight(Panel panel, bool active) =>
        panel.AddThemeStyleboxOverride("panel", active ? StudioTheme.Panel(new Color("2a3238"), StudioTheme.Clay, 2, 14, 0) : StudioTheme.Panel(new Color("242c32"), new Color("435058"), 1, 14, 0));
    private Control Build()
    {
        var background = new ColorRect { Color = new Color("192228"), MouseFilter = MouseFilterEnum.Ignore };
        AddChild(background); background.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _libraryPane = new Control { Name = "ForgeLibrary" }; AddChild(_libraryPane); _libraryPane.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var title = StudioTheme.Heading(_libraryPane, "FORGE", 42); Place(title, 72, 54, 600, 58);
        var intro = LabelAt(_libraryPane, "Create a local arena or reopen a saved creation.", 21); Place(intro, 76, 120, 900, 35);
        Backplate(_libraryPane, 56, 174, 880, 506);
        Backplate(_libraryPane, 950, 174, 434, 506);
        Place(LabelAt(_libraryPane, "MY CREATIONS", 19), 76, 194, 500, 34);
        _entries = new ItemList { Name = "ForgeEntryList" }; _libraryPane.AddChild(_entries); Place(_entries, 76, 236, 838, 418);
        _emptyLibrary = LabelAt(_libraryPane, "No saved creations yet\nStart a canvas to make your first arena.", 20);
        _emptyLibrary.HorizontalAlignment = HorizontalAlignment.Center;
        _emptyLibrary.VerticalAlignment = VerticalAlignment.Center;
        _emptyLibrary.MouseFilter = MouseFilterEnum.Ignore;
        Place(_emptyLibrary, 76, 236, 838, 418);
        Place(LabelAt(_libraryPane, "NEW CANVAS", 19), 974, 194, 362, 34);
        var dimensions = new HBoxContainer(); _libraryPane.AddChild(dimensions); Place(dimensions, 974, 245, 386, 42); LabelAt(dimensions, "Width"); _width = Number(dimensions, "ForgeWidth", 9, 21); _width.Value = 13; LabelAt(dimensions, "Height"); _height = Number(dimensions, "ForgeHeight", 9, 21); _height.Value = 11;
        var layoutColumn = StudioTheme.Column(_libraryPane, 6); Place(layoutColumn, 974, 302, 386, 150);
        LabelAt(layoutColumn, "Starting layout");
        _layout = Option(layoutColumn, "ForgeLayout", "Empty", "Crossroads", "Courtyard");
        _layoutHint = LabelAt(layoutColumn, "", 16); _layoutHint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _layout.SelectionChanged += ShowLayoutHint; ShowLayoutHint();
        var canvasHelp = StudioTheme.Hint(_libraryPane, "Every layout keeps a fixed perimeter wall. Choose 9–21 cells per side.", 15);
        Place(canvasHelp, 974, 470, 386, 80);
        _libraryStatus = LabelAt(_libraryPane, "", 17); _libraryStatus.Name = "ForgeLibraryStatus"; _libraryStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart; Place(_libraryStatus, 76, 784, 1100, 65);
        var newButton = ButtonAt(_libraryPane, "ForgeNew", "New creation", NewDraft); Place(newButton, 76, 705, 230, 52);
        _open = ButtonAt(_libraryPane, "ForgeOpen", "Open selected", OpenSelected); Place(_open, 326, 705, 230, 52);
        var back = ButtonAt(_libraryPane, "ForgeBack", "Back", RequestBack); Place(back, 576, 705, 160, 52);
        _entries.ItemActivated += _ => OpenSelected();

        _editorPane = new Control { Name = "ForgeDraft" }; AddChild(_editorPane); _editorPane.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); _editorPane.Visible = false;
        var heading = StudioTheme.Heading(_editorPane, "FORGE", 34); Place(heading, 48, 24, 400, 50);
        _saveState = LabelAt(_editorPane, "", 17); _saveState.Name = "ForgeSaveState"; _saveState.HorizontalAlignment = HorizontalAlignment.Right; Place(_saveState, 640, 34, 748, 32);
        _hint = StudioTheme.Hint(_editorPane, "", 16); _hint.Name = "ForgeHint"; Place(_hint, 48, 73, 1340, 30);
        _palettePlate = Backplate(_editorPane, 32, 108, 254, 702); _boardPlate = Backplate(_editorPane, 296, 108, 676, 636); _rulesPlate = Backplate(_editorPane, 982, 108, 426, 702);
        _board = new ForgeBoard(); _editorPane.AddChild(_board); Place(_board, 310, 120, 650, 610); _board.PaintRequested += Paint; _board.CursorChanged += Inspect;
        _board.StrokeStarted += () => { _inStroke = true; _strokeCommitted = false; };
        _board.StrokeEnded += () => _inStroke = false;
        _inspect = LabelAt(_editorPane, "", 17); _inspect.Name = "ForgeInspect"; Place(_inspect, 310, 746, 650, 28);
        _status = LabelAt(_editorPane, "", 16); _status.Name = "ForgeStatus"; _status.AutowrapMode = TextServer.AutowrapMode.WordSmart; Place(_status, 310, 776, 650, 74);
        var left = new VBoxContainer(); _editorPane.AddChild(left); Place(left, 48, 120, 230, 620); left.AddThemeConstantOverride("separation", 8);
        LabelAt(left, "PAINT", 19);
        _tool = Option(left, "ForgeTool", ToolNames);
        _toolHint = LabelAt(left, "", 15); _toolHint.Name = "ForgeToolHint"; _toolHint.AutowrapMode = TextServer.AutowrapMode.WordSmart; _toolHint.CustomMinimumSize = new(0, 56);
        _tierCaption = LabelAt(left, "Floor / ramp base tier"); _tier = Option(left, "ForgeTier", "0", "1", "2");
        _directionCaption = LabelAt(left, "Ramp rises toward"); _direction = Option(left, "ForgeDirection", "North", "East", "South", "West");
        _seatCaption = LabelAt(left, "Spawn seat"); _seat = Option(left, "ForgeSeat", "1", "2", "3", "4", "5", "6", "7", "8");
        _symmetryCaption = LabelAt(left, "Brush"); _symmetry = Option(left, "ForgeSymmetry", "Single", "Mirror left-right", "Mirror top-bottom");
        _symmetry.AddThemeFontSizeOverride("font_size", 16);
        _symmetry.SelectionChanged += () => { _board.Symmetry = (ForgeSymmetry)_symmetry.Selected; _board.QueueRedraw(); };
        StudioTheme.Hint(left, "Floor tiers: linen 0, sage 1, blue 2. Ramp arrow points uphill. C crate · F fire · B bomb · H heart · R remote.", 15);
        _tool.SelectionChanged += ShowToolSettings;
        var rightScroll = new ScrollContainer { Name = "ForgeRulesScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }; _editorPane.AddChild(rightScroll); Place(rightScroll, 999, 123, 390, 668);
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; rightScroll.AddChild(right); right.AddThemeConstantOverride("separation", 5);
        LabelAt(right, "CREATION & RULES", 19);
        _mapName = Field(right, "ForgeMapName", "Arena name"); _ruleName = Field(right, "ForgeRuleName", "Rules name");
        LabelAt(right, "Mode"); _mode = Option(right, "ForgeMode", "Survival", "Tally");
        _modeDescription = LabelAt(right, "", 16); _modeDescription.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var cpuRow = StudioTheme.Row(right, 12);
        var cpuCount = StudioTheme.Column(cpuRow, 5);
        LabelAt(cpuCount, "CPU players"); _bots = Number(cpuCount, "ForgeBots", 1, 7);
        var cpuLevel = StudioTheme.Column(cpuRow, 5); cpuLevel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        LabelAt(cpuLevel, "CPU difficulty"); _difficulty = Option(cpuLevel, "ForgeDifficulty", "Easy", "Normal", "Hard");
        LabelAt(right, "Time limit (seconds)"); _time = Number(right, "ForgeTime", 60, 300);
        _survivalRules = StudioTheme.Column(right, 6);
        LabelAt(_survivalRules, "Wins to victory"); _wins = Number(_survivalRules, "ForgeWins", 1, 5);
        _sudden = new CheckButton { Name = "ForgeSuddenDeath", Text = "Sudden death" }; _survivalRules.AddChild(_sudden);
        _ghosts = new CheckButton { Name = "ForgeGhosts", Text = "Ghost comeback" }; _survivalRules.AddChild(_ghosts);
        _tallyRules = StudioTheme.Column(right, 6);
        LabelAt(_tallyRules, "Eliminations to win"); _target = Number(_tallyRules, "ForgeTarget", 1, 20);
        LabelAt(_tallyRules, "Respawn delay (seconds)"); _respawn = Number(_tallyRules, "ForgeRespawn", 1, 6);
        _mapName.TextChanged += _ => UpdateFields(); _ruleName.TextChanged += _ => UpdateFields();
        _mode.SelectionChanged += UpdateFields; _difficulty.SelectionChanged += UpdateFields;
        foreach (var spin in new[] { _bots, _wins, _time, _target, _respawn }) spin.ValueChanged += _ => UpdateFields();
        _sudden.Toggled += _ => UpdateFields(); _ghosts.Toggled += _ => UpdateFields();
        var actions = new HBoxContainer(); _editorPane.AddChild(actions); Place(actions, 48, 829, 1340, 42); actions.AddThemeConstantOverride("separation", 12);
        ButtonAt(actions, "ForgeEditorBack", "Library", RequestBack); _undoButton = ButtonAt(actions, "ForgeUndo", "Undo", Undo); _redoButton = ButtonAt(actions, "ForgeRedo", "Redo", Redo);
        actions.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        ButtonAt(actions, "ForgeValidate", "Validate", Validate); _saveButton = ButtonAt(actions, "ForgeSave", "Save", Save);
        _play = StudioTheme.Button(actions, "Playtest", Play, true); _play.Name = "ForgePlay";
        _confirm = new ColorRect { Name = "ForgeConfirm", Visible = false, Color = new Color(0, 0, 0, .65f), MouseFilter = MouseFilterEnum.Stop }; AddChild(_confirm); _confirm.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var confirmCard = new PanelContainer(); confirmCard.AddThemeStyleboxOverride("panel", StudioTheme.Card(24, .98f)); _confirm.AddChild(confirmCard); Place(confirmCard, 420, 300, 600, 240);
        var confirmColumn = StudioTheme.Column(confirmCard, 14); StudioTheme.Heading(confirmColumn, "Discard unsaved changes?", 25); LabelAt(confirmColumn, "Your draft has changes that have not been saved.");
        var row = StudioTheme.Row(confirmColumn, 14); _keep = ButtonAt(row, "ForgeKeep", "Keep editing", () => { _confirm.Visible = false; _afterDiscard = null; _board.GrabFocus(); });
        var discard = ButtonAt(row, "ForgeDiscard", "Discard", () => { _confirm.Visible = false; var action = _afterDiscard; _afterDiscard = null; action?.Invoke(); });
        _keep.FocusNext = _keep.FocusPrevious = _keep.GetPathTo(discard);
        discard.FocusNext = discard.FocusPrevious = discard.GetPathTo(_keep);
        ShowToolSettings(); ShowHint(); Hook();
        return _libraryPane;
    }
    private static readonly string[] ToolNames = ["Floor", "Ramp", "Wall", "Pit", "Water", "Crate", "Fire", "Bomb", "Heart", "Remote", "Spawn", "Erase prop"];
    private static readonly string[] ToolHelp =
    [
        "Walkable floor at the chosen tier.",
        "Slope rising one level toward the chosen side.",
        "Solid block that stops bombers.",
        "An open gap in the arena floor.",
        "Water on the ground level.",
        "Breakable crate on a flat floor cell.",
        "Fire power-up on a flat floor cell.",
        "Extra bomb on a flat floor cell.",
        "Heart on a flat floor cell.",
        "Remote detonator on a flat floor cell.",
        "Starting point for the chosen seat. Moves that seat's old spawn.",
        "Clears a prop or spawn and keeps the terrain.",
    ];
    private static readonly string[] LayoutHelp =
    [
        "An open court with two spawn points.",
        "A grid of wall pillars with crates in the lanes and four spawn points.",
        "A raised central yard reached by four ramps, a heart at its centre and four spawn points.",
    ];
    private void ShowLayoutHint() => _layoutHint.Text = LayoutHelp[_layout.Selected];
    private void ShowToolSettings()
    {
        int tool = _tool.Selected;
        bool seat = tool == 10;
        _toolHint.Text = ToolHelp[tool];
        _tierCaption.Visible = _tier.Visible = tool is 0 or 1;
        _directionCaption.Visible = _direction.Visible = tool == 1;
        _seatCaption.Visible = _seat.Visible = seat;
        _symmetryCaption.Visible = _symmetry.Visible = !seat;
        _board.Symmetry = seat ? ForgeSymmetry.Single : (ForgeSymmetry)_symmetry.Selected; _board.QueueRedraw();
    }
    private void ShowHint()
    {
        var hub = ControllerHub.Current;
        var family = hub is null ? ControllerFamily.Keyboard : hub.ActiveFamily;
        if (family == ControllerFamily.Keyboard)
        {
            var modifier = OS.GetName() == "macOS" ? "Cmd" : "Ctrl";
            _hint.Text = $"Click or Enter paints (hold and drag/move for a line)  •  WASD / arrows move or change a choice  •  {modifier}+Z / {modifier}+Y undo / redo  •  Esc library";
            return;
        }
        string ButtonText(JoyButton button) => ControllerProfile.ButtonName(family, button);
        _hint.Text = $"{ButtonText(ControllerProfile.ConfirmButton(family))} paints (hold and move for a line)  •  D-pad moves or changes a choice  •  "
            + $"{ButtonText(JoyButton.LeftShoulder)} / {ButtonText(JoyButton.RightShoulder)} panel  •  {ButtonText(JoyButton.Y)} undo  •  {ButtonText(JoyButton.X)} redo  •  {ButtonText(ControllerProfile.CancelButton(family))} library";
    }
    private void OnFocusChanged(Control focus)
    {
        if (_draft == null || !IsVisibleInTree()) return;
        bool Within(Control area) => focus == area || area.IsAncestorOf(focus);
        Highlight(_boardPlate, focus == _board);
        Highlight(_palettePlate, Within(_tool.GetParent<Control>()));
        Highlight(_rulesPlate, Within(_mode.GetParent<Control>()));
    }
    private void Hook()
    {
        if (_hooked || _libraryPane == null || !IsInsideTree()) return;
        _hooked = true;
        GetViewport().GuiFocusChanged += OnFocusChanged;
        if (ControllerHub.Current is { } hub) hub.PromptChanged += ShowHint;
    }
    public override void _EnterTree() => Hook();
    public override void _ExitTree()
    {
        if (!_hooked) return;
        _hooked = false;
        GetViewport().GuiFocusChanged -= OnFocusChanged;
        if (ControllerHub.Current is { } hub) hub.PromptChanged -= ShowHint;
    }
    /// <summary>Shows whether the draft matches the library copy and how much history is available.</summary>
    private void ShowState()
    {
        if (_draft == null) return;
        string state = _saved == null ? "Not saved yet" : HasUnsavedChanges ? "Unsaved changes" : "Saved";
        _saveState.Text = $"{(HasUnsavedChanges ? "●" : "✓")}  {state}   ·   {_undo.Count} undo  ·  {_redo.Count} redo";
        _saveState.AddThemeColorOverride("font_color", HasUnsavedChanges ? StudioTheme.Butter : StudioTheme.Sage);
        _undoButton.Disabled = _undo.Count == 0; _redoButton.Disabled = _redo.Count == 0;
        _saveButton.Disabled = !HasUnsavedChanges;
    }
    private static ForgeChoice Option(Node parent, string name, params string[] values)
    {
        var choice = new ForgeChoice { Name = name, CustomMinimumSize = new(0, 38) };
        choice.Configure(values);
        parent.AddChild(choice);
        return choice;
    }
    private static LineEdit Field(Node parent, string name, string caption) { LabelAt(parent, caption); var e = new LineEdit { Name = name, MaxLength = 120 }; parent.AddChild(e); return e; }
    private static SpinBox Number(Node parent, string name, int min, int max, int step = 1) { var s = new SpinBox { Name = name, MinValue = min, MaxValue = max, Step = step, CustomMinimumSize = new(0, 36) }; parent.AddChild(s); return s; }
    private void RefreshLibrary()
    {
        _entries.Clear(); _listed.Clear();
        try { if (_library != null) _listed.AddRange(_library.List()); foreach (var entry in _listed) _entries.AddItem(entry.Error == null ? entry.Name : $"{entry.Name} — unreadable: {entry.Error}"); }
        catch (Exception e) { Notice($"Library could not be read: {e.Message}"); }
        _emptyLibrary.Visible = _listed.Count == 0;
        _open.Disabled = _listed.Count == 0;
        if (_listed.Count > 0) _entries.Select(0);
    }
    private void FocusLibrary() => (_listed.Count == 0 ? _libraryPane.GetNode<Control>("ForgeNew") : _entries).GrabFocus();
    private void NewDraft() { OpenDraft(ForgeDocument.Create((int)_width.Value, (int)_height.Value, (ForgeLayout)_layout.Selected), false); }
    private void OpenSelected()
    {
        var selected = _entries.GetSelectedItems(); if (selected.Length == 0) return;
        var entry = _listed[selected[0]]; if (entry.Error != null) { Notice($"Cannot open this creation: {entry.Error}"); return; }
        try { if (_library != null) OpenDraft(_library.Load(entry.Id), true); }
        catch (Exception e) { Notice($"Could not open creation: {e.Message}"); }
    }
    private void OpenDraft(ForgeDocument document, bool saved)
    {
        _draft = document; _saved = saved ? document : null; _undo.Clear(); _redo.Clear(); _libraryPane.Visible = false; _editorPane.Visible = true; Sync(); Notice(saved ? "Creation opened." : "New draft. Save when you are ready."); _board.GrabFocus();
    }
    private void ConfirmDiscard(Action action)
    {
        if (Equals(_draft, _saved)) { action(); return; }
        _afterDiscard = action; _confirm.Visible = true; _keep.GrabFocus();
    }
    private void Commit(ForgeDocument next, bool sync = true)
    {
        if (_draft == null || Equals(_draft, next)) return;
        // A drag or held-confirm stroke is one undo step: only its first paint records history.
        if (!_inStroke || !_strokeCommitted) PushHistory(_undo, _draft);
        _strokeCommitted = _inStroke;
        _redo.Clear(); _draft = next; if (sync) Sync(); else { _board.Document = _draft; _board.QueueRedraw(); ShowState(); }
    }
    private void Sync()
    {
        if (_draft == null) return;
        _syncing = true; var r = _draft.Rules;
        _mapName.Text = _draft.Map.Name; _ruleName.Text = r.Name; _mode.Select((int)r.Mode);
        _bots.Value = r.Bots; _difficulty.Select(r.BotDifficulty == "easy" ? 0 : r.BotDifficulty == "hard" ? 2 : 1);
        _wins.Value = r.Wins; _time.Value = r.RoundSeconds; _sudden.ButtonPressed = r.SuddenDeath; _ghosts.ButtonPressed = r.Ghosts; _target.Value = r.ScoreTarget; _respawn.Value = r.RespawnSeconds;
        _syncing = false; _board.Document = _draft; _board.QueueRedraw(); Inspect(_board.CursorX, _board.CursorZ); ShowModeRules(r.Mode); ShowState();
    }
    private void UpdateFields()
    {
        if (_syncing || _draft == null) return;
        var r = _draft.Rules with { Name = _ruleName.Text, Mode = (ForgeMode)_mode.Selected, Bots = (int)_bots.Value, BotDifficulty = new[] { "easy", "normal", "hard" }[_difficulty.Selected], Wins = (int)_wins.Value, RoundSeconds = (int)_time.Value, SuddenDeath = _sudden.ButtonPressed, Ghosts = _ghosts.ButtonPressed, ScoreTarget = (int)_target.Value, RespawnSeconds = (int)_respawn.Value };
        Commit(_draft with { Map = _draft.Map with { Name = _mapName.Text }, Rules = r }, false);
        ShowModeRules(r.Mode);
        Notice("Draft changed. Save or playtest when ready.");
    }
    private void ShowModeRules(ForgeMode mode)
    {
        bool tally = mode == ForgeMode.Tally;
        _survivalRules.Visible = !tally; _tallyRules.Visible = tally;
        _modeDescription.Text = tally ? "Score by eliminating rivals. Bombers respawn." : "The last bomber standing wins each round.";
    }
    private void Paint(int x, int z)
    {
        if (_draft == null) return; var map = _draft.Map;
        if (x == 0 || z == 0 || x == map.Width - 1 || z == map.Height - 1) { Notice("The perimeter is a fixed wall."); return; }
        int index = z * map.Width + x; var c = map.Cells[index]; int tier = _tier.Selected; int tool = _tool.Selected;
        if (tool is >= 5 and <= 10 && c.Terrain != ForgeTerrain.Floor)
        {
            Notice("Props and spawns need flat floor. Choose a floor cell.");
            return;
        }
        ForgeMap updated;
        if (tool == 10)
        {
            // A seat has exactly one spawn, so Spawn ignores the brush and moves the seat's old marker.
            var cells = map.Cells.ToBuilder(); int seat = _seat.Selected + 1;
            for (int i = 0; i < cells.Count; i++) if (cells[i].Spawn == seat) cells[i] = cells[i] with { Spawn = 0 };
            cells[index] = c with { Spawn = seat, Prop = ForgeProp.None };
            updated = map with { Cells = cells.ToImmutable() };
        }
        else
        {
            if (tool == 0) c = new ForgeCell(ForgeTerrain.Floor, tier);
            else if (tool == 1) { var dx = new[] { 0, 1, 0, -1 }[_direction.Selected]; var dz = new[] { -1, 0, 1, 0 }[_direction.Selected]; c = new ForgeCell(ForgeTerrain.Ramp, tier, dx, dz); }
            else if (tool <= 4) c = new ForgeCell(tool == 2 ? ForgeTerrain.Wall : tool == 3 ? ForgeTerrain.Pit : ForgeTerrain.Water);
            else if (tool <= 9) c = c with { Prop = (ForgeProp)(tool - 4), Spawn = 0 };
            else c = c with { Prop = ForgeProp.None, Spawn = 0 };
            // Props and Erase only overlay the mirrored cell, so its terrain and tier survive.
            if (!ForgeBrush.TryPaint(map, x, z, c, (ForgeSymmetry)_symmetry.Selected, tool >= 5, out updated))
            {
                Notice("The mirrored cell needs flat floor for this prop. Nothing changed.");
                return;
            }
        }
        if (updated.Cells.SequenceEqual(map.Cells)) return;
        Commit(_draft with { Map = updated });
        Notice(HasUnsavedChanges ? "Draft changed. Validate before playtesting." : "Matches the saved creation.");
    }
    private void Inspect(int x, int z)
    {
        if (_draft == null || x >= _draft.Map.Width || z >= _draft.Map.Height) return;
        var c = _draft.Map.Cells[z * _draft.Map.Width + x]; _inspect.Text = $"Cell {x}, {z}  ·  {c.Terrain}  ·  tier {c.Tier}" + (c.Spawn > 0 ? $"  ·  seat {c.Spawn}" : c.Prop != ForgeProp.None ? $"  ·  {c.Prop}" : "");
    }
    private static void PushHistory(List<ForgeDocument> history, ForgeDocument document)
    {
        if (history.Count == HistoryLimit) history.RemoveAt(0);
        history.Add(document);
    }
    private void MoveHistory(List<ForgeDocument> from, List<ForgeDocument> to, string notice)
    {
        if (_draft == null || from.Count == 0) return;
        PushHistory(to, _draft);
        _draft = from[^1]; from.RemoveAt(from.Count - 1);
        _strokeCommitted = false; // A stroke continuing after undo starts a new history step.
        Sync(); Notice(notice);
    }
    private void Undo() => MoveHistory(_undo, _redo, "Undid change.");
    private void Redo() => MoveHistory(_redo, _undo, "Redid change.");
    private bool ValidateDraft()
    {
        if (_draft == null) return false;
        var errors = ForgeCompiler.Validate(_draft);
        Notice(errors.Count == 0 ? "Ready to play." : "Cannot play: " + errors[0] + (errors.Count > 1 ? $"  (+{errors.Count - 1} more)" : ""));
        return errors.Count == 0;
    }
    private void Validate() { ValidateDraft(); }
    private void Save()
    {
        if (_draft == null || _library == null) return;
        try { _library.Save(_draft); _saved = _draft; ShowState(); Notice("Saved to your local library."); }
        catch (Exception e) { Notice($"Could not save this draft: {e.Message}"); }
    }
    private void Play() { if (ValidateDraft() && _draft != null) PlaytestRequested?.Invoke(_draft); }
    public override void _UnhandledInput(InputEvent e)
    {
        if (!IsVisibleInTree() || _draft == null || _confirm.Visible || e is not InputEventJoypadButton { Pressed: true } button) return;
        if (button.ButtonIndex is JoyButton.Y or JoyButton.X)
        {
            if (button.ButtonIndex == JoyButton.Y) Undo(); else Redo();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (button.ButtonIndex is not (JoyButton.LeftShoulder or JoyButton.RightShoulder)) return;
        Control[] panels = [_board, _tool, _mode, _play];
        var focus = GetViewport().GuiGetFocusOwner();
        int current = Array.FindIndex(panels, panel => panel == focus || (focus is not null && panel.GetParent().IsAncestorOf(focus) && panel != _board));
        int direction = button.ButtonIndex == JoyButton.RightShoulder ? 1 : -1;
        panels[(Math.Max(0, current) + direction + panels.Length) % panels.Length].GrabFocus();
        GetViewport().SetInputAsHandled();
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (!IsVisibleInTree() || _draft == null || _confirm.Visible || e is not InputEventKey k || !k.Pressed || k.Echo || !(k.CtrlPressed||k.MetaPressed)) return;
        if (k.Keycode == Key.Z) { if (k.ShiftPressed) Redo(); else Undo(); GetViewport().SetInputAsHandled(); }
        else if (k.Keycode == Key.Y) { Redo(); GetViewport().SetInputAsHandled(); }
    }
}
