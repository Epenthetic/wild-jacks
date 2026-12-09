using WildJacks.Core.Cards;
using WildJacks.Core.Rules;

namespace WildJacks.Core.AI;

/// <summary>
/// A straightforward opponent: answers attacks when it can, sheds its most valuable legal cards (stacking same-rank cards),
/// draws when stuck, and announces "Last card". <paramref name="attentiveness"/> (0-1) is the chance it notices a Lock or
/// a missed "Last card" or a sneak card each time it reacts. It never sneaks cards itself.
/// </summary>
public sealed class SimpleAgent(Random rng, double attentiveness = 1.0) : IAgent
{
    public PlayerAction ChooseAction(Round round, int player)
    {
        var hand = round.HandOf(player);
        if (round.Phase == TurnPhase.AwaitingAnswer)
        {
            var answer = hand
                .Where(c => round.CheckAnswer(c) is null)
                .OrderBy(c => c.IsJoker) // keep Jokers when a 7 or 8 will do
                .Cast<Card?>()
                .FirstOrDefault();
            return answer is { } card
                ? Play(player, hand, new[] { card })
                : new AcceptAttack(player);
        }

        var legal = hand
            .Where(round.IsLegalSingle)
            .OrderBy(c => c.IsWild) // save wilds
            .ThenByDescending(c => c.Points)
            .Cast<Card?>()
            .FirstOrDefault();
        if (legal is { } first)
        {
            var stack = new List<Card> { first };
            if (!first.IsWild || first.Rank == Rank.Jack)
            {
                stack.AddRange(hand.Where(c => c != first && c.Rank == first.Rank));
            }

            return Play(player, hand, stack);
        }

        return round.HasDrawnThisTurn ? new EndTurn(player) : new DrawCard(player);
    }

    public PlayerAction? React(Round round, int player)
    {
        if (round.Phase == TurnPhase.Finished || round.StatusOf(player) != PlayerStatus.Active)
        {
            return null;
        }

        if (round.IsLockOnPile && Notices())
        {
            return new Announce(player, Announcement.Lock);
        }

        if (round.OpenSneakPlaysBack is { } back && round.CanChallenge(player, back) && Notices())
        {
            return new Challenge(player, back);
        }

        if (round.CanCallOut(player))
        {
            return new Announce(player, Announcement.LastCard); // cover a missed announcement
        }

        var target = round.Players.FirstOrDefault(p => p != player && round.CanCallOut(p), -1);
        return target >= 0 && Notices() ? new CallOut(player, target) : null;
    }

    private bool Notices() => rng.NextDouble() < attentiveness;

    private static PlayCards Play(int player, IReadOnlyList<Card> hand, IReadOnlyList<Card> cards)
    {
        var remaining = hand.Except(cards).ToList();
        var last = cards[^1];
        Suit? suit = last.IsWild ? FavouriteSuit(remaining) : null;
        var announce = remaining.Count == 1 ? Announcement.LastCard : Announcement.None;
        return new PlayCards(player, cards, suit, announce);
    }

    private static Suit FavouriteSuit(IEnumerable<Card> cards) =>
        cards.Where(c => c.Suit is not null)
            .GroupBy(c => c.Suit!.Value)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .DefaultIfEmpty(Suit.Hearts)
            .First();
}
