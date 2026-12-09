namespace WildJacks.Core.Rules;

/// <summary>Anti-griefing limits: the pass limit, card hoarding, stalled rounds, and forfeits.</summary>
public sealed partial class Round
{
    private readonly List<int> _hoardingForfeits = new();

    private void CountPass(Seat seat)
    {
        if (!_hadLegalPlayAtTurnStart)
        {
            seat.ForcedPasses++;
            return;
        }

        seat.ChosenPasses++;
        if (seat.ChosenPasses > _options.PassLimit)
        {
            Forfeit(seat, ForfeitReason.PassLimit);
        }
    }

    private void OnCardsPlayed(Seat seat, int count)
    {
        seat.ChosenPasses = 0;
        seat.ForcedPasses = 0;
        if (seat.Hoarding is null)
        {
            return;
        }

        seat.Hoarding.CardsPlayed += count;
        if (seat.Hoarding.CardsPlayed >= _options.HoardingCardsToPlay)
        {
            seat.Hoarding = null;
            Emit(new HoardingWarningCleared(seat.Id));
        }
    }

    /// <summary>Only an intentional draw (holding a legal play) can start a hoarding warning, and never after attack draws.</summary>
    private void CheckHoardingOnDraw(Seat seat)
    {
        if (seat.Hoarding is null
            && !seat.ReceivedAttackDraw
            && HasLegalPlay(seat.Id)
            && seat.Hand.Count >= _options.HoardingLimit(ActiveCount))
        {
            seat.Hoarding = new HoardingWatch(seat.Hand.Count + 1, _options.HoardingWarningTurns);
            Emit(new HoardingWarningIssued(seat.Id, _options.HoardingWarningTurns, _options.HoardingCardsToPlay));
        }
    }

    private bool IsCappedByHoarding(Seat seat) => seat.Hoarding is not null && seat.Hand.Count >= seat.Hoarding.HandCap;

    private void FinishOwnTurn(Seat seat, bool countsTowardHoarding)
    {
        if (seat.Status != PlayerStatus.Active || seat.Hand.Count == 0 || seat.Hoarding is null)
        {
            return;
        }

        if (countsTowardHoarding)
        {
            seat.Hoarding.TurnsLeft--;
        }

        if (seat.Hoarding.TurnsLeft <= 0)
        {
            Forfeit(seat, ForfeitReason.Hoarding);
        }
    }

    /// <summary>
    /// The player has no legal play and can't draw. Returns false if that ended the round.
    /// </summary>
    private bool SkipStuckPlayer(Seat seat)
    {
        if (!PileHasCards)
        {
            seat.StallSkips++;
            Emit(new PlayerSkipped(seat.Id, SkipReason.Stalled));
            if (seat.StallSkips >= _options.StallSkipsToCancelRound)
            {
                Cancel();
                return false;
            }

            return true;
        }

        // The hoarding cap stops them drawing: a forced pass, not held against them.
        seat.ForcedPasses++;
        Emit(new PlayerSkipped(seat.Id, SkipReason.NoLegalPlay));
        return true;
    }

    private void Forfeit(Seat seat, ForfeitReason reason)
    {
        seat.Status = PlayerStatus.Forfeited;
        seat.Hoarding = null;
        seat.PointsLost = seat.Hand.Sum(c => c.Points) + (seat.Hand.Count * _options.ForfeitPenaltyPerCard);

        // Forfeited cards go back into play (RULES.md; ADR 0029).
        _returnedCards.AddRange(seat.Hand);
        seat.Hand.Clear();

        if (reason == ForfeitReason.Hoarding)
        {
            _hoardingForfeits.Add(seat.Id);
        }

        Emit(new PlayerForfeited(seat.Id, reason, seat.PointsLost));

        if (ActiveCount == 1 && Phase is TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer)
        {
            EndRound(_seats.Values.Single(s => s.Status == PlayerStatus.Active).Id, RoundEndReason.LastPlayerStanding, extraPenalty: 0);
        }
    }

    /// <summary>A forfeit that happens outside the player's own turn flow (a false "Lock" call): keep the round moving.</summary>
    private void ForfeitOutOfTurnFlow(Seat seat)
    {
        var wasActing = seat.Id == CurrentPlayer && Phase is TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer;
        Forfeit(seat, ForfeitReason.FalseLockCall);
        if (Result is not null || !wasActing)
        {
            return;
        }

        if (_pending is not null)
        {
            var rest = _pending.Where(e => e.Target != seat.Id).ToList();
            _pending = null;
            ApplyEffects(rest);
        }

        StartTurn(NextActive(seat.Id));
    }
}
