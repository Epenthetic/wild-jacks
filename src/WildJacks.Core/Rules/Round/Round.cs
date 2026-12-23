using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>
/// One round: deal, turns, attacks, announcements and the end-of-round tally. State changes only through
/// <see cref="Apply"/> (player actions) and <see cref="Tick"/> (time passing).
/// Players are identified by game seat ids; <see cref="Players"/> lists the ones in this round, clockwise.
/// </summary>
/// <remarks>
/// Split by concern into partial files: Turns, Attacks, Limits (pass limit, hoarding, stalls),
/// Announcements (Last card, Lock, Slam), Sneak (sneak cards, inspecting, challenges), Review (looking back at the pile)
/// and Ending (tally and results).
/// </remarks>
public sealed partial class Round
{
    private readonly GameOptions _options;
    private readonly Random _rng;
    private readonly List<int> _order;
    private readonly Dictionary<int, Seat> _seats;
    private readonly List<Card> _drawPile; // index 0 is the next card drawn
    private readonly List<Card> _discard; // last element is the face-up card
    private readonly List<Card> _returnedCards = new(); // forfeited cards awaiting the next reshuffle (ADR 0029)
    private readonly List<GameEvent> _log = new();

    private Round(
        GameOptions options,
        IReadOnlyList<int> players,
        int dealer,
        int dealSize,
        IReadOnlyDictionary<int, List<Card>> hands,
        List<Card> drawPile,
        Card startingCard,
        Random rng)
    {
        if (players.Count < 2)
        {
            throw new ArgumentException("A round needs at least 2 players.", nameof(players));
        }

        if (!players.Contains(dealer))
        {
            throw new ArgumentException("The dealer must be one of the players.", nameof(dealer));
        }

        for (var n = 2; n <= players.Count; n++)
        {
            _ = options.HoardingLimit(n); // fail loudly if a limit is missing
        }

        _options = options;
        _rng = rng;
        _order = players.ToList();
        _seats = players.ToDictionary(p => p, p => new Seat(p, hands[p]));
        _drawPile = drawPile;
        _discard = new List<Card> { startingCard };
        Dealer = dealer;
        DealSize = dealSize;
        Direction = Direction.Clockwise;

        Emit(new RoundStarted(dealer, dealSize, startingCard));
        Begin(startingCard);
    }

    public int Dealer { get; }

    public int DealSize { get; }

    public Direction Direction { get; private set; }

    public int CurrentPlayer { get; private set; }

    public TurnPhase Phase { get; private set; }

    /// <summary>Round clock, advanced only by <see cref="Tick"/>. Used for callout windows.</summary>
    public TimeSpan Now { get; private set; }

    /// <summary>Suit picked for a wild face-up card. Null on a wild means any suit may be played (a starting Jack or Joker).</summary>
    public Suit? ChosenSuit { get; private set; }

    public Card TopCard => _discard[^1];

    public int DrawPileCount => _drawPile.Count;

    public bool HasDrawnThisTurn => _drewThisTurn;

    public IReadOnlyList<int> Players => _order;

    public IReadOnlyList<AttackEffect>? PendingAttack => _pending;

    public RoundResult? Result { get; private set; }

    /// <summary>Earliest time the current player may act, after the reaction delay that follows each play.</summary>
    public TimeSpan NextTurnActionAt { get; private set; }

    public IReadOnlyList<GameEvent> Log => _log;

    public IReadOnlyList<Card> HandOf(int player) => _seats[player].Hand;

    public PlayerStatus StatusOf(int player) => _seats[player].Status;

    private int ActiveCount => _seats.Values.Count(s => s.Status == PlayerStatus.Active);

    private bool PileHasCards => _drawPile.Count > 0 || _discard.Count > 1 || _returnedCards.Count > 0;

    /// <summary>Shuffles a full deck and deals <paramref name="dealSize"/> cards to each player, one at a time, clockwise from the dealer's left.</summary>
    public static Round Deal(GameOptions options, IReadOnlyList<int> players, int dealer, int dealSize, Random rng)
    {
        if (dealSize < 1 || (dealSize * players.Count) + 1 > Deck.Size)
        {
            throw new ArgumentOutOfRangeException(nameof(dealSize), "Not enough cards for that deal.");
        }

        var deck = Deck.Shuffled(Deck.CreateStandard(), rng);
        var hands = players.ToDictionary(p => p, _ => new List<Card>());
        var dealerIndex = players.ToList().IndexOf(dealer);
        for (var round = 0; round < dealSize; round++)
        {
            for (var i = 1; i <= players.Count; i++)
            {
                hands[players[(dealerIndex + i) % players.Count]].Add(deck[0]);
                deck.RemoveAt(0);
            }
        }

        var starting = deck[0];
        deck.RemoveAt(0);
        return new Round(options, players, dealer, dealSize, hands, deck, starting, rng);
    }

    /// <summary>Builds a round from an exact layout (tests, tutorials, replays). Players are the hand keys, in ascending (clockwise) order.</summary>
    public static Round FromLayout(
        GameOptions options,
        int dealer,
        IReadOnlyDictionary<int, IReadOnlyList<Card>> hands,
        IEnumerable<Card> drawPile,
        Card startingCard,
        Random? rng = null)
    {
        var players = hands.Keys.OrderBy(p => p).ToList();
        var copies = hands.ToDictionary(kv => kv.Key, kv => kv.Value.ToList());
        var dealSize = hands.Values.Max(h => h.Count);
        return new Round(options, players, dealer, dealSize, copies, drawPile.ToList(), startingCard, rng ?? new Random(0));
    }

    public ApplyResult Apply(PlayerAction action)
    {
        if (!_seats.TryGetValue(action.Player, out var seat))
        {
            return ApplyResult.Fail($"Player {action.Player} isn't in this round.");
        }

        if (Phase == TurnPhase.Finished)
        {
            return ApplyResult.Fail("The round is over.");
        }

        if (seat.Status != PlayerStatus.Active)
        {
            return ApplyResult.Fail("You're out of this round.");
        }

        var logStart = _log.Count;
        var playCountBefore = _playCount;
        var error = action switch
        {
            Challenge challenge => TryChallenge(seat, challenge.PlaysBack),
            InspectPlay inspect => TryInspect(seat, inspect.PlaysBack),
            StopInspecting => TryStopInspecting(seat),
            ReviewPlays => TryReview(seat),
            StopReviewing => TryStopReviewing(seat),
            Announce announce => TryAnnounce(seat, announce.Kind),
            CallOut callOut => TryCallOut(seat, callOut.Target),
            ArrangeHand arrange => TryArrangeHand(seat, arrange.Order),
            SetHandDisplay display => TrySetHandDisplay(seat, display.Display, display.SplitStackCount),
            _ when Phase == TurnPhase.Cooldown => "The round is over; only \"Lock\" can still be called.",
            _ when action.Player != CurrentPlayer => $"It's not player {action.Player}'s turn.",
            _ when Now < NextTurnActionAt => "Wait a moment: players can still react to the last play.",
            DrawCard => TryDraw(),
            PlayCards play when Phase == TurnPhase.AwaitingAnswer => TryAnswer(play),
            PlayCards play => TryPlay(play),
            EndTurn => TryEndTurn(),
            AcceptAttack => TryAccept(),
            _ => "Unknown action.",
        };

        if (error is null)
        {
            AgeChallengeWindows(action, playCountBefore);
        }

        return error is null
            ? new ApplyResult(true, null, _log.Skip(logStart).ToList())
            : ApplyResult.Fail(error);
    }

    /// <summary>Advances the round clock. Closes the between-rounds window when it runs out.</summary>
    public ApplyResult Tick(TimeSpan elapsed)
    {
        if (elapsed < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsed), "Time can't go backwards.");
        }

        var logStart = _log.Count;
        Now += elapsed;
        if (Phase == TurnPhase.Cooldown && Now >= _wentOut!.Deadline)
        {
            EndRound(_wentOut.Player, RoundEndReason.WentOut, extraPenalty: 0);
        }

        return new ApplyResult(true, null, _log.Skip(logStart).ToList());
    }

    // ---------------------------------------------------------------- shared helpers

    private bool DrawOne(Seat seat, bool forced)
    {
        if (_drawPile.Count == 0)
        {
            if (_discard.Count <= 1 && _returnedCards.Count == 0)
            {
                return false;
            }

            // Only the cards beneath the face-up card are reshuffled.
            var top = _discard[^1];
            var reshuffled = Deck.Shuffled(_discard.Take(_discard.Count - 1).Concat(_returnedCards), _rng);
            _returnedCards.Clear();
            _discard.Clear();
            _discard.Add(top);
            _drawPile.AddRange(reshuffled);
            Emit(new DiscardReshuffled(reshuffled.Count));
        }

        var card = _drawPile[0];
        _drawPile.RemoveAt(0);
        AddToHand(seat, card);
        Emit(new CardDrawn(seat.Id, card, forced));
        return true;
    }

    private static void AddToHand(Seat seat, Card card)
    {
        seat.Hand.Add(card);
        seat.DeclaredLastCard = false;
        seat.ExposedSince = null;
    }

    private static string? CheckOwned(Seat seat, IReadOnlyList<Card> cards)
    {
        if (cards.Distinct().Count() != cards.Count)
        {
            return "The same card can't be played twice.";
        }

        return cards.All(seat.Hand.Contains) ? null : "You don't hold that card.";
    }

    private void Reverse()
    {
        Direction = Direction == Direction.Clockwise ? Direction.Counterclockwise : Direction.Clockwise;
        Emit(new DirectionChanged(Direction));
    }

    /// <summary>The next player still in the round, in the current direction.</summary>
    private int NextActive(int from)
    {
        var index = _order.IndexOf(from);
        var n = _order.Count;
        for (var step = 1; step <= n; step++)
        {
            var id = _order[(((index + (step * (int)Direction)) % n) + n) % n];
            if (_seats[id].Status == PlayerStatus.Active)
            {
                return id;
            }
        }

        return from;
    }

    /// <summary>Like <see cref="NextActive"/>, but stacked attacks never land on the attacker.</summary>
    private void Emit(GameEvent e) => _log.Add(e);

    private sealed class Seat(int id, List<Card> hand)
    {
        public int Id { get; } = id;

        public List<Card> Hand { get; } = hand;

        public PlayerStatus Status { get; set; } = PlayerStatus.Active;

        public int ChosenPasses { get; set; }

        public int ForcedPasses { get; set; }

        public int StallSkips { get; set; }

        public bool ReceivedAttackDraw { get; set; }

        public HoardingWatch? Hoarding { get; set; }

        public bool DeclaredLastCard { get; set; }

        /// <summary>When the player reached one card without announcing it; null when they can't be called out.</summary>
        public TimeSpan? ExposedSince { get; set; }

        public int PointsLost { get; set; }

        public HandDisplay Display { get; set; } = HandDisplay.Standard;

        public int SplitStackCount { get; set; }

        /// <summary>Own turns in a row the current Stacked or Split display has been in use.</summary>
        public int DisplayTurnsUsed { get; set; }

        /// <summary>Own turns this round with Stacked in use, against its per-round budget.</summary>
        public int StackedTurnsSpent { get; set; }

        /// <summary>Own turns this round with Split in use, against its per-round budget.</summary>
        public int SplitTurnsSpent { get; set; }

        /// <summary>The turn number last charged to the Stacked budget, so a turn is never charged twice.</summary>
        public int StackedChargedTurn { get; set; } = -1;

        /// <summary>The turn number last charged to the Split budget.</summary>
        public int SplitChargedTurn { get; set; } = -1;

        /// <summary>
        /// The play being inspected, as its absolute index in the round's plays (not plays back, which shifts as new plays
        /// are made); null when not inspecting. Read it through <see cref="Round.InspectingOf"/>.
        /// </summary>
        public int? InspectingPlay { get; set; }

        /// <summary>Looking back at the pile (the reviewable plays). Read it through <see cref="Round.IsReviewing"/>.</summary>
        public bool Reviewing { get; set; }

        /// <summary>Caught sneaking after later turns were taken: the next turn is skipped.</summary>
        public bool LosesNextTurn { get; set; }

        /// <summary>Every display choice this round, Standard included.</summary>
        public int DisplayChoices { get; set; }
    }

    private sealed class HoardingWatch(int handCap, int turns)
    {
        public HoardingWatch Copy() => new(HandCap, TurnsLeft) { CardsPlayed = CardsPlayed };

        public int HandCap { get; } = handCap;

        public int TurnsLeft { get; set; } = turns;

        public int CardsPlayed { get; set; }
    }
}
