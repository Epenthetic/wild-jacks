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

    private static float ShortSideInches()
    {
        var size = DisplayServer.ScreenGetSize();
        var dpi = Math.Max(1, DisplayServer.ScreenGetDpi());
        return Math.Min(size.X, size.Y) / (float)dpi;
    }
}
