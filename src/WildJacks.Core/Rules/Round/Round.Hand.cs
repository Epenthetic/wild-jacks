using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>Hand management and public table history.</summary>
public sealed partial class Round
{
    /// <summary>Every play this round, oldest first (public information: everyone saw these cards go down).</summary>
    public IEnumerable<CardsPlayed> PlayHistory => _log.OfType<CardsPlayed>();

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
}
