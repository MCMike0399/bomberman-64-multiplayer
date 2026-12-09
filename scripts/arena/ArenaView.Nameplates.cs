using Godot;
using BlastCircuit.Arena.Models;
using Bomber.Game.Matches;

namespace BlastCircuit.Arena;

public partial class ArenaView
{
    private const float ReferencePixelSize = .003f;
    private static readonly Color NameplateOutline = new("242d51");
    private readonly Node2D _nameplates = new() { Name = "PlayerNameplates" };

    // Match the visible 3D tints after tonemapping, including on pale snow and stone.
    private static Color NameplateFill(BattleTeam team) => team switch
    {
        BattleTeam.Red => new("ffafb2"),
        BattleTeam.Blue => new("a7e7ff"),
        BattleTeam.Green => new("bbf9c5"),
        BattleTeam.Yellow => new("fff9b0"),
        _ => new("fffdf0"),
    };

    private void AddNameplateCanvas()
    {
        // Draw in 2D after depth of field and 3D upscaling, but beneath the battle HUD.
        var canvas = new CanvasLayer { Layer = 0 };
        AddChild(canvas);
        canvas.AddChild(_nameplates);
        _nameplates.Draw += DrawNameplates;
    }

    private void UpdateNameplateVisibility()
    {
        _nameplates.Visible = IsVisibleInTree() && _camera.Current;
        _nameplates.QueueRedraw();
    }

    private void DrawNameplates()
    {
        if (!_camera.Current || !IsVisibleInTree()) return;
        var right = _camera.GlobalBasis.X;
        foreach (var entity in _entities.Values)
        {
            if (entity is not BomberModel player || !player.Nameplate.IsVisibleInTree()) continue;
            var tag = player.Nameplate;
            var anchor = tag.GlobalPosition;
            if (_camera.IsPositionBehind(anchor)) continue;
            var center = _camera.UnprojectPosition(anchor);

            // Retain perspective sizing, with a floor so rear tags still have room for letter detail.
            float worldEm = tag.FontSize * ReferencePixelSize * player.GlobalBasis.X.Length();
            float screenEm = _camera.UnprojectPosition(anchor + right * worldEm).DistanceTo(center);
            int size = Math.Max(1, Mathf.RoundToInt(Math.Max(14, screenEm) * tag.PixelSize / ReferencePixelSize));
            // The old high-resolution glyph outlines survived downsampling better than thin native strokes.
            int outline = Math.Max(2, Mathf.RoundToInt(Math.Max(.68f * size, .85f * Math.Min(size, 14))));
            var font = tag.Font;
            var name = tag.Text;
            float textWidth = font.GetStringSize(name, HorizontalAlignment.Left, -1, size).X;
            var origin = (center + new Vector2(-textWidth / 2, (font.GetAscent(size) - font.GetDescent(size)) / 2)).Round();
            _nameplates.DrawStringOutline(font, origin, name, fontSize: size, size: outline, modulate: NameplateOutline);
            _nameplates.DrawString(font, origin, name, fontSize: size, modulate: tag.Modulate);
        }
    }
}
