using Godot;
using Bomber.Game.Forge;
using BlastCircuit.UI;
using System;

namespace BlastCircuit.Forge;

public partial class ForgeBoard : Control
{
    private ForgeDocument? _document;
    public ForgeDocument? Document
    {
        get => _document;
        set { _document = value; if (value != null) { CursorX = Math.Clamp(CursorX, 0, value.Map.Width - 1); CursorZ = Math.Clamp(CursorZ, 0, value.Map.Height - 1); } }
    }
    public int CursorX { get; private set; } = 1;
    public int CursorZ { get; private set; } = 1;
    public event Action<int, int>? PaintRequested;
    public event Action<int, int>? CursorChanged;

    public ForgeBoard() { Name = "ForgeBoard"; FocusMode = FocusModeEnum.All; MouseFilter = MouseFilterEnum.Stop; }
    private float CellSize => Document == null ? 1 : Math.Min(Size.X / Document.Map.Width, Size.Y / Document.Map.Height);
    private Vector2 Origin => Document == null ? Vector2.Zero : (Size - new Vector2(Document.Map.Width, Document.Map.Height) * CellSize) / 2;
    public override void _Draw()
    {
        if (Document == null) return;
        var map = Document.Map; float s = CellSize; var origin = Origin;
        DrawRect(new Rect2(origin - new Vector2(4, 4), new Vector2(map.Width, map.Height) * s + new Vector2(8, 8)), StudioTheme.Ink);
        for (int z = 0; z < map.Height; z++) for (int x = 0; x < map.Width; x++)
        {
            var c = map.Cells[z * map.Width + x]; var p = origin + new Vector2(x, z) * s;
            Color color = c.Terrain switch { ForgeTerrain.Wall => StudioTheme.InkSoft, ForgeTerrain.Pit => StudioTheme.Night, ForgeTerrain.Water => StudioTheme.Teal, ForgeTerrain.Ramp => StudioTheme.Butter, _ => c.Tier switch { 1 => StudioTheme.Sage, 2 => StudioTheme.Slate, _ => StudioTheme.Linen } };
            DrawRect(new Rect2(p + Vector2.One, new Vector2(s - 2, s - 2)), color);
            string mark = c.Spawn > 0 ? c.Spawn.ToString() : c.Prop switch { ForgeProp.Crate => "C", ForgeProp.Fire => "F", ForgeProp.Bomb => "B", ForgeProp.Heart => "H", ForgeProp.Remote => "R", _ => c.Terrain == ForgeTerrain.Ramp ? (c.RampX > 0 ? ">" : c.RampX < 0 ? "<" : c.RampZ > 0 ? "v" : "^") : c.Terrain == ForgeTerrain.Floor && c.Tier > 0 ? c.Tier.ToString() : "" };
            if (mark.Length > 0) DrawString(StudioTheme.Display, p + new Vector2(s * .3f, s * .72f), mark, fontSize: Math.Max(12, (int)(s * .55f)), modulate: c.Spawn > 0 ? StudioTheme.ClayDeep : StudioTheme.Ink);
            if (x == CursorX && z == CursorZ) DrawRect(new Rect2(p + new Vector2(2, 2), new Vector2(s - 4, s - 4)), StudioTheme.Clay, false, 3);
        }
    }
    public override void _GuiInput(InputEvent e)
    {
        if (Document == null) return;
        if (e is InputEventMouseButton m && m.Pressed && m.ButtonIndex == MouseButton.Left)
        {
            var cell = (m.Position - Origin) / CellSize; int x = (int)Math.Floor(cell.X), z = (int)Math.Floor(cell.Y);
            if (x >= 0 && z >= 0 && x < Document.Map.Width && z < Document.Map.Height) { CursorX = x; CursorZ = z; GrabFocus(); CursorChanged?.Invoke(x, z); PaintRequested?.Invoke(x, z); QueueRedraw(); AcceptEvent(); }
        }
        else
        {
            int dx = e.IsActionPressed("ui_left", allowEcho: true) ? -1 : e.IsActionPressed("ui_right", allowEcho: true) ? 1 : 0;
            int dz = e.IsActionPressed("ui_up", allowEcho: true) ? -1 : e.IsActionPressed("ui_down", allowEcho: true) ? 1 : 0;
            if (dx != 0 || dz != 0) { CursorX = Math.Clamp(CursorX + dx, 0, Document.Map.Width - 1); CursorZ = Math.Clamp(CursorZ + dz, 0, Document.Map.Height - 1); CursorChanged?.Invoke(CursorX, CursorZ); QueueRedraw(); AcceptEvent(); }
            else if (e.IsActionPressed("ui_accept")) { PaintRequested?.Invoke(CursorX, CursorZ); AcceptEvent(); }
        }
    }
}
