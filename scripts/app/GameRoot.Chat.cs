using System.Text.Json;
using BlastCircuit.InputDevices;
using BlastCircuit.UI;
using Bomber.Client.Controls;
using Bomber.Client.Sessions;
using Bomber.Game.Online;
using Godot;

namespace BlastCircuit.App;

public partial class GameRoot
{
    private PanelContainer _chatPanel = null!;
    private Label _chatPrompt = null!, _chatFeed = null!;
    private LineEdit _chatEntry = null!;
    private Control? _chatOpener;
    private readonly Queue<string> _chatLines = new();
    private ulong _chatUntil;
    private float _previewWidth;
    private bool EditingChat => _chatEntry is { Visible: true };
    private bool ChatAvailable => _session is NetworkSession { Party.Chat: true, IsEnded: false } &&
        (ScreenName is "Lobby" or "Match" or "Results" || ScreenName == "Setup" && _postMatchSetup);

    private void BuildChat(CanvasLayer layer)
    {
        _chatPanel = new PanelContainer
        {
            Name = "RoomChat", Visible = false, Theme = ArcadeTheme.Create(),
            AnchorTop = 1, AnchorBottom = 1, GrowVertical = Control.GrowDirection.Begin,
            OffsetLeft = 24, MouseFilter = Control.MouseFilterEnum.Ignore
        };
        _chatPanel.AddThemeStyleboxOverride("panel", ArcadeTheme.Panel(new Color(ArcadeTheme.Night, .86f), null, 0, 8, 6));
        layer.AddChild(_chatPanel);
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _chatPanel.AddChild(column);
        _chatPrompt = ArcadeTheme.Text(column, "", 15, ArcadeTheme.Gold);
        _chatFeed = ArcadeTheme.Text(column, "", 16);
        _chatFeed.Name = "ChatFeed";
        _chatFeed.ClipText = true;
        _chatFeed.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _chatFeed.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _chatFeed.MouseFilter = _chatPrompt.MouseFilter = Control.MouseFilterEnum.Ignore;
        _chatEntry = new LineEdit { Name = "ChatEntry", Visible = false, MaxLength = RoomChat.MaxLength,
            PlaceholderText = "Room chat   ·   Enter sends, Esc cancels", ContextMenuEnabled = false };
        _chatEntry.AddThemeFontSizeOverride("font_size", 16);
        column.AddChild(_chatEntry);
        _chatEntry.AddThemeStyleboxOverride("normal", ArcadeTheme.Panel(ArcadeTheme.Cream, ArcadeTheme.Ink, 1, 6, 6));
        _chatEntry.AddThemeStyleboxOverride("focus", ArcadeTheme.Panel(Colors.Transparent, ArcadeTheme.Gold, 2, 6, 0));
        _chatEntry.TextChanged += _ => _chatPrompt.Visible = false;
        _chatEntry.FocusExited += () => CloseChat(restore: false);
    }

    private static Key ChatKey
    {
        get
        {
            bool Free(Key key) => ControllerHub.Current.Controls.ActionFor(BindingScheme.Keyboard1, ControlDefaults.Key(key)) is null;
            // Delete is reserved from gameplay even when both preferred letters are bound.
            return Free(Key.T) ? Key.T : Free(Key.Y) ? Key.Y : Key.Delete;
        }
    }

    private bool ChatInput(InputEvent input)
    {
        if (!EditingChat)
        {
            if (!ChatAvailable || _preparingGraphics || input is not InputEventKey
                { Pressed: true, Echo: false, AltPressed: false, MetaPressed: false, CtrlPressed: false, ShiftPressed: false } key ||
                (key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode) != ChatKey) return false;
            _chatOpener = GetViewport().GuiGetFocusOwner();
            _session!.ReleaseInputs();
            ControllerHub.Current.RearmControls();
            _chatEntry.Visible = true;
            _chatFeed.Text = string.Join("\n", _chatLines);
            _chatPrompt.Visible = false;
            _chatFeed.ClipText = false;
            _chatFeed.TextOverrunBehavior = TextServer.OverrunBehavior.NoTrimming;
            _chatFeed.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            UpdateChat();
            _chatEntry.GrabFocus();
            return true;
        }
        if (input.IsActionPressed("ui_cancel"))
        {
            CloseChat();
            return true;
        }
        if (input is not InputEventKey { Pressed: true, Keycode: Key.Enter or Key.KpEnter } enter) return false;
        if (enter.AltPressed && enter.Keycode == Key.Enter) return false;
        if (enter.Echo || enter.AltPressed || enter.CtrlPressed || enter.MetaPressed || enter.ShiftPressed) return true;
        string text = _chatEntry.Text;
        if (string.IsNullOrWhiteSpace(text) || _session is NetworkSession room && room.TrySendChat(text))
            CloseChat();
        else
        {
            _chatPrompt.Visible = true;
            _chatPrompt.Text = !RoomChat.Valid(text) ? "Use one line of plain text" :
                _session?.Status == "Connected" ? "Wait a second, then press Enter" : "Reconnecting… Try again shortly";
        }
        return true;
    }

    private void CloseChat(bool restore = true)
    {
        if (!EditingChat) return;
        _chatEntry.Visible = false;
        _chatEntry.Clear();
        _chatFeed.AutowrapMode = TextServer.AutowrapMode.Off;
        _chatFeed.ClipText = true;
        _chatFeed.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        ControllerHub.Current.IgnoreHeldMovementKeys();
        _chatFeed.Text = _chatLines.LastOrDefault() ?? "";
        ControllerHub.Current.RearmControls();
        if (restore && GodotObject.IsInstanceValid(_chatOpener) && _chatOpener!.IsVisibleInTree()
            && _chatOpener is not BaseButton { Disabled: true }) _chatOpener.GrabFocus();
        else if (restore) _menu.FocusPresentedScreen(restore: true);
        _chatOpener = null;
    }

    private void ReceiveChat(JsonElement data)
    {
        if (data.ValueKind != JsonValueKind.Object || !data.TryGetProperty("slot", out var seat) ||
            seat.ValueKind != JsonValueKind.Number || !seat.TryGetInt32(out int slot) || slot is < 0 or > 7 ||
            !data.TryGetProperty("name", out var name) || name.ValueKind != JsonValueKind.String ||
            !data.TryGetProperty("text", out var body) || body.ValueKind != JsonValueKind.String ||
            !RoomChat.Valid(body.GetString()!)) return;
        string tag = $"P{slot + 1}";
        string sender = name.GetString()!;
        if (sender != tag && RoomChat.Valid(sender)) tag += " " + sender;
        if (_chatLines.Count == 3) _chatLines.Dequeue();
        _chatLines.Enqueue($"{tag}   {body.GetString()}");
        _chatFeed.Text = EditingChat ? string.Join("\n", _chatLines) : _chatLines.Last();
        _previewWidth = Math.Min(354, ArcadeTheme.Body.GetStringSize(_chatLines.Last(), fontSize: 16).X + 20);
        _chatUntil = Time.GetTicksMsec() + 5000;
    }

    private void UpdateChat()
    {
        if (!ChatAvailable)
        {
            CloseChat(restore: false);
            _chatPanel.Visible = false;
            return;
        }
        bool recent = _chatLines.Count > 0 && Time.GetTicksMsec() < _chatUntil;
        _chatPanel.Visible = EditingChat || recent || ScreenName == "Lobby";
        if (!_chatPanel.Visible) return;
        if (!EditingChat)
        {
            _chatPrompt.Visible = !recent;
            if (!recent)
            {
                _chatPrompt.Text = ControlPrompts.Label(ControlDefaults.Key(ChatKey), ControllerFamily.Keyboard) + "  Chat";
            }
        }
        _chatFeed.Visible = _chatLines.Count > 0 && (EditingChat || recent);
        float width = EditingChat ? 354 : recent ? _previewWidth : _chatPrompt.GetMinimumSize().X + 16;
        _chatPanel.OffsetRight = _chatPanel.OffsetLeft + width;
        float bottom = _roomMessages.Visible ? _roomMessages.OffsetTop - 12 : _hud.Visible ? -82 : -72;
        _chatPanel.OffsetBottom = bottom;
        _chatPanel.OffsetTop = bottom - _chatPanel.GetCombinedMinimumSize().Y;
    }

    private void ClearChat()
    {
        if (_chatPanel is null) return;
        CloseChat(restore: false);
        _chatLines.Clear();
        _chatFeed.Text = "";
        _chatPanel.Visible = false;
    }
}
