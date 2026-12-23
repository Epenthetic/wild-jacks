namespace WildJacks.Core.Rules;

/// <summary>
/// Looking back at the pile: a player opens a view of the reviewable plays (<see cref="ReviewablePlays"/>, ADR 0014).
/// Public, like inspecting: everyone sees who is looking. Viewing changes nothing else in the round.
/// </summary>
public sealed partial class Round
{
    /// <summary>
    /// True while <paramref name="player"/> is looking back at the pile. False for players who are no longer active (they
    /// can't look). Public: the UI shows everyone an indicator above the viewer.
    /// </summary>
    public bool IsReviewing(int player) =>
        _seats.TryGetValue(player, out var seat) && seat.Reviewing && seat.Status == PlayerStatus.Active;

    private string? TryReview(Seat seat)
    {
        if (seat.Reviewing)
        {
            return "You're already looking back at the pile.";
        }

        seat.Reviewing = true;
        Emit(new ReviewingPlays(seat.Id));
        return null;
    }

    private string? TryStopReviewing(Seat seat)
    {
        if (!seat.Reviewing)
        {
            return "You aren't looking back at the pile.";
        }

        seat.Reviewing = false;
        Emit(new ReviewingStopped(seat.Id));
        return null;
    }
}
