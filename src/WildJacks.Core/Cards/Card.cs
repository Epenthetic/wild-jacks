namespace WildJacks.Core.Cards;

public enum Suit
{
    Clubs,
    Diamonds,
    Hearts,
    Spades,
}

public enum Rank
{
    Ace = 1,
    Two,
    Three,
    Four,
    Five,
    Six,
    Seven,
    Eight,
    Nine,
    Ten,
    Jack,
    Queen,
    King,
    Joker,
}

public enum JokerKind
{
    Adult,
    Baby,
}

/// <summary>
/// A single card. Suited cards have a <see cref="Suit"/>; the two Jokers have a <see cref="JokerKind"/> instead.
/// </summary>
public readonly record struct Card
{
    public Rank Rank { get; }
    public Suit? Suit { get; }
    public JokerKind? Joker { get; }

    private Card(Rank rank, Suit? suit, JokerKind? joker)
    {
        Rank = rank;
        Suit = suit;
        Joker = joker;
    }

    public static Card Of(Rank rank, Suit suit)
    {
        if (rank == Rank.Joker)
        {
            throw new ArgumentException("Use Card.JokerCard for Jokers.", nameof(rank));
        }

        return new Card(rank, suit, null);
    }

    public static Card JokerCard(JokerKind kind) => new(Rank.Joker, null, kind);

    public bool IsJoker => Rank == Rank.Joker;

    /// <summary>Points this card costs a player still holding it at the end of a round.</summary>
    public int Points => Rank switch
    {
        Rank.Jack => 20,
        Rank.Queen => 30,
        Rank.King => 40,
        Rank.Joker => 50,
        _ => (int)Rank, // Ace = 1, 2-10 = face value
    };

    public override string ToString() => IsJoker ? $"{Joker} Joker" : $"{Rank} of {Suit}";
}
