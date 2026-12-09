using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>
/// Sneak cards (experienced-player mode): an invalid card hidden mid-stack, and challenges against the latest play.
/// A sneak play keeps a snapshot of the round from just before it, so a caught sneak can be undone exactly.
/// </summary>
public sealed partial class Round
{
    private ChallengeWindow? _challengeWindow;

    /// <summary>True if <paramref name="player"/> may challenge the most recent play right now.</summary>
    public bool CanChallenge(int player) =>
        _options.SneakCardsAllowed
        && _challengeWindow is { } window
        && window.Player != player
        && Phase != TurnPhase.Finished
        && _seats.TryGetValue(player, out var seat)
        && seat.Status == PlayerStatus.Active;

    /// <summary>True if the most recent play hid a sneak card and can still be challenged. For agents and assisted mode only.</summary>
    public bool IsSneakOnPile => _challengeWindow?.Before is not null && Phase != TurnPhase.Finished;

    /// <summary>
    /// Separates a stack into its real cards and sneak cards. Without sneak cards this is <see cref="CheckStack"/>;
    /// with them, the first and last cards must be real and each real card must follow the previous real card.
    /// </summary>
    private (IReadOnlyList<Card> Real, bool Sneaked, string? Error) SplitSneakCards(Seat seat, IReadOnlyList<Card> cards)
    {
        var error = CheckStack(cards);
        if (error is null || !_options.SneakCardsAllowed || !IsLegalSingle(cards[0]))
        {
            return (cards, false, error);
        }

        var real = new List<Card> { cards[0] };
        for (var i = 1; i < cards.Count; i++)
        {
            if (Chains(real[^1], cards[i]))
            {
                real.Add(cards[i]);
            }
            else if (i == cards.Count - 1)
            {
                return (cards, false, "The last card of a stack must follow the stack.");
            }
        }

        if (cards.Count - real.Count > _options.SneakCardsPerPlay)
        {
            return (cards, false, $"At most {_options.SneakCardsPerPlay} sneak card(s) can be hidden in one stack.");
        }

        if (seat.Display == HandDisplay.Stacked && !IsOverflowing(seat))
        {
            return (cards, false, "Sneak cards can't be played from a stacked hand.");
        }

        return (real, true, null);
    }

    private string? TryChallenge(Seat challenger)
    {
        if (!_options.SneakCardsAllowed)
        {
            return "Sneak cards aren't used in this game.";
        }

        if (_challengeWindow is not { } window)
        {
            return "There's no play to challenge.";
        }

        if (window.Player == challenger.Id)
        {
            return "You can't challenge your own play.";
        }

        _challengeWindow = null;
        if (window.Before is null)
        {
            var drawn = DrawPenalty(challenger, _options.WrongChallengePenaltyDraw);
            Emit(new WrongChallenge(challenger.Id, window.Player, drawn));
            return null;
        }

        Restore(window.Before);
        var cards = window.Cards;
        var sneaker = _seats[window.Player];
        var penalty = DrawPenalty(sneaker, _options.SneakCaughtPenaltyDraw);
        Emit(new SneakCaught(challenger.Id, sneaker.Id, cards, penalty));

        // The sneaking player loses the turn.
        NextTurnActionAt = Now + _options.TurnReactionDelay;
        StartTurn(NextActive(sneaker.Id));
        return null;
    }

    private int DrawPenalty(Seat seat, int count)
    {
        var drawn = 0;
        while (drawn < count && DrawOne(seat, forced: true))
        {
            drawn++;
        }

        return drawn;
    }

    /// <summary>Any action by someone else ends the chance to challenge; arranging or displaying a hand doesn't.</summary>
    private bool ClosesChallengeWindow(PlayerAction action) => action switch
    {
        ArrangeHand or SetHandDisplay => false,
        Announce => action.Player != _challengeWindow?.Player,
        _ => true,
    };

    private Snapshot Capture() => new(
        _drawPile.ToList(),
        _discard.ToList(),
        Direction,
        CurrentPlayer,
        Phase,
        ChosenSuit,
        _drewThisTurn,
        _hadLegalPlayAtTurnStart,
        _pending?.ToList(),
        _lockOnPile,
        _wentOut,
        _hoardingForfeits.ToList(),
        _seats.Values.ToDictionary(s => s.Id, SeatSnapshot.Of));

    /// <summary>Puts the round back as it was before the sneak play; the sneaking player gets their cards back.</summary>
    private void Restore(Snapshot s)
    {
        Replace(_drawPile, s.DrawPile);
        Replace(_discard, s.Discard);
        Direction = s.Direction;
        CurrentPlayer = s.CurrentPlayer;
        Phase = s.Phase;
        ChosenSuit = s.ChosenSuit;
        _drewThisTurn = s.DrewThisTurn;
        _hadLegalPlayAtTurnStart = s.HadLegalPlayAtTurnStart;
        _pending = s.Pending?.ToList();
        _lockOnPile = s.LockOnPile;
        _wentOut = s.WentOut;
        Replace(_hoardingForfeits, s.HoardingForfeits);

        foreach (var seat in _seats.Values)
        {
            var display = (seat.Display, seat.SplitStackCount);
            s.Seats[seat.Id].ApplyTo(seat);
            if ((seat.Display, seat.SplitStackCount) != display)
            {
                Emit(new HandDisplayChanged(seat.Id, seat.Display, seat.SplitStackCount));
            }
        }
    }

    private static void Replace<T>(List<T> target, IEnumerable<T> source)
    {
        target.Clear();
        target.AddRange(source);
    }

    /// <summary>The latest play, which can be challenged until someone else acts. <c>Before</c> is set only for sneak plays.</summary>
    private sealed record ChallengeWindow(int Player, IReadOnlyList<Card> Cards, Snapshot? Before);

    private sealed record Snapshot(
        List<Card> DrawPile,
        List<Card> Discard,
        Direction Direction,
        int CurrentPlayer,
        TurnPhase Phase,
        Suit? ChosenSuit,
        bool DrewThisTurn,
        bool HadLegalPlayAtTurnStart,
        List<AttackEffect>? Pending,
        bool LockOnPile,
        WentOutState? WentOut,
        List<int> HoardingForfeits,
        Dictionary<int, SeatSnapshot> Seats);

    private sealed record SeatSnapshot(
        List<Card> Hand,
        PlayerStatus Status,
        int ChosenPasses,
        int ForcedPasses,
        int StallSkips,
        bool ReceivedAttackDraw,
        HoardingWatch? Hoarding,
        bool DeclaredLastCard,
        TimeSpan? ExposedSince,
        int PointsLost,
        int DisplayChanges,
        int DisplayChoices,
        int DisplayTurnsUsed,
        HandDisplay Display,
        int SplitStackCount)
    {
        public static SeatSnapshot Of(Seat seat) => new(
            seat.Hand.ToList(),
            seat.Status,
            seat.ChosenPasses,
            seat.ForcedPasses,
            seat.StallSkips,
            seat.ReceivedAttackDraw,
            seat.Hoarding?.Copy(),
            seat.DeclaredLastCard,
            seat.ExposedSince,
            seat.PointsLost,
            seat.DisplayChanges,
            seat.DisplayChoices,
            seat.DisplayTurnsUsed,
            seat.Display,
            seat.SplitStackCount);

        public void ApplyTo(Seat seat)
        {
            // Keep a player's own hand order if only its order changed while the play could be challenged.
            if (seat.Hand.Count != Hand.Count || !Hand.All(seat.Hand.Contains))
            {
                Replace(seat.Hand, Hand);
            }

            seat.Status = Status;
            seat.ChosenPasses = ChosenPasses;
            seat.ForcedPasses = ForcedPasses;
            seat.StallSkips = StallSkips;
            seat.ReceivedAttackDraw = ReceivedAttackDraw;
            seat.Hoarding = Hoarding?.Copy();
            seat.DeclaredLastCard = DeclaredLastCard;
            seat.ExposedSince = ExposedSince;
            seat.PointsLost = PointsLost;

            // A display chosen since the play stays; otherwise turns counted (or expiries) caused by the undone play are put back.
            if (seat.DisplayChoices == DisplayChoices)
            {
                seat.Display = Display;
                seat.SplitStackCount = SplitStackCount;
                seat.DisplayChanges = DisplayChanges;
                seat.DisplayTurnsUsed = DisplayTurnsUsed;
            }
        }
    }
}
