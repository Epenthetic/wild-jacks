using WildJacks.Core.Cards;

namespace WildJacks.Core.Tests.Cards;

public class DeckTests
{
    [Fact]
    public void Standard_deck_has_54_unique_cards_including_two_jokers()
    {
        var deck = Deck.CreateStandard();

        Assert.Equal(54, deck.Count);
        Assert.Equal(54, deck.Distinct().Count());
        Assert.Equal(2, deck.Count(c => c.IsJoker));
        Assert.All(Enum.GetValues<Suit>(), suit => Assert.Equal(13, deck.Count(c => c.Suit == suit)));
    }

    [Theory]
    [InlineData(Rank.Ace, 1)]
    [InlineData(Rank.Two, 2)]
    [InlineData(Rank.Seven, 7)]
    [InlineData(Rank.Ten, 10)]
    [InlineData(Rank.Jack, 20)]
    [InlineData(Rank.Queen, 30)]
    [InlineData(Rank.King, 40)]
    public void Suited_card_points(Rank rank, int expected)
    {
        Assert.Equal(expected, Card.Of(rank, Suit.Hearts).Points);
    }

    [Theory]
    [InlineData(JokerKind.Adult)]
    [InlineData(JokerKind.Baby)]
    public void Both_jokers_are_worth_50(JokerKind kind)
    {
        Assert.Equal(50, Card.JokerCard(kind).Points);
    }

    [Fact]
    public void Whole_deck_is_worth_680_points()
    {
        // Per suit: A-10 = 55, J+Q+K = 90, so 145 x 4 = 580, plus two Jokers at 50 = 680.
        Assert.Equal(680, Deck.CreateStandard().Sum(c => c.Points));
    }

    [Fact]
    public void Shuffle_is_deterministic_for_a_seed_and_keeps_every_card()
    {
        var deck = Deck.CreateStandard();

        var a = Deck.Shuffled(deck, new Random(42));
        var b = Deck.Shuffled(deck, new Random(42));

        Assert.Equal(a, b);
        Assert.NotEqual(deck, a);
        Assert.Equal(deck.OrderBy(c => c.ToString()), a.OrderBy(c => c.ToString()));
    }
}
