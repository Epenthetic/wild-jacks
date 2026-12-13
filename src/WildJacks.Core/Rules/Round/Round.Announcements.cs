using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>Announcements and callouts: "Last card", Lock, Slam and Slam reversal.</summary>
public sealed partial class Round
{
    private bool _lockOnPile;

    /// <summary>
    /// True while the last four cards on the pile are one number or symbol in all four suits and nothing has been played on them.
    /// For AI and assisted mode only: standard play must not reveal this to players.
    /// </summary>
    public bool IsLockOnPile => _lockOnPile;

    /// <summary>True if <paramref name="target"/> can be called out right now for not announcing "Last card".</summary>
    public bool CanCallOut(int target) =>
        _seats.TryGetValue(target, out var seat) && seat.Status == PlayerStatus.Active && IsExposed(seat);

    /// <summary>Reminders for assisted/casual mode. Always empty in standard play.</summary>
    public Announcement Reminders(int player)
    {
        if (!_options.AnnouncementReminders || !_seats.TryGetValue(player, out var seat) || seat.Status != PlayerStatus.Active)
        {
            return Announcement.None;
        }

        var reminders = Announcement.None;
        var aboutToGoDown = player == CurrentPlayer && Phase == TurnPhase.AwaitingPlay && seat.Hand.Count == 2 && !seat.DeclaredLastCard;
        if (aboutToGoDown || IsExposed(seat))
        {
            reminders |= Announcement.LastCard;
        }

        if (_lockOnPile && Phase != TurnPhase.Finished)
        {
            reminders |= Announcement.Lock;
        }

        return reminders;
    }

    private string? TryAnnounce(Seat seat, Announcement kind)
    {
        switch (kind)
        {
            case Announcement.LastCard:
                if (Phase == TurnPhase.Cooldown)
                {
                    return "The round is over; only \"Lock\" can still be called.";
                }

                Emit(new Announced(seat.Id, kind));
                if (seat.Hand.Count <= 2)
                {
                    seat.DeclaredLastCard = true;
                    seat.ExposedSince = null;
                }

                return null;

            case Announcement.Lock:
                if (Phase == TurnPhase.Cooldown && !_wentOut!.Slam && seat.Id == _wentOut.Player)
                {
                    return "You've already gone out.";
                }

                Emit(new Announced(seat.Id, kind));
                CallLock(seat);
                return null;

            default:
                return "Announce \"Last card\" or \"Lock\", one at a time.";
        }
    }

    private void CallLock(Seat caller)
    {
        if (Phase == TurnPhase.Cooldown)
        {
            var wentOut = _wentOut!;
            if (!wentOut.Slam)
            {
                Forfeit(caller, ForfeitReason.FalseLockCall);
            }
            else if (caller.Id == wentOut.Player)
            {
                EndRound(caller.Id, RoundEndReason.Slam, _options.SlamPenalty);
            }
            else
            {
                SlamReversal(caller, _seats[wentOut.Player]);
            }

            return;
        }

        if (_lockOnPile)
        {
            EndRound(caller.Id, RoundEndReason.Lock, extraPenalty: 0);
        }
        else
        {
            ForfeitOutOfTurnFlow(caller);
        }
    }

    /// <summary>
    /// "Lock" announced together with a play. Returns true if the round ended.
    /// A false call forfeits the player, unless the play really takes them out (then the round is ending anyway).
    /// </summary>
    private bool ClaimLockWithPlay(Seat seat, IReadOnlyList<AttackEffect> effects)
    {
        Emit(new Announced(seat.Id, Announcement.Lock));
        if (_lockOnPile)
        {
            if (seat.Hand.Count == 0 && !DrawsOwnCards(seat.Id, effects))
            {
                ApplyEffects(effects); // a Slam on a power card still hits before the tally
                EndRound(seat.Id, RoundEndReason.Slam, _options.SlamPenalty);
            }
            else
            {
                EndRound(seat.Id, RoundEndReason.Lock, extraPenalty: 0);
            }

            return true;
        }

        if (seat.Hand.Count > 0 || DrawsOwnCards(seat.Id, effects))
        {
            Forfeit(seat, ForfeitReason.FalseLockCall);
        }

        return Result is not null;
    }

    private string? TryCallOut(Seat caller, int targetId)
    {
        if (Phase is not (TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer))
        {
            return "The round is over.";
        }

        if (targetId == caller.Id || !_seats.TryGetValue(targetId, out var target) || target.Status != PlayerStatus.Active)
        {
            return "You can't call out that player.";
        }

        if (!IsExposed(target))
        {
            // A wrong callout: the caller draws instead.
            var penalty = 0;
            for (var i = 0; i < _options.WrongCalloutPenaltyDraw; i++)
            {
                if (DrawOne(caller, forced: true))
                {
                    penalty++;
                }
            }

            Emit(new WrongCallout(caller.Id, target.Id, penalty));
            return null;
        }

        var drawn = 0;
        for (var i = 0; i < _options.LastCardPenaltyDraw; i++)
        {
            if (DrawOne(target, forced: true))
            {
                drawn++;
            }
        }

        Emit(new CalledOut(caller.Id, target.Id, drawn));
        return null;
    }

    /// <summary>Saying "Last card" together with a play. Everyone hears it, so nobody calls the player out by mistake.</summary>
    private void DeclareLastCard(Seat seat, int cardsAboutToPlay)
    {
        Emit(new Announced(seat.Id, Announcement.LastCard));
        if (seat.Hand.Count - cardsAboutToPlay <= 1)
        {
            seat.DeclaredLastCard = true;
        }
    }

    private bool IsExposed(Seat seat) =>
        seat.ExposedSince is { } since
        && seat.Hand.Count == 1
        && !seat.DeclaredLastCard
        && Now - since <= _options.CalloutWindow;

    private bool IsLockAtTop() => TopRunLength >= 4; // a number or symbol has exactly four cards, one per suit

    /// <summary>How many cards of the face-up card's number sit together on top of the pile (0 for a Joker). Public: every play is seen.</summary>
    public int TopRunLength
    {
        get
        {
            var top = _discard[^1];
            if (top.IsJoker)
            {
                return 0;
            }

            var run = 0;
            for (var i = _discard.Count - 1; i >= 0 && _discard[i].Rank == top.Rank; i--)
            {
                run++;
            }

            return run;
        }
    }
}
