using System;
using System.Linq;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// Holds a menu page, set with <see cref="SetContent"/>. On desktops it centers the page like a
/// <see cref="CenterContainer"/>. On phones the page is drawn at <see cref="Device.PhoneMenuScale"/>, laid out across
/// the screen's width, and scrolls when it's taller than the screen, so a bigger text size makes the text bigger
/// instead of shrinking the page to fit (ADR 0062, which replaces the fit-to-screen scaling of ADR 0038).
/// </summary>
public partial class FitContainer : Container
{
    /// <summary>The share of the screen width the page fills on phones.</summary>
    public float Fill { get; set; } = 0.94f;

    /// <summary>The scroll area holding the page on phones; null on desktops.</summary>
    public ScrollContainer? Scroll { get; private set; }

    /// <summary>Adds the page. Call once, from <c>_Ready</c>.</summary>
    protected void SetContent(Control content)
    {
        if (!Device.Phone)
        {
            AddChild(content);
            return;
        }

        Scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true }; // controllers scroll by moving focus (ADR 0043)
        var scaler = new PhoneScaler { Fill = Fill, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill };
        scaler.AddChild(content);
        Scroll.AddChild(scaler);
        AddChild(Scroll);
        foreach (var panel in Descendants<PanelContainer>(content))
        {
            panel.MouseFilter = MouseFilterEnum.Pass; // a drag that starts on a panel still scrolls the page
        }
    }

    public override void _Notification(int what)
    {
        if (what != NotificationSortChildren)
        {
            return;
        }

        foreach (var node in GetChildren())
        {
            if (node is not Control { Visible: true } child || child.TopLevel)
            {
                continue;
            }

            if (Device.Phone)
            {
                FitChildInRect(child, new Rect2(Vector2.Zero, Size));
                continue;
            }

            var min = child.GetCombinedMinimumSize();
            child.Scale = Vector2.One;
            child.Size = min;
            child.Position = ((Size - min) / 2).Floor();
        }
    }

    public override Vector2 _GetMinimumSize() => Device.Phone ? Vector2.Zero : MaxChildMinimum();

    private Vector2 MaxChildMinimum()
    {
        var size = Vector2.Zero;
        foreach (var node in GetChildren())
        {
            if (node is Control { Visible: true, TopLevel: false } child)
            {
                size = size.Max(child.GetCombinedMinimumSize());
            }
        }

        return size;
    }

    private static System.Collections.Generic.IEnumerable<T> Descendants<T>(Node root) where T : Node
    {
        foreach (var child in root.GetChildren())
        {
            if (child is T match)
            {
                yield return match;
            }

            foreach (var deeper in Descendants<T>(child))
            {
                yield return deeper;
            }
        }
    }

    /// <summary>
    /// Phones: draws its one child at <see cref="Device.PhoneMenuScale"/>, as wide as <see cref="Fill"/> of the width,
    /// centered when it's short and as tall as it needs when it's long (the scroll area around it then scrolls). When the
    /// page doesn't fit the width beside the mascot, the mascot hides; only if it still doesn't fit is it drawn smaller.
    /// </summary>
    private partial class PhoneScaler : Container
    {
        public float Fill { get; set; } = 0.94f;

        private float _height;

        public override void _Notification(int what)
        {
            if (what == NotificationSortChildren)
            {
                Arrange();
            }
        }

        public override Vector2 _GetMinimumSize() => new(0, _height);

        private void Arrange()
        {
            if (GetChildren().OfType<Control>().FirstOrDefault(c => c.Visible) is not { } content || Size.X <= 0)
            {
                return;
            }

            var available = Size.X * Fill;
            var scale = Device.PhoneMenuScale;
            var min = content.GetCombinedMinimumSize();
            if (min.X * scale > available && MascotPart(content) is { Visible: true } mascot)
            {
                mascot.Visible = false; // no room beside the page: the page's text comes first
                min = content.GetCombinedMinimumSize();
            }

            if (min.X * scale > available)
            {
                scale = available / min.X; // last resort, so nothing runs off the screen
            }

            var margin = (Size.X - available) / 2;
            content.Scale = new Vector2(scale, scale);
            content.Size = new Vector2(available / scale, min.Y);
            var height = content.Size.Y * scale;
            content.Position = new Vector2(margin, Math.Max(margin, (Size.Y - height) / 2)).Floor();
            var needed = height + 2 * margin;
            if (Math.Abs(needed - _height) > 0.5f)
            {
                _height = needed;
                UpdateMinimumSize(); // the scroll area learns how far the page reaches
            }
        }

        /// <summary>The mascot beside the page (with its speech bubble, if it has one), from <see cref="MascotArt.Beside"/>.</summary>
        private static Control? MascotPart(Control content)
        {
            if (Descendants<MascotArt>(content).FirstOrDefault() is not { } mascot)
            {
                return null;
            }

            return mascot.GetParent() == content || mascot.GetParent() is not Control parent ? mascot : parent;
        }
    }
}
