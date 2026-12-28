using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// The welcome screen, shown at every launch before the first-launch screen and the home screen
/// (<see cref="WildJacks.Core.Play.LaunchOrder"/>): the logo, the mascot drawn large with his greeting when it fits, a
/// Start button and the installed version in a corner. Start, a tap or click anywhere, Enter or Space, or the
/// controller's A or Start button continue. No timer, and nothing waits on the entrance fade (skipped when animation
/// is off). Unlike the menus, this screen is laid out by hand so the mascot uses most of the free height either way up.
/// </summary>
public partial class WelcomeScreen : Container
{
    /// <summary>Upright, the mascot is at least this share of the screen height (checked by <see cref="LayoutCheck"/>).</summary>
    public const float MinPortraitMascotShare = 0.35f;

    /// <summary>Sideways (and on desktops), the mascot is at least this share of the screen height.</summary>
    public const float MinLandscapeMascotShare = 0.5f;

    /// <summary>Raised once, by Start or any of the other ways to continue.</summary>
    public event Action? Finished;

    /// <summary>Fade the mascot and his greeting in. Off by default; the owner sets it from the animation setting.</summary>
    public bool Animate { get; init; }

    public Button StartButton { get; }

    public MascotArt Mascot { get; } = new();

    /// <summary>The greeting bubble; hidden when it doesn't fit beside a mascot of the minimum size.</summary>
    public Control Greeting { get; } = MascotArt.SpeechBubble(GameInfo.Greeting, 200);

    public Control Logo { get; } = Ui.Logo(56);

    public Label Version { get; }

    private readonly Label _greetingText;
    private readonly Control _greetingTail;
    private bool _finished;

    public WelcomeScreen()
    {
        StartButton = Ui.Button("Start", Finish, 26);
        StartButton.CustomMinimumSize = new Vector2(240, Device.Phone ? 64 : 56); // fingertip-sized (ADR 0036)
        StartButton.AccessibilityDescription = "Or tap anywhere to continue";
        Version = Ui.Label($"Version {Updates.InstalledVersion}", 14, Art.HighContrastCards ? Art.Cream : new Color(Art.Cream, 0.75f));
        _greetingText = Greeting.FindChildren("*", nameof(Label), true, false).OfType<Label>().First();
        _greetingText.AccessibilityLive = AccessibilityServer.AccessibilityLiveMode.Polite; // screen readers say hello (ADR 0048)
        _greetingTail = Greeting.GetChildren().OfType<Control>().Last(); // the tail under the bubble, pointing at the mascot
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop; // a tap anywhere continues
        AccessibilityName = $"Welcome to {GameInfo.Title}";
        foreach (var part in new[] { Logo, Greeting, Mascot, Version })
        {
            AddChild(part);
            IgnoreMouse(part); // taps on the pictures and text reach this screen
        }

        AddChild(StartButton);
        if (Animate)
        {
            Mascot.Modulate = Greeting.Modulate = Colors.Transparent;
            var tween = CreateTween().SetParallel();
            tween.TweenProperty(Mascot, "modulate", Colors.White, 0.5);
            tween.TweenProperty(Greeting, "modulate", Colors.White, 0.4).SetDelay(0.3);
        }
    }

    public override void _Notification(int what)
    {
        if (what == NotificationSortChildren)
        {
            Arrange();
        }
    }

    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } or InputEventScreenTouch { Pressed: true })
        {
            AcceptEvent();
            Finish();
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        // A focused Start takes Enter, Space and A itself; these cover the case where nothing has focus.
        if (e.IsActionPressed("ui_accept") || e is InputEventJoypadButton { ButtonIndex: JoyButton.Start, Pressed: true })
        {
            GetViewport().SetInputAsHandled();
            Finish();
        }
    }

    private void Finish()
    {
        if (_finished || !IsInsideTree())
        {
            return;
        }

        _finished = true;
        Callable.From(() => Finished?.Invoke()).CallDeferred(); // not while the press is still being handled
    }

    /// <summary>
    /// Upright: the logo on top, the greeting and the mascot in the middle, Start below. Sideways: the mascot on the
    /// left, the logo, greeting and Start beside him. The version sits in a strip along the bottom-right corner.
    /// </summary>
    private void Arrange()
    {
        if (Size.X <= 0 || Size.Y <= 0)
        {
            return;
        }

        var insets = Device.SafeInsets(GetViewport());
        var area = new Rect2(insets.Left, insets.Top, Size.X - insets.Left - insets.Right, Size.Y - insets.Top - insets.Bottom);
        var margin = Math.Max(12, Math.Min(area.Size.X, area.Size.Y) * 0.04f);
        area = area.Grow(-margin);
        var gap = margin * 0.75f;

        var version = Version.GetCombinedMinimumSize();
        Place(Version, new Rect2(area.End - version, version));
        area.Size -= new Vector2(0, version.Y + gap / 2);

        if (area.Size.Y > area.Size.X)
        {
            ArrangeUpright(area, gap);
        }
        else
        {
            ArrangeSideways(area, gap);
        }
    }

    private void ArrangeUpright(Rect2 area, float gap)
    {
        var (logoSize, logoScale) = LogoFit(area.Size.X);
        var start = StartSize(area.Size.X);
        _greetingTail.Visible = true;
        var bubble = BubbleSize(Math.Min(area.Size.X, 560));
        var free = area.Size.Y - logoSize.Y - start.Y - 2 * gap;
        var minMascot = Size.Y * MinPortraitMascotShare;
        Greeting.Visible = free - bubble.Y >= minMascot;
        var mascotHeight = Math.Min(free - (Greeting.Visible ? bubble.Y : 0), area.Size.X * 4 / 3);
        var mascot = new Vector2(mascotHeight * 3 / 4, mascotHeight);

        var total = logoSize.Y + gap + (Greeting.Visible ? bubble.Y : 0) + mascot.Y + gap + start.Y;
        var y = area.Position.Y + Math.Max(0, (area.Size.Y - total) / 2);
        var centerX = area.Position.X + area.Size.X / 2;
        PlaceLogo(new Vector2(centerX - logoSize.X / 2, y), logoScale);
        y += logoSize.Y + gap;
        if (Greeting.Visible)
        {
            Place(Greeting, new Rect2(centerX - bubble.X / 2, y, bubble));
            y += bubble.Y;
        }

        Place(Mascot, new Rect2(centerX - mascot.X / 2, y, mascot));
        y += mascot.Y + gap;
        Place(StartButton, new Rect2(centerX - start.X / 2, y, start));
    }

    private void ArrangeSideways(Rect2 area, float gap)
    {
        var mascotHeight = Math.Min(area.Size.Y, area.Size.X * 0.45f * 4 / 3);
        var mascot = new Vector2(mascotHeight * 3 / 4, mascotHeight);
        var columnWidth = Math.Min(area.Size.X - mascot.X - 2 * gap, 640);
        var left = area.Position.X + (area.Size.X - (mascot.X + 2 * gap + columnWidth)) / 2;
        Place(Mascot, new Rect2(left, area.Position.Y + (area.Size.Y - mascot.Y) / 2, mascot));

        var (logoSize, logoScale) = LogoFit(columnWidth);
        var start = StartSize(columnWidth);
        _greetingTail.Visible = false; // the bubble sits beside him, not above
        var bubble = BubbleSize(Math.Min(columnWidth, 520));
        var withoutBubble = logoSize.Y + 2 * gap + start.Y;
        Greeting.Visible = withoutBubble + bubble.Y + gap <= area.Size.Y;
        var total = withoutBubble + (Greeting.Visible ? bubble.Y + gap : 0);

        var columnX = left + mascot.X + 2 * gap;
        var centerX = columnX + columnWidth / 2;
        var y = area.Position.Y + Math.Max(0, (area.Size.Y - total) / 2);
        PlaceLogo(new Vector2(centerX - logoSize.X / 2, y), logoScale);
        y += logoSize.Y + 2 * gap;
        if (Greeting.Visible)
        {
            Place(Greeting, new Rect2(centerX - bubble.X / 2, y, bubble));
            y += bubble.Y + gap;
        }

        Place(StartButton, new Rect2(centerX - start.X / 2, y, start));
    }

    /// <summary>The logo's drawn size and scale: its own size, shrunk to fit the width (it's the name, not text to read).</summary>
    private (Vector2 Size, float Scale) LogoFit(float width)
    {
        var min = Logo.GetCombinedMinimumSize();
        var scale = min.X > width ? width / min.X : 1;
        return (min * scale, scale);
    }

    private void PlaceLogo(Vector2 position, float scale)
    {
        Place(Logo, new Rect2(position, Logo.GetCombinedMinimumSize()));
        Logo.Scale = new Vector2(scale, scale); // after Place, which resets the scale
    }

    private Vector2 StartSize(float width)
    {
        var min = StartButton.GetCombinedMinimumSize();
        return new Vector2(Math.Min(Math.Max(min.X, 280), Math.Max(min.X, width)), min.Y);
    }

    /// <summary>Wraps the greeting at <paramref name="width"/> and returns the bubble's size (it settles a frame later).</summary>
    private Vector2 BubbleSize(float width)
    {
        var labelWidth = Math.Max(120, width - 28);
        if (Math.Abs(_greetingText.CustomMinimumSize.X - labelWidth) > 0.5f)
        {
            _greetingText.CustomMinimumSize = new Vector2(labelWidth, 0);
        }

        return Greeting.GetCombinedMinimumSize() with { X = labelWidth + 28 };
    }

    private void Place(Control child, Rect2 rect) => FitChildInRect(child, new Rect2(rect.Position.Floor(), rect.Size.Floor()));

    private static void IgnoreMouse(Control root)
    {
        root.MouseFilter = MouseFilterEnum.Ignore;
        foreach (var child in root.GetChildren().OfType<Control>())
        {
            IgnoreMouse(child);
        }
    }
}
