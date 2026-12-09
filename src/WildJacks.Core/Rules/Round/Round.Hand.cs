using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>Hand management (order and display) and the table history.</summary>
public sealed partial class Round
{
    /// <summary>Every play this round, oldest first. Full history is for replays and agents; players may only review <see cref="ReviewablePlays"/>.</summary>
    public IEnumerable<CardsPlayed> PlayHistory => _log.OfType<CardsPlayed>();

    /// <summary>The most recent plays players are allowed to look back at, oldest first.</summary>
    public IReadOnlyList<CardsPlayed> ReviewablePlays => PlayHistory.TakeLast(_options.ReviewablePlays).ToList();

    /// <summary>How the player's hand is displayed to everyone.</summary>
    public (HandDisplay Display, int SplitStackCount) DisplayOf(int player)
    {
        var seat = _seats[player];
        return (seat.Display, seat.SplitStackCount);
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

        if (_options.HandDisplayChangesPerRound is { } limit && seat.DisplayChanges >= limit)
        {
            return "You can't change your hand display again this round.";
        }

        if (display == HandDisplay.Split ? splitStackCount < 1 : splitStackCount != 0)
        {
            return "A split display needs at least one card in the stack; other displays take no count.";
        }

        seat.Display = display;
        seat.SplitStackCount = splitStackCount;
        seat.DisplayChanges++;
        Emit(new HandDisplayChanged(seat.Id, display, splitStackCount));
        return null;
    }
}
