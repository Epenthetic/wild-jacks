using WildJacks.Core.AI;
using WildJacks.Core.Cards;
using WildJacks.Core.Rules;

namespace WildJacks.Core.Tests.Rules;

/// <summary>Helpers for building exact round layouts. Players are 0..n-1; the dealer is the last player, so player 0 goes first.</summary>
internal static class TestKit
{
    public static Card C(string text) => Card.Parse(text);

    public static List<Card> Cs(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Card.Parse).ToList();

    /// <summary>Standard rules without the pause between turns, so scripts can play back to back.</summary>
    public static readonly GameOptions Instant = GameOptions.Standard with { TurnReactionDelay = TimeSpan.Zero };

    public static Round Layout(string start, string drawPile, params string[] hands) =>
        Layout(Instant, start, drawPile, hands);

    public static Round Layout(GameOptions options, string start, string drawPile, params string[] hands)
    {
        var dict = hands
            .Select((h, i) => (i, (IReadOnlyList<Card>)Cs(h)))
            .ToDictionary(x => x.i, x => x.Item2);
        return Round.FromLayout(options, dealer: hands.Length - 1, dict, Cs(drawPile), C(start));
    }

    /// <summary>Cards that are never legal on a heart-5 face-up card: clubs, diamonds and spades, no 5s, no wilds, no power cards.</summary>
    public static string NeverLegalOn5H(params string[] exclude)
    {
        var excluded = exclude.SelectMany(Cs).ToHashSet();
        var ranks = new[] { "A", "2", "3", "4", "6", "10", "Q", "K" };
        var cards = from suit in new[] { "C", "D", "S" }
                    from rank in ranks
                    let card = C(rank + suit)
                    where !excluded.Contains(card)
                    select rank + suit;
        return string.Join(' ', cards);
    }

    public static ApplyResult Ok(this Round round, PlayerAction action)
    {
        var result = round.Apply(action);
        Assert.True(result.Succeeded, result.Error);
        return result;
    }

    public static string Fails(this Round round, PlayerAction action)
    {
        var result = round.Apply(action);
        Assert.False(result.Succeeded, $"Expected {action} to be rejected.");
        return result.Error!;
    }

    public static ApplyResult Play(this Round round, int player, string cards, Suit? suit = null) =>
        round.Ok(new PlayCards(player, Cs(cards), suit));

    public static string PlayFails(this Round round, int player, string cards, Suit? suit = null) =>
        round.Fails(new PlayCards(player, Cs(cards), suit));

    public static void DrawAndPass(this Round round, int player)
    {
        round.Ok(new DrawCard(player));
        round.Ok(new EndTurn(player));
    }

    public static int HandSize(this Round round, int player) => round.HandOf(player).Count;

    /// <summary>Lets the between-rounds window run out.</summary>
    public static ApplyResult Settle(this Round round) => round.Tick(GameOptions.Standard.CalloutWindow);

    /// <summary>Fully attentive simple agents for every player in the round.</summary>
    public static IReadOnlyDictionary<int, IAgent> Bots(this Round round, int seed = 0)
    {
        var rng = new Random(seed);
        return round.Players.ToDictionary(p => p, _ => (IAgent)new SimpleAgent(rng));
    }
}
