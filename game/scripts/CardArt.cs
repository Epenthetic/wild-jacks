using Godot;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;

namespace WildJacks.Game;

/// <summary>
/// Draws one card at any size: a face, or the back when <see cref="Card"/> is null.
/// Ignores the mouse, so it can sit inside a button (see <see cref="Ui.StyleCard{T}"/>).
/// </summary>
public partial class CardArt : Control
{
    private Card? _card;
    private string? _badge;
    private string? _caption;
    private bool _selected;
    private bool _hovered;

    public CardArt()
    {
        MouseFilter = MouseFilterEnum.Ignore;
    }

    /// <summary>The part of a full-size hand face below its visible window.</summary>
    internal float BottomCrop { get; set; }

    public Card? Card
    {
        get => _card;
        set { _card = value; QueueRedraw(); }
    }

    /// <summary>Brass tag in the lower left corner, such as the play order "1": the next hand card never covers that edge.</summary>
    public string? Badge
    {
        get => _badge;
        set { _badge = value; QueueRedraw(); }
    }

    /// <summary>Text across a card back, such as "Draw 41".</summary>
    public string? Caption
    {
        get => _caption;
        set { _caption = value; QueueRedraw(); }
    }

    public bool Selected
    {
        get => _selected;
        set { _selected = value; QueueRedraw(); }
    }

    public bool Hovered
    {
        get => _hovered;
        set { _hovered = value; QueueRedraw(); }
    }

    /// <summary>Has controller or keyboard focus: lifted, with a light outline outside the selection ring.</summary>
    public bool Focused
    {
        get => _focused;
        set { _focused = value; QueueRedraw(); }
    }

    private bool _focused;

    public override void _Draw()
    {
        var lift = Selected ? -Size.Y * 0.08f : Hovered || Focused ? -Size.Y * 0.03f : 0;
        var body = new Rect2(new Vector2(0, lift), Size);
        var radius = Size.X * 0.1f;

        // Soft drop shadow.
        DrawColoredPolygon(Art.RoundedRect(new Rect2(body.Position + new Vector2(2, 4), body.Size), radius), new Color(0, 0, 0, 0.35f));

        if (Card is { } card)
        {
            if (Art.HighContrastCards)
            {
                DrawContrastFace(card, body, radius);
            }
            else
            {
                DrawFace(card, body, radius);
            }
        }
        else
        {
            DrawBack(body, radius);
        }

        if (Selected)
        {
            DrawPolyline(Close(Art.RoundedRect(body.Grow(1.5f), radius + 1.5f)), Art.Brass, Art.HighContrastCards ? 6 : 3, true);
        }

        if (Focused)
        {
            DrawPolyline(Close(Art.RoundedRect(body.Grow(5), radius + 5)), Art.Paper, 3, true);
        }

        if (Badge is { } badge)
        {
            var r = Mathf.Max(9, Size.X * 0.17f);
            var c = body.Position + new Vector2(r * 1.05f, body.Size.Y - BottomCrop - r * 1.05f);
            DrawCircle(c, r, Art.Brass);
            DrawCircle(c, r, Art.Ink, false, 2, true);
            DrawCentered(Art.Slab, badge, c, (int)(r * 1.5f), Colors.Black);
        }
    }

    private void DrawFace(Card card, Rect2 body, float radius)
    {
        DrawColoredPolygon(Art.RoundedRect(body, radius), Art.Paper);
        DrawPolyline(Close(Art.RoundedRect(body, radius)), new Color(Art.Ink, 0.25f), 1, true);

        var w = body.Size.X;
        var h = body.Size.Y;
        var ink = Art.SuitColor(card.Suit);
        var indexSize = (int)(h * 0.2f);

        if (card.IsJoker)
        {
            var art = new Rect2(body.Position + new Vector2(w * 0.08f, h * 0.2f), new Vector2(w * 0.84f, h * 0.6f));
            Art.DrawJoker(this, art, card.Joker);
            DrawCentered(Art.Slab, "JOKER", body.Position + new Vector2(w / 2, h * 0.1f), (int)(h * 0.12f), Art.BarnRed);
            DrawCentered(Art.Slab, "JOKER", body.Position + new Vector2(w / 2, h * 0.9f), (int)(h * 0.12f), Art.BarnRed);
            return;
        }

        var suit = card.Suit!.Value;
        var rank = RankText(card.Rank);

        // Corner indices: rank with a small suit beside it, top-left and (upside down) bottom-right.
        DrawIndex(rank, suit, body.Position + new Vector2(w * 0.08f, h * 0.04f), indexSize, ink);
        DrawSetTransform(body.Position + body.Size, Mathf.Pi, Vector2.One);
        DrawIndex(rank, suit, new Vector2(w * 0.08f, h * 0.04f), indexSize, ink);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);

        var center = new Rect2(body.Position + new Vector2(w * 0.1f, h * 0.24f), new Vector2(w * 0.8f, h * 0.52f));
        if (!DrawPicture(card.Rank, suit, center))
        {
            Art.DrawSuit(this, suit, center.GetCenter(), Mathf.Min(center.Size.X, center.Size.Y) * (card.Rank == Rank.Ace ? 0.95f : 0.7f));
        }
    }

    /// <summary>The character on a Jack, Queen or King; false for other ranks.</summary>
    private bool DrawPicture(Rank rank, Suit suit, Rect2 box)
    {
        switch (rank)
        {
            case Rank.Jack:
                Art.DrawWildJack(this, box, Art.IsRed(suit) ? Art.BarnRed : Art.Felt);
                return true;
            case Rank.Queen:
                Art.DrawCowQueen(this, box, Art.IsRed(suit) ? Art.BarnRed : Art.Denim);
                return true;
            case Rank.King:
                Art.DrawPigKing(this, box, Art.IsRed(suit) ? Art.BarnRed : Art.Denim);
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// High-contrast face (ADR 0047): one large index with the suit under it, down the left edge, where it stays visible
    /// when hand cards overlap. The suit or a small picture fills the rest.
    /// </summary>
    private void DrawContrastFace(Card card, Rect2 body, float radius)
    {
        var w = body.Size.X;
        var h = body.Size.Y;
        DrawColoredPolygon(Art.RoundedRect(body, radius), Colors.White);
        var border = Mathf.Max(1.5f, w * 0.025f);
        DrawPolyline(Close(Art.RoundedRect(body.Grow(-border / 2), radius - border / 2)), Colors.Black, border, true);

        var indexCenter = body.Position.X + w * 0.2f;
        var indexHeight = h - BottomCrop - (Badge is not null && BottomCrop > 0 ? w * 0.34f : 0);
        var main = new Rect2(body.Position + new Vector2(w * 0.39f, h * 0.94f - w * 0.52f), new Vector2(w * 0.56f, w * 0.52f));
        if (card.IsJoker)
        {
            for (var i = 0; i < 5; i++)
            {
                DrawFitted("JOKER"[i].ToString(), new Vector2(indexCenter, body.Position.Y + indexHeight * (0.14f + 0.18f * i)), (int)(indexHeight * 0.2f), w * 0.26f, Art.ContrastRed);
            }

            Art.DrawJoker(this, new Rect2(body.Position + new Vector2(w * 0.39f, h * 0.2f), new Vector2(w * 0.54f, h * 0.6f)), card.Joker);
            return;
        }

        var suit = card.Suit!.Value;
        var ink = Art.SuitColor(suit);
        var rankY = BottomCrop > 0 ? indexHeight * 0.25f : h * 0.18f;
        var pipY = BottomCrop > 0 ? indexHeight * 0.71f : h * 0.5f;
        DrawFitted(RankText(card.Rank), new Vector2(indexCenter, body.Position.Y + rankY), (int)Mathf.Min(h * 0.35f, indexHeight * 0.45f), w * 0.31f, ink);
        Art.DrawSuit(this, suit, new Vector2(indexCenter, body.Position.Y + pipY), Mathf.Min(h * 0.2f, indexHeight * 0.33f));
        if (!DrawPicture(card.Rank, suit, main))
        {
            Art.DrawSuit(this, suit, main.GetCenter(), main.Size.Y);
        }
    }

    private void DrawBack(Rect2 body, float radius)
    {
        DrawColoredPolygon(Art.RoundedRect(body, radius), Art.Denim);
        if (Size.X < 40)
        {
            DrawPolyline(Close(Art.RoundedRect(body.Grow(-1), radius)), Art.Rope, 1, true); // too small for detail
            return;
        }

        var inner = body.Grow(-Size.X * 0.08f);
        DrawColoredPolygon(Art.RoundedRect(inner, radius * 0.7f), Art.DenimLight);
        Art.DrawStitches(this, inner.Grow(-Size.X * 0.04f), radius * 0.5f, Art.Rope, Mathf.Max(1, Size.X * 0.02f), Mathf.Max(3, Size.X * 0.05f));

        // A horseshoe, points up for luck.
        var c = body.GetCenter();
        var r = Size.X * 0.22f;
        DrawArc(c, r, Mathf.Pi * 0.15f + Mathf.Pi, Mathf.Pi * 0.85f + Mathf.Pi - Mathf.Tau, 24, Art.Rope, r * 0.38f, true);
        for (var i = 0; i < 6; i++)
        {
            var angle = Mathf.Pi * (0.2f + (0.6f * i / 5f)); // nail holes along the shoe
            DrawCircle(c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r, r * 0.06f, Art.Denim);
        }
        if (Caption is { } caption)
        {
            var band = new Rect2(body.Position + new Vector2(0, body.Size.Y * 0.72f), new Vector2(body.Size.X, body.Size.Y * 0.16f));
            DrawRect(band, new Color(Art.Walnut, 0.75f));
            DrawCentered(Art.Body, caption, band.GetCenter(), (int)(band.Size.Y * 0.62f), Art.Cream);
        }
    }

    private void DrawIndex(string rank, Suit suit, Vector2 topLeft, int size, Color ink)
    {
        var font = Art.Slab;
        var ascent = font.GetAscent(size);
        DrawString(font, topLeft + new Vector2(0, ascent), rank, HorizontalAlignment.Left, -1, size, ink);
        var width = font.GetStringSize(rank, HorizontalAlignment.Left, -1, size).X;
        Art.DrawSuit(this, suit, topLeft + new Vector2(width + size * 0.4f, ascent * 0.6f), size * 0.55f);
    }

    private void DrawCentered(Font font, string text, Vector2 center, int size, Color color)
    {
        var extent = font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
        var baseline = center.Y + (font.GetAscent(size) - font.GetDescent(size)) / 2;
        DrawString(font, new Vector2(center.X - extent.X / 2, baseline), text, HorizontalAlignment.Left, -1, size, color);
    }

    /// <summary>Centered slab text, squeezed sideways when it's wider than <paramref name="maxWidth"/> (a "10").</summary>
    private void DrawFitted(string text, Vector2 center, int size, float maxWidth, Color color)
    {
        var width = Art.Slab.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        DrawSetTransform(center, 0, new Vector2(Mathf.Min(1, maxWidth / width), 1));
        DrawCentered(Art.Slab, text, Vector2.Zero, size, color);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static Vector2[] Close(Vector2[] points)
    {
        var closed = new Vector2[points.Length + 1];
        points.CopyTo(closed, 0);
        closed[^1] = points[0];
        return closed;
    }

    private static string RankText(Rank rank) => rank switch
    {
        Rank.Ace => "A",
        Rank.Jack => "J",
        Rank.Queen => "Q",
        Rank.King => "K",
        _ => ((int)rank).ToString(),
    };
}
