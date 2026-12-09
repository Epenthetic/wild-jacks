using WildJacks.Core.Cards;
using WildJacks.Core.Rules;

namespace WildJacks.Core.AI;

/// <summary>
/// A more human opponent. It scores every legal play it could make:
/// <list type="bullet">
/// <item>takes a Lock when it can, and avoids leaving a run on top that the next player is likely to lock, judging from the cards it has seen;</item>
/// <item>saves attack cards for opponents who are close to going out, instead of hitting whoever sits next;</item>
/// <item>sheds as many cards as it can, high ones first, keeps wild cards, and leaves a suit it can follow;</item>
/// <item>draws instead of playing when every play would hand someone a Lock.</item>
/// </list>
/// Reactions (Lock calls, callouts, challenges) come from <see cref="SimpleAgent"/> with the given attentiveness.
/// It only uses what the table shows: its own hand, the pile, plays so far and opponents' card counts.
/// Pass <c>seesWholeStacks: false</c> when others' stacks are partly hidden (sneak games): it then counts only the top card of their plays.
/// </summary>
public sealed class TacticalAgent(Random rng, double attentiveness = 0.3, TacticalTuning? tuning = null, bool seesWholeStacks = true) : IAgent
{
    private const double GoOut = 1000;
    private const double TakeLock = 800;

    private readonly TacticalTuning _t = tuning ?? TacticalTuning.Default;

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
        if (best.score < _t.DrawInsteadBelow && hand.Count < 8)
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
        if (remaining.Count == 0 && !DrawsOwnCards(round, player, cards))
        {
            return GoOut;
        }

        var score = rng.NextDouble() * 3; // a little variety
        score += cards.Sum(c => c.Points) * _t.PointsWeight;
        score += cards.Count * _t.ShedWeight; // fewer cards in hand is the whole game // shed high cards

        var run = RunAfter(round, cards);
        if (run >= 4)
        {
            return TakeLock;
        }

        if (run >= 2)
        {
            score -= _t.LockRiskPenalty * LockRisk(round, player, remaining, cards, run);
        }

        score += AttackValue(round, player, cards, _t);

        // Wilds are flexible: keep them unless nothing else works.
        score -= cards.Count(c => c.Rank == Rank.Jack) * _t.JackPenalty;
        score -= cards.Count(c => c.IsJoker) * _t.JokerPenalty;

        // Leave a suit we can follow next time.
        var suit = cards[^1].IsWild ? FavouriteSuit(remaining) : cards[^1].Suit;
        score += remaining.Count(c => c.Suit == suit || c.Rank == cards[^1].Rank) * _t.FollowWeight;
        return score;
    }

    /// <summary>Power cards are worth playing against opponents close to going out, and worth saving otherwise.</summary>
    private static double AttackValue(Round round, int player, IReadOnlyList<Card> cards, TacticalTuning t)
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
            target = NextActive(round, target);
            if (target == player)
            {
                value -= card.Rank == Rank.Eight ? t.SkipThreatWeight : t.DrawThreatWeight * 2; // the stack comes back around to us
                continue;
            }

            var count = round.HandOf(target).Count;
            var threat = count <= 2 ? 1.0 : count <= 4 ? 0.4 : 0.0;
            if (count == fewest)
            {
                threat += 0.3;
            }

            value += card.Rank == Rank.Eight
                ? (threat * t.SkipThreatWeight) + t.SkipBase
                : (threat * t.DrawThreatWeight) + t.DrawBase; // a draw card is also a defence: save it unless it hurts a leader
        }

        return value;
    }

    /// <summary>
    /// The chance that the next player holds the cards to finish a Lock on this run.
    /// Cards of that number already seen on the pile or in our own hand can't be theirs; the rest are spread over the unseen cards.
    /// </summary>
    private double LockRisk(Round round, int player, IReadOnlyList<Card> remaining, IReadOnlyList<Card> cards, int run)
    {
        var rank = cards[^1].Rank;
        var missing = 4 - run;
        var unseen = 4 - remaining.Count(c => c.Rank == rank) - SeenOnPile(round, player, rank) - cards.Count(c => c.Rank == rank);
        if (unseen < missing)
        {
            return 0;
        }

        var next = NextOpponent(round, player, player);
        var nextHand = round.HandOf(next).Count;
        var pool = round.DrawPileCount + round.Players
            .Where(p => p != player && round.StatusOf(p) == PlayerStatus.Active)
            .Sum(p => round.HandOf(p).Count);
        return AtLeast(missing, unseen, nextHand, pool);
    }

    /// <summary>Cards of this number played onto the pile since it was last reshuffled.</summary>
    private int SeenOnPile(Round round, int player, Rank rank)
    {
        var seen = 0;
        foreach (var e in round.Log)
        {
            switch (e)
            {
                case RoundStarted s:
                    seen = s.StartingCard.Rank == rank ? 1 : 0;
                    break;
                case DiscardReshuffled:
                    seen = round.TopCard.Rank == rank ? 1 : 0; // only the top card stays; close enough
                    break;
                case CardsPlayed p:
                    var visible = seesWholeStacks || p.Player == player ? p.Cards : p.Cards.TakeLast(1);
                    seen += visible.Count(c => c.Rank == rank);
                    break;
            }
        }

        return seen;
    }

    /// <summary>Hypergeometric: the chance that a hand of <paramref name="hand"/> cards from <paramref name="pool"/> holds at least <paramref name="need"/> of <paramref name="good"/>.</summary>
    private static double AtLeast(int need, int good, int hand, int pool)
    {
        if (pool <= 0 || hand <= 0)
        {
            return 0;
        }

        hand = Math.Min(hand, pool);
        good = Math.Min(good, pool);
        var below = 0.0;
        for (var k = 0; k < need; k++)
        {
            below += Choose(good, k) * Choose(pool - good, hand - k) / Choose(pool, hand);
        }

        return Math.Clamp(1 - below, 0, 1);
    }

    private static double Choose(int n, int k)
    {
        if (k < 0 || k > n)
        {
            return 0;
        }

        var result = 1.0;
        for (var i = 1; i <= k; i++)
        {
            result = result * (n - k + i) / i;
        }

        return result;
    }

    /// <summary>True when the stack's draw effects come back around to us, which would stop us going out.</summary>
    private static bool DrawsOwnCards(Round round, int player, IReadOnlyList<Card> cards)
    {
        var target = player;
        foreach (var card in cards.Where(c => c.Rank is Rank.Seven or Rank.Eight or Rank.Joker))
        {
            target = NextActive(round, target);
            if (target == player && card.Rank != Rank.Eight)
            {
                return true;
            }
        }

        return false;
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

    /// <summary>The next player still in the round, including the one asking: stack effects can come back around.</summary>
    private static int NextActive(Round round, int from) => NextOpponent(round, from, attacker: -1);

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

/// <summary>Weights for <see cref="TacticalAgent"/>'s scoring, so it can be tuned and measured without code changes.</summary>
public sealed record TacticalTuning
{
    public static readonly TacticalTuning Default = new();

    /// <summary>Penalty for handing the next player a Lock, multiplied by the chance they can take it.</summary>
    public double LockRiskPenalty { get; init; } = 300;

    /// <summary>Draw instead of playing when the best play scores below this.</summary>
    public double DrawInsteadBelow { get; init; } = -60;

    public double PointsWeight { get; init; } = 0.3;

    /// <summary>Bonus per card played.</summary>
    public double ShedWeight { get; init; } = 8;
    public double JackPenalty { get; init; } = 15;
    public double JokerPenalty { get; init; } = 10;
    public double FollowWeight { get; init; } = 2;

    public double DrawThreatWeight { get; init; } = 35;
    public double DrawBase { get; init; } = -12;
    public double SkipThreatWeight { get; init; } = 25;
    public double SkipBase { get; init; } = -6;
}
