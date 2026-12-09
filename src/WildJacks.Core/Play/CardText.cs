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
