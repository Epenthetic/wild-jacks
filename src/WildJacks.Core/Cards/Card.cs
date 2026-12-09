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

    /// <summary>Jacks and Jokers: playable on any card; the player picks the suit.</summary>
    public bool IsWild => Rank is Rank.Jack or Rank.Joker;

    /// <summary>Cards with an effect on other players: 7, 8, 9 and Joker. (A Jack is wild, not a power card.)</summary>
    public bool IsPower => Rank is Rank.Seven or Rank.Eight or Rank.Nine or Rank.Joker;

    /// <summary>
    /// Parses short notation: rank (A, 2-10, J, Q, K) followed by suit (C, D, H, S), e.g. "7H", "10C", "QS".
    /// Jokers are "JokerA" (Adult) and "JokerB" (Baby).
    /// </summary>
    public static Card Parse(string text)
    {
        var t = text.Trim().ToUpperInvariant();
        if (t == "JOKERA")
        {
            return JokerCard(JokerKind.Adult);
        }

        if (t == "JOKERB")
        {
            return JokerCard(JokerKind.Baby);
        }

        if (t.Length < 2)
        {
            throw new FormatException($"Can't parse card '{text}'.");
        }

        var suit = t[^1] switch
        {
            'C' => Cards.Suit.Clubs,
            'D' => Cards.Suit.Diamonds,
            'H' => Cards.Suit.Hearts,
            'S' => Cards.Suit.Spades,
            _ => throw new FormatException($"Can't parse suit in '{text}'."),
        };

        var rank = t[..^1] switch
        {
            "A" => Rank.Ace,
            "J" => Rank.Jack,
            "Q" => Rank.Queen,
            "K" => Rank.King,
            var n when int.TryParse(n, out var v) && v is >= 2 and <= 10 => (Rank)v,
            _ => throw new FormatException($"Can't parse rank in '{text}'."),
        };

        return Of(rank, suit);
    }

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
