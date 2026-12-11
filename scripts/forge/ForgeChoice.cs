using Godot;
using BlastCircuit.UI;
using System;

namespace BlastCircuit.Forge;

/// <summary>An inline editor selector using the same input actions as the board.</summary>
/// <remarks>
/// Left and right cycle the value in place. A click on the left half steps back, the right half forwards.
/// With a <see cref="Glyph"/> the face shows a pictogram instead of the value's name; the name stays
/// available as the tooltip and the accessible name, prefixed with <see cref="Caption"/>.
/// </remarks>
public partial class ForgeChoice : Button
{
    private string[] _values = [];
    private int? _pressedTarget;
    public int Selected { get; private set; }
    public int ItemCount => _values.Length;
    /// <summary>What the choice sets, such as "Ramp rises toward". Spoken and shown in the tooltip.</summary>
    public string Caption { get; init; } = "";
    /// <summary>Draws value <c>index</c> centered on a point with a half-size.</summary>
    public Action<CanvasItem, Vector2, float, int>? Glyph { get; init; }
    /// <summary>Writes the value's name beside the glyph, for short names that carry meaning (modes).</summary>
    public bool ShowName { get; set; }
    /// <summary>Optional longer explanation for the tooltip.</summary>
    public Func<int, string>? Details { get; set; }
    public event Action? SelectionChanged;
    public string ValueName(int index) => _values[index];

    public override void _Ready()
    {
        GuiInput += input =>
        {
            if (input.IsActionPressed("ui_left", allowEcho: true)) { Change(-1); AcceptEvent(); }
            else if (input.IsActionPressed("ui_right", allowEcho: true)) { Change(1); AcceptEvent(); }
            else if (input is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
                _pressedTarget = TargetAt(click.Position);
            else if (input.IsActionPressed("ui_accept"))
                _pressedTarget = null;
        };
        Pressed += () =>
        {
            int target = _pressedTarget ?? (Selected + 1) % ItemCount;
            _pressedTarget = null;
            if (target != Selected) { Select(target); SelectionChanged?.Invoke(); }
        };
    }

    /// <summary>True when the control paints its own face instead of the value's name.</summary>
    protected virtual bool DrawsFace => Glyph != null;
    /// <summary>The value a click at <paramref name="position"/> chooses.</summary>
    protected virtual int TargetAt(Vector2 position) => (Selected + (position.X < Size.X / 2 ? -1 : 1) + ItemCount) % ItemCount;

    public void Configure(string[] values)
    {
        if (values.Length == 0) throw new ArgumentException("An editor choice needs at least one value.", nameof(values));
        _values = values;
        Select(0);
    }

    public void Select(int index)
    {
        Selected = index;
        string spoken = Caption.Length > 0 ? $"{Caption}: {_values[index]}" : _values[index];
        Text = DrawsFace ? "" : $"‹  {_values[index]}  ›";
        AccessibilityName = spoken;
        TooltipText = Details == null ? spoken : $"{spoken}\n{Details(index)}";
        QueueRedraw();
    }

    private void Change(int direction)
    {
        Select((Selected + direction + ItemCount) % ItemCount);
        SelectionChanged?.Invoke();
    }

    public override void _Draw()
    {
        if (Glyph == null) return;
        // The raised key's face drops onto its lip while pressed; move the drawing with it.
        float drop = GetDrawMode() is DrawMode.Pressed or DrawMode.HoverPressed ? 2 : 0;
        float mid = Size.Y / 2 + drop, s = Size.Y * .3f;
        var arrow = Disabled ? new Color(StudioTheme.Muted, .6f) : HasFocus() ? StudioTheme.Clay : StudioTheme.Sand;
        ArcadeIcons.Chevron(this, new Vector2(16, mid), 6, -1, arrow);
        ArcadeIcons.Chevron(this, new Vector2(Size.X - 16, mid), 6, 1, arrow);
        if (!ShowName) { Glyph(this, new Vector2(Size.X / 2, mid), s, Selected); return; }
        var font = StudioTheme.Display; int size = 19;
        string name = _values[Selected];
        float width = font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X, gap = 10, start = (Size.X - (s * 2 + gap + width)) / 2;
        Glyph(this, new Vector2(start + s, mid), s, Selected);
        DrawString(font, new Vector2(start + s * 2 + gap, mid + (font.GetAscent(size) - font.GetDescent(size)) / 2), name, HorizontalAlignment.Left, -1, size,
            Disabled ? StudioTheme.Muted : StudioTheme.Ink);
    }
}
