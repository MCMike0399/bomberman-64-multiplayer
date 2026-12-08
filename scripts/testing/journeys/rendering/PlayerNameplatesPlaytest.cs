using Godot;
using BlastCircuit.Arena.Models;
using BlastCircuit.Rendering;
using BlastCircuit.UI.Menu;
using Bomber.Client.Sessions;
using Bomber.Game.Matches;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task PlayerNameplates()
    {
        var original = _root.Preferences.Graphics;
        var originalSize = GetWindow().Size;
        var failures = new List<string>();
        await ResizeWindow(new(1280, 800));
        try
        {
            // Start with the reported arena at the preset that enables depth of field.
            foreach (var preset in new[] { GraphicsPreset.High, GraphicsPreset.Medium, GraphicsPreset.Low })
            {
                await SelectGraphics(preset);
                foreach (string stage in ArcadeMenu.BattleStageIds.OrderBy(id => id != "up-and-down").Append("circuit-garden"))
                {
                    bool practice = stage == "circuit-garden";
                    _root.StartLocal(new SessionSettings(Stage: stage, Bots: practice ? 0 : 7, SuddenDeath: false),
                        1, practice: practice, seed: 64);
                    await WaitState(s => s.GetProperty("phase").GetInt32() == 1, "nameplates enter play on " + stage, 180);
                    var arena = LightingArena;
                    var camera = GetViewport().GetCamera3D()!;
                    var attributes = (CameraAttributesPractical)camera.Attributes;
                    Check(GetViewport().Scaling3DScale == GraphicsQuality.RenderScale &&
                        attributes.DofBlurFarEnabled == (preset == GraphicsPreset.High), "requested graphics are active at " + preset);
                    string sample = $"nameplates-{stage}-{GraphicsQuality.ToWire(preset)}";
                    _root.SetProcess(false);
                    try
                    {
                        // Let the last snapshot settle, then hold the same camera and player poses for the control.
                        await Frames(3);
                        arena.SetProcess(false);
                        var actors = AuditDescendants(arena).OfType<BomberModel>()
                            .Where(actor => actor.IsVisibleInTree() && actor.DisplayName.Length > 0)
                            .OrderBy(actor => camera.ToLocal(actor.GlobalPosition).Z).ToArray();
                        Check(actors.Length == (practice ? 1 : 8), "all opening nameplates are represented on " + stage);
                        await Capture(sample);
                        using var pixels = Image.LoadFromFile(_screenshots[^1]);
                        var projected = actors.Select(actor => (actor.DisplayName, Point:
                            camera.UnprojectPosition(actor.Nameplate.GlobalPosition) *
                            new Vector2(pixels.GetWidth(), pixels.GetHeight()) / GetViewport().GetVisibleRect().Size)).ToArray();
                        var ink = projected.Select(tag => NameplateInk(pixels, tag.Point)).ToArray();
                        Event("nameplate-ink", new { sample, tags = projected.Select((tag, index) => new {
                            tag.DisplayName, x = tag.Point.X, y = tag.Point.Y, fillPixels = ink[index] }) });
                        if (stage == "up-and-down" && preset == GraphicsPreset.High)
                        {
                            try
                            {
                                attributes.DofBlurFarEnabled = attributes.DofBlurNearEnabled = false;
                                await Capture(sample + "-dof-off");
                                using var control = Image.LoadFromFile(_screenshots[^1]);
                                var controlInk = projected.Select(tag => NameplateInk(control, tag.Point)).ToArray();
                                Event("nameplate-dof-control", new { fillPixels = controlInk });
                                for (int i = 0; i < projected.Length; i++)
                                    if (controlInk[i] < 8 || Math.Min(ink[i], controlInk[i]) * 5 < Math.Max(ink[i], controlInk[i]) * 4)
                                        failures.Add($"{projected[i].DisplayName} glyph fill with DOF on/off: {ink[i]}/{controlInk[i]} pixels");
                            }
                            finally { attributes.DofBlurFarEnabled = attributes.DofBlurNearEnabled = true; }
                        }
                        for (int i = 0; i < projected.Length; i++)
                            if (ink[i] < 8) failures.Add($"{sample} {projected[i].DisplayName} only has {ink[i]} solid glyph pixels");
                        if (preset == GraphicsPreset.High)
                        {
                            // These opening tags sit over snow, pale stone, or bright turf in the fixed seed.
                            var (name, minimum) = stage switch
                            {
                                "blizzard-battle" => ("Bot 5", 120),
                                "greedy-trap" => ("Bot 7", 90),
                                "rock-garden" => ("Bot 7", 180),
                                _ => ("", 0),
                            };
                            if (minimum > 0)
                            {
                                var point = projected.Single(tag => tag.DisplayName == name).Point;
                                int dark = NameplateInk(pixels, point, color => color.R8 + color.G8 + color.B8 < 200
                                    && color.B8 > color.G8 + 14 && color.G8 > color.R8 - 3, halfWidth: 34, halfHeight: 12);
                                Event("nameplate-outline", new { sample, name, dark, minimum });
                                if (dark < minimum) failures.Add($"{sample} {name} has only {dark} dark outline pixels (need {minimum})");
                            }
                        }
                    }
                    finally
                    {
                        arena.SetProcess(true);
                        _root.SetProcess(true);
                    }
                    _root.Navigate("Modes");
                    await Frames(3);
                }
            }
            await CheckTeamNameplates(failures);
            Check(failures.Count == 0, "every opening nameplate has visible glyph fill, including under High DOF" +
                (failures.Count == 0 ? "" : ": " + string.Join(", ", failures.Take(12))));
        }
        finally
        {
            _root.Navigate("Modes");
            if (_root.Preferences.Graphics != original) await SelectGraphics(original);
            if (GetWindow().Size != originalSize) await ResizeWindow(originalSize);
        }
    }

    private async Task CheckTeamNameplates(List<string> failures)
    {
        await SelectGraphics(GraphicsPreset.High);
        var teams = new TeamRules { Enabled = true }.WithSeat(0, BattleTeam.Red).WithSeat(1, BattleTeam.Blue)
            .WithSeat(2, BattleTeam.Green).WithSeat(3, BattleTeam.Yellow);
        _root.StartLocal(new SessionSettings(Stage: "up-and-down", Bots: 2, SuddenDeath: false) { Teams = teams },
            2, seed: 64);
        await WaitState(s => s.GetProperty("phase").GetInt32() == 1, "team-nameplate match reaches play", 180);
        await ResizeWindow(new(1280, 720));
        await Capture("nameplates-teams-widescreen");
        using var image = Image.LoadFromFile(_screenshots[^1]);
        var camera = GetViewport().GetCamera3D()!;
        var actors = AuditDescendants(LightingArena).OfType<BomberModel>().Where(actor => actor.IsVisibleInTree()).ToArray();
        Check(actors.Length == 4 && image.GetWidth() == 1280 && image.GetHeight() == 720,
            "all four team nameplates are sampled in the resized widescreen battle");
        var tints = State.GetProperty("players").EnumerateArray().ToDictionary(
            p => PlayerNames.Display(p.GetProperty("name").GetString(), p.GetProperty("slot").GetInt32()),
            p => p.GetProperty("team").GetInt32() switch
            {
                (int)BattleTeam.Red => new Color("ffafb2"),
                (int)BattleTeam.Blue => new Color("a7e7ff"),
                (int)BattleTeam.Green => new Color("bbf9c5"),
                (int)BattleTeam.Yellow => new Color("fff9b0"),
                _ => throw new InvalidOperationException("Missing team in the rendered roster."),
            });
        foreach (var actor in actors)
        {
            var point = camera.UnprojectPosition(actor.Nameplate.GlobalPosition) *
                        new Vector2(image.GetWidth(), image.GetHeight()) / GetViewport().GetVisibleRect().Size;
            var tint = tints[actor.DisplayName];
            int ink = NameplateInk(image, point, color => Math.Abs(color.R8 - tint.R8) <= 12
                && Math.Abs(color.G8 - tint.G8) <= 12 && Math.Abs(color.B8 - tint.B8) <= 12);
            Event("nameplate-team-tint", new { actor.DisplayName, x = point.X, y = point.Y, expected = tint.ToHtml(), fillPixels = ink });
            if (ink < 8) failures.Add($"{actor.DisplayName} team glyph tint at widescreen: {ink} pixels");
        }
    }

    private static int NameplateInk(Image capture, Vector2 center, Func<Color, bool>? tint = null, int halfWidth = 30, int halfHeight = 7)
    {
        // Include both the authored cream and the near-white tone from the old 3D pass.
        int count = 0;
        for (int y = Math.Max(0, Mathf.RoundToInt(center.Y) - halfHeight); y < Math.Min(capture.GetHeight(), Mathf.RoundToInt(center.Y) + halfHeight); y++)
        for (int x = Math.Max(0, Mathf.RoundToInt(center.X) - halfWidth); x < Math.Min(capture.GetWidth(), Mathf.RoundToInt(center.X) + halfWidth); x++)
        {
            var color = capture.GetPixel(x, y);
            if (tint?.Invoke(color) ?? (color.R8 >= 253 && color.G8 >= 245 && color.B8 is >= 211 and <= 244)) count++;
        }
        return count;
    }
}
