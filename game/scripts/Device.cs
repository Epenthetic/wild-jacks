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

    /// <summary>Screens whose short side is under this many inches count as phones.</summary>
    private const float PhoneShortSideInches = 4.2f;

    /// <summary>True when screens should use the compact, touch-first layout.</summary>
    public static bool Phone { get; private set; }

    public static void Configure(Window root, string[] args)
    {
        var preview = args.Contains("--phone");
        Phone = preview || OS.HasFeature("mobile") && ShortSideInches() < PhoneShortSideInches;
        if (!Phone)
        {
            return;
        }

        root.ContentScaleSize = PhoneCanvas;
        if (preview && !OS.HasFeature("mobile") && DisplayServer.GetName() != "headless")
        {
            var size = new Vector2I(1560, 720); // a 19.5:9 phone in landscape
            DisplayServer.WindowSetSize(size);
            DisplayServer.WindowSetPosition(DisplayServer.ScreenGetPosition() + (DisplayServer.ScreenGetSize() - size) / 2);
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
