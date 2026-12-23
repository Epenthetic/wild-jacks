using System.Collections.Generic;
using System.Linq;
using Godot;

namespace WildJacks.Game;

/// <summary>
/// The translucent eye shown above a seat while that player looks back at the pile. Drawn in code (no image files),
/// in the table's colors; in high-contrast mode it is opaque with a heavy dark outline.
/// </summary>
public partial class ViewerEye : Control
{
    /// <summary>How see-through the eye is when fully shown (high-contrast mode shows it solid).</summary>
    public static float ShownAlpha => Art.HighContrastCards ? 1f : 0.78f;

    public ViewerEye()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        CustomMinimumSize = new Vector2(46, 28);
        Size = CustomMinimumSize;
        Modulate = new Color(1, 1, 1, 0);
        Visible = false;
    }

    /// <summary>The seat the eye belongs to.</summary>
    public int Player { get; init; }

    /// <summary>True once the eye has been asked to show (it may still be fading in).</summary>
    public bool Showing { get; private set; }

    private Tween? _fade;

    /// <summary>Fades the eye in or out over <paramref name="seconds"/>; 0 shows or hides it at once (animation off).</summary>
    public void SetShowing(bool show, float seconds)
    {
        if (show == Showing)
        {
            if (_fade is null || !_fade.IsRunning())
            {
                Visible = show; // settled: keep the alpha right if high contrast was switched meanwhile
                Modulate = new Color(1, 1, 1, show ? ShownAlpha : 0);
            }

            return;
        }

        Showing = show;
        _fade?.Kill();
        _fade = null;
        if (seconds <= 0)
        {
            Visible = show;
            Modulate = new Color(1, 1, 1, show ? ShownAlpha : 0);
            return;
        }

        Visible = true;
        _fade = CreateTween();
        _fade.TweenProperty(this, "modulate:a", show ? ShownAlpha : 0f, seconds);
        if (!show)
        {
            _fade.TweenCallback(Callable.From(() => Visible = false));
        }
    }

    public override void _Draw()
    {
        var w = Size.X;
        var h = Size.Y;
        var center = new Vector2(w / 2, h / 2);

        // An almond: two arcs meeting at the corners of the eye. The corners appear once, so the polygon has no repeated points.
        const int Steps = 24;
        var outline = new List<Vector2>();
        for (var i = 0; i <= Steps; i++)
        {
            outline.Add(Corner(i, -1));
        }

        for (var i = Steps - 1; i >= 1; i--)
        {
            outline.Add(Corner(i, 1));
        }

        Vector2 Corner(int i, int side)
        {
            var t = i / (float)Steps;
            return new Vector2(w * 0.04f + t * w * 0.92f, center.Y + side * Mathf.Sin(Mathf.Pi * t) * h * 0.48f);
        }

        var closed = outline.Append(outline[0]).ToArray();
        DrawColoredPolygon(outline.ToArray(), Art.Paper);
        var iris = h * 0.34f;
        DrawCircle(center, iris, Art.HighContrastCards ? Art.ContrastBlue : Art.Denim);
        DrawCircle(center, iris * 0.5f, Art.Ink);
        DrawCircle(center + new Vector2(-iris * 0.35f, -iris * 0.35f), iris * 0.18f, Art.Paper);
        if (Art.HighContrastCards)
        {
            DrawPolyline(closed, Colors.Black, 4, true); // a visible edge against any background
        }
        else
        {
            DrawPolyline(closed, Art.LeatherDark, 2, true);
        }
    }
}
