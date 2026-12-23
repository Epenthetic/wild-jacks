using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>
/// Sneak cards (experienced-player mode): an invalid card hidden mid-stack, inspecting plays, and challenges.
/// Every play opens a challenge window that lasts a set number of other players' turns. A sneak play also keeps
/// a snapshot of the round from just before it: an early catch (nothing has happened since) restores it exactly;
/// a late catch takes the cards back and costs the player their next turn instead.
/// </summary>
public sealed partial class Round
{
    private readonly List<ChallengeWindow> _challengeWindows = new();
    private int _playCount;

    /// <summary>True if <paramref name="player"/> may challenge the play <paramref name="playsBack"/> plays ago (0 is the latest).</summary>
    public bool CanChallenge(int player, int playsBack = 0) =>
        _options.SneakCardsAllowed
        && Phase != TurnPhase.Finished
        && WindowFor(playsBack) is { } window
        && window.Player != player
        && _seats.TryGetValue(player, out var seat)
        && seat.Status == PlayerStatus.Active;

    /// <summary>
    /// How many plays back the play <paramref name="player"/> is inspecting is now, or null. Null once that play leaves the
    /// reviewable plays, and for players who are no longer active (they can't inspect). Public: the UI shows everyone an indicator.
    /// </summary>
    public int? InspectingOf(int player)
    {
        var seat = _seats[player];
        if (seat.InspectingPlay is not { } index || seat.Status != PlayerStatus.Active)
        {
            return null;
        }

        var playsBack = _playCount - 1 - index;
        return playsBack >= 0 && playsBack < _options.ReviewablePlays ? playsBack : null;
    }

    /// <summary>How many plays back an open sneak play is, or null. For agents and assisted mode only.</summary>
    public int? OpenSneakPlaysBack =>
        Phase == TurnPhase.Finished
            ? null
            : _challengeWindows.Where(w => w.Before is not null).Select(w => (int?)(_playCount - 1 - w.PlayIndex)).Min();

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

        if (seat.Hand.Count < _options.SneakMinHandSize)
        {
            return (cards, false, $"You need at least {_options.SneakMinHandSize} cards in hand to sneak.");
        }

        if (cards.Count == seat.Hand.Count)
        {
            return (cards, false, "You can't go out with a sneak card.");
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

    private string? TryInspect(Seat seat, int playsBack)
    {
        if (playsBack < 0 || playsBack >= Math.Min(_options.ReviewablePlays, _playCount))
        {
            return $"You can only inspect one of the last {_options.ReviewablePlays} plays.";
        }

        var play = PlayHistory.ElementAt(_playCount - 1 - playsBack);
        seat.InspectingPlay = _playCount - 1 - playsBack; // absolute, so later plays don't shift it onto another stack
        Emit(new PlayInspected(seat.Id, playsBack, play.Cards));
        return null;
    }

    private string? TryStopInspecting(Seat seat)
    {
        if (seat.InspectingPlay is null)
        {
            return "You aren't inspecting a play.";
        }

        seat.InspectingPlay = null;
        Emit(new InspectingStopped(seat.Id));
        return null;
    }

    private string? TryChallenge(Seat challenger, int playsBack)
    {
        if (!_options.SneakCardsAllowed)
        {
            return "Sneak cards aren't used in this game.";
        }

        if (playsBack < 0 || playsBack >= _options.ReviewablePlays)
        {
            return $"You can only challenge one of the last {_options.ReviewablePlays} plays.";
        }

        if (WindowFor(playsBack) is not { } window)
        {
            return "That play can no longer be challenged.";
        }

        if (window.Player == challenger.Id)
        {
            return "You can't challenge your own play.";
        }

        _challengeWindows.Remove(window);
        if (window.Before is null)
        {
            var drawn = DrawPenalty(challenger, _options.WrongChallengePenaltyDraw);
            Emit(new WrongChallenge(challenger.Id, window.Player, drawn));
            return null;
        }

        var sneaker = _seats[window.Player];

        // Early catch: nothing else has happened, so undo the play exactly. (A sneak play can't go out.)
        if (window.Fresh)
        {
            Restore(window.Before, window.PlayIndex);
            var penalty = DrawPenalty(sneaker, _options.SneakCaughtPenaltyDraw);
            Emit(new SneakCaught(challenger.Id, sneaker.Id, window.Cards, penalty, Late: false));
            NextTurnActionAt = Now + _options.TurnReactionDelay;
            CountPass(sneaker); // the lost turn counts as a pass
            if (Result is null)
            {
                StartTurn(NextActive(sneaker.Id));
            }
            return null;
        }

        // Late catch: later turns stand. Take back what's still in the piles, draw, and lose a turn.
        var takenBack = TakeBack(window);
        var drawnLate = DrawPenalty(sneaker, _options.SneakCaughtPenaltyDraw);
        Emit(new SneakCaught(challenger.Id, sneaker.Id, takenBack, drawnLate, Late: true));
        if (CurrentPlayer == sneaker.Id && Phase == TurnPhase.AwaitingPlay)
        {
            NextTurnActionAt = Now + _options.TurnReactionDelay;
            StartTurn(NextActive(sneaker.Id));
        }
        else
        {
            sneaker.LosesNextTurn = true;
        }

        return null;
    }

    private IReadOnlyList<Card> TakeBack(ChallengeWindow window)
    {
        var seat = _seats[window.Player];
        var top = TopCard;
        var taken = new List<Card>();
        foreach (var card in window.Cards)
        {
            // The face-up card stays if it's the only card left on the discard pile.
            if ((_discard.Count > 1 && _discard.Remove(card)) || _drawPile.Remove(card) || _returnedCards.Remove(card))
            {
                AddToHand(seat, card);
                taken.Add(card);
            }
        }

        if (TopCard != top)
        {
            // The card beneath the stack is face up again.
            ChosenSuit = window.Before!.ChosenSuit;
            _lockOnPile = false;
        }

        return taken;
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

    private ChallengeWindow? WindowFor(int playsBack) =>
        _challengeWindows.FirstOrDefault(w => w.PlayIndex == _playCount - 1 - playsBack);

    private void OpenChallengeWindow(int player, IReadOnlyList<Card> cards, Snapshot? before)
    {
        _challengeWindows.Add(new ChallengeWindow(_playCount, player, cards.ToList(), before));
        _playCount++;
    }

    /// <summary>Called as each turn starts: other players' turns use up challenge windows.</summary>
    private void CountChallengeTurns(int player)
    {
        _challengeWindows.RemoveAll(w => w.OtherTurns >= _options.ChallengeTurns);
        foreach (var window in _challengeWindows.Where(w => w.Player != player))
        {
            window.OtherTurns++;
        }
    }

    /// <summary>After a successful action, plays from before it can no longer be undone exactly.</summary>
    private void AgeChallengeWindows(PlayerAction action, int playCountBefore)
    {
        foreach (var window in _challengeWindows.Where(w => w.PlayIndex < playCountBefore))
        {
            window.Fresh &= action switch
            {
                ArrangeHand or SetHandDisplay or InspectPlay or StopInspecting or ReviewPlays or StopReviewing => true,
                Announce => action.Player == window.Player,
                _ => false,
            };
        }
    }

    private Snapshot Capture() => new(
        _drawPile.ToList(),
        _discard.ToList(),
        _returnedCards.ToList(),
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
        _turnNumber,
        _challengeWindows.ToDictionary(w => w.PlayIndex, w => w.OtherTurns),
        _seats.Values.ToDictionary(s => s.Id, SeatSnapshot.Of));

    /// <summary>Puts the round back as it was before the play at <paramref name="playIndex"/>; the sneaking player gets their cards back.</summary>
    private void Restore(Snapshot s, int playIndex)
    {
        Replace(_drawPile, s.DrawPile);
        Replace(_discard, s.Discard);
        Replace(_returnedCards, s.ReturnedCards);
        Direction = s.Direction;
        CurrentPlayer = s.CurrentPlayer;
        Phase = s.Phase;
        ChosenSuit = s.ChosenSuit;
        _drewThisTurn = s.DrewThisTurn;
        _hadLegalPlayAtTurnStart = s.HadLegalPlayAtTurnStart;
        _pending = s.Pending?.ToList();
        _lockOnPile = s.LockOnPile;
        _wentOut = s.WentOut;
        _turnNumber = s.TurnNumber;
        Replace(_hoardingForfeits, s.HoardingForfeits);

        _challengeWindows.RemoveAll(w => w.PlayIndex >= playIndex || !s.WindowTurns.ContainsKey(w.PlayIndex));
        foreach (var window in _challengeWindows)
        {
            window.OtherTurns = s.WindowTurns[window.PlayIndex];
        }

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

    /// <summary>A play that can still be challenged. <c>Before</c> is set only for sneak plays.</summary>
    private sealed class ChallengeWindow(int playIndex, int player, IReadOnlyList<Card> cards, Snapshot? before)
    {
        public int PlayIndex { get; } = playIndex;

        public int Player { get; } = player;

        public IReadOnlyList<Card> Cards { get; } = cards;

        public Snapshot? Before { get; } = before;

        public int OtherTurns { get; set; }

        /// <summary>True while nothing has happened since the play that an exact undo would disturb.</summary>
        public bool Fresh { get; set; } = true;
    }

    private sealed record Snapshot(
        List<Card> DrawPile,
        List<Card> Discard,
        List<Card> ReturnedCards,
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
        int TurnNumber,
        Dictionary<int, int> WindowTurns,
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
        bool LosesNextTurn,
        int DisplayChoices,
        int DisplayTurnsUsed,
        int StackedTurnsSpent,
        int SplitTurnsSpent,
        int StackedChargedTurn,
        int SplitChargedTurn,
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
            seat.LosesNextTurn,
            seat.DisplayChoices,
            seat.DisplayTurnsUsed,
            seat.StackedTurnsSpent,
            seat.SplitTurnsSpent,
            seat.StackedChargedTurn,
            seat.SplitChargedTurn,
            seat.Display,
            seat.SplitStackCount);

        public void ApplyTo(Seat seat)
        {
            // Keep a player's own hand order if only its order changed since the play.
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
            seat.LosesNextTurn = LosesNextTurn;

            // A display chosen since the play stays; otherwise turns counted (or expiries) caused by the undone play are put back.
            if (seat.DisplayChoices == DisplayChoices)
            {
                seat.Display = Display;
                seat.SplitStackCount = SplitStackCount;
                seat.DisplayTurnsUsed = DisplayTurnsUsed;
                seat.StackedTurnsSpent = StackedTurnsSpent;
                seat.SplitTurnsSpent = SplitTurnsSpent;
                seat.StackedChargedTurn = StackedChargedTurn;
                seat.SplitChargedTurn = SplitChargedTurn;
            }
        }
    }
}
