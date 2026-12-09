using WildJacks.Core.Cards;
using WildJacks.Core.Rules;

namespace WildJacks.Core.Tests.Rules;

/// <summary>Helpers for building exact round layouts. Players are 0..n-1; the dealer is the last player, so player 0 goes first.</summary>
internal static class TestKit
{
    public static Card C(string text) => Card.Parse(text);

    public static List<Card> Cs(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Card.Parse).ToList();

    public static Round Layout(string start, string drawPile, params string[] hands) =>
        Layout(GameOptions.Standard, start, drawPile, hands);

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

    /// <summary>A simple bot: accept attacks, play the first legal card, otherwise draw and play if possible.</summary>
    public static void BotTurn(this Round round)
    {
        var p = round.CurrentPlayer;
        if (round.Phase == TurnPhase.AwaitingAnswer)
        {
            round.Ok(new AcceptAttack(p));
            return;
        }

        if (TryPlayFirstLegal(round, p))
        {
            return;
        }

        round.Ok(new DrawCard(p));
        if (round.CurrentPlayer == p && round.Phase == TurnPhase.AwaitingPlay && !TryPlayFirstLegal(round, p))
        {
            round.Ok(new EndTurn(p));
        }
    }

    private static bool TryPlayFirstLegal(Round round, int p)
    {
        var card = round.HandOf(p).FirstOrDefault(round.IsLegalSingle);
        if (card == default)
        {
            return false;
        }

        round.Ok(new PlayCards(p, new[] { card }, card.IsWild ? Suit.Hearts : null));
        return true;
    }
}
