using Godot;

namespace WildJacks.Game;

/// <summary>Layout bounds shared by the live controls and the baked tabletop.</summary>
internal partial class TableSurface : PanelContainer
{
    private const float TiltRatio = 1.25f;
    private readonly bool _upright;

    public TableSurface() { }

    internal TableSurface(Control content, int margin, bool upright)
    {
        _upright = upright;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var padding = new StyleBoxEmpty();
        padding.SetContentMarginAll(margin);
        AddThemeStyleboxOverride("panel", padding);
        AddChild(content);
    }

    // Keep the tall portrait piles clear of the two outer plaques on the shallower rim.
    internal static Vector2 PileOffset(bool upright) => upright ? new Vector2(0, 34) : Vector2.Zero;

    internal (Vector2 Center, Vector2 Radii) TopEllipse
    {
        get
        {
            var ry = Mathf.Min(Size.X * 0.475f / TiltRatio, Size.Y * (_upright ? 0.36f : 0.435f));
            // Visually center on the play area, not the bottom rows of portrait controls.
            var center = Size * new Vector2(0.5f, _upright ? 0.39f : 0.49f);
            return (center, new Vector2(ry * TiltRatio, ry));
        }
    }
}
