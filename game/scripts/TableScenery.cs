using System;
using Godot;

namespace WildJacks.Game;

/// <summary>Original saloon artwork, rendered only into the table's static 2D target.</summary>
internal sealed partial class TableScenery : Node2D
{
    internal readonly record struct Layout(Vector2 Size, Vector2 Center, Vector2 Radii, Vector2 PileSize,
        float PileGap, int Chairs, bool Phone, bool Upright);

    private const int RimSegments = 72;
    private static readonly Color NearBlack = new("180f0c");
    private static readonly Color Apron = new("3d231a");
    private static readonly Color LitEdge = new("d9a266");
    private static readonly Color DarkEdge = new("573326");
    private static readonly Color ChairWood = new("72472f");
    private static readonly Color ChairBevel = new("b88152");
    private static readonly Color FloorDark = new("34231a");
    private static readonly Color FloorLight = new("513421");
    private static readonly Color WallDark = new("251916");
    private static readonly Color WallLight = new("3e2920");

    private readonly GradientTexture2D _wash = new()
    {
        Width = 256, Height = 256,
        Fill = GradientTexture2D.FillEnum.Radial,
        Gradient = new Gradient
        {
            Offsets = new[] { 0f, 0.36f, 0.69f, 1f },
            Colors = new[] { new Color(Art.Brass, 0.22f), new Color(Art.Brass, 0.06f), new Color(NearBlack, 0.26f), new Color(NearBlack, 0.74f) },
        },
    };
    internal Layout Geometry { get; private set; }
    internal int BakeRevision { get; private set; }
    internal int DrawnRevision { get; private set; }

    internal void Paint(Layout layout, Vector2I pixels)
    {
        Geometry = layout;
        BakeRevision++;
        Scale = (Vector2)pixels / layout.Size;
        // Bias the pool slightly toward the light; the vignette stays behind all text and cards.
        var lamp = (layout.Center + layout.Radii * Art.TableLight * 0.18f) / layout.Size;
        _wash.FillFrom = lamp;
        _wash.FillTo = lamp + new Vector2(0.62f, 0);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var (size, center, radii, pileSize, gap, chairs, phone, upright) = Geometry;
        if (size.X <= 0 || size.Y <= 0) return;

        var floorTop = upright ? 0 : size.Y * 0.20f;
        DrawFloor(size, floorTop, center.X);
        if (!upright) DrawWall(size.X, floorTop, center.X);
        DrawTextureRect(_wash, new Rect2(Vector2.Zero, size), false);
        if (!upright) DrawLantern(center.X - radii.X * 0.28f, floorTop);

        for (var i = 0; i < chairs; i++)
        {
            var angle = RimSeats.Angle(i, chairs, phone, upright);
            var spot = RimSeats.Spot(center, radii, angle);
            DrawChair(spot - new Vector2(0, 34), angle * 0.27f);
        }

        DrawTable(center, radii);
        foreach (var side in new[] { -1, 1 })
        {
            var heel = center + TableSurface.PileOffset(upright) + new Vector2(side * (pileSize.X + gap) / 2, pileSize.Y * 0.48f);
            ContactShadow(heel - Art.TableLight * 7, pileSize.X * 0.46f, 12, 0.22f);
        }
        DrawnRevision = BakeRevision;
    }

    private void DrawFloor(Vector2 size, float top, float focusX)
    {
        DrawRect(new Rect2(0, top, size.X, size.Y - top), FloorDark);
        const int planks = 17;
        var step = size.X / (planks - 4);
        var rng = new RandomNumberGenerator { Seed = 823 };
        Vector2 Point(float x, float t) => new(Mathf.Lerp(focusX, x, 0.57f + t * 0.43f), Mathf.Lerp(top, size.Y, t));
        for (var i = -6; i < planks + 3; i++)
        {
            var x = i * step;
            var right = x + step - 2;
            DrawColoredPolygon(new[] { Point(x, 0), Point(right, 0), Point(right, 1), Point(x, 1) },
                FloorDark.Lerp(FloorLight, rng.RandfRange(0.22f, 1f)));
            for (var j = 0; j < 2; j++)
            {
                var grain = x + step * rng.RandfRange(0.14f, 0.85f);
                DrawLine(Point(grain, rng.RandfRange(0, 0.3f)), Point(grain, rng.RandfRange(0.62f, 1)), new Color(NearBlack, 0.22f), 1);
            }
            var joint = rng.RandfRange(0.18f, 0.86f);
            DrawLine(Point(x, joint), Point(right, joint), new Color(NearBlack, 0.55f), 1.5f);
        }
    }

    private void DrawWall(float width, float height, float centerX)
    {
        DrawRect(new Rect2(0, 0, width, height), WallDark);
        for (var i = 0; i < 20; i++)
        {
            var panel = width / 20;
            DrawRect(new Rect2(i * panel, 0, panel - 2, height), WallDark.Lerp(WallLight, i % 3 == 0 ? 0.76f : 0.52f));
        }
        DrawRect(new Rect2(0, height - 5, width, 5), Apron);
        var half = Mathf.Min(width * 0.18f, 205);
        var left = centerX - half;
        DrawRect(new Rect2(left, height * 0.52f, half * 2, height * 0.44f), NearBlack);
        DrawRect(new Rect2(left - 7, height * 0.49f, half * 2 + 14, 6), WallLight);
        DrawRect(new Rect2(left + 12, height * 0.33f, half * 2 - 24, 3), Apron);
        for (var i = 0; i < 6; i++)
        {
            var x = left + half * (0.25f + i * 0.28f);
            var h = height * (i % 3 == 0 ? 0.17f : 0.12f);
            DrawRect(new Rect2(x, height * 0.33f - h, 10, h), i % 2 == 0 ? Art.BarnRed.Darkened(0.72f) : NearBlack);
            DrawRect(new Rect2(x + 3, height * 0.33f - h - 4, 4, 5), NearBlack);
        }
    }

    private void DrawLantern(float x, float wallHeight)
    {
        var y = wallHeight * 0.31f;
        var glow = new Vector2(x, y);
        DrawLine(new Vector2(x, 0), glow, NearBlack, 2);
        DrawColoredPolygon(Art.Ellipse(glow, 28, 24, 24), new Color(Art.Brass, 0.08f));
        DrawColoredPolygon(Art.Ellipse(glow, 16, 15, 24), new Color(Art.Brass, 0.14f));
        DrawRect(new Rect2(x - 8, y - 9, 16, 18), Art.Brass.Darkened(0.28f));
        DrawRect(new Rect2(x - 4, y - 7, 8, 14), Art.Cream.Lerp(Art.Brass, 0.56f));
        DrawRect(new Rect2(x - 10, y - 11, 20, 4), NearBlack);
        DrawRect(new Rect2(x - 10, y + 8, 20, 4), NearBlack);
    }

    private void DrawChair(Vector2 position, float tilt)
    {
        ContactShadow(position + new Vector2(4, 57), 43, 17, 0.18f);
        DrawSetTransform(position, tilt, Vector2.One);
        DrawRect(new Rect2(-35, 3, 7, 59), Apron);
        DrawRect(new Rect2(28, 3, 7, 59), Apron);
        var silhouette = Art.RoundedRect(new Rect2(-42, -22, 84, 54), 15, 4);
        var light = Art.TableLight.Rotated(-tilt);
        DrawPolygon(silhouette, Array.ConvertAll(silhouette,
            p => Apron.Lerp(ChairBevel, 0.48f + 0.40f * (p / new Vector2(43, 32)).Dot(light))));
        DrawColoredPolygon(Art.RoundedRect(new Rect2(-37, -17, 74, 46), 12, 4), ChairWood);
        DrawLine(new Vector2(-26, -15), new Vector2(26, -15), new Color(ChairBevel, 0.76f), 2, true);
        DrawCircle(new Vector2(-28, -8), 2, ChairBevel);
        DrawCircle(new Vector2(28, -8), 2, ChairBevel);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void ContactShadow(Vector2 center, float rx, float ry, float opacity)
    {
        for (var i = 2; i >= 0; i--)
        {
            var spread = 1 + i * 0.22f;
            DrawColoredPolygon(Art.Ellipse(center, rx * spread, ry * spread, 32), new Color(NearBlack, opacity / (i + 1)));
        }
    }

    private void DrawTable(Vector2 center, Vector2 radii)
    {
        var (rx, ry) = radii;
        var bevel = ry * 0.022f;
        var depth = ry * 0.073f;
        var foot = center + new Vector2(0, ry * 1.19f);
        ContactShadow(foot - Art.TableLight * (depth * 1.4f), rx * 0.77f, ry * 0.26f, 0.24f);
        DrawColoredPolygon(Art.Ellipse(foot, rx * 0.26f, ry * 0.071f), Apron);
        var stem = new Rect2(center.X - rx * 0.11f, center.Y + ry * 0.82f, rx * 0.22f, ry * 0.39f);
        DrawPolygon(new[] { stem.Position, new Vector2(stem.End.X, stem.Position.Y), stem.End, new Vector2(stem.Position.X, stem.End.Y) },
            new[] { DarkEdge, NearBlack, NearBlack, DarkEdge });
        // A shifted face exposes the apron only along the near side. An inset closer to the far rim thins that bevel.
        DrawLitEllipse(center + new Vector2(0, depth), rx, ry, NearBlack, Apron.Lightened(0.13f), rim: true);
        DrawLitEllipse(center, rx, ry, DarkEdge, LitEdge, rim: true);
        var inset = center - new Vector2(0, bevel * 0.48f);
        DrawLitEllipse(inset, rx - bevel, ry - bevel, new Color("553326"), new Color("9a6240"), rim: false);
        DrawGrain(inset, rx - bevel - 1, ry - bevel - 1);
    }

    private void DrawLitEllipse(Vector2 center, float rx, float ry, Color shade, Color sun, bool rim)
    {
        var points = Art.Ellipse(center, rx, ry, RimSegments);
        var colors = new Color[points.Length];
        for (var i = 0; i < points.Length; i++)
        {
            var local = (points[i] - center) / new Vector2(rx, ry);
            var direction = rim ? (local / new Vector2(rx, ry)).Normalized() : local;
            var light = (1 + direction.Dot(Art.TableLight)) * 0.5f;
            colors[i] = shade.Lerp(sun, rim ? light * light : light);
        }
        DrawPolygon(points, colors);
    }

    private void DrawGrain(Vector2 center, float rx, float ry)
    {
        var rng = new RandomNumberGenerator { Seed = 2917 };
        var points = new Vector2[19];
        var strands = Mathf.Clamp((int)(ry / 5f), 30, 60);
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
                points[j] = center + new Vector2(rx * along * Mathf.Sqrt(1 - y * y), ry * y);
            }
            var sheen = i % 4 == 0;
            DrawPolyline(points, new Color(sheen ? LitEdge : Apron, rng.RandfRange(0.04f, sheen ? 0.19f : 0.16f)), sheen ? 1.5f : 1f, true);
        }
    }
}
