using Godot;

namespace WildJacks.Game;

/// <summary>Full-screen walnut planks behind the table and menus.</summary>
public partial class WoodBackdrop : Control
{
    public WoodBackdrop()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Art.Walnut);
        var rng = new RandomNumberGenerator { Seed = 1849 };
        const float plank = 132;
        for (var x = 0f; x < Size.X; x += plank)
        {
            var tone = Art.Walnut.Lerp(Art.WalnutLight, rng.Randf());
            DrawRect(new Rect2(x, 0, plank, Size.Y), tone);

            // A few long grain lines per plank, and the seam on its left.
            for (var g = 0; g < 5; g++)
            {
                var gx = x + rng.RandfRange(10, plank - 10);
                DrawLine(new Vector2(gx, 0), new Vector2(gx + rng.RandfRange(-14, 14), Size.Y), new Color(0, 0, 0, 0.12f), rng.RandfRange(1, 2.5f), true);
            }

            DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), new Color(0, 0, 0, 0.45f), 2);
        }

        // Darken the edges a touch so the table reads as lit from above.
        var edge = new Color(0, 0, 0, 0.35f);
        var clear = new Color(0, 0, 0, 0);
        DrawPolygon(new[] { Vector2.Zero, new Vector2(Size.X, 0), new Vector2(Size.X, 90), new Vector2(0, 90) }, new[] { edge, edge, clear, clear });
        DrawPolygon(new[] { new Vector2(0, Size.Y - 90), new Vector2(Size.X, Size.Y - 90), Size, new Vector2(0, Size.Y) }, new[] { clear, clear, edge, edge });
    }
}
