using System;
using System.Collections.Generic;
using Godot;
using WildJacks.Core.Cards;

namespace WildJacks.Game;

/// <summary>
/// The look of the game, drawn in code (ADR 0028): clean, modern, Southern.
/// Walnut and saddle-leather tones around a denim-teal felt, cream cards with flat vector suits,
/// and the Wild Jack, a burly cowboy with an oversized mustache, on every Jack.
/// Everything is vector drawing, so painted assets can replace any piece later without touching the layout.
/// </summary>
public static class Art
{
    // ------------------------------------------------------------------ palette

    public static readonly Color Walnut = new("2b1d14");
    public static readonly Color WalnutLight = new("3a281c");
    public static readonly Color Felt = new("1f4e5a");
    public static readonly Color FeltDark = new("173b44");
    public static readonly Color Rope = new("c9a66b");
    public static readonly Color Leather = new("7a4a2a");
    public static readonly Color LeatherDark = new("5a3520");
    public static readonly Color Brass = new("e2b04a");
    public static readonly Color Cream = new("f6eedc");
    public static readonly Color Paper = new("fbf6ea");
    public static readonly Color Ink = new("2a2420");
    public static readonly Color BarnRed = new("b5322b");
    public static readonly Color Denim = new("2f4a6d");
    public static readonly Color DenimLight = new("3d5f87");
    public static readonly Color Skin = new("d9a27a");
    public static readonly Color SkinShade = new("c48963");
    public static readonly Color Whiskers = new("4a2e1c");
    public static readonly Color Sky = new("ead9b8");

    public static Color SuitColor(Suit? suit) => suit is Suit.Hearts or Suit.Diamonds ? BarnRed : Ink;

    // ------------------------------------------------------------------ fonts

    private static Font? _slab;

    /// <summary>A slab serif for headings and card indices, falling back to whatever serif the system has.</summary>
    public static Font Slab => _slab ??= new SystemFont
    {
        FontNames = new[] { "Rockwell", "Roboto Slab", "Zilla Slab", "Courier New", "Georgia", "serif" },
        FontWeight = 700,
    };

    public static Font Body => ThemeDB.FallbackFont;

    // ------------------------------------------------------------------ shapes

    public static Vector2[] Ellipse(Vector2 center, float rx, float ry, int segments = 40)
    {
        var points = new Vector2[segments];
        for (var i = 0; i < segments; i++)
        {
            var a = Mathf.Tau * i / segments;
            points[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }

        return points;
    }

    public static Vector2[] RoundedRect(Rect2 r, float radius, int perCorner = 6)
    {
        radius = Mathf.Min(radius, Mathf.Min(r.Size.X, r.Size.Y) / 2);
        var points = new List<Vector2>();
        var corners = new[]
        {
            (r.Position + new Vector2(r.Size.X - radius, radius), -Mathf.Pi / 2),
            (r.Position + new Vector2(r.Size.X - radius, r.Size.Y - radius), 0f),
            (r.Position + new Vector2(radius, r.Size.Y - radius), Mathf.Pi / 2),
            (r.Position + new Vector2(radius, radius), Mathf.Pi),
        };
        foreach (var (center, start) in corners)
        {
            for (var i = 0; i <= perCorner; i++)
            {
                var a = start + (Mathf.Pi / 2 * i / perCorner);
                points.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
            }
        }

        return points.ToArray();
    }

    /// <summary>Draws a suit as flat vector shapes, centered on <paramref name="c"/>, about <paramref name="size"/> tall.</summary>
    public static void DrawSuit(CanvasItem ci, Suit suit, Vector2 c, float size, Color? color = null)
    {
        var ink = color ?? SuitColor(suit);
        var s = size / 2;
        switch (suit)
        {
            case Suit.Hearts:
                ci.DrawCircle(c + new Vector2(-s * 0.48f, -s * 0.3f), s * 0.52f, ink);
                ci.DrawCircle(c + new Vector2(s * 0.48f, -s * 0.3f), s * 0.52f, ink);
                ci.DrawColoredPolygon(new[] { c + new Vector2(-s * 0.98f, -s * 0.12f), c + new Vector2(s * 0.98f, -s * 0.12f), c + new Vector2(0, s * 0.95f) }, ink);
                break;
            case Suit.Diamonds:
                ci.DrawColoredPolygon(new[] { c + new Vector2(0, -s), c + new Vector2(s * 0.72f, 0), c + new Vector2(0, s), c + new Vector2(-s * 0.72f, 0) }, ink);
                break;
            case Suit.Spades:
                ci.DrawCircle(c + new Vector2(-s * 0.46f, s * 0.12f), s * 0.48f, ink);
                ci.DrawCircle(c + new Vector2(s * 0.46f, s * 0.12f), s * 0.48f, ink);
                ci.DrawColoredPolygon(new[] { c + new Vector2(-s * 0.93f, s * 0.02f), c + new Vector2(0, -s), c + new Vector2(s * 0.93f, s * 0.02f) }, ink);
                ci.DrawColoredPolygon(new[] { c + new Vector2(-s * 0.08f, s * 0.3f), c + new Vector2(s * 0.08f, s * 0.3f), c + new Vector2(s * 0.32f, s), c + new Vector2(-s * 0.32f, s) }, ink);
                break;
            case Suit.Clubs:
                ci.DrawCircle(c + new Vector2(0, -s * 0.45f), s * 0.42f, ink);
                ci.DrawCircle(c + new Vector2(-s * 0.48f, s * 0.12f), s * 0.42f, ink);
                ci.DrawCircle(c + new Vector2(s * 0.48f, s * 0.12f), s * 0.42f, ink);
                ci.DrawColoredPolygon(new[] { c + new Vector2(-s * 0.08f, 0), c + new Vector2(s * 0.08f, 0), c + new Vector2(s * 0.32f, s), c + new Vector2(-s * 0.32f, s) }, ink);
                break;
        }
    }

    public static void DrawStar(CanvasItem ci, Vector2 c, float outer, float inner, Color color, int points = 5)
    {
        var poly = new Vector2[points * 2];
        for (var i = 0; i < poly.Length; i++)
        {
            var a = (-Mathf.Pi / 2) + (Mathf.Pi * i / points);
            var r = i % 2 == 0 ? outer : inner;
            poly[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        ci.DrawColoredPolygon(poly, color);
    }

    /// <summary>A dashed rounded outline, like stitching on leather or denim.</summary>
    public static void DrawStitches(CanvasItem ci, Rect2 r, float radius, Color color, float width = 1.5f, float dash = 4)
    {
        var points = RoundedRect(r, radius, 8);
        var draw = true;
        var left = dash;
        for (var i = 0; i < points.Length; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % points.Length];
            var length = a.DistanceTo(b);
            var at = 0f;
            while (at < length)
            {
                var step = Mathf.Min(left, length - at);
                if (draw)
                {
                    ci.DrawLine(a.Lerp(b, at / length), a.Lerp(b, (at + step) / length), color, width, true);
                }

                at += step;
                left -= step;
                if (left <= 0.001f)
                {
                    draw = !draw;
                    left = dash;
                }
            }
        }
    }

    // ------------------------------------------------------------------ the Wild Jack

    /// <summary>
    /// The Wild Jack: a burly, friendly cowboy with an oversized handlebar mustache, drawn into <paramref name="box"/>.
    /// His bandana takes the card's suit color.
    /// </summary>
    public static void DrawWildJack(CanvasItem ci, Rect2 box, Color bandana)
    {
        Vector2 P(float x, float y) => box.Position + new Vector2(x * box.Size.X, y * box.Size.Y);
        float W(float w) => w * box.Size.X;
        float H(float h) => h * box.Size.Y;

        // Backdrop: a warm sky, sun low behind him.
        ci.DrawColoredPolygon(RoundedRect(box, W(0.08f)), Sky);
        ci.DrawCircle(P(0.5f, 0.42f), W(0.36f), new Color(Brass, 0.35f));

        // Burly shoulders in a denim shirt, with a yoke line and pearl snaps.
        ci.DrawColoredPolygon(new[] { P(0.02f, 1f), P(0.06f, 0.8f), P(0.24f, 0.7f), P(0.76f, 0.7f), P(0.94f, 0.8f), P(0.98f, 1f) }, DenimLight);
        ci.DrawPolyline(new[] { P(0.1f, 0.84f), P(0.34f, 0.8f), P(0.5f, 0.9f), P(0.66f, 0.8f), P(0.9f, 0.84f) }, Denim, W(0.025f), true);
        ci.DrawCircle(P(0.5f, 0.95f), W(0.018f), Paper);

        // Neck and bandana knotted at the front.
        ci.DrawColoredPolygon(new[] { P(0.4f, 0.6f), P(0.6f, 0.6f), P(0.62f, 0.74f), P(0.38f, 0.74f) }, SkinShade);
        ci.DrawColoredPolygon(new[] { P(0.3f, 0.7f), P(0.7f, 0.7f), P(0.5f, 0.86f) }, bandana);
        ci.DrawCircle(P(0.5f, 0.72f), W(0.04f), bandana.Darkened(0.2f));

        // Ears, then a broad face with a strong jaw.
        ci.DrawCircle(P(0.29f, 0.47f), W(0.05f), SkinShade);
        ci.DrawCircle(P(0.71f, 0.47f), W(0.05f), SkinShade);
        ci.DrawColoredPolygon(Ellipse(P(0.5f, 0.47f), W(0.215f), H(0.2f)), Skin);
        ci.DrawColoredPolygon(new[] { P(0.32f, 0.5f), P(0.68f, 0.5f), P(0.62f, 0.64f), P(0.5f, 0.67f), P(0.38f, 0.64f) }, Skin);

        // Kind eyes under heavy brows, and a solid nose.
        ci.DrawCircle(P(0.42f, 0.44f), W(0.022f), Ink);
        ci.DrawCircle(P(0.58f, 0.44f), W(0.022f), Ink);
        ci.DrawLine(P(0.36f, 0.395f), P(0.46f, 0.385f), Whiskers, H(0.03f), true);
        ci.DrawLine(P(0.54f, 0.385f), P(0.64f, 0.395f), Whiskers, H(0.03f), true);
        ci.DrawColoredPolygon(Ellipse(P(0.5f, 0.5f), W(0.045f), H(0.04f)), SkinShade);

        // The mustache: oversized handlebar, reaching past his cheeks and curled up at the tips.
        // Drawn as two simple halves (one self-crossing outline won't triangulate) joined under the nose.
        var half = new[]
        {
            (0.5f, 0.535f), (0.6f, 0.52f), (0.7f, 0.525f), (0.79f, 0.5f), (0.85f, 0.45f), (0.86f, 0.4f),
            (0.9f, 0.39f), (0.92f, 0.44f), (0.88f, 0.52f), (0.79f, 0.58f), (0.68f, 0.615f), (0.58f, 0.61f), (0.5f, 0.585f),
        };
        ci.DrawColoredPolygon(Array.ConvertAll(half, p => P(p.Item1, p.Item2)), Whiskers);
        ci.DrawColoredPolygon(Array.ConvertAll(half, p => P(1 - p.Item1, p.Item2)), Whiskers);
        ci.DrawColoredPolygon(Ellipse(P(0.5f, 0.56f), W(0.06f), H(0.03f)), Whiskers);

        // A friendly smile under it.
        ci.DrawArc(P(0.5f, 0.615f), W(0.05f), 0.25f, Mathf.Pi - 0.25f, 10, Ink, H(0.016f), true);

        // The hat: a wide brim and a pinched crown with a band.
        ci.DrawColoredPolygon(Ellipse(P(0.5f, 0.3f), W(0.47f), H(0.065f)), LeatherDark);
        ci.DrawColoredPolygon(new[] { P(0.27f, 0.31f), P(0.31f, 0.1f), P(0.42f, 0.07f), P(0.5f, 0.12f), P(0.58f, 0.07f), P(0.69f, 0.1f), P(0.73f, 0.31f) }, Leather);
        ci.DrawColoredPolygon(new[] { P(0.28f, 0.255f), P(0.72f, 0.255f), P(0.725f, 0.3f), P(0.275f, 0.3f) }, Rope);
    }

    // ------------------------------------------------------------------ the Jokers: a stallion and a pony

    public static readonly Color StallionCoat = new("4a2a1a");
    public static readonly Color StallionMane = new("1c1410");
    public static readonly Color PonyCoat = new("b8693a");
    public static readonly Color PonyMane = new("d9b26a");

    /// <summary>The Adult Joker is a stallion; the Baby Joker is a pony.</summary>
    public static void DrawJoker(CanvasItem ci, Rect2 box, JokerKind? kind)
    {
        ci.DrawColoredPolygon(RoundedRect(box, box.Size.X * 0.08f), Sky);
        ci.DrawCircle(box.Position + box.Size * new Vector2(0.62f, 0.4f), box.Size.X * 0.3f, new Color(Brass, 0.35f));
        if (kind == JokerKind.Baby)
        {
            DrawPony(ci, box);
        }
        else
        {
            DrawStallion(ci, box);
        }
    }

    /// <summary>Horse head and neck in profile, facing right, in unit coordinates of the box.</summary>
    private static readonly (float X, float Y)[] HorseHead =
    {
        (0.15f, 1f), (0.2f, 0.6f), (0.38f, 0.22f), (0.42f, 0.17f), (0.45f, 0.05f), (0.5f, 0.17f), (0.6f, 0.24f),
        (0.78f, 0.5f), (0.88f, 0.64f), (0.9f, 0.72f), (0.84f, 0.78f), (0.76f, 0.78f), (0.62f, 0.68f), (0.55f, 0.72f), (0.6f, 1f),
    };

    /// <summary>A tall dark-bay stallion with a long flowing black mane and a white blaze.</summary>
    private static void DrawStallion(CanvasItem ci, Rect2 box)
    {
        Vector2 P(float x, float y) => box.Position + new Vector2(x * box.Size.X, y * box.Size.Y);

        // Mane streaming back along the neck.
        ci.DrawColoredPolygon(new[]
        {
            P(0.4f, 0.2f), P(0.28f, 0.28f), P(0.1f, 0.48f), P(0.17f, 0.53f), P(0.03f, 0.72f), P(0.11f, 0.75f), P(0.02f, 0.97f),
            P(0.16f, 0.97f), P(0.2f, 0.6f), P(0.36f, 0.26f),
        }, StallionMane);
        ci.DrawColoredPolygon(Array.ConvertAll(HorseHead, p => P(p.X, p.Y)), StallionCoat);

        // Blaze, forelock, eye, nostril.
        ci.DrawColoredPolygon(new[] { P(0.6f, 0.27f), P(0.64f, 0.28f), P(0.86f, 0.63f), P(0.83f, 0.66f) }, Paper);
        ci.DrawColoredPolygon(new[] { P(0.44f, 0.15f), P(0.56f, 0.19f), P(0.6f, 0.34f), P(0.5f, 0.27f) }, StallionMane);
        ci.DrawCircle(P(0.58f, 0.39f), box.Size.X * 0.03f, Ink);
        ci.DrawCircle(P(0.585f, 0.383f), box.Size.X * 0.01f, Paper);
        ci.DrawColoredPolygon(Ellipse(P(0.85f, 0.7f), box.Size.X * 0.022f, box.Size.Y * 0.015f), Ink);

        // Bridle in barn red.
        var strap = box.Size.X * 0.025f;
        ci.DrawLine(P(0.5f, 0.2f), P(0.63f, 0.66f), BarnRed, strap, true);
        ci.DrawLine(P(0.7f, 0.48f), P(0.75f, 0.74f), BarnRed, strap, true);
        ci.DrawLine(P(0.63f, 0.6f), P(0.84f, 0.6f), BarnRed, strap, true);
    }

    /// <summary>A small, round chestnut pony with a fluffy flaxen mane and a white star.</summary>
    private static void DrawPony(CanvasItem ci, Rect2 box)
    {
        // Same profile, shorter and lower in the frame, so it reads as the little one.
        Vector2 P(float x, float y) => box.Position + new Vector2((0.14f + (x * 0.74f)) * box.Size.X, (0.26f + (y * 0.74f)) * box.Size.Y);
        var unit = box.Size.X * 0.74f;

        ci.DrawColoredPolygon(Array.ConvertAll(HorseHead, p => P(p.X, p.Y)), PonyCoat);
        ci.DrawCircle(P(0.66f, 0.62f), unit * 0.16f, PonyCoat); // rounder cheek

        // Fluffy mane in tufts down the neck, and a big forelock.
        foreach (var (x, y, r) in new[] { (0.36f, 0.24f, 0.09f), (0.28f, 0.38f, 0.1f), (0.22f, 0.54f, 0.1f), (0.18f, 0.7f, 0.1f), (0.16f, 0.88f, 0.1f) })
        {
            ci.DrawCircle(P(x, y), unit * r, PonyMane);
        }

        ci.DrawCircle(P(0.52f, 0.22f), unit * 0.08f, PonyMane);
        ci.DrawCircle(P(0.58f, 0.29f), unit * 0.06f, PonyMane);

        // Star, a big friendly eye, nostril.
        DrawStar(ci, P(0.66f, 0.4f), unit * 0.05f, unit * 0.022f, Paper);
        ci.DrawCircle(P(0.57f, 0.44f), unit * 0.045f, Ink);
        ci.DrawCircle(P(0.58f, 0.43f), unit * 0.016f, Paper);
        ci.DrawColoredPolygon(Ellipse(P(0.85f, 0.7f), unit * 0.025f, unit * 0.018f), Ink);
    }
}
