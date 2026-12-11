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
    private Label _status = null!, _libraryStatus = null!, _inspect = null!, _emptyLibrary = null!;
    private Label _focusCaption = null!;
    private Label _saveState = null!, _hint = null!, _toolName = null!, _layoutHint = null!;
    private Panel _boardPlate = null!, _palettePlate = null!, _rulesPlate = null!;
    private Control _paletteArea = null!, _rulesArea = null!, _actions = null!, _help = null!;
    private Control? _focusBeforeHelp;
    private ForgeChoice _layout = null!;
    private ForgePalette _tool = null!;
    private Button _keep = null!, _open = null!, _play = null!, _undoButton = null!, _redoButton = null!, _saveButton = null!, _helpClose = null!;
    private bool _inStroke, _strokeCommitted, _hooked;
    private SpinBox _width = null!, _height = null!;
    private LineEdit _mapName = null!, _ruleName = null!;
    private ForgeChoice _symmetry = null!, _tier = null!, _direction = null!, _seat = null!, _mode = null!, _difficulty = null!;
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
        else { libraryPane.Visible = false; _editorPane.Visible = true; if (restoreFocus) (_help.Visible ? (Control)_helpClose : _board).GrabFocus(); }
    }
    public void Notice(string message) { if (_status != null) _status.Text = message; if (_libraryStatus != null) _libraryStatus.Text = message; }
    public void RequestBack()
    {
        if (_libraryPane == null) { LeaveRequested?.Invoke(); return; }
        if (_confirm.Visible) { _confirm.Visible = false; _afterDiscard = null; _board.GrabFocus(); return; }
        if (_help.Visible) { ToggleHelp(); return; }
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
        var canvasHelp = StudioTheme.Hint(_libraryPane, "9–21 cells per side.\nThe outer wall is fixed.", 15);
        Place(canvasHelp, 974, 470, 386, 80);
        _libraryStatus = LabelAt(_libraryPane, "", 17); _libraryStatus.Name = "ForgeLibraryStatus"; _libraryStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart; Place(_libraryStatus, 76, 784, 1100, 65);
        var newButton = ButtonAt(_libraryPane, "ForgeNew", "New creation", NewDraft); Place(newButton, 76, 705, 230, 52);
        _open = ButtonAt(_libraryPane, "ForgeOpen", "Open selected", OpenSelected); Place(_open, 326, 705, 230, 52);
        var back = ButtonAt(_libraryPane, "ForgeBack", "Back", RequestBack); Place(back, 576, 705, 160, 52);
        _entries.ItemActivated += _ => OpenSelected();

        _editorPane = new Control { Name = "ForgeDraft" }; AddChild(_editorPane); _editorPane.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); _editorPane.Visible = false;
        var heading = StudioTheme.Heading(_editorPane, "FORGE", 34); Place(heading, 48, 24, 400, 50);
        _focusCaption = LabelAt(_editorPane, "", 18); _focusCaption.Name = "ForgeFocusCaption";
        _focusCaption.HorizontalAlignment = HorizontalAlignment.Center;
        Place(_focusCaption, 310, 34, 650, 32);
        _saveState = LabelAt(_editorPane, "", 17); _saveState.Name = "ForgeSaveState"; _saveState.HorizontalAlignment = HorizontalAlignment.Right; _saveState.MouseFilter = MouseFilterEnum.Pass; Place(_saveState, 640, 34, 748, 32);
        _palettePlate = Backplate(_editorPane, 32, 92, 254, 718); _boardPlate = Backplate(_editorPane, 296, 92, 676, 676); _rulesPlate = Backplate(_editorPane, 982, 92, 426, 718);
        _board = new ForgeBoard(); _editorPane.AddChild(_board); Place(_board, 310, 104, 650, 652); _board.PaintRequested += Paint; _board.CursorChanged += Inspect;
        _board.StrokeStarted += () => { _inStroke = true; _strokeCommitted = false; };
        _board.StrokeEnded += () => _inStroke = false;
        _status = LabelAt(_editorPane, "", 16); _status.Name = "ForgeStatus"; _status.AutowrapMode = TextServer.AutowrapMode.WordSmart; _status.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite; Place(_status, 310, 774, 480, 48);
        _inspect = StudioTheme.Hint(_editorPane, "", 16); _inspect.Name = "ForgeInspect"; _inspect.HorizontalAlignment = HorizontalAlignment.Right; _inspect.AutowrapMode = TextServer.AutowrapMode.Off; Place(_inspect, 800, 774, 160, 28);

        // Paint palette: pictogram tiles first, then only the settings the chosen tool uses.
        var left = new VBoxContainer(); _editorPane.AddChild(left); Place(left, 48, 108, 222, 690); left.AddThemeConstantOverride("separation", 12); _paletteArea = left;
        _tool = new ForgePalette { Name = "ForgeTool", Caption = "Paint tool", Details = tool => ToolHelp[tool], CustomMinimumSize = new(0, 296) };
        _tool.Configure(ToolNames); left.AddChild(_tool);
        _toolName = StudioTheme.Heading(left, "", 22); _toolName.Name = "ForgeToolName"; _toolName.HorizontalAlignment = HorizontalAlignment.Center;
        _tier = Option(left, "ForgeTier", "Floor tier", (c, at, size, i) => ForgeIcons.Tier(c, at, size, i), "0", "1", "2");
        _direction = Option(left, "ForgeDirection", "Ramp rises toward", (c, at, size, i) => ForgeIcons.Tool(c, 1, at, size, uphill: Uphill(i)), "North", "East", "South", "West");
        _seat = Option(left, "ForgeSeat", "Spawn seat", (c, at, size, i) => ForgeIcons.Spawn(c, at, size, i + 1), "1", "2", "3", "4", "5", "6", "7", "8");
        _symmetry = Option(left, "ForgeSymmetry", "Brush", (c, at, size, i) => ForgeIcons.Symmetry(c, at, size, (ForgeSymmetry)i), "Single", "Mirror left-right", "Mirror top-bottom");
        foreach (var setting in new[] { _tier, _direction, _seat, _symmetry }) setting.CustomMinimumSize = new(0, 56);
        _symmetry.SelectionChanged += () => { _board.Symmetry = (ForgeSymmetry)_symmetry.Selected; _board.QueueRedraw(); };
        foreach (var setting in new[] { _tier, _direction, _seat }) setting.SelectionChanged += PreviewTool;
        _tool.SelectionChanged += ShowToolSettings;

        // Rules: each row leads with a pictogram; names live in tooltips and accessible names.
        var rightScroll = new ScrollContainer { Name = "ForgeRulesScroll", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }; _editorPane.AddChild(rightScroll); Place(rightScroll, 999, 108, 390, 690);
        var right = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; rightScroll.AddChild(right); right.AddThemeConstantOverride("separation", 12); _rulesArea = right;
        _mapName = Field(GlyphRow(right, "Arena name", (c, at, size) => ForgeIcons.Arena(c, at, size)), "ForgeMapName", "Arena name");
        _ruleName = Field(GlyphRow(right, "Rules name", (c, at, size) => ForgeIcons.Ticket(c, at, size)), "ForgeRuleName", "Rules name");
        _mode = Option(right, "ForgeMode", "Mode", (c, at, size, i) => { if (i == 0) ForgeIcons.Crown(c, at, size); else ForgeIcons.Tally(c, at, size, StudioTheme.Ink); }, "Survival", "Tally");
        _mode.ShowName = true; _mode.Details = mode => ModeHelp[mode]; _mode.CustomMinimumSize = new(0, 52); _mode.Select(0);
        var cpu = GlyphRow(right, "CPU players", (c, at, size) => ForgeIcons.Robot(c, at, size, StudioTheme.Cream));
        _bots = Number(cpu, "ForgeBots", "CPU players", 1, 7); _bots.SizeFlagsHorizontal = SizeFlags.Fill; _bots.CustomMinimumSize = new(104, 44);
        _difficulty = Option(cpu, "ForgeDifficulty", "CPU difficulty", (c, at, size, i) => ForgeIcons.Difficulty(c, at, size * 1.4f, i + 1), "Easy", "Normal", "Hard");
        _difficulty.SizeFlagsHorizontal = SizeFlags.ExpandFill; _difficulty.CustomMinimumSize = new(0, 44);
        _time = Number(GlyphRow(right, "Time limit", (c, at, size) => ForgeIcons.Clock(c, at, size, StudioTheme.Cream)), "ForgeTime", "Time limit (seconds)", 60, 300, " s");
        _survivalRules = StudioTheme.Column(right, 12);
        _wins = Number(GlyphRow(_survivalRules, "Wins to victory", (c, at, size) => ArcadeIcons.Star(c, at, size * .8f, ArcadeTheme.Gold)), "ForgeWins", "Wins to victory", 1, 5);
        _sudden = Toggle(GlyphRow(_survivalRules, "Sudden death", (c, at, size) => ForgeIcons.Skull(c, at, size, StudioTheme.Cream)), "ForgeSuddenDeath", "Sudden death");
        _ghosts = Toggle(GlyphRow(_survivalRules, "Ghost comeback", (c, at, size) => ForgeIcons.Ghost(c, at, size, StudioTheme.Cream)), "ForgeGhosts", "Ghost comeback");
        _tallyRules = StudioTheme.Column(right, 12);
        _target = Number(GlyphRow(_tallyRules, "Eliminations to win", (c, at, size) => ForgeIcons.Target(c, at, size, StudioTheme.Cream)), "ForgeTarget", "Eliminations to win", 1, 20);
        _respawn = Number(GlyphRow(_tallyRules, "Respawn delay", (c, at, size) => ForgeIcons.Respawn(c, at, size, StudioTheme.Cream)), "ForgeRespawn", "Respawn delay (seconds)", 1, 6, " s");
        _mapName.TextChanged += _ => UpdateFields(); _ruleName.TextChanged += _ => UpdateFields();
        _mode.SelectionChanged += UpdateFields; _difficulty.SelectionChanged += UpdateFields;
        foreach (var spin in new[] { _bots, _wins, _time, _target, _respawn }) spin.ValueChanged += _ => UpdateFields();
        _sudden.Toggled += _ => UpdateFields(); _ghosts.Toggled += _ => UpdateFields();

        // Actions: pictogram keys with tooltips; Playtest keeps its word as the primary call to action.
        var actions = new HBoxContainer(); _editorPane.AddChild(actions); Place(actions, 48, 829, 1340, 46); actions.AddThemeConstantOverride("separation", 12); _actions = actions;
        var modifier = OS.GetName() == "macOS" ? "Cmd" : "Ctrl";
        IconButton(actions, "ForgeEditorBack", "Library", "Esc", ForgeIcons.Back, RequestBack);
        IconButton(actions, "ForgeHelp", "Help and legend", "F1", ForgeIcons.Help, ToggleHelp);
        actions.AddChild(new Control { CustomMinimumSize = new(12, 0) });
        _undoButton = IconButton(actions, "ForgeUndo", "Undo", modifier + "+Z", (c, at, size, ink) => ForgeIcons.Turn(c, at, size, ink, false), Undo);
        _redoButton = IconButton(actions, "ForgeRedo", "Redo", modifier + "+Y", (c, at, size, ink) => ForgeIcons.Turn(c, at, size, ink, true), Redo);
        actions.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        IconButton(actions, "ForgeValidate", "Check the arena is playable", "", ForgeIcons.Check, Validate);
        _saveButton = IconButton(actions, "ForgeSave", "Save to your library", "", ForgeIcons.Save, Save);
        _play = StudioTheme.Button(actions, "Playtest", Play, true); _play.Name = "ForgePlay"; _play.TooltipText = "Validate and play this arena";
        BuildHelp();
        _confirm = new ColorRect { Name = "ForgeConfirm", Visible = false, Color = new Color(0, 0, 0, .65f), MouseFilter = MouseFilterEnum.Stop }; AddChild(_confirm); _confirm.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var confirmCard = new PanelContainer(); confirmCard.AddThemeStyleboxOverride("panel", StudioTheme.Card(24, .98f)); _confirm.AddChild(confirmCard); Place(confirmCard, 420, 300, 600, 240);
        var confirmColumn = StudioTheme.Column(confirmCard, 14); StudioTheme.Heading(confirmColumn, "Discard unsaved changes?", 25); LabelAt(confirmColumn, "Your draft has changes that have not been saved.");
        var row = StudioTheme.Row(confirmColumn, 14); _keep = ButtonAt(row, "ForgeKeep", "Keep editing", () => { _confirm.Visible = false; _afterDiscard = null; _board.GrabFocus(); });
        var discard = ButtonAt(row, "ForgeDiscard", "Discard", () => { _confirm.Visible = false; var action = _afterDiscard; _afterDiscard = null; action?.Invoke(); });
        _keep.FocusNext = _keep.FocusPrevious = _keep.GetPathTo(discard);
        discard.FocusNext = discard.FocusPrevious = discard.GetPathTo(_keep);
        foreach (var choice in new ForgeChoice[] { _tool, _tier, _direction, _seat, _symmetry, _mode, _difficulty })
            choice.SelectionChanged += () => { if (choice.HasFocus()) _focusCaption.Text = choice.AccessibilityName; };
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
    private static readonly string[] ModeHelp =
    [
        "The last bomber standing wins each round.",
        "Score by eliminating rivals. Bombers respawn.",
    ];
    private void ShowLayoutHint() => _layoutHint.Text = LayoutHelp[_layout.Selected];
    /// <summary>The ramp chevron direction for a <see cref="_direction"/> index (North, East, South, West).</summary>
    private static int Uphill(int direction) => new[] { -2, 1, 2, -1 }[direction];
    private void ShowToolSettings()
    {
        int tool = _tool.Selected;
        bool seat = tool == 10;
        _toolName.Text = ToolNames[tool];
        _tier.Visible = tool is 0 or 1;
        _direction.Visible = tool == 1;
        _seat.Visible = seat;
        _symmetry.Visible = !seat;
        _board.Symmetry = seat ? ForgeSymmetry.Single : (ForgeSymmetry)_symmetry.Selected; _board.QueueRedraw();
        PreviewTool();
    }
    private void PreviewTool() => _tool.Preview(_seat.Selected + 1, _tier.Selected, Uphill(_direction.Selected));
    private void ShowHint()
    {
        var hub = ControllerHub.Current;
        var family = hub is null ? ControllerFamily.Keyboard : hub.ActiveFamily;
        if (family == ControllerFamily.Keyboard)
        {
            var modifier = OS.GetName() == "macOS" ? "Cmd" : "Ctrl";
            _hint.Text = "Click or Enter paints. Hold and drag, or hold Enter and move, for a line.\n"
                + $"WASD or arrows move the cursor or change a focused choice.\n{modifier}+Z undo  ·  {modifier}+Y redo  ·  F1 help  ·  Esc library";
            return;
        }
        string ButtonText(JoyButton button) => ControllerProfile.ButtonName(family, button);
        _hint.Text = $"{ButtonText(ControllerProfile.ConfirmButton(family))} paints. Hold it and move for a line.\n"
            + $"D-pad moves the cursor or changes a focused choice.\n{ButtonText(JoyButton.LeftShoulder)} / {ButtonText(JoyButton.RightShoulder)} switch panel  ·  "
            + $"{ButtonText(JoyButton.Y)} undo  ·  {ButtonText(JoyButton.X)} redo  ·  {ButtonText(ControllerProfile.CancelButton(family))} library";
    }
    /// <summary>Controls, tool legend and tier colors, kept off the canvas until asked for.</summary>
    private void BuildHelp()
    {
        _help = new ColorRect { Color = new Color(0, 0, 0, .55f), Visible = false, MouseFilter = MouseFilterEnum.Stop };
        _editorPane.AddChild(_help);
        _help.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var card = new PanelContainer { Name = "ForgeHelpCard" };
        card.AddThemeStyleboxOverride("panel", StudioTheme.Card(24, .98f));
        _help.AddChild(card);
        Place(card, 352, 90, 736, 700);
        var column = StudioTheme.Column(card, 14);
        var top = StudioTheme.Row(column, 12);
        var title = StudioTheme.Heading(top, "How to forge", 26); title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _helpClose = IconButton(top, "ForgeHelpClose", "Close help", "Esc", (c, at, size, ink) =>
        {
            c.DrawLine(at - new Vector2(size, size) * .5f, at + new Vector2(size, size) * .5f, ink, Math.Max(3, size * .2f), true);
            c.DrawLine(at + new Vector2(-size, size) * .5f, at + new Vector2(size, -size) * .5f, ink, Math.Max(3, size * .2f), true);
        }, ToggleHelp);
        _hint = LabelAt(column, "", 16); _hint.Name = "ForgeHint"; _hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var legend = new GridContainer { Columns = 2 }; legend.AddThemeConstantOverride("h_separation", 18); legend.AddThemeConstantOverride("v_separation", 8); column.AddChild(legend);
        for (int i = 0; i < ToolNames.Length; i++)
        {
            int tool = i;
            var row = GlyphRow(legend, ToolNames[i], (c, at, size) => ForgeIcons.Tool(c, tool, at, size * .9f));
            row.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            HelpText(row, $"{ToolNames[i]}  ·  {ToolHelp[i]}", 250);
        }
        HelpText(GlyphRow(column, "Floor tiers", (c, at, size) => ForgeIcons.Tier(c, at, size, 2)), "Floor tiers: linen 0, sage 1, blue 2. Corner steps count the tier.", 500);
        HelpText(GlyphRow(column, "Mirror brush", (c, at, size) => ForgeIcons.Symmetry(c, at, size, ForgeSymmetry.LeftRight)), "A mirror brush also paints the cell inside the dashed outline.", 500);
        _helpClose.FocusNeighborLeft = _helpClose.FocusNeighborRight = _helpClose.FocusNeighborBottom = _helpClose.FocusNeighborTop = _helpClose.FocusNext = _helpClose.FocusPrevious = _helpClose.GetPathTo(_helpClose);
    }
    private static void HelpText(Node row, string text, float width)
    {
        var label = LabelAt(row, text, 15); label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new(width, 0); label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }
    private void ToggleHelp()
    {
        if (_draft == null || _confirm.Visible) return;
        if (_help.Visible)
        {
            _help.Visible = false;
            (_focusBeforeHelp is { } previous && previous.IsVisibleInTree() ? previous : _board).GrabFocus();
            _focusBeforeHelp = null;
            return;
        }
        var focus = GetViewport().GuiGetFocusOwner();
        _focusBeforeHelp = focus ?? _board;
        _help.Visible = true; _helpClose.GrabFocus();
    }
    private void OnFocusChanged(Control focus)
    {
        if (_draft == null || !IsVisibleInTree()) return;
        bool Within(Control area) => focus == area || area.IsAncestorOf(focus);
        _focusCaption.Text = focus == _board || Within(_help) || Within(_confirm) ? "" : focus.AccessibilityName;
        Highlight(_boardPlate, focus == _board);
        Highlight(_palettePlate, Within(_paletteArea));
        Highlight(_rulesPlate, Within(_rulesArea));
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
        _saveState.Text = $"{(HasUnsavedChanges ? "●" : "✓")}  {state}";
        _saveState.TooltipText = $"{_undo.Count} undo  ·  {_redo.Count} redo";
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
    /// <summary>A pictogram choice; <paramref name="caption"/> names it for tooltips and screen readers.</summary>
    private static ForgeChoice Option(Node parent, string name, string caption, Action<CanvasItem, Vector2, float, int> glyph, params string[] values)
    {
        var choice = new ForgeChoice { Name = name, Caption = caption, Glyph = glyph, CustomMinimumSize = new(0, 38) };
        choice.Configure(values);
        parent.AddChild(choice);
        return choice;
    }
    /// <summary>A row led by a hoverable pictogram that carries the row's name.</summary>
    private static HBoxContainer GlyphRow(Node parent, string caption, Action<CanvasItem, Vector2, float> glyph)
    {
        var row = StudioTheme.Row(parent, 10);
        var icon = new Control { CustomMinimumSize = new(36, 36), TooltipText = caption, MouseFilter = MouseFilterEnum.Pass, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        icon.Draw += () => glyph(icon, icon.Size / 2, 15);
        row.AddChild(icon);
        return row;
    }
    /// <summary>A square key showing only a pictogram; its name and shortcut are in the tooltip and accessible name.</summary>
    private static Button IconButton(Node parent, string name, string caption, string shortcut, Action<CanvasItem, Vector2, float, Color> glyph, Action action)
    {
        var b = new Button { Name = name, Text = "", CustomMinimumSize = new(64, 46), AccessibilityName = caption, AccessibilityDescription = shortcut,
            TooltipText = shortcut.Length > 0 ? $"{caption}  ·  {shortcut}" : caption };
        b.Draw += () =>
        {
            float drop = b.GetDrawMode() is BaseButton.DrawMode.Pressed or BaseButton.DrawMode.HoverPressed ? 2 : 0;
            glyph(b, b.Size / 2 + new Vector2(0, drop), 13, b.Disabled ? new Color(StudioTheme.Muted, .8f) : StudioTheme.Ink);
        };
        parent.AddChild(b); b.Pressed += action; return b;
    }
    private static LineEdit Field(Node parent, string name, string caption)
    {
        var e = new LineEdit { Name = name, MaxLength = 120, PlaceholderText = caption, TooltipText = caption, AccessibilityName = caption, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        parent.AddChild(e); return e;
    }
    private static SpinBox Number(Node parent, string name, int min, int max, int step = 1) { var s = new SpinBox { Name = name, MinValue = min, MaxValue = max, Step = step, CustomMinimumSize = new(0, 36) }; parent.AddChild(s); return s; }
    private static SpinBox Number(Node parent, string name, string caption, int min, int max, string suffix = "")
    {
        var s = Number(parent, name, min, max);
        s.Suffix = suffix; s.TooltipText = caption; s.AccessibilityName = caption; s.GetLineEdit().AccessibilityName = caption;
        s.SizeFlagsHorizontal = SizeFlags.ExpandFill; s.CustomMinimumSize = new(0, 44);
        return s;
    }
    private static CheckButton Toggle(Node parent, string name, string caption)
    {
        var toggle = new CheckButton { Name = name, Text = caption, SizeFlagsHorizontal = SizeFlags.ExpandFill }; parent.AddChild(toggle); return toggle;
    }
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
            if (!ForgeBrush.TryPaint(map, x, z, c, (ForgeSymmetry)_symmetry.Selected, tool >= 5, out updated, out var reason))
            {
                Notice(reason);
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
        var c = _draft.Map.Cells[z * _draft.Map.Width + x];
        string top = c.Spawn > 0 ? $"Seat {c.Spawn}" : c.Prop != ForgeProp.None ? c.Prop.ToString() : c.Terrain is ForgeTerrain.Floor or ForgeTerrain.Ramp && c.Tier > 0 ? $"{c.Terrain} {c.Tier}" : c.Terrain.ToString();
        _inspect.Text = $"{x}, {z}  ·  {top}";
        _board.AccessibilityDescription = $"Cell {x}, {z}: {c.Terrain}, tier {c.Tier}" + (c.Spawn > 0 ? $", seat {c.Spawn}" : c.Prop != ForgeProp.None ? $", {c.Prop}" : "");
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
        if (!IsVisibleInTree() || _draft == null || _confirm.Visible || _help.Visible || e is not InputEventJoypadButton { Pressed: true } button) return;
        if (button.ButtonIndex is JoyButton.Y or JoyButton.X)
        {
            if (ControllerHub.Current?.Devices.Any(pad => pad.Mapped && pad.Device.RuntimeId == button.Device) != true) return;
            if (button.ButtonIndex == JoyButton.Y) Undo(); else Redo();
            GetViewport().SetInputAsHandled();
            return;
        }
        if (button.ButtonIndex is not (JoyButton.LeftShoulder or JoyButton.RightShoulder)) return;
        // Shoulders land on each area's main control: board, palette tools, mode, then Playtest.
        Control[] areas = [_board, _paletteArea, _rulesArea, _actions], panels = [_board, _tool, _mode, _play];
        var focus = GetViewport().GuiGetFocusOwner();
        int current = Array.FindIndex(areas, area => focus is not null && (area == focus || area.IsAncestorOf(focus)));
        int direction = button.ButtonIndex == JoyButton.RightShoulder ? 1 : -1;
        panels[(Math.Max(0, current) + direction + panels.Length) % panels.Length].GrabFocus();
        GetViewport().SetInputAsHandled();
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (!IsVisibleInTree() || _draft == null || _confirm.Visible || e is not InputEventKey k || !k.Pressed || k.Echo) return;
        if (k.Keycode == Key.F1) { ToggleHelp(); GetViewport().SetInputAsHandled(); return; }
        if (_help.Visible || !(k.CtrlPressed || k.MetaPressed)) return;
        if (k.Keycode == Key.Z) { if (k.ShiftPressed) Redo(); else Undo(); GetViewport().SetInputAsHandled(); }
        else if (k.Keycode == Key.Y) { Redo(); GetViewport().SetInputAsHandled(); }
    }
}
