using WildJacks.Core.Cards;
using WildJacks.Core.Rules;

namespace WildJacks.Core.AI;

/// <summary>
/// A more human opponent. It scores every legal play it could make:
/// <list type="bullet">
/// <item>takes a Lock when it can, and avoids leaving three (or two) of a kind on top for the next player to lock, unless it holds the missing card;</item>
/// <item>saves attack cards for opponents who are close to going out, instead of hitting whoever sits next;</item>
/// <item>keeps wild cards, sheds high cards, and leaves a suit it can follow;</item>
/// <item>draws instead of playing when every play would hand someone a Lock.</item>
/// </list>
/// Reactions (Lock calls, callouts, challenges) come from <see cref="SimpleAgent"/> with the given attentiveness.
/// It only uses what the table shows: its own hand, the pile, plays so far and opponents' card counts.
/// </summary>
public sealed class TacticalAgent(Random rng, double attentiveness = 0.3) : IAgent
{
    private const double GoOut = 1000;
    private const double TakeLock = 800;
    private const double OpenThreeForLock = -120;
    private const double OpenTwoForLock = -25;
    private const double AvoidByDrawingBelow = -60;

    private readonly SimpleAgent _reactions = new(rng, attentiveness);

    public PlayerAction? React(Round round, int player) => _reactions.React(round, player);

    public PlayerAction ChooseAction(Round round, int player)
    {
        var hand = round.HandOf(player);
        if (round.Phase == TurnPhase.AwaitingAnswer)
        {
            return Answer(round, player, hand);
        }

        var best = Candidates(round, hand)
            .Select(cards => (cards, score: Score(round, player, hand, cards)))
            .OrderByDescending(x => x.score)
            .FirstOrDefault();

        if (best.cards is null)
        {
            return round.HasDrawnThisTurn ? new EndTurn(player) : new DrawCard(player);
        }

        // A human doesn't hand the next player a Lock if a draw might give them something better.
        if (best.score < AvoidByDrawingBelow && hand.Count < 8)
        {
            if (!round.HasDrawnThisTurn && round.DrawPileCount > 0)
            {
                return new DrawCard(player);
            }

            if (round.HasDrawnThisTurn)
            {
                return new EndTurn(player);
            }
        }

        return Play(round, player, hand, best.cards);
    }

    // ------------------------------------------------------------------ candidates

    /// <summary>Singles and stacks that start with a legal card, including mixed power stacks. Each is checked with <see cref="Round.CheckStack"/>.</summary>
    private static IEnumerable<IReadOnlyList<Card>> Candidates(Round round, IReadOnlyList<Card> hand)
    {
        var seen = new HashSet<string>();
        foreach (var first in hand.Where(round.IsLegalSingle))
        {
            var sameRank = hand.Where(c => c != first && c.Rank == first.Rank).ToList();
            var jokers = hand.Where(c => c.IsJoker && c != first).ToList();
            var options = new List<List<Card>> { new() { first } };
            if (sameRank.Count > 0 && first.Rank != Rank.Jack)
            {
                options.Add(new List<Card> { first }.Concat(sameRank).ToList());
            }

            if (first.Rank is Rank.Seven or Rank.Eight && jokers.Count > 0)
            {
                options.Add(new List<Card> { first, jokers[0] }.Concat(sameRank).ToList());
            }

            if (first.IsJoker)
            {
                var powers = hand.Where(c => c.Rank is Rank.Seven or Rank.Eight).GroupBy(c => c.Rank).Select(g => g.ToList());
                options.AddRange(powers.Select(group => new List<Card> { first }.Concat(group).ToList()));
            }

            foreach (var cards in options.Where(o => round.CheckStack(o) is null))
            {
                if (seen.Add(string.Join(",", cards)))
                {
                    yield return cards;
                }
            }
        }
    }

    // ------------------------------------------------------------------ scoring

    private double Score(Round round, int player, IReadOnlyList<Card> hand, IReadOnlyList<Card> cards)
    {
        var remaining = hand.Except(cards).ToList();
        if (remaining.Count == 0)
        {
            return GoOut;
        }

        var score = rng.NextDouble() * 3; // a little variety
        score += cards.Sum(c => c.Points) * 0.3; // shed high cards

        var run = RunAfter(round, cards);
        if (run >= 4)
        {
            return TakeLock;
        }

        var missing = 4 - run;
        var holdTheRest = remaining.Count(c => c.Rank == cards[^1].Rank) >= missing;
        if (!cards[^1].IsJoker && !holdTheRest)
        {
            score += run == 3 ? OpenThreeForLock : run == 2 ? OpenTwoForLock : 0;
        }

        score += AttackValue(round, player, cards);

        // Wilds are flexible: keep them unless nothing else works.
        score -= cards.Count(c => c.Rank == Rank.Jack) * 15;
        score -= cards.Count(c => c.IsJoker) * 10;

        // Leave a suit we can follow next time.
        var suit = cards[^1].IsWild ? FavouriteSuit(remaining) : cards[^1].Suit;
        score += remaining.Count(c => c.Suit == suit || c.Rank == cards[^1].Rank) * 2;
        return score;
    }

    /// <summary>Power cards are worth playing against opponents close to going out, and worth saving otherwise.</summary>
    private static double AttackValue(Round round, int player, IReadOnlyList<Card> cards)
    {
        var opponents = round.Players.Where(p => p != player && round.StatusOf(p) == PlayerStatus.Active).ToList();
        if (opponents.Count == 0)
        {
            return 0;
        }

        var fewest = opponents.Min(p => round.HandOf(p).Count);
        var target = player;
        var value = 0.0;
        foreach (var card in cards.Where(c => c.Rank is Rank.Seven or Rank.Eight or Rank.Joker))
        {
            target = NextOpponent(round, target, player);
            var count = round.HandOf(target).Count;
            var threat = count <= 2 ? 1.0 : count <= 4 ? 0.4 : 0.0;
            if (count == fewest)
            {
                threat += 0.3;
            }

            value += card.Rank == Rank.Eight
                ? (threat * 25) - 6
                : (threat * 35) - 12; // a draw card is also a defence: save it unless it hurts a leader
        }

        return value;
    }

    /// <summary>How many cards of the same number would be on top of the pile after this play (Jokers break a run).</summary>
    private static int RunAfter(Round round, IReadOnlyList<Card> cards)
    {
        var top = cards[^1];
        if (top.IsJoker)
        {
            return 0;
        }

        var run = 0;
        for (var i = cards.Count - 1; i >= 0 && cards[i].Rank == top.Rank; i--)
        {
            run++;
        }

        // The whole play is one number: it builds on whatever run of that number is already on top.
        return run == cards.Count && round.TopCard.Rank == top.Rank && !round.TopCard.IsJoker
            ? run + round.TopRunLength
            : run;
    }

    private static int NextOpponent(Round round, int from, int attacker)
    {
        var order = round.Players;
        var n = order.Count;
        var index = order.ToList().IndexOf(from);
        for (var step = 1; step <= n; step++)
        {
            var id = order[(((index + (step * (int)round.Direction)) % n) + n) % n];
            if (id != attacker && round.StatusOf(id) == PlayerStatus.Active)
            {
                return id;
            }
        }

        return from;
    }

    // ------------------------------------------------------------------ answering and playing

    private static PlayerAction Answer(Round round, int player, IReadOnlyList<Card> hand)
    {
        var answer = hand
            .Where(c => round.CheckAnswer(c) is null)
            .OrderBy(c => c.IsJoker) // a 7 will do: keep the Joker
            .Cast<Card?>()
            .FirstOrDefault();
        return answer is { } card
            ? Play(round, player, hand, new[] { card })
            : new AcceptAttack(player);
    }

    private static PlayCards Play(Round round, int player, IReadOnlyList<Card> hand, IReadOnlyList<Card> cards)
    {
        var remaining = hand.Except(cards).ToList();
        var ordered = OrderForSuit(cards, remaining);
        Suit? suit = ordered[^1].IsWild ? FavouriteSuit(remaining) : null;
        var announce = remaining.Count == 1 ? Announcement.LastCard : Announcement.None;
        if (RunAfter(round, ordered) >= 4)
        {
            announce |= Announcement.Lock;
        }

        return new PlayCards(player, ordered, suit, announce);
    }

    /// <summary>In a same-number stack, end on the suit we hold most of, so we can follow it next turn.</summary>
    private static IReadOnlyList<Card> OrderForSuit(IReadOnlyList<Card> cards, IReadOnlyList<Card> remaining)
    {
        if (cards.Count < 2 || cards.Any(c => c.IsWild) || cards.Select(c => c.Rank).Distinct().Count() > 1)
        {
            return cards;
        }

        var favourite = FavouriteSuit(remaining);
        var last = cards.Skip(1).FirstOrDefault(c => c.Suit == favourite);
        return last == default ? cards : cards.Where(c => c != last).Append(last).ToList();
    }

    private static Suit FavouriteSuit(IEnumerable<Card> cards) =>
        cards.Where(c => c.Suit is not null)
            .GroupBy(c => c.Suit!.Value)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .DefaultIfEmpty(Suit.Hearts)
            .First();
}
