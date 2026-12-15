using WildJacks.Core.Cards;
using WildJacks.Core.Play;

namespace WildJacks.Core.Tests.Play;

public class CardTextTests
{
    [Theory]
    [InlineData("7H", "Seven of Hearts")]
    [InlineData("10C", "Ten of Clubs")]
    [InlineData("JS", "Jack of Spades")]
    [InlineData("AD", "Ace of Diamonds")]
    public void SpokenNamesTheCard(string card, string spoken) => Assert.Equal(spoken, CardText.Spoken(Card.Parse(card)));

    [Fact]
    public void BothJokersAreSpokenAlike()
    {
        Assert.Equal("Joker", CardText.Spoken(Card.JokerCard(JokerKind.Adult)));
        Assert.Equal("Joker", CardText.Spoken(Card.JokerCard(JokerKind.Baby)));
    }

    [Theory]
    [InlineData("Ann plays 7♥ 10♣.", "Ann plays Seven of Hearts Ten of Clubs.")]
    [InlineData("You drew Q♦ (forced).", "You drew Queen of Diamonds (forced).")]
    [InlineData("Suit called: ♠", "Suit called: Spades")]
    [InlineData("Ann plays Joker, calls ♥.", "Ann plays Joker, calls Hearts.")]
    [InlineData("Last play: Bo (+2 hidden)", "Last play: Bo (+2 hidden)")]
    public void SpeakableRewritesShortLabels(string text, string spoken) => Assert.Equal(spoken, CardText.Speakable(text));

    [Fact]
    public void SpeakableUndoesShort()
    {
        foreach (var card in Deck.CreateStandard())
        {
            Assert.Equal(CardText.Spoken(card), CardText.Speakable(CardText.Short(card)));
        }
    }
}
