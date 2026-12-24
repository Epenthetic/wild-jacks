using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>Turn flow: the starting card, drawing, playing and stacking, and moving to the next player.</summary>
public sealed partial class Round
{
    private bool _drewThisTurn;
    private bool _hadLegalPlayAtTurnStart;

    /// <summary>True if <paramref name="card"/> could be played alone on the current face-up card.</summary>
    public bool IsLegalSingle(Card card)
    {
        if (card.IsWild)
        {
            return true;
        }

        if (TopCard.IsWild)
        {
            return ChosenSuit is null || card.Suit == ChosenSuit;
        }

        return card.Suit == TopCard.Suit || card.Rank == TopCard.Rank;
    }

    public bool HasLegalPlay(int player) => _seats[player].Hand.Any(IsLegalSingle);

    /// <summary>Checks a stack without playing it: null if legal, otherwise the reason.</summary>
    public string? CheckStack(IReadOnlyList<Card> cards)
    {
        if (cards.Count == 0)
        {
            return "Play at least one card.";
        }

        if (!IsLegalSingle(cards[0]))
        {
            return "The first card must match the face-up card's suit or number.";
        }

        for (var i = 1; i < cards.Count; i++)
        {
            if (!Chains(cards[i - 1], cards[i]))
            {
                return "Stacked cards must all be the same number or symbol.";
            }
        }

        return null;
    }

    /// <summary>True if <paramref name="card"/> may follow <paramref name="previous"/> in a stack.</summary>
    private bool Chains(Card previous, Card card) =>
        card.Rank == previous.Rank
        || (_options.AllowMixedPowerStacks && (MixesWithJoker(previous, card) || MixesWithJoker(card, previous)))
        || (_options.AllowSevenEightNineStacks && MixesSevenEightNine(previous, card));

    /// <summary>The power-card mix allowed in stacks (RULES.md).</summary>
    private static bool MixesWithJoker(Card joker, Card other) => joker.IsJoker && other.Rank is Rank.Seven or Rank.Eight;

    /// <summary>7s and 8s in any order, and 9s ending an attack stack (RULES.md "Stacking power cards"). 9s never lead into anything else.</summary>
    private static bool MixesSevenEightNine(Card previous, Card card) =>
        ((previous.Rank is Rank.Seven or Rank.Eight) && (card.Rank is Rank.Seven or Rank.Eight))
        || ((previous.Rank is Rank.Seven or Rank.Eight or Rank.Joker) && card.Rank == Rank.Nine);

    /// <summary>
    /// How many 9s end an attack stack (RULES.md "Stacking power cards"): 0 when the stack has no 9s or is only 9s. Only
    /// meaningful for a stack that passed <see cref="CheckStack"/>.
    /// </summary>
    public static int EndingNines(IReadOnlyList<Card> cards)
    {
        var nines = 0;
        for (var i = cards.Count - 1; i >= 0 && cards[i].Rank == Rank.Nine; i--)
        {
            nines++;
        }

        return nines == cards.Count ? 0 : nines;
    }

    /// <summary>
    /// True if a stack uses the 7/8/9 mixes (RULES.md "Stacking power cards"): a 7 next to an 8, or 9s ending an attack
    /// stack. Those stacks are only legal with <see cref="GameOptions.AllowSevenEightNineStacks"/>. Only meaningful for a
    /// stack that passed <see cref="CheckStack"/>; for agents and smoke-test reports.
    /// </summary>
    public static bool IsSevenEightNineMix(IReadOnlyList<Card> cards)
    {
        if (EndingNines(cards) > 0)
        {
            return true;
        }

        for (var i = 1; i < cards.Count; i++)
        {
            if ((cards[i - 1].Rank, cards[i].Rank) is (Rank.Seven, Rank.Eight) or (Rank.Eight, Rank.Seven))
            {
                return true;
            }
        }

        return false;
    }

    private void Begin(Card starting)
    {
        // The starting card's action hits the first player, who must accept it.
        var first = NextActive(Dealer);
        switch (starting.Rank)
        {
            case Rank.Nine:
                Reverse();
                StartTurn(NextActive(first)); // counterclockwise from the first player: the dealer
                break;
            case Rank.Seven:
            case Rank.Eight:
            case Rank.Joker:
                ApplyEffects(new[] { EffectOf(starting, first)! });
                StartTurn(NextActive(first));
                break;
            default:
                StartTurn(first);
                break;
        }
    }

    private string? TryDraw()
    {
        if (Phase != TurnPhase.AwaitingPlay)
        {
            return "Accept or answer the attack first.";
        }

        if (_drewThisTurn)
        {
            return "You can only draw one card per turn.";
        }

        if (!PileHasCards)
        {
            return "There are no cards left to draw.";
        }

        var seat = _seats[CurrentPlayer];
        if (IsCappedByHoarding(seat))
        {
            return "You can't draw more cards until you've played some.";
        }

        CheckHoardingOnDraw(seat);
        DrawOne(seat, forced: false);
        _drewThisTurn = true;
        return null;
    }

    private string? TryPlay(PlayCards play)
    {
        var seat = _seats[play.Player];
        var error = (play.Cards.Count == 0 ? "Play at least one card." : null)
            ?? CheckOwned(seat, play.Cards);
        if (error is not null)
        {
            return error;
        }

        var (real, sneaked, stackError) = SplitSneakCards(seat, play.Cards);
        error = stackError ?? CheckSuitChoice(play.Cards[^1], play.ChosenSuit);
        if (error is not null)
        {
            return error;
        }

        var before = sneaked ? Capture() : null; // a caught sneak puts everything back

        if (play.Announce.HasFlag(Announcement.LastCard))
        {
            DeclareLastCard(seat, cardsAboutToPlay: play.Cards.Count);
        }

        PutOnPile(seat, play.Cards, play.ChosenSuit, isAnswer: false, before);
        if (play.Announce.HasFlag(Announcement.Lock) && ClaimLockWithPlay(seat, BuildEffects(seat.Id, real)))
        {
            return null;
        }

        FinishOwnTurn(seat, countsTowardHoarding: true);
        ResolvePlay(seat, real); // sneak cards have no power
        return null;
    }

    private string? TryEndTurn()
    {
        if (Phase != TurnPhase.AwaitingPlay)
        {
            return "Accept or answer the attack first.";
        }

        if (!_drewThisTurn)
        {
            return "Draw a card or play before ending your turn.";
        }

        var seat = _seats[CurrentPlayer];
        CountPass(seat);
        FinishOwnTurn(seat, countsTowardHoarding: _hadLegalPlayAtTurnStart);
        if (Result is null)
        {
            StartTurn(NextActive(seat.Id));
        }

        return null;
    }

    private void ResolvePlay(Seat seat, IReadOnlyList<Card> cards)
    {
        if (Result is not null)
        {
            return;
        }

        var wentOut = seat.Hand.Count == 0 && seat.Status == PlayerStatus.Active; // a forfeited hand is emptied too

        if (cards[0].Rank == Rank.Nine)
        {
            foreach (var _ in cards)
            {
                Reverse();
            }

            if (wentOut)
            {
                GoOut(seat);
                return;
            }

            // An even number of reverses comes back to the player; in a 2-player game every 9 does.
            var again = seat.Status == PlayerStatus.Active && (ActiveCount == 2 || cards.Count % 2 == 0);
            StartTurn(again ? seat.Id : NextActive(seat.Id));
            return;
        }

        var effects = BuildEffects(seat.Id, cards);
        var endingNines = EndingNines(cards);
        if (endingNines > 0)
        {
            ResolveEndingNines(seat, effects, endingNines, wentOut);
            return;
        }

        if (wentOut)
        {
            ApplyEffects(effects); // going out on a power card: it still hits, and can't be answered
            if (seat.Hand.Count == 0)
            {
                GoOut(seat);
            }
            else
            {
                StartTurn(NextActive(effects[^1].Target)); // their own stack made them draw: not out after all
            }
        }
        else if (effects.Count == 0)
        {
            StartTurn(NextActive(seat.Id));
        }
        else
        {
            BeginAttack(seat.Id, effects);
        }
    }

    /// <summary>
    /// An attack stack ending in 9s (RULES.md "Stacking power cards"): the 9s cover the last card, so every effect happens at
    /// once and nothing can be answered. Effects follow the old direction; then each 9 reverses it, and an odd number hands
    /// the turn to the last player hit (with 2 players, back to the attacker). An even number plays on as if there were no 9s.
    /// </summary>
    private void ResolveEndingNines(Seat seat, List<AttackEffect> effects, int nines, bool wentOut)
    {
        ApplyEffects(effects);
        for (var i = 0; i < nines; i++)
        {
            Reverse();
        }

        if (wentOut && seat.Hand.Count == 0)
        {
            GoOut(seat);
            return;
        }

        var last = effects[^1].Target;
        int next;
        if (nines % 2 == 0)
        {
            next = NextActive(last);
        }
        else if (ActiveCount == 2)
        {
            next = seat.Status == PlayerStatus.Active ? seat.Id : NextActive(last);
        }
        else
        {
            next = _seats[last].Status == PlayerStatus.Active ? last : NextActive(last);
        }

        StartTurn(next);
    }

    private void StartTurn(int player)
    {
        while (Result is null)
        {
            var seat = _seats[player];
            if (seat.LosesNextTurn)
            {
                seat.LosesNextTurn = false;
                Emit(new PlayerSkipped(player, SkipReason.CaughtSneaking));
                player = NextActive(player);
                continue;
            }

            CurrentPlayer = player;
            Phase = TurnPhase.AwaitingPlay;
            _drewThisTurn = false;
            _hadLegalPlayAtTurnStart = HasLegalPlay(player);
            Emit(new TurnStarted(player));
            _turnNumber++;
            CountChallengeTurns(player);
            CountDisplayTurn(seat);

            if (_hadLegalPlayAtTurnStart || (PileHasCards && !IsCappedByHoarding(seat)))
            {
                return;
            }

            if (!SkipStuckPlayer(seat))
            {
                return;
            }

            player = NextActive(player);
        }
    }

    private static string? CheckSuitChoice(Card last, Suit? chosen)
    {
        if (last.IsWild && chosen is null)
        {
            return "Pick a suit for the wild card.";
        }

        if (!last.IsWild && chosen is not null)
        {
            return "A suit can only be picked when the last card is a Jack or Joker.";
        }

        return null;
    }

    private void PutOnPile(Seat seat, IReadOnlyList<Card> cards, Suit? chosen, bool isAnswer, Snapshot? before = null)
    {
        OpenChallengeWindow(seat.Id, cards, before);
        foreach (var card in cards)
        {
            seat.Hand.Remove(card);
            _discard.Add(card);
        }

        ChosenSuit = cards[^1].IsWild ? chosen : null;
        Emit(new CardsPlayed(seat.Id, cards.ToList(), ChosenSuit, isAnswer));

        _lockOnPile = IsLockAtTop();
        NextTurnActionAt = Now + _options.TurnReactionDelay;
        seat.ExposedSince = seat.Hand.Count == 1 && !seat.DeclaredLastCard ? Now : null;
        OnCardsPlayed(seat, cards.Count);
    }
}
