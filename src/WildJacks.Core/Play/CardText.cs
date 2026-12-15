using System.Text.RegularExpressions;
using WildJacks.Core.Cards;

namespace WildJacks.Core.Play;

/// <summary>Short card labels for text-based tables and logs: "7♥", "10♣", "J♠", "Joker".</summary>
public static class CardText
{
    public static string Short(Card card) => card.IsJoker ? "Joker" : $"{RankText(card.Rank)}{SuitSymbol(card.Suit!.Value)}";

    public static string Short(IEnumerable<Card> cards) => string.Join(" ", cards.Select(Short));

    public static string SuitSymbol(Suit suit) => suit switch
    {
        Suit.Clubs => "♣",
        Suit.Diamonds => "♦",
        Suit.Hearts => "♥",
        Suit.Spades => "♠",
        _ => "?",
    };

    /// <summary>Card names for screen readers: "Seven of Hearts", "Jack of Spades", "Joker" (the Jokers play alike).</summary>
    public static string Spoken(Card card) => card.IsJoker ? "Joker" : $"{card.Rank} of {card.Suit}";

    public static string Spoken(IEnumerable<Card> cards) => string.Join(", ", cards.Select(Spoken));

    /// <summary>
    /// Rewrites short card labels in a line of text for screen readers: "J♠" becomes "Jack of Spades"
    /// and a lone suit symbol becomes its name. Other text is left alone.
    /// </summary>
    public static string Speakable(string text)
    {
        var cards = ShortCard.Replace(text, m => $"{RankName(m.Groups[1].Value)} of {SuitName(m.Groups[2].Value[0])}");
        return LoneSuit.Replace(cards, m => SuitName(m.Value[0]));
    }

    private static readonly Regex ShortCard = new(@"\b(10|[2-9AJQK])([♣♦♥♠])", RegexOptions.CultureInvariant);

    private static readonly Regex LoneSuit = new("[♣♦♥♠]", RegexOptions.CultureInvariant);

    private static string RankName(string rank) => rank switch
    {
        "A" => "Ace",
        "J" => "Jack",
        "Q" => "Queen",
        "K" => "King",
        _ => ((Rank)int.Parse(rank, System.Globalization.CultureInfo.InvariantCulture)).ToString(),
    };

    private static string SuitName(char symbol) => symbol switch
    {
        '♣' => "Clubs",
        '♦' => "Diamonds",
        '♥' => "Hearts",
        _ => "Spades",
    };

    public static bool IsRed(Card card) => card.Suit is Suit.Hearts or Suit.Diamonds;

    private static string RankText(Rank rank) => rank switch
    {
        Rank.Ace => "A",
        Rank.Jack => "J",
        Rank.Queen => "Q",
        Rank.King => "K",
        _ => ((int)rank).ToString(),
    };
}
