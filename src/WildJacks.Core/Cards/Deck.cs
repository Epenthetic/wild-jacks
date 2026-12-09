namespace WildJacks.Core.Cards;

public static class Deck
{
    public const int Size = 54;

    /// <summary>The full 54-card deck in a fixed order: 52 suited cards, then the Adult and Baby Jokers.</summary>
    public static IReadOnlyList<Card> CreateStandard()
    {
        var cards = new List<Card>(Size);
        foreach (var suit in Enum.GetValues<Suit>())
        {
            for (var rank = Rank.Ace; rank <= Rank.King; rank++)
            {
                cards.Add(Card.Of(rank, suit));
            }
        }

        cards.Add(Card.JokerCard(JokerKind.Adult));
        cards.Add(Card.JokerCard(JokerKind.Baby));
        return cards;
    }

    /// <summary>Returns a shuffled copy. All randomness comes from the supplied <paramref name="rng"/> so games can be replayed from a seed.</summary>
    public static List<Card> Shuffled(IEnumerable<Card> cards, Random rng)
    {
        var list = cards.ToList();
        for (var i = list.Count - 1; i > 0; i--)
        {
            var j = rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }

        return list;
    }
}
