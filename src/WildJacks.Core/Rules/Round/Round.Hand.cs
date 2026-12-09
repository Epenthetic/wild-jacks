using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>Hand management (order and display) and the table history.</summary>
public sealed partial class Round
{
    /// <summary>Every play this round, oldest first. Full history is for replays and agents; players may only review <see cref="ReviewablePlays"/>.</summary>
    public IEnumerable<CardsPlayed> PlayHistory => _log.OfType<CardsPlayed>();

    /// <summary>The most recent plays players are allowed to look back at, oldest first.</summary>
    public IReadOnlyList<CardsPlayed> ReviewablePlays => PlayHistory.TakeLast(_options.ReviewablePlays).ToList();

    /// <summary>How the player's hand is displayed to everyone. Overflow overrides the chosen display while the hand is too big.</summary>
    public (HandDisplay Display, int SplitStackCount) DisplayOf(int player)
    {
        var seat = _seats[player];
        return IsOverflowing(seat) ? (HandDisplay.Overflow, 0) : (seat.Display, seat.SplitStackCount);
    }

    private bool IsOverflowing(Seat seat) => seat.Hand.Count >= _options.OverflowHandSize;

    /// <summary>Stacked and Split displays last a set number of the player's own turns, then revert to Standard.</summary>
    private void CountDisplayTurn(Seat seat)
    {
        var limit = seat.Display switch
        {
            HandDisplay.Stacked => _options.StackedDisplayTurns,
            HandDisplay.Split => _options.SplitDisplayTurns,
            _ => null,
        };
        if (limit is null)
        {
            return;
        }

        seat.DisplayTurnsUsed++;
        if (seat.DisplayTurnsUsed > limit)
        {
            seat.Display = HandDisplay.Standard;
            seat.SplitStackCount = 0;
            seat.DisplayTurnsUsed = 0;
            Emit(new HandDisplayChanged(seat.Id, HandDisplay.Standard, 0, Expired: true));
        }
    }

    private string? TryArrangeHand(Seat seat, IReadOnlyList<Card> order)
    {
        if (order.Count != seat.Hand.Count || order.Distinct().Count() != order.Count || !order.All(seat.Hand.Contains))
        {
            return "The new order must contain exactly the cards in your hand.";
        }

        seat.Hand.Clear();
        seat.Hand.AddRange(order);
        Emit(new HandArranged(seat.Id, order.ToList()));
        return null;
    }

    private string? TrySetHandDisplay(Seat seat, HandDisplay display, int splitStackCount)
    {
        if (!_options.HandDisplaysEnabled)
        {
            return "Hand displays are turned off in this game.";
        }

        if (display == HandDisplay.Overflow)
        {
            return "Overflow can't be chosen; it's used automatically when a hand is too big.";
        }

        var limited = display != HandDisplay.Standard; // going back to Standard is free
        if (limited && IsOverflowing(seat))
        {
            return "Your hand is too big to stack or split.";
        }

        if (limited && _options.HandDisplayChangesPerRound is { } limit && seat.DisplayChanges >= limit)
        {
            return "You can't stack or split your hand again this round.";
        }

        if (display == HandDisplay.Split ? splitStackCount < 1 : splitStackCount != 0)
        {
            return "A split display needs at least one card in the stack; other displays take no count.";
        }

        seat.Display = display;
        seat.SplitStackCount = splitStackCount;
        seat.DisplayChanges += limited ? 1 : 0;
        seat.DisplayChoices++;

        // The turn it's chosen in counts as the first turn.
        seat.DisplayTurnsUsed = CurrentPlayer == seat.Id && Phase is TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer ? 1 : 0;
        Emit(new HandDisplayChanged(seat.Id, display, splitStackCount));
        return null;
    }
}
