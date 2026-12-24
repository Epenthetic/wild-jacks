using WildJacks.Core.Cards;
using WildJacks.Core.Rules;

namespace WildJacks.Core.Play;

/// <summary>Things a new player is told once, the first time they come up in a real game. Saved by name: don't rename.</summary>
public enum Tip
{
    NoLegalPlay,
    Attacked,
    SneakCards,
    LastCard,
    WildCard,
    Stacking,
    AfterDrawing,
    CalledOut,
    Hoarding,
    RoundEnding,
    NinesTurnBack,
}

/// <summary>
/// First-time tips (ADR 0046). A tip explains a rule when it first matters, and never points out a chance the player has
/// missed, such as a Lock on the pile: noticing those is part of the game. Texts must agree with RULES.md.
/// </summary>
public static class Tips
{
    /// <summary>The tip to show now, or null. Looks only at what the player can see.</summary>
    public static Tip? Next(Round round, GameOptions options, int player, IReadOnlySet<Tip> seen)
    {
        if (!round.Players.Contains(player) || round.StatusOf(player) != PlayerStatus.Active)
        {
            return null;
        }

        foreach (var tip in Enum.GetValues<Tip>())
        {
            if (!seen.Contains(tip) && Applies(tip, round, options, player))
            {
                return tip;
            }
        }

        return null;
    }

    /// <summary>
    /// The tip's text. Pass the round and player for <see cref="Tip.NinesTurnBack"/>, so it says "9s" when more than one 9
    /// ended the play; without them it says "9".
    /// </summary>
    public static string Text(Tip tip, GameOptions options, Round? round = null, int player = -1) => tip switch
    {
        Tip.NoLegalPlay => "Nothing in your hand fits the pile. Draw a card: if it fits, you can play it right away.",
        Tip.Attacked => "You're hit by a Draw. Answer with one 7 or Joker that fits to pass it on with more cards added, or accept it and draw.",
        Tip.SneakCards => "Sneak cards are on: a stack may hide one card that doesn't belong. Inspect a play to see all of it, and challenge it if something's wrong.",
        Tip.LastCard => $"When a play leaves you with one card, say \"Last card\". Otherwise anyone can call you out for {options.CalloutWindow.TotalSeconds:0} seconds, and you draw {options.LastCardPenaltyDraw}.",
        Tip.WildCard => "You have a wild card. Jacks and Jokers go on anything, and you pick the next suit. A Joker also makes the next player draw 5.",
        Tip.Stacking => "You can play cards of the same number together. The first must fit the pile, and the last ends up on top.",
        Tip.AfterDrawing => $"After drawing, you can still play any card that fits, or end your turn. Passing {options.PassLimit} times in a row when you could have played forfeits the round.",
        Tip.CalledOut => "You were called out for not saying \"Last card\". You can say it before your play, with it, or right after.",
        Tip.Hoarding => $"Your hand is very big and you chose to draw. Play {options.HoardingCardsToPlay} cards within {options.HoardingWarningTurns} turns, or you forfeit the round.",
        Tip.RoundEnding => "Someone went out, so the round is ending. If they finished four of a kind on the pile and didn't call it, anyone can still call \"Lock\". A wrong call forfeits.",
        Tip.NinesTurnBack => (round is not null && TurnBackPlay(round, player) is { } play && Round.EndingNines(play.Cards) > 1
                ? "Your 9s hand"
                : "Your 9 hands")
            + " the turn back to the player you just hit, and play now goes the other way, so they can attack you next.",
        _ => throw new ArgumentOutOfRangeException(nameof(tip)),
    };

    private static bool Applies(Tip tip, Round round, GameOptions options, int player)
    {
        var myPlay = round.CurrentPlayer == player && round.Phase == TurnPhase.AwaitingPlay;
        var hand = round.HandOf(player);
        return tip switch
        {
            Tip.NoLegalPlay => myPlay && !round.HasDrawnThisTurn && !round.HasLegalPlay(player),
            Tip.Attacked => round.CurrentPlayer == player && round.Phase == TurnPhase.AwaitingAnswer,
            Tip.SneakCards => options.SneakCardsAllowed && myPlay,
            Tip.LastCard => myPlay && hand.Count == 2 && round.HasLegalPlay(player),
            Tip.WildCard => myPlay && hand.Any(c => c.IsWild),
            Tip.Stacking => myPlay && hand.Any(first => IsPlain(first) && round.IsLegalSingle(first) && hand.Any(c => c != first && c.Rank == first.Rank)),
            Tip.AfterDrawing => myPlay && round.HasDrawnThisTurn && round.HasLegalPlay(player),
            Tip.CalledOut => round.Log.OfType<CalledOut>().Any(e => e.Target == player),
            Tip.Hoarding => round.Log.OfType<HoardingWarningIssued>().Any(e => e.Player == player),
            Tip.RoundEnding => round.Phase == TurnPhase.Cooldown,
            Tip.NinesTurnBack => round.Players.Count(p => round.StatusOf(p) == PlayerStatus.Active) >= 3
                && TurnBackPlay(round, player) is not null,
            _ => false,
        };
    }

    /// <summary>The player's latest play that ended in an odd number of 9s, which handed the turn back (RULES.md "Stacking power cards").</summary>
    private static CardsPlayed? TurnBackPlay(Round round, int player) =>
        round.Log.OfType<CardsPlayed>().LastOrDefault(e => e.Player == player && !e.IsAnswer && Round.EndingNines(e.Cards) % 2 == 1);

    private static bool IsPlain(Card card) => !card.IsWild && card.Rank is not (Rank.Seven or Rank.Eight or Rank.Nine);
}
