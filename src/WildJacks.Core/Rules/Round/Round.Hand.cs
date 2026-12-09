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

    private int _turnNumber;

    /// <summary>
    /// At the start of each own turn, a Stacked or Split display uses one turn of the per-round budget. It reverts to Standard
    /// when it has run its turns in a row, the budget is spent, or the hand overflows.
    /// </summary>
    private void CountDisplayTurn(Seat seat)
    {
        if (seat.Display is not (HandDisplay.Stacked or HandDisplay.Split))
        {
            return;
        }

        var inARow = seat.Display == HandDisplay.Stacked ? _options.StackedDisplayTurns : _options.SplitDisplayTurns;
        if (seat.DisplayTurnsUsed >= (inARow ?? int.MaxValue) || BudgetSpent(seat) || IsOverflowing(seat))
        {
            seat.Display = HandDisplay.Standard;
            seat.SplitStackCount = 0;
            seat.DisplayTurnsUsed = 0;
            Emit(new HandDisplayChanged(seat.Id, HandDisplay.Standard, 0, Expired: true));
            return;
        }

        seat.DisplayTurnsUsed++;
        ChargeDisplayTurn(seat);
    }

    private bool BudgetSpent(Seat seat) =>
        _options.HandDisplayTurnsPerRound is { } budget && seat.DisplayTurnsSpent >= budget;

    private void ChargeDisplayTurn(Seat seat)
    {
        if (seat.DisplayChargedTurn != _turnNumber)
        {
            seat.DisplayTurnsSpent++;
            seat.DisplayChargedTurn = _turnNumber;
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

        var ownTurn = CurrentPlayer == seat.Id && Phase is TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer;
        var chargedThisTurn = ownTurn && seat.DisplayChargedTurn == _turnNumber;
        if (limited && BudgetSpent(seat) && !chargedThisTurn)
        {
            return "You've used up stacking and splitting for this round.";
        }

        if (display == HandDisplay.Split ? splitStackCount < 1 : splitStackCount != 0)
        {
            return "A split display needs at least one card in the stack; other displays take no count.";
        }

        seat.Display = display;
        seat.SplitStackCount = splitStackCount;
        seat.DisplayChoices++;

        // Choosing during your own turn uses that turn.
        seat.DisplayTurnsUsed = limited && ownTurn ? 1 : 0;
        if (limited && ownTurn)
        {
            ChargeDisplayTurn(seat);
        }
        Emit(new HandDisplayChanged(seat.Id, display, splitStackCount));
        return null;
    }
}
