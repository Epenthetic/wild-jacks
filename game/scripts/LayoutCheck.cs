using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// Headless self-check for the phone menus (<c>-- --phone --layout-check</c>): builds each menu screen off screen, in
/// a viewport the size of the phone canvas, in landscape and portrait and at every text size, and measures what a
/// player would see: the text size as drawn (font size times any scaling, in logical pixels of the phone canvas), the
/// share of the screen width the content uses, and whether the page is cut off with no way to scroll to the rest.
/// Then checks the first-launch rule. Prints one line per measurement and "Layout check passed" or "Layout check
/// failed: ...". Doesn't read or change any saved setting.
/// </summary>
public partial class LayoutCheck : Node
{
    /// <summary>Landscape pages must use at least this share of the screen width.</summary>
    private const float MinLandscapeWidthShare = 0.85f;

    private readonly List<string> _failures = new();

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        try
        {
            await Run();
        }
        catch (Exception e)
        {
            _failures.Add($"the check threw {e.GetType().Name}: {e.Message}");
        }

        Ui.TextScale = 100;
        Device.PreviewPortrait(false);
        if (_failures.Count == 0)
        {
            GD.Print("Layout check passed.");
            GetTree().Quit();
        }
        else
        {
            GD.PrintErr($"Layout check failed: {string.Join("; ", _failures)}");
            GetTree().Quit(1);
        }
    }

    private async Task Run()
    {
        if (!Device.Phone)
        {
            _failures.Add("run with --phone: the check measures the phone layout");
            return;
        }

        var screens = new (string Name, Func<Control> Build)[]
        {
            ("first launch", () => new FirstRunScreen()),
            ("setup", () => new SetupScreen()),
            ("settings", () => new SettingsScreen()),
            ("settings in game", () => new SettingsScreen { InGame = true }),
            ("rules", () => new RulesScreen()),
        };

        foreach (var portrait in new[] { false, true })
        {
            Device.PreviewPortrait(portrait);
            var canvas = portrait ? Device.PhonePortraitCanvas : Device.PhoneCanvas;
            foreach (var (name, build) in screens)
            {
                var sizes = new Dictionary<int, float>();
                foreach (var percent in PlayerSettings.TextScales)
                {
                    var m = await Measure(build, canvas, percent);
                    sizes[percent] = m.Text;
                    var where = $"{name}, {(portrait ? "portrait" : "landscape")}, text {percent}%";
                    GD.Print($"Layout: {where}: text {m.Text:0.0} px (smallest {m.Smallest:0.0} px), content width {m.WidthShare:P0}, "
                        + $"height {m.Height:0} of {canvas.Y} px, {(m.Scrolls ? "scrolls" : "no scroll")}, scale {m.Scale:0.00}, mascot {(m.Mascot ? "shown" : "hidden")}");
                    if (!portrait && m.WidthShare < MinLandscapeWidthShare)
                    {
                        _failures.Add($"{where}: the content uses {m.WidthShare:P0} of the width (at least {MinLandscapeWidthShare:P0} wanted)");
                    }

                    if (m.Right > canvas.X + 1)
                    {
                        _failures.Add($"{where}: the content runs {m.Right - canvas.X:0} px off the right edge");
                    }

                    if (m.Height > canvas.Y + 1 && !m.Scrolls)
                    {
                        _failures.Add($"{where}: the page is {m.Height:0} px tall and can't scroll");
                    }

                    if (m.Paged && m.Scale < Device.PhoneMenuScale - 0.01f)
                    {
                        _failures.Add($"{where}: the page is drawn at {m.Scale:0.00}, smaller than the phone menu scale {Device.PhoneMenuScale:0.00}");
                    }
                }

                if (!(sizes[130] > sizes[115] && sizes[115] > sizes[100]))
                {
                    _failures.Add($"{name}, {(portrait ? "portrait" : "landscape")}: the text doesn't grow with the text size ({sizes[100]:0.0} / {sizes[115]:0.0} / {sizes[130]:0.0} px)");
                }
            }
        }

        CheckFirstRunRule();
    }

    private readonly record struct Measurement(float Text, float Smallest, float WidthShare, float Right, float Height, bool Scrolls, float Scale, bool Mascot, bool Paged);

    /// <summary>Builds the screen in an off-screen viewport of the canvas size and measures it once the layout settles.</summary>
    private async Task<Measurement> Measure(Func<Control> build, Vector2I canvas, int percent)
    {
        Ui.TextScale = percent;
        var viewport = new SubViewport { Size = canvas, Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled };
        var host = new Control { Theme = Ui.CreateTheme() };
        AddChild(viewport);
        viewport.AddChild(host);
        host.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var screen = build();
        host.AddChild(screen);
        for (var i = 0; i < 6; i++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        var texts = Find<Control>(screen).Where(c => c.IsVisibleInTree() && c is Label or Button or RichTextLabel).ToList();
        var sizes = texts.Select(c => (Control: c, Size: DrawnFontSize(c))).Where(t => t.Size > 0).ToList();

        // The reference text: the label of a settings row (18 px before scaling), the first title elsewhere.
        var reference = sizes.FirstOrDefault(t => t.Control is Label { Text: "Text size" or "Game" });
        if (reference.Control is null)
        {
            reference = sizes.FirstOrDefault(t => t.Control is RichTextLabel);
        }

        if (reference.Control is null)
        {
            reference = sizes.OrderByDescending(t => t.Size).Skip(1).FirstOrDefault();
        }

        // The page's own panel is the biggest one (the mascot's speech bubble is a panel too).
        var panels = Find<PanelContainer>(screen).Where(p => p.IsVisibleInTree()).OrderByDescending(p => p.GetGlobalRect().Area).ToList();
        var mascots = Find<MascotArt>(screen).Where(m => m.IsVisibleInTree()).ToList();
        var parts = panels.Take(1).Cast<Control>().Concat(mascots).Select(c => c.GetGlobalRect()).ToList();
        var bounds = parts.Count == 0 ? new Rect2() : parts.Aggregate((a, b) => a.Merge(b));
        var scrolls = Find<ScrollContainer>(screen).Any(s => s.IsVisibleInTree() && s.GetVScrollBar().MaxValue > s.Size.Y + 1)
            || Find<RichTextLabel>(screen).Any(r => r.IsVisibleInTree() && r.GetContentHeight() > r.Size.Y);
        var content = panels.FirstOrDefault();
        var height = content is null ? 0 : content.Size.Y * content.GetGlobalTransform().Scale.Y;
        var scale = content?.GetGlobalTransform().Scale.Y ?? 1;
        var result = new Measurement(reference.Size, sizes.Count == 0 ? 0 : sizes.Min(t => t.Size), bounds.Size.X / canvas.X, bounds.End.X, height, scrolls, scale, mascots.Count > 0, screen is FitContainer);

        viewport.QueueFree();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        return result;
    }

    /// <summary>The font size as drawn: the control's font size times the scaling of the control and its parents.</summary>
    private static float DrawnFontSize(Control control)
    {
        var size = control is RichTextLabel ? control.GetThemeFontSize("normal_font_size") : control.GetThemeFontSize("font_size");
        return size * control.GetGlobalTransform().Scale.Y;
    }

    /// <summary>First launch (ADR 0062): shown on a fresh install only, never to players who already have settings.</summary>
    private void CheckFirstRunRule()
    {
        var existing = new ConfigFile();
        existing.SetValue("player", "text_scale", 115);
        var notDone = new ConfigFile();
        notDone.SetValue("player", "first_run_done", false);
        var done = new ConfigFile();
        done.SetValue("player", "first_run_done", true);
        var cases = new (string Name, ConfigFile? Config, bool Shown)[]
        {
            ("fresh install (no settings file)", null, true),
            ("existing settings without the flag", existing, false),
            ("first launch not finished", notDone, true),
            ("first launch finished", done, false),
        };
        foreach (var (name, config, shown) in cases)
        {
            var actual = !PlayerSettings.FirstRunDoneIn(config);
            GD.Print($"Layout: first-launch screen, {name}: {(actual ? "shown" : "not shown")}");
            if (actual != shown)
            {
                _failures.Add($"first launch, {name}: {(actual ? "shown" : "not shown")}, expected {(shown ? "shown" : "not shown")}");
            }
        }
    }

    private static IEnumerable<T> Find<T>(Node root) where T : Node
    {
        foreach (var child in root.GetChildren())
        {
            if (child is T match)
            {
                yield return match;
            }

            foreach (var deeper in Find<T>(child))
            {
                yield return deeper;
            }
        }
    }
}
