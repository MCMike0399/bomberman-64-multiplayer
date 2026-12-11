using Godot;
using Bomber.Game.Forge;
using BlastCircuit.UI;
using System;

namespace BlastCircuit.Forge;

/// <summary>Pictograms shared by the Forge palette, board, rules and action bar.</summary>
/// <remarks>
/// The palette draws terrain with the same <see cref="Terrain"/> routine as the board, so a selected tool
/// looks like the cell it paints. Tiers also carry step pips so they never depend on color alone.
/// </remarks>
public static class ForgeIcons
{
    public static readonly Color Wood = new("c08a4f"), WoodDark = new("7d5530"), Mortar = new("3f3833"), RemoteBlue = new("3b62b8"), BombBody = new("34303f");
    private static Color Ink => StudioTheme.Ink;

    public static Color TierColor(int tier) => tier switch { 1 => StudioTheme.Sage, 2 => StudioTheme.Slate, _ => StudioTheme.Linen };
    public static Color TerrainColor(ForgeTerrain terrain, int tier) => terrain switch
    {
        ForgeTerrain.Wall => StudioTheme.InkSoft, ForgeTerrain.Pit => StudioTheme.Night, ForgeTerrain.Water => StudioTheme.Teal,
        ForgeTerrain.Ramp => StudioTheme.Butter, _ => TierColor(tier),
    };
    /// <summary>The arrow direction used by <see cref="ArcadeIcons.Chevron"/> for a ramp's uphill side.</summary>
    public static int Uphill(int rampX, int rampZ) => rampX > 0 ? 1 : rampX < 0 ? -1 : rampZ > 0 ? 2 : -2;

    /// <summary>A terrain surface filling <paramref name="r"/>: bricks, waves, a hole, an uphill chevron or a flat tier.</summary>
    public static void Terrain(CanvasItem c, Rect2 r, ForgeTerrain terrain, int tier, int uphill = -2)
    {
        c.DrawRect(r, TerrainColor(terrain, tier));
        float u = Math.Min(r.Size.X, r.Size.Y), line = Math.Max(1.5f, u * .05f);
        switch (terrain)
        {
            case ForgeTerrain.Wall:
                for (int row = 1; row < 3; row++) c.DrawLine(r.Position + new Vector2(0, r.Size.Y * row / 3), r.Position + new Vector2(r.Size.X, r.Size.Y * row / 3), Mortar, line);
                for (int row = 0; row < 3; row++)
                {
                    float x = r.Size.X * (row % 2 == 0 ? .5f : .25f);
                    for (; x < r.Size.X; x += r.Size.X * .5f)
                        c.DrawLine(r.Position + new Vector2(x, r.Size.Y * row / 3), r.Position + new Vector2(x, r.Size.Y * (row + 1) / 3), Mortar, line);
                }
                c.DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, line)), new Color(1, 1, 1, .18f));
                break;
            case ForgeTerrain.Pit:
                var hole = r.GetCenter();
                c.DrawSetTransform(hole, 0, new Vector2(1, .62f));
                c.DrawCircle(Vector2.Zero, u * .38f, StudioTheme.Edge);
                c.DrawCircle(new Vector2(0, u * .04f), u * .32f, new Color("0d0b0e"));
                c.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                break;
            case ForgeTerrain.Water:
                for (int wave = 0; wave < 2; wave++)
                {
                    float y = r.Position.Y + r.Size.Y * (.38f + wave * .26f);
                    var points = new Vector2[9];
                    for (int i = 0; i < points.Length; i++)
                        points[i] = new Vector2(r.Position.X + r.Size.X * (.16f + i * .085f), y + Mathf.Sin(i * Mathf.Pi / 2) * u * .06f);
                    c.DrawPolyline(points, new Color(StudioTheme.Paper, .8f), line, true);
                }
                break;
            case ForgeTerrain.Ramp:
                ArcadeIcons.Chevron(c, r.GetCenter(), u * .3f, uphill, StudioTheme.Clay);
                TierPips(c, r, tier);
                break;
            default:
                TierPips(c, r, tier);
                break;
        }
    }
    /// <summary>Small corner steps for a raised tier, so tiers do not depend on color alone.</summary>
    private static void TierPips(CanvasItem c, Rect2 r, int tier)
    {
        float u = Math.Min(r.Size.X, r.Size.Y), pip = Math.Max(3, u * .11f);
        for (int i = 0; i < tier; i++)
            c.DrawRect(new Rect2(r.Position + new Vector2(u * .1f + i * pip * 1.5f, u * .1f), new Vector2(pip, pip)), new Color(Ink, .55f));
    }
    public static void Prop(CanvasItem c, Vector2 center, float s, ForgeProp prop)
    {
        switch (prop)
        {
            case ForgeProp.Crate: Crate(c, center, s); break;
            case ForgeProp.Fire: ArcadeIcons.Flame(c, center + new Vector2(0, s * .12f), s * .9f); break;
            case ForgeProp.Bomb: ArcadeIcons.Bomb(c, center + new Vector2(-s * .12f, s * .14f), s * .62f, BombBody, .8f); break;
            case ForgeProp.Heart: ArcadeIcons.Heart(c, center + new Vector2(0, s * .05f), s * .72f); break;
            case ForgeProp.Remote: ArcadeIcons.Bomb(c, center + new Vector2(0, s * .22f), s * .58f, RemoteBlue, 0, 0, true); break;
        }
    }
    public static void Crate(CanvasItem c, Vector2 center, float s)
    {
        var box = new Rect2(center - new Vector2(s, s) * .78f, new Vector2(s, s) * 1.56f);
        float line = Math.Max(2, s * .12f);
        c.DrawRect(box, Wood);
        c.DrawRect(box.Grow(-line * 1.6f), Wood.Lightened(.12f));
        c.DrawLine(box.Position + Vector2.One * line, box.End - Vector2.One * line, WoodDark, line, true);
        c.DrawLine(new Vector2(box.Position.X, box.End.Y) + new Vector2(line, -line), new Vector2(box.End.X, box.Position.Y) + new Vector2(-line, line), WoodDark, line, true);
        c.DrawRect(box, Ink, false, line);
    }
    /// <summary>A player-colored seat badge with its number.</summary>
    public static void Spawn(CanvasItem c, Vector2 center, float s, int seat)
    {
        var fill = ArcadeTheme.Players[(seat - 1 + ArcadeTheme.Players.Length) % ArcadeTheme.Players.Length];
        c.DrawCircle(center, s * .82f + Math.Max(2, s * .1f), Ink);
        c.DrawCircle(center, s * .82f, fill);
        string digit = seat.ToString();
        int size = Math.Max(10, (int)(s * 1.15f));
        var font = StudioTheme.Display;
        var extent = font.GetStringSize(digit, HorizontalAlignment.Left, -1, size);
        var text = fill.Luminance > .55f ? Ink : StudioTheme.Paper;
        c.DrawString(font, center + new Vector2(-extent.X / 2, (font.GetAscent(size) - font.GetDescent(size)) / 2), digit, HorizontalAlignment.Left, -1, size, text);
    }
    public static void Eraser(CanvasItem c, Vector2 center, float s)
    {
        c.DrawSetTransform(center, -Mathf.Pi / 4, Vector2.One);
        var body = new Rect2(new Vector2(-s * .78f, -s * .36f), new Vector2(s * 1.56f, s * .72f));
        c.DrawRect(body, StudioTheme.Paper);
        c.DrawRect(new Rect2(body.Position, new Vector2(body.Size.X * .42f, body.Size.Y)), new Color("ee8f8a"));
        c.DrawRect(body, Ink, false, Math.Max(2, s * .1f));
        c.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Palette tool <paramref name="tool"/> in the editor's tool order.</summary>
    public static void Tool(CanvasItem c, int tool, Vector2 center, float s, int seat = 1, int tier = 0, int uphill = -2)
    {
        var tile = new Rect2(center - new Vector2(s, s), new Vector2(s, s) * 2);
        switch (tool)
        {
            case 0: Terrain(c, tile, ForgeTerrain.Floor, tier); break;
            case 1: Terrain(c, tile, ForgeTerrain.Ramp, tier, uphill); break;
            case 2: Terrain(c, tile, ForgeTerrain.Wall, 0); break;
            case 3: Terrain(c, tile, ForgeTerrain.Pit, 0); break;
            case 4: Terrain(c, tile, ForgeTerrain.Water, 0); break;
            case >= 5 and <= 9: Prop(c, center, s, (ForgeProp)(tool - 4)); return;
            case 10: Spawn(c, center, s, seat); return;
            default: Eraser(c, center, s); return;
        }
        c.DrawRect(tile, Ink, false, Math.Max(2, s * .08f));
    }

    /// <summary>Three steps; those up to <paramref name="tier"/> are filled with that tier's floor color.</summary>
    public static void Tier(CanvasItem c, Vector2 center, float s, int tier)
    {
        float w = s * .62f, line = Math.Max(2, s * .1f);
        for (int i = 0; i < 3; i++)
        {
            float h = s * (.55f + i * .5f);
            var step = new Rect2(center + new Vector2((i - 1.5f) * w, s * .8f - h), new Vector2(w, h));
            c.DrawRect(step, i <= tier ? TierColor(tier) : new Color(StudioTheme.Line, .5f));
            c.DrawRect(step, i <= tier ? Ink : new Color(Ink, .35f), false, line);
        }
    }
    /// <summary>A 4×4 grid with the painted cell and, when mirrored, its reflection across the mirror axis.</summary>
    public static void Symmetry(CanvasItem c, Vector2 center, float s, ForgeSymmetry symmetry)
    {
        float cell = s * .44f, line = Math.Max(1.5f, s * .06f);
        var origin = center - new Vector2(cell, cell) * 2;
        void Cell(int x, int z, Color color) => c.DrawRect(new Rect2(origin + new Vector2(x, z) * cell, new Vector2(cell, cell)), color);
        for (int z = 0; z < 4; z++) for (int x = 0; x < 4; x++) Cell(x, z, StudioTheme.Linen);
        switch (symmetry)
        {
            case ForgeSymmetry.LeftRight: Cell(0, 1, StudioTheme.Clay); Cell(3, 1, StudioTheme.Clay); break;
            case ForgeSymmetry.TopBottom: Cell(1, 0, StudioTheme.Clay); Cell(1, 3, StudioTheme.Clay); break;
            default: Cell(1, 1, StudioTheme.Clay); break;
        }
        for (int i = 1; i < 4; i++)
        {
            c.DrawLine(origin + new Vector2(i * cell, 0), origin + new Vector2(i * cell, cell * 4), new Color(Ink, .3f), 1);
            c.DrawLine(origin + new Vector2(0, i * cell), origin + new Vector2(cell * 4, i * cell), new Color(Ink, .3f), 1);
        }
        if (symmetry == ForgeSymmetry.LeftRight) c.DrawLine(center + new Vector2(0, -s), center + new Vector2(0, s), StudioTheme.ClayDeep, line * 2);
        if (symmetry == ForgeSymmetry.TopBottom) c.DrawLine(center + new Vector2(-s, 0), center + new Vector2(s, 0), StudioTheme.ClayDeep, line * 2);
        c.DrawRect(new Rect2(origin, new Vector2(cell, cell) * 4), Ink, false, line);
    }
    /// <summary>One to three lit bombs, matching the roster's CPU difficulty pips.</summary>
    public static void Difficulty(CanvasItem c, Vector2 center, float s, int level)
    {
        for (int i = 0; i < 3; i++)
        {
            var at = center + new Vector2((i - 1) * s * .95f, s * .12f);
            if (i < level) ArcadeIcons.Bomb(c, at, s * .34f, StudioTheme.Clay, .6f);
            else c.DrawArc(at, s * .34f, 0, Mathf.Tau, 24, new Color(Ink, .35f), 2, true);
        }
    }
    public static void Crown(CanvasItem c, Vector2 center, float s)
    {
        Vector2 At(float x, float y) => center + new Vector2(x, y) * s;
        Vector2[] crown = [At(-.8f, .5f), At(-.8f, -.45f), At(-.4f, 0), At(0, -.6f), At(.4f, 0), At(.8f, -.45f), At(.8f, .5f)];
        c.DrawColoredPolygon(crown, ArcadeTheme.Gold);
        c.DrawPolyline([.. crown, crown[0]], Ink, Math.Max(2, s * .12f), true);
    }
    public static void Tally(CanvasItem c, Vector2 center, float s, Color ink)
    {
        float line = Math.Max(2, s * .14f);
        for (int i = 0; i < 4; i++) c.DrawLine(center + new Vector2((i - 1.5f) * s * .32f, -s * .6f), center + new Vector2((i - 1.5f) * s * .32f, s * .6f), ink, line, true);
        c.DrawLine(center + new Vector2(-s * .8f, s * .4f), center + new Vector2(s * .8f, -s * .4f), StudioTheme.Clay, line, true);
    }

    // Rule-row glyphs take a stroke color: the rules card is dark, so callers pass cream.
    public static void Arena(CanvasItem c, Vector2 center, float s)
    {
        var r = new Rect2(center - new Vector2(s, s) * .8f, new Vector2(s, s) * 1.6f);
        Terrain(c, r, ForgeTerrain.Floor, 0);
        float cell = r.Size.X / 3;
        for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) if ((i + j) % 2 == 0 && !(i == 1 && j == 1))
            c.DrawRect(new Rect2(r.Position + new Vector2(i, j) * cell, new Vector2(cell, cell)), StudioTheme.InkSoft);
        c.DrawRect(r, Ink, false, 2);
    }
    public static void Ticket(CanvasItem c, Vector2 center, float s)
    {
        var r = new Rect2(center - new Vector2(s * .7f, s * .85f), new Vector2(s * 1.4f, s * 1.7f));
        c.DrawRect(r, StudioTheme.Paper); c.DrawRect(r, Ink, false, 2);
        for (int i = 0; i < 3; i++) c.DrawLine(r.Position + new Vector2(s * .3f, s * (.45f + i * .4f)), r.Position + new Vector2(r.Size.X - s * .3f, s * (.45f + i * .4f)), new Color(Ink, .55f), 2);
    }
    public static void Robot(CanvasItem c, Vector2 center, float s, Color ink)
    {
        float line = Math.Max(2, s * .12f);
        var head = new Rect2(center - new Vector2(s * .75f, s * .5f), new Vector2(s * 1.5f, s * 1.1f));
        c.DrawLine(center + new Vector2(0, -s * .5f), center + new Vector2(0, -s * .85f), ink, line);
        c.DrawCircle(center + new Vector2(0, -s * .9f), s * .14f, StudioTheme.Clay);
        c.DrawRect(head, ink, false, line);
        c.DrawCircle(center + new Vector2(-s * .3f, 0), s * .14f, ink); c.DrawCircle(center + new Vector2(s * .3f, 0), s * .14f, ink);
        c.DrawLine(center + new Vector2(-s * .3f, s * .32f), center + new Vector2(s * .3f, s * .32f), ink, line * .8f);
    }
    public static void Clock(CanvasItem c, Vector2 center, float s, Color ink)
    {
        float line = Math.Max(2, s * .12f);
        c.DrawArc(center, s * .8f, 0, Mathf.Tau, 32, ink, line, true);
        c.DrawLine(center, center + new Vector2(0, -s * .5f), ink, line, true);
        c.DrawLine(center, center + new Vector2(s * .38f, s * .12f), StudioTheme.Clay, line, true);
    }
    public static void Skull(CanvasItem c, Vector2 center, float s, Color ink)
    {
        c.DrawCircle(center + new Vector2(0, -s * .15f), s * .7f, ink);
        c.DrawRect(new Rect2(center + new Vector2(-s * .38f, s * .2f), new Vector2(s * .76f, s * .5f)), ink);
        var hole = new Color("242c32");
        c.DrawCircle(center + new Vector2(-s * .27f, -s * .12f), s * .19f, hole); c.DrawCircle(center + new Vector2(s * .27f, -s * .12f), s * .19f, hole);
        for (int i = -1; i <= 1; i++) c.DrawLine(center + new Vector2(i * s * .18f, s * .42f), center + new Vector2(i * s * .18f, s * .7f), hole, Math.Max(1.5f, s * .08f));
    }
    public static void Ghost(CanvasItem c, Vector2 center, float s, Color ink)
    {
        var points = new System.Collections.Generic.List<Vector2>();
        for (int i = 0; i <= 12; i++) points.Add(center + Vector2.FromAngle(Mathf.Pi + i * Mathf.Pi / 12) * s * .68f + new Vector2(0, -s * .1f));
        for (int i = 0; i <= 6; i++) points.Add(center + new Vector2(s * .68f - i * s * 1.36f / 6, s * (i % 2 == 0 ? .78f : .55f)));
        c.DrawColoredPolygon(points.ToArray(), ink);
        var eye = new Color("242c32");
        c.DrawCircle(center + new Vector2(-s * .24f, -s * .12f), s * .13f, eye); c.DrawCircle(center + new Vector2(s * .24f, -s * .12f), s * .13f, eye);
    }
    public static void Target(CanvasItem c, Vector2 center, float s, Color ink)
    {
        float line = Math.Max(2, s * .12f);
        c.DrawArc(center, s * .78f, 0, Mathf.Tau, 32, ink, line, true);
        c.DrawArc(center, s * .42f, 0, Mathf.Tau, 24, StudioTheme.Clay, line, true);
        c.DrawCircle(center, s * .12f, ink);
    }
    public static void Respawn(CanvasItem c, Vector2 center, float s, Color ink)
    {
        float line = Math.Max(2, s * .13f);
        c.DrawArc(center, s * .66f, -Mathf.Pi * .35f, Mathf.Pi * 1.4f, 28, ink, line, true);
        var tip = center + Vector2.FromAngle(-Mathf.Pi * .35f) * s * .66f;
        c.DrawColoredPolygon([tip + new Vector2(s * .34f, -s * .02f), tip + new Vector2(-s * .16f, -s * .3f), tip + new Vector2(-s * .02f, s * .28f)], ink);
    }

    // Action-bar glyphs take a color so disabled keys can fade them.
    public static void Back(CanvasItem c, Vector2 center, float s, Color ink)
    {
        float line = Math.Max(2.5f, s * .18f);
        c.DrawLine(center + new Vector2(s * .7f, 0), center + new Vector2(-s * .55f, 0), ink, line, true);
        c.DrawPolyline([center + new Vector2(-s * .05f, -s * .55f), center + new Vector2(-s * .62f, 0), center + new Vector2(-s * .05f, s * .55f)], ink, line, true);
    }
    /// <summary>A curved arrow; <paramref name="mirror"/> turns undo into redo.</summary>
    public static void Turn(CanvasItem c, Vector2 center, float s, Color ink, bool mirror)
    {
        float line = Math.Max(2.5f, s * .18f), flip = mirror ? -1 : 1;
        var arc = new Vector2[17];
        for (int i = 0; i < arc.Length; i++)
        {
            var p = Vector2.FromAngle(-Mathf.Pi + i * (Mathf.Pi * 1.3f) / (arc.Length - 1)) * s * .58f + new Vector2(0, s * .1f);
            arc[i] = center + new Vector2(p.X * flip, p.Y);
        }
        c.DrawPolyline(arc, ink, line, true);
        var start = arc[0];
        c.DrawColoredPolygon([start + new Vector2(0, s * .45f), start + new Vector2(-s * .38f * flip, -s * .05f), start + new Vector2(s * .38f * flip, -s * .05f)], ink);
    }
    public static void Check(CanvasItem c, Vector2 center, float s, Color ink) =>
        c.DrawPolyline([center + new Vector2(-s * .6f, 0), center + new Vector2(-s * .18f, s * .45f), center + new Vector2(s * .65f, -s * .5f)], ink, Math.Max(3, s * .22f), true);
    public static void Save(CanvasItem c, Vector2 center, float s, Color ink)
    {
        float stroke = Math.Max(2.5f, s * .16f);
        Vector2 At(float x, float y) => center + new Vector2(x, y) * s;
        c.DrawLine(At(0, -.7f), At(0, .15f), ink, stroke, true);
        c.DrawPolyline([At(-.32f, -.15f), At(0, .2f), At(.32f, -.15f)], ink, stroke, true);
        c.DrawPolyline([At(-.62f, .2f), At(-.62f, .62f), At(.62f, .62f), At(.62f, .2f)], ink, stroke, true);
    }
    public static void Play(CanvasItem c, Vector2 center, float s, Color ink) =>
        c.DrawColoredPolygon([center + new Vector2(-s * .45f, -s * .62f), center + new Vector2(s * .62f, 0), center + new Vector2(-s * .45f, s * .62f)], ink);
    public static void Help(CanvasItem c, Vector2 center, float s, Color ink)
    {
        c.DrawArc(center, s * .78f, 0, Mathf.Tau, 32, ink, Math.Max(2.5f, s * .14f), true);
        var font = StudioTheme.Display; int size = Math.Max(12, (int)(s * 1.2f));
        var extent = font.GetStringSize("?", HorizontalAlignment.Left, -1, size);
        c.DrawString(font, center + new Vector2(-extent.X / 2, (font.GetAscent(size) - font.GetDescent(size)) / 2), "?", HorizontalAlignment.Left, -1, size, ink);
    }
}
