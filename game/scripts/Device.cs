using System;
using System.Linq;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// Picks the phone layout (ADR 0036). Phones get a smaller logical canvas, so everything draws larger and touch targets
/// stay finger-sized; tablets and desktops keep the 1440x900 design size.
/// Run with <c>-- --phone</c> on a desktop to preview the phone layout in a phone-shaped window.
/// </summary>
public static class Device
{
    /// <summary>The logical canvas on phones: about 60 logical pixels is a comfortable fingertip (roughly 7 mm).</summary>
    public static readonly Vector2I PhoneCanvas = new(1280, 600);

    /// <summary>The same canvas turned upright, for portrait tables (ADR 0041).</summary>
    public static readonly Vector2I PhonePortraitCanvas = new(600, 1280);

    /// <summary>Tables with at most this many players may turn upright on phones; bigger tables need the width.</summary>
    public const int MaxPortraitPlayers = 4;

    /// <summary>
    /// Phones: menu pages are drawn this much larger than their design size, on top of the phone canvas, so menu text
    /// at 100% matches what the setup screen showed before (ADR 0062). The text size setting multiplies on top.
    /// </summary>
    public const float PhoneMenuScale = 1.25f;

    /// <summary>Screens whose short side is under this many inches count as phones.</summary>
    private const float PhoneShortSideInches = 4.2f;

    /// <summary>True when screens should use the compact, touch-first layout.</summary>
    public static bool Phone { get; private set; }

    /// <summary>True when a phone's screen is taller than wide (the phone layout in portrait).</summary>
    public static bool Portrait { get; private set; }

    /// <summary>Raised when <see cref="Portrait"/> changes, after the canvas has turned.</summary>
    public static event Action? OrientationChanged;

    private static Window? _root;

    public static void Configure(Window root, string[] args)
    {
        var preview = args.Contains("--phone");
        Phone = preview || OS.HasFeature("mobile") && ShortSideInches() < PhoneShortSideInches;
        if (!Phone)
        {
            return;
        }

        _root = root;
        if (preview && !OS.HasFeature("mobile") && DisplayServer.GetName() != "headless")
        {
            // A 19.5:9 phone; --portrait stands it upright, scaled to fit the monitor.
            var screen = DisplayServer.ScreenGetSize();
            var size = new Vector2I(1560, 720);
            if (args.Contains("--portrait"))
            {
                var height = Math.Min(1560, (int)(screen.Y * 0.9f));
                size = new Vector2I(height * 9 / 19, height);
            }

            DisplayServer.WindowSetSize(size);
            DisplayServer.WindowSetPosition(DisplayServer.ScreenGetPosition() + (screen - size) / 2);
        }

        root.SizeChanged += FitCanvas;
        FitCanvas();
    }

    /// <summary>
    /// Phones: which way screens may turn. Menus and tables of up to <see cref="MaxPortraitPlayers"/> follow the
    /// player's orientation setting; bigger tables pass false and stay landscape (ADR 0041, 0062).
    /// </summary>
    public static void AllowPortrait(bool allowed)
    {
        if (!Phone || !OS.HasFeature("mobile"))
        {
            return;
        }

        DisplayServer.ScreenSetOrientation(!allowed ? DisplayServer.ScreenOrientation.SensorLandscape : PlayerSettings.TableOrientation switch
        {
            TableOrientation.Landscape => DisplayServer.ScreenOrientation.SensorLandscape,
            TableOrientation.Portrait => DisplayServer.ScreenOrientation.SensorPortrait,
            _ => DisplayServer.ScreenOrientation.Sensor,
        });
    }

    /// <summary>
    /// For headless checks (<see cref="LayoutCheck"/>): layouts built from now on are laid out as if the phone were
    /// turned this way. A headless run has no window to turn.
    /// </summary>
    public static void PreviewPortrait(bool portrait)
    {
        if (portrait != Portrait)
        {
            Portrait = portrait;
            OrientationChanged?.Invoke();
        }
    }

    /// <summary>
    /// For headless checks (<see cref="LayoutCheck"/>): screens and themes built from now on use the phone layout or the
    /// desktop one. Doesn't touch the window or its canvas; the check builds its screens in viewports of its own.
    /// </summary>
    public static void PreviewPhone(bool phone) => Phone = phone;

    /// <summary>Turns the logical canvas with the window, so the phone layout keeps the same scale either way up.</summary>
    private static void FitCanvas()
    {
        var size = _root!.Size;
        var portrait = size.Y > size.X;
        _root.ContentScaleSize = portrait ? PhonePortraitCanvas : PhoneCanvas;
        if (portrait != Portrait)
        {
            Portrait = portrait;
            OrientationChanged?.Invoke();
        }
    }

    /// <summary>
    /// Space to keep clear for camera notches and rounded corners, in logical pixels of <paramref name="viewport"/>
    /// (left, top, right, bottom). Zero on desktops, where the safe area describes the screen, not the window.
    /// </summary>
    public static (float Left, float Top, float Right, float Bottom) SafeInsets(Viewport viewport)
    {
        if (!OS.HasFeature("mobile"))
        {
            return default;
        }

        var window = DisplayServer.WindowGetSize();
        var safe = DisplayServer.GetDisplaySafeArea();
        if (window.X <= 0 || window.Y <= 0 || safe.Size.X <= 0 || safe.Size.Y <= 0)
        {
            return default;
        }

        var scale = viewport.GetVisibleRect().Size / window;
        return (
            Math.Max(0, safe.Position.X) * scale.X,
            Math.Max(0, safe.Position.Y) * scale.Y,
            Math.Max(0, window.X - safe.End.X) * scale.X,
            Math.Max(0, window.Y - safe.End.Y) * scale.Y);
    }

    private static float ShortSideInches()
    {
        var size = DisplayServer.ScreenGetSize();
        var dpi = Math.Max(1, DisplayServer.ScreenGetDpi());
        return Math.Min(size.X, size.Y) / (float)dpi;
    }
}
