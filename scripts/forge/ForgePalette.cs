using Godot;
using BlastCircuit.UI;
using System;

namespace BlastCircuit.Forge;

/// <summary>The paint tools as a grid of pictogram tiles. One focus stop: left/right cycle tools, a click picks a tile.</summary>
public partial class ForgePalette : ForgeChoice
{
    private const int Columns = 3;
    private const float Gap = 8;
    private int _hover = -1, _seat = 1, _tier, _uphill = -2;
    private int Rows => (ItemCount + Columns - 1) / Columns;
    private float Tile => (Size.X - Gap * (Columns - 1)) / Columns;

    /// <summary>The spawn, floor and ramp tiles preview the current seat, tier and uphill side.</summary>
    public void Preview(int seat, int tier, int uphill)
    {
        _seat = seat; _tier = tier; _uphill = uphill; QueueRedraw();
    }

    public override void _Ready()
    {
        base._Ready();
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "disabled", "focus" }) AddThemeStyleboxOverride(state, new StyleBoxEmpty());
        MouseDefaultCursorShape = CursorShape.PointingHand;
        GuiInput += input =>
        {
            if (input is not InputEventMouseMotion motion) return;
            int hover = IndexAt(motion.Position);
            if (hover != _hover) { _hover = hover; QueueRedraw(); }
        };
        MouseExited += () => { _hover = -1; QueueRedraw(); };
        FocusEntered += QueueRedraw; FocusExited += QueueRedraw;
        Resized += () => { if (Size.X > 0) CustomMinimumSize = new Vector2(0, Rows * Tile + (Rows - 1) * Gap); };
    }

    private Rect2 TileRect(int index) => new(new Vector2(index % Columns, index / Columns) * (Tile + Gap), new Vector2(Tile, Tile));
    private int IndexAt(Vector2 position)
    {
        for (int i = 0; i < ItemCount; i++) if (TileRect(i).HasPoint(position)) return i;
        return -1;
    }
    protected override bool DrawsFace => true;
    protected override int TargetAt(Vector2 position) { int index = IndexAt(position); return index < 0 ? Selected : index; }
    public override string _GetTooltip(Vector2 atPosition)
    {
        int index = IndexAt(atPosition);
        return index < 0 ? TooltipText : $"{ValueName(index)}\n{Details?.Invoke(index)}";
    }

    public override void _Draw()
    {
        bool focused = HasFocus();
        for (int i = 0; i < ItemCount; i++)
        {
            var rect = TileRect(i);
            bool selected = i == Selected;
            var fill = selected ? StudioTheme.Butter : i == _hover ? StudioTheme.ButterSoft : StudioTheme.Paper;
            if (selected && focused) DrawStyleBox(StudioTheme.Panel(Colors.Transparent, StudioTheme.Clay, 4, 16, 0), rect.Grow(5));
            DrawStyleBox(StudioTheme.Panel(fill, selected ? StudioTheme.Ink : StudioTheme.Line, selected ? 3 : 2, 12, 0), rect);
            ForgeIcons.Tool(this, i, rect.GetCenter(), rect.Size.X * .3f, _seat, _tier, _uphill);
        }
    }
}
