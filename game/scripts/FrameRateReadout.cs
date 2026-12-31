using System;
using Godot;
using WildJacks.Core.Diagnostics;

namespace WildJacks.Game;

/// <summary>
/// The frame rate readout (graphics plan step 0a, decision D4): a small pill in a screen corner, above every screen,
/// showing frames per second and the slowest frame of the last few seconds, e.g. <c>60 fps · slowest 21 ms</c>. Shown
/// only while Settings > "Show frame rate" is on; <see cref="Main"/> adds it then and frees it when the setting goes off,
/// so it costs nothing while off.
/// <para>
/// Frame times are read from the clock (<see cref="Time.GetTicksUsec"/>) once per processed frame, not from the
/// process delta, which Godot may smooth or scale. Each frame only stores one number in <see cref="FrameStats"/>'s
/// preallocated window; the text is built and the pill placed only on the update, about twice a second. It never takes
/// input, follows the text size, and screen readers know it by one fixed name instead of hearing every update (ADR 0048).
/// </para>
/// </summary>
public partial class FrameRateReadout : CanvasLayer
{
    /// <summary>Above every screen, the in-match menu and the drawer (all on the default layer 0).</summary>
    public const int ReadoutLayer = 100;

    /// <summary>Seconds between updates of the text.</summary>
    public const double UpdateSeconds = 0.5;

    /// <summary>The name screen readers use, instead of the changing numbers.</summary>
    public const string AccessibleName = "Frame rate readout";

    /// <summary>Base font size before the text size setting (<see cref="Ui.FontSize"/>).</summary>
    private const int FontSize = 16;

    /// <summary>Gap to the screen edge, in logical pixels, inside any camera notch or rounded corner.</summary>
    private const float EdgeGap = 4;

    /// <summary>Which corner of the screen the pill sits in.</summary>
    public enum Corner
    {
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
    }

    private readonly FrameStats _stats = new();
    private readonly PanelContainer _pill = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
    private readonly Label _label = new() { MouseFilter = Control.MouseFilterEnum.Ignore, Text = "… fps · slowest … ms" };
    private ulong _lastTicks;
    private double _sinceUpdate;
    private int _builtTextScale = -1;

    /// <summary>The pill, for the layout check.</summary>
    public Control Pill => _pill;

    /// <summary>The text on show, for the layout check.</summary>
    public string Text => _label.Text;

    /// <summary>Set by the layout check to place the pill as if on that layout; null follows <see cref="Device"/>.</summary>
    public (bool Phone, bool Portrait)? LayoutOverride { get; set; }

    /// <summary>Set by the layout check to try another corner; null uses <see cref="CornerFor"/>.</summary>
    public Corner? CornerOverride { get; set; }

    /// <summary>
    /// The corner for each table layout. The top left is the one corner clear of the hand, the pile and every button in
    /// all three table layouts at every text size (measured by <c>--layout-check</c>, which also prints the other clear
    /// corners): the bottom is the hand on phones, and the top right holds "More" on phones. It may cover the top
    /// corner of the first seat's panel; the seats aren't controls.
    /// </summary>
    public static Corner CornerFor(bool phone, bool portrait) => Corner.TopLeft;

    /// <summary>
    /// Makes <paramref name="parent"/> hold a readout exactly while <paramref name="on"/>: adds one when it's missing,
    /// frees the one there when it goes off, so nothing runs per frame while it's off. Returns the readout now shown.
    /// </summary>
    public static FrameRateReadout? Sync(Node parent, FrameRateReadout? current, bool on)
    {
        if (on && current is null)
        {
            current = new FrameRateReadout();
            parent.AddChild(current);
        }
        else if (!on && current is not null)
        {
            parent.RemoveChild(current);
            current.QueueFree();
            current = null;
        }

        return current;
    }

    public override void _Ready()
    {
        Layer = ReadoutLayer;
        ProcessMode = ProcessModeEnum.Always; // keeps measuring while the in-match menu pauses the table
        _label.AccessibilityName = AccessibleName;
        _label.AddThemeColorOverride("font_color", Art.Cream);
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        var box = Ui.Box(new Color(Art.Ink, 0.72f), new Color(Art.Cream, 0.35f), radius: 999, margin: 6, borderWidth: 1);
        box.ContentMarginLeft = box.ContentMarginRight = 12;
        box.ContentMarginTop = box.ContentMarginBottom = 3;
        _pill.AddThemeStyleboxOverride("panel", box);
        _pill.FocusMode = Control.FocusModeEnum.None;
        _pill.AddChild(_label);
        AddChild(_pill);
        ApplyTextScale();
        _lastTicks = Time.GetTicksUsec();
        Place();
    }

    public override void _Process(double delta)
    {
        var now = Time.GetTicksUsec();
        _stats.Add((now - _lastTicks) / 1_000_000.0);
        _lastTicks = now;
        if ((_sinceUpdate += delta) < UpdateSeconds)
        {
            return;
        }

        _sinceUpdate = 0;
        _label.Text = _stats.Sample().Text;
        ApplyTextScale();
        Place();
    }

    /// <summary>The text size changed since the pill was built: take the new size (checked on each update only).</summary>
    private void ApplyTextScale()
    {
        if (_builtTextScale == Ui.TextScale)
        {
            return;
        }

        _builtTextScale = Ui.TextScale;
        _label.AddThemeFontSizeOverride("font_size", Ui.FontSize(FontSize));
    }

    /// <summary>Puts the pill in its corner of the visible screen, clear of camera notches and rounded corners.</summary>
    public void Place()
    {
        var viewport = GetViewport();
        if (viewport is null)
        {
            return;
        }

        var (phone, portrait) = LayoutOverride ?? (Device.Phone, Device.Portrait);
        var screen = viewport.GetVisibleRect();
        var (left, top, right, bottom) = Device.SafeInsets(viewport);
        _pill.Size = Vector2.Zero; // shrinks to the text (a control is never smaller than its minimum size)
        var size = _pill.Size;
        var corner = CornerOverride ?? CornerFor(phone, portrait);
        var x = corner is Corner.TopLeft or Corner.BottomLeft ? screen.Position.X + left + EdgeGap : screen.End.X - right - EdgeGap - size.X;
        var y = corner is Corner.TopLeft or Corner.TopRight ? screen.Position.Y + top + EdgeGap : screen.End.Y - bottom - EdgeGap - size.Y;
        _pill.Position = new Vector2(MathF.Round(x), MathF.Round(y));
    }

    /// <summary>For the layout check: shows a sample reading at once, the widest the readout normally gets.</summary>
    public void ShowSample(FrameSample sample)
    {
        _label.Text = sample.Text;
        ApplyTextScale();
        Place();
    }
}
