using Godot;
using Bomber.Game.Forge;
using BlastCircuit.UI;
using System;

namespace BlastCircuit.Forge;

/// <summary>The snapped drafting grid. A held mouse button or held confirm paints one grouped stroke.</summary>
public partial class ForgeBoard : Control
{
    private ForgeDocument? _document;
    private bool _mouseStroke, _confirmStroke;
    public ForgeDocument? Document
    {
        get => _document;
        set { _document = value; if (value != null) { CursorX = Math.Clamp(CursorX, 0, value.Map.Width - 1); CursorZ = Math.Clamp(CursorZ, 0, value.Map.Height - 1); } }
    }
    public int CursorX { get; private set; } = 1;
    public int CursorZ { get; private set; } = 1;
    public ForgeSymmetry Symmetry { get; set; }
    public event Action<int, int>? PaintRequested;
    public event Action<int, int>? CursorChanged;
    /// <summary>Paints between a start and an end belong to one undo step.</summary>
    public event Action? StrokeStarted, StrokeEnded;

    public ForgeBoard()
    {
        Name = "ForgeBoard"; FocusMode = FocusModeEnum.All; MouseFilter = MouseFilterEnum.Stop; AccessibilityName = "Arena board";
        FocusEntered += QueueRedraw;
        FocusExited += () => { EndStroke(); QueueRedraw(); };
    }
    private float CellSize => Document == null ? 1 : Math.Min(Size.X / Document.Map.Width, Size.Y / Document.Map.Height);
    private Vector2 Origin => Document == null ? Vector2.Zero : (Size - new Vector2(Document.Map.Width, Document.Map.Height) * CellSize) / 2;
    public override void _Draw()
    {
        if (Document == null) return;
        var map = Document.Map; float s = CellSize; var origin = Origin;
        var frame = new Rect2(origin - new Vector2(4, 4), new Vector2(map.Width, map.Height) * s + new Vector2(8, 8));
        DrawRect(frame, StudioTheme.Ink);
        if (HasFocus()) DrawRect(frame, StudioTheme.Clay, false, 2);
        for (int z = 0; z < map.Height; z++) for (int x = 0; x < map.Width; x++)
        {
            var c = map.Cells[z * map.Width + x]; var p = origin + new Vector2(x, z) * s;
            var cell = new Rect2(p + Vector2.One, new Vector2(s - 2, s - 2));
            ForgeIcons.Terrain(this, cell, c.Terrain, c.Tier, ForgeIcons.Uphill(c.RampX, c.RampZ));
            if (c.Spawn > 0) ForgeIcons.Spawn(this, cell.GetCenter(), s * .36f, c.Spawn);
            else if (c.Prop != ForgeProp.None) ForgeIcons.Prop(this, cell.GetCenter(), s * .34f, c.Prop);
        }
        // Draw the cursor last so neighbouring cells never cover its ring. Each ring pairs a dark and a light
        // stroke so it stays visible on every terrain color, including butter ramps.
        var cursor = origin + new Vector2(CursorX, CursorZ) * s;
        if (Symmetry != ForgeSymmetry.Single)
        {
            var (otherX, otherZ) = ForgeBrush.ReflectedCell(map, CursorX, CursorZ, Symmetry);
            var mirror = origin + new Vector2(otherX, otherZ) * s;
            if (mirror != cursor) Ring(new Rect2(mirror + new Vector2(4, 4), new Vector2(s - 8, s - 8)), StudioTheme.Paper, 2, dashed: true);
        }
        Ring(new Rect2(cursor + new Vector2(2, 2), new Vector2(s - 4, s - 4)), HasFocus() ? StudioTheme.Clay : new Color(StudioTheme.Clay, .6f), 3, dashed: false);
    }
    /// <summary>An ink outline under a lighter inner stroke; the mirror ring is dashed so it never reads as the cursor.</summary>
    private void Ring(Rect2 rect, Color light, float width, bool dashed)
    {
        DrawRect(rect, StudioTheme.Ink, false, width + 3);
        if (!dashed) { DrawRect(rect, light, false, width); return; }
        Vector2[] corners = [rect.Position, new(rect.End.X, rect.Position.Y), rect.End, new(rect.Position.X, rect.End.Y)];
        for (int i = 0; i < 4; i++) DrawDashedLine(corners[i], corners[(i + 1) % 4], light, width, Math.Max(4, rect.Size.X / 6));
    }
    private bool CellAt(Vector2 position, out int x, out int z)
    {
        var cell = (position - Origin) / CellSize; x = (int)Math.Floor(cell.X); z = (int)Math.Floor(cell.Y);
        return Document != null && x >= 0 && z >= 0 && x < Document.Map.Width && z < Document.Map.Height;
    }
    private void MoveTo(int x, int z, bool paint)
    {
        bool moved = x != CursorX || z != CursorZ;
        CursorX = x; CursorZ = z;
        if (moved) CursorChanged?.Invoke(x, z);
        if (paint) PaintRequested?.Invoke(x, z);
        QueueRedraw();
    }
    private void EndStroke()
    {
        if (!_mouseStroke && !_confirmStroke) return;
        _mouseStroke = _confirmStroke = false;
        StrokeEnded?.Invoke();
    }
    public override void _GuiInput(InputEvent e)
    {
        if (Document == null) return;
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } m)
        {
            if (m.Pressed && CellAt(m.Position, out int x, out int z))
            {
                GrabFocus(); EndStroke(); _mouseStroke = true; StrokeStarted?.Invoke();
                MoveTo(x, z, true); AcceptEvent();
            }
            else if (!m.Pressed && _mouseStroke) { EndStroke(); AcceptEvent(); }
        }
        else if (e is InputEventMouseMotion motion && _mouseStroke)
        {
            if ((motion.ButtonMask & MouseButtonMask.Left) == 0) EndStroke();
            else if (CellAt(motion.Position, out int x, out int z) && (x != CursorX || z != CursorZ))
            {
                var line = Geometry2D.BresenhamLine(new(CursorX, CursorZ), new(x, z));
                foreach (var point in line)
                    if (point.X != CursorX || point.Y != CursorZ) MoveTo(point.X, point.Y, true);
            }
            AcceptEvent();
        }
        else if (e.IsActionReleased("ui_accept"))
        {
            if (_confirmStroke) { EndStroke(); AcceptEvent(); }
        }
        else
        {
            int dx = e.IsActionPressed("ui_left", allowEcho: true) ? -1 : e.IsActionPressed("ui_right", allowEcho: true) ? 1 : 0;
            int dz = e.IsActionPressed("ui_up", allowEcho: true) ? -1 : e.IsActionPressed("ui_down", allowEcho: true) ? 1 : 0;
            if (dx != 0 || dz != 0)
            {
                // Holding confirm while moving draws a line; check the live state so a lost release cannot stick.
                if (_confirmStroke && !Input.IsActionPressed("ui_accept")) EndStroke();
                MoveTo(Math.Clamp(CursorX + dx, 0, Document.Map.Width - 1), Math.Clamp(CursorZ + dz, 0, Document.Map.Height - 1), _confirmStroke);
                AcceptEvent();
            }
            else if (e.IsActionPressed("ui_accept"))
            {
                EndStroke(); _confirmStroke = true; StrokeStarted?.Invoke();
                PaintRequested?.Invoke(CursorX, CursorZ); AcceptEvent();
            }
        }
    }
}
