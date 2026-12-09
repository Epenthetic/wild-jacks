namespace WildJacks.Core.Rules;

/// <summary>Ending a round: going out and the between-rounds window, Lock and Slam results, cancellation, and the tally.</summary>
public sealed partial class Round
{
    private WentOutState? _wentOut;

    /// <summary>When the between-rounds window closes, while the round is in <see cref="TurnPhase.Cooldown"/>.</summary>
    public TimeSpan? CooldownEndsAt => Phase == TurnPhase.Cooldown ? _wentOut?.Deadline : null;

    /// <summary>A player emptied their hand. Open the between-rounds window, when a missed Slam can still be called.</summary>
    private void GoOut(Seat seat)
    {
        if (Result is not null)
        {
            return;
        }

        _pending = null;
        _wentOut = new WentOutState(seat.Id, _lockOnPile, Now + _options.CalloutWindow);
        Phase = TurnPhase.Cooldown;
        CurrentPlayer = seat.Id;
        Emit(new PlayerWentOut(seat.Id));
    }

    /// <summary>The caller and the player who missed their Slam swap hands; the caller wins and everyone else takes the Slam penalty.</summary>
    private void SlamReversal(Seat caller, Seat missed)
    {
        var callersCards = caller.Hand.ToList();
        caller.Hand.Clear();
        caller.Hand.AddRange(missed.Hand);
        missed.Hand.Clear();
        missed.Hand.AddRange(callersCards);
        Emit(new HandsSwapped(caller.Id, missed.Id));

        EndRound(caller.Id, RoundEndReason.SlamReversal, _options.SlamPenalty);
    }

    private void EndRound(int winner, RoundEndReason reason, int extraPenalty)
    {
        foreach (var seat in _seats.Values.Where(s => s.Status == PlayerStatus.Active && s.Id != winner))
        {
            seat.PointsLost = seat.Hand.Sum(c => c.Points) + extraPenalty;
        }

        Finish(new RoundResult(RoundOutcome.Won, reason, winner, PointsLostByPlayer(), _hoardingForfeits.ToList()));
    }

    private void Cancel()
    {
        // Players still in the round lose nothing; anyone who already forfeited keeps their loss.
        foreach (var seat in _seats.Values.Where(s => s.Status == PlayerStatus.Active))
        {
            seat.PointsLost = 0;
        }

        Finish(new RoundResult(RoundOutcome.Cancelled, RoundEndReason.Cancelled, null, PointsLostByPlayer(), _hoardingForfeits.ToList()));
    }

    private void Finish(RoundResult result)
    {
        _pending = null;
        Phase = TurnPhase.Finished;
        Result = result;
        Emit(new RoundEnded(result));
    }

    private Dictionary<int, int> PointsLostByPlayer() => _seats.Values.ToDictionary(s => s.Id, s => s.PointsLost);

    private sealed record WentOutState(int Player, bool Slam, TimeSpan Deadline);
}
