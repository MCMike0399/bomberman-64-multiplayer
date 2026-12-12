using Godot;
using Bomber.Client.Sessions;
using BlastCircuit.Arena.Stages;
using BlastCircuit.Rendering;
using BlastCircuit.UI.Menu;

namespace BlastCircuit.Testing;

public partial class PlaytestDriver
{
    private async Task MiniaturePreviewRegression()
    {
        await FirstUseRendering();
        var menu = _root.FindChildren("*", "", true, false).OfType<ArcadeMenu>().Single();
        var original = _root.Preferences.Graphics;
        string[] VisiblePreviews() => AuditDescendants(menu).OfType<TempleStageView>()
            .Where(stage => stage.GetParent().Name == "ArenaDiorama" && stage.IsVisibleInTree())
            .Select(stage => stage.Layout.Id).ToArray();

        // Tour 03 owns the per-arena preset matrix. Exercise the cached preview
        // across a real settings change and then launch from the same menu.
        menu.Configure(new SessionSettings(), 1);
        try
        {
            foreach (var preset in new[] { GraphicsPreset.Low, GraphicsPreset.High })
            {
                await SelectGraphics(preset);
                CheckMenuSampling();
                _root.Navigate("Setup");
                await Frames(8);
                var previews = VisiblePreviews();
                Check(previews.SequenceEqual([menu.Settings.Stage]), "only the selected arena appears after switching to " + preset);
                await KeyPress(Key.Right);
                await Frames(4);
                var next = VisiblePreviews();
                Check(next.SequenceEqual([menu.Settings.Stage]) && next[0] != previews[0],
                    "changing arenas shows only the new selection at " + preset);
                await Capture("menu-preview-" + GraphicsQuality.ToWire(preset));
            }
        }
        finally
        {
            if (!_root.GraphicsPreparing) await SelectGraphics(original);
        }
        Check(VisiblePreviews().Length == 0 && _root.Preferences.Graphics == original,
            "returning to mode select hides the arena preview and restores the original preset");
        await AssetAudit();
        menu.Configure(new SessionSettings(), 1);
        await SetupMenus();
    }
}
