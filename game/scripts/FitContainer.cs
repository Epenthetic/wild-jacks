using System;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// Centers its children like a <see cref="CenterContainer"/>. On phones it also scales them up (or down) to fill most of
/// the screen, so menus use the whole display instead of sitting small in the middle (ADR 0036).
/// </summary>
public partial class FitContainer : Container
{
    /// <summary>The share of the screen the content may fill on phones.</summary>
    public float Fill { get; set; } = 0.94f;

    public float MaxScale { get; set; } = 2.2f;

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

            var min = child.GetCombinedMinimumSize();
            var scale = 1f;
            if (Device.Phone && min.X > 0 && min.Y > 0)
            {
                scale = Math.Clamp(Math.Min(Size.X * Fill / min.X, Size.Y * Fill / min.Y), 0.5f, MaxScale);
            }

            // Set the transform directly: FitChildInRect would reset the scale.
            child.Scale = new Vector2(scale, scale);
            child.Size = min;
            child.Position = ((Size - min * scale) / 2).Floor();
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
}
