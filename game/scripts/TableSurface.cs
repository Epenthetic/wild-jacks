using Godot;

namespace WildJacks.Game;

/// <summary>A static walnut top under the existing table controls, with the old layout padding.</summary>
internal partial class TableSurface : PanelContainer
{
    private const int RimSegments = 112;
    private const int GrainSamples = 25;
    private static readonly Color SunlitWood = new("895736");
    private static readonly Color ShadedWood = new("543327");
    private static readonly Color LitEdge = new("ca935b");
    private static readonly Color DarkEdge = new("4b2b20");
    private static readonly Color Apron = new("3d231a");
    private static readonly Color Shadow = new("1a100c");
    private readonly bool _upright;

    public TableSurface() => Resized += QueueRedraw;

    internal TableSurface(Control content, int margin, bool upright = false) : this()
    {
        _upright = upright;
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var padding = new StyleBoxEmpty();
        padding.SetContentMarginAll(margin);
        AddThemeStyleboxOverride("panel", padding);
        AddChild(content);
    }

    internal (Vector2 Center, Vector2 Radii) TopEllipse
    {
        get
        {
            var rx = Size.X * 0.475f;
            var ry = Mathf.Min(rx, Size.Y * (_upright ? 0.36f : 0.435f));
            if (!_upright)
            {
                rx = Mathf.Min(rx, ry * 1.35f);
            }

            // Visually center on the play area, not the bottom rows of portrait controls.
            var center = Size * new Vector2(0.5f, _upright ? 0.39f : 0.49f);
            return (center, new Vector2(rx, ry));
        }
    }

    // Godot retains these canvas commands until resize/QueueRedraw; no per-frame grain generation or texture uploads.
    public override void _Draw()
    {
        var (center, radii) = TopEllipse;
        var (rx, ry) = radii;
        if (Mathf.Min(rx, ry) < 4)
        {
            return;
        }

        var scale = Mathf.Min(rx, ry);
        var bevel = scale * 0.018f;
        var depth = scale * 0.035f;
        var awayFromLight = -Art.TableLight;
        var shadowCenter = center + awayFromLight * (depth * 1.5f);
        for (var band = 4; band >= 1; band--)
        {
            var spread = depth * band * 0.44f;
            DrawColoredPolygon(Art.Ellipse(shadowCenter, rx + spread, ry + spread, RimSegments), new Color(Shadow, 0.13f));
        }

        DrawColoredPolygon(Art.Ellipse(center + new Vector2(0, depth), rx, ry, RimSegments), Apron);
        DrawLitEllipse(center, rx, ry, DarkEdge, LitEdge, rim: true);
        DrawLitEllipse(center, rx - bevel, ry - bevel, ShadedWood, SunlitWood, rim: false);
        DrawGrain(center, rx - bevel - 1, ry - bevel - 1);
    }

    private void DrawLitEllipse(Vector2 center, float rx, float ry, Color shade, Color sun, bool rim)
    {
        var points = Art.Ellipse(center, rx, ry, RimSegments);
        var colors = new Color[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            var offset = points[i] - center;
            var acrossFace = new Vector2(offset.X / rx, offset.Y / ry);
            // The bevel reacts to the ellipse normal; the face has one soft, directional wash.
            var direction = rim ? new Vector2(acrossFace.X / rx, acrossFace.Y / ry).Normalized() : acrossFace;
            var light = (1 + direction.Dot(Art.TableLight)) * 0.5f;
            colors[i] = shade.Lerp(sun, rim ? light * light : light);
        }

        DrawPolygon(points, colors);
    }

    private void DrawGrain(Vector2 center, float rx, float ry)
    {
        var rng = new RandomNumberGenerator { Seed = 2917 };
        var points = new Vector2[GrainSamples];
        var strands = Mathf.Clamp((int)(ry / 3.6f), 38, 84);
        for (var i = 0; i < strands; i++)
        {
            var row = Mathf.Lerp(-0.985f, 0.985f, (i + rng.Randf()) / strands);
            var phase = rng.Randf() * Mathf.Tau;
            var start = rng.RandfRange(-0.99f, -0.22f);
            var end = rng.RandfRange(0.22f, 0.99f);
            for (var j = 0; j < points.Length; j++)
            {
                var along = Mathf.Lerp(start, end, (float)j / (points.Length - 1));
                var y = row + (1 - Mathf.Abs(row)) * (0.022f * Mathf.Sin(5 * along + 7 * row) + 0.007f * Mathf.Sin(13 * along + phase));
                // Parameterize each strand inside the ellipse rather than clipping rectangular artwork.
                var x = along * Mathf.Sqrt(1 - y * y);
                points[j] = center + new Vector2(rx * x, ry * y);
            }

            var sheen = i % 4 == 0;
            var opacity = rng.RandfRange(0.04f, sheen ? 0.19f : 0.16f);
            DrawPolyline(points, new Color(sheen ? LitEdge : Apron, opacity), sheen ? 1.5f : 1f, true);
        }
    }
}
