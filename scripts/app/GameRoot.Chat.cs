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
        _chatPanel.AddThemeStyleboxOverride("panel", ArcadeTheme.Panel(new Color(ArcadeTheme.Night, .92f), ArcadeTheme.Aqua, 2, 12, 10));
        layer.AddChild(_chatPanel);
        var column = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _chatPanel.AddChild(column);
        _chatPrompt = ArcadeTheme.Text(column, "", 16, ArcadeTheme.Gold);
        _chatFeed = ArcadeTheme.Text(column, "", 17);
        _chatFeed.Name = "ChatFeed";
        _chatFeed.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _chatFeed.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
        _chatFeed.MouseFilter = _chatPrompt.MouseFilter = Control.MouseFilterEnum.Ignore;
        _chatEntry = new LineEdit { Name = "ChatEntry", Visible = false, MaxLength = RoomChat.MaxLength,
            PlaceholderText = "Message everyone in this room", ContextMenuEnabled = false };
        column.AddChild(_chatEntry);
        _chatEntry.AddThemeStyleboxOverride("normal", ArcadeTheme.Panel(ArcadeTheme.Cream, ArcadeTheme.Ink, 2, 8, 9));
        _chatEntry.AddThemeStyleboxOverride("focus", ArcadeTheme.Panel(Colors.Transparent, ArcadeTheme.Gold, 3, 8, 0));
        _chatEntry.TextChanged += _ => _chatPrompt.Text = ChatInstructions;
        _chatEntry.FocusExited += () => CloseChat(restore: false);
    }

    private const string ChatInstructions = "Room chat    Enter to send    Esc to cancel";
    private bool ChatKeyBound => ControlBindings.Actions(BindingScheme.Keyboard1)
        .Any(action => PlayerControls.Bound(0, action, ControlDefaults.Key(Key.T)));

    private bool ChatInput(InputEvent input)
    {
        if (!EditingChat)
        {
            if (!ChatAvailable || _preparingGraphics || input is not InputEventKey
                { Pressed: true, Echo: false, Keycode: Key.T, AltPressed: false, MetaPressed: false } key ||
                key.CtrlPressed != ChatKeyBound) return false;
            _chatOpener = GetViewport().GuiGetFocusOwner();
            _session!.ReleaseInputs();
            ControllerHub.Current.RearmControls();
            _chatEntry.Visible = true;
            _chatFeed.Text = string.Join("\n", _chatLines);
            _chatPrompt.Text = ChatInstructions;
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
        if (enter.Echo) return true;
        string text = _chatEntry.Text;
        if (string.IsNullOrWhiteSpace(text) || _session is NetworkSession room && room.TrySendChat(text))
            CloseChat();
        else
            _chatPrompt.Text = !RoomChat.Valid(text) ? "Use one line of plain text" :
                _session?.Status == "Connected" ? "Wait a second, then press Enter" : "Reconnecting… Try again shortly";
        return true;
    }

    private void CloseChat(bool restore = true)
    {
        if (!EditingChat) return;
        _chatEntry.Visible = false;
        _chatEntry.Clear();
        _chatFeed.Text = _chatLines.LastOrDefault() ?? "";
        ControllerHub.Current.RearmControls();
        if (restore && GodotObject.IsInstanceValid(_chatOpener) && _chatOpener!.IsVisibleInTree()
            && _chatOpener is not BaseButton { Disabled: true }) _chatOpener.GrabFocus();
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
        _chatUntil = Time.GetTicksMsec() + 7000;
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
        _chatPanel.Visible = EditingChat || recent || ScreenName != "Match";
        if (!_chatPanel.Visible) return;
        if (!EditingChat) _chatPrompt.Text = ChatKeyBound ? "Ctrl+T   Room chat" : "T   Room chat";
        _chatFeed.Visible = _chatLines.Count > 0 && (EditingChat || recent);
        _chatPanel.OffsetRight = EditingChat || recent ? 508 : 24 + _chatPrompt.GetMinimumSize().X + 22;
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
