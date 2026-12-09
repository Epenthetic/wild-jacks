using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>
/// One round: deal, turns, attacks, and the end-of-round tally. State changes only through <see cref="Apply"/>.
/// Players are identified by game seat ids; <see cref="Players"/> lists the ones in this round, clockwise.
/// </summary>
public sealed class Round
{
    private readonly GameOptions _options;
    private readonly Random _rng;
    private readonly List<int> _order;
    private readonly Dictionary<int, Seat> _seats;
    private readonly List<Card> _drawPile; // index 0 is the next card drawn
    private readonly List<Card> _discard; // last element is the face-up card
    private readonly List<GameEvent> _log = new();
    private readonly List<int> _hoardingForfeits = new();

    private List<AttackEffect>? _pending;
    private bool _drewThisTurn;
    private bool _hadLegalPlayAtTurnStart;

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

    /// <summary>Suit picked for a wild face-up card. Null on a wild means any suit may be played (a starting Jack or Joker).</summary>
    public Suit? ChosenSuit { get; private set; }

    public Card TopCard => _discard[^1];

    public int DrawPileCount => _drawPile.Count;

    public bool HasDrawnThisTurn => _drewThisTurn;

    public IReadOnlyList<int> Players => _order;

    public IReadOnlyList<AttackEffect>? PendingAttack => _pending;

    public RoundResult? Result { get; private set; }

    public IReadOnlyList<GameEvent> Log => _log;

    public IReadOnlyList<Card> HandOf(int player) => _seats[player].Hand;

    public PlayerStatus StatusOf(int player) => _seats[player].Status;

    private int ActiveCount => _seats.Values.Count(s => s.Status == PlayerStatus.Active);

    private bool PileHasCards => _drawPile.Count > 0 || _discard.Count > 1;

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

    public ApplyResult Apply(PlayerAction action)
    {
        if (Phase == TurnPhase.Finished)
        {
            return ApplyResult.Fail("The round is over.");
        }

        if (action.Player != CurrentPlayer)
        {
            return ApplyResult.Fail($"It's not player {action.Player}'s turn.");
        }

        var logStart = _log.Count;
        var error = action switch
        {
            DrawCard => TryDraw(),
            PlayCards play when Phase == TurnPhase.AwaitingAnswer => TryAnswer(play),
            PlayCards play => TryPlay(play),
            EndTurn => TryEndTurn(),
            AcceptAttack => TryAccept(),
            _ => "Unknown action.",
        };

        return error is null
            ? new ApplyResult(true, null, _log.Skip(logStart).ToList())
            : ApplyResult.Fail(error);
    }

    // ---------------------------------------------------------------- start of round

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
                var effect = EffectOf(starting, first)!;
                ApplyEffects(new[] { effect });
                StartTurn(NextActive(first));
                break;
            default:
                StartTurn(first);
                break;
        }
    }

    // ---------------------------------------------------------------- actions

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

        // Only an intentional draw (holding a legal play) can start a hoarding warning, and never after attack draws.
        if (seat.Hoarding is null
            && !seat.ReceivedAttackDraw
            && HasLegalPlay(seat.Id)
            && seat.Hand.Count >= _options.HoardingLimit(ActiveCount))
        {
            seat.Hoarding = new HoardingWatch(seat.Hand.Count + 1, _options.HoardingWarningTurns);
            Emit(new HoardingWarningIssued(seat.Id, _options.HoardingWarningTurns, _options.HoardingCardsToPlay));
        }

        DrawOne(seat, forced: false);
        _drewThisTurn = true;
        return null;
    }

    private string? TryPlay(PlayCards play)
    {
        if (play.Cards.Count == 0)
        {
            return "Play at least one card.";
        }

        var seat = _seats[play.Player];
        var error = CheckOwned(seat, play.Cards) ?? CheckStack(play.Cards) ?? CheckSuitChoice(play.Cards[^1], play.ChosenSuit);
        if (error is not null)
        {
            return error;
        }

        PutOnPile(seat, play.Cards, play.ChosenSuit, isAnswer: false);
        FinishOwnTurn(seat, countsTowardHoarding: true);
        ResolvePlay(seat, play.Cards);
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
        if (_hadLegalPlayAtTurnStart)
        {
            seat.ChosenPasses++;
            if (seat.ChosenPasses > _options.PassLimit)
            {
                Forfeit(seat, ForfeitReason.PassLimit);
            }
        }
        else
        {
            seat.ForcedPasses++;
        }

        FinishOwnTurn(seat, countsTowardHoarding: _hadLegalPlayAtTurnStart);
        if (Result is null)
        {
            StartTurn(NextActive(seat.Id));
        }

        return null;
    }

    private string? TryAccept()
    {
        if (Phase != TurnPhase.AwaitingAnswer || _pending is null)
        {
            return "There's no attack to accept.";
        }

        var effects = _pending;
        _pending = null;
        ApplyEffects(effects);
        StartTurn(NextActive(effects[^1].Target));
        return null;
    }

    private string? TryAnswer(PlayCards play)
    {
        if (play.Cards.Count != 1)
        {
            return "An answer must be a single card.";
        }

        var seat = _seats[play.Player];
        var card = play.Cards[0];
        var last = _pending![^1];
        var error = CheckOwned(seat, play.Cards);
        if (error is null && card.Rank == Rank.Jack)
        {
            error = "A Jack can't be used to answer.";
        }
        else if (error is null && last.Kind == AttackKind.Draw)
        {
            if (card.Rank == Rank.Seven)
            {
                if (TopCard.IsJoker && card.Suit != ChosenSuit)
                {
                    error = "A 7 played on a Joker must match the chosen suit.";
                }
            }
            else if (!card.IsJoker)
            {
                error = "A Draw can only be answered with a 7 or a Joker.";
            }
        }
        else if (error is null && card.Rank != Rank.Eight)
        {
            error = "A Skip can only be answered with an 8.";
        }

        error ??= CheckSuitChoice(card, play.ChosenSuit);
        if (error is not null)
        {
            return error;
        }

        var previous = _pending;
        _pending = null;
        PutOnPile(seat, play.Cards, play.ChosenSuit, isAnswer: true);

        var earlier = previous.Take(previous.Count - 1).ToList();
        var target = NextActive(seat.Id);
        AttackEffect next;
        if (last.Kind == AttackKind.Draw)
        {
            // The whole draw moves on; earlier targets draw nothing but have still lost their turns.
            var total = previous.Where(e => e.Kind == AttackKind.Draw).Sum(e => e.DrawCount) + (card.IsJoker ? 5 : 2);
            foreach (var e in earlier)
            {
                Emit(new PlayerSkipped(e.Target, SkipReason.PassedOverByAnswer));
            }

            next = new AttackEffect(target, AttackKind.Draw, total);
        }
        else
        {
            // Skips don't add up: earlier effects happen, and one more player is skipped.
            ApplyEffects(earlier);
            next = new AttackEffect(target, AttackKind.Skip, 0);
        }

        FinishOwnTurn(seat, countsTowardHoarding: true);
        if (seat.Hand.Count == 0)
        {
            ApplyEffects(new[] { next }); // going out: the effect can't be answered
            Win(seat.Id);
            return null;
        }

        if (Result is null)
        {
            BeginAttack(new List<AttackEffect> { next });
        }

        return null;
    }

    // ---------------------------------------------------------------- resolution

    private void ResolvePlay(Seat seat, IReadOnlyList<Card> cards)
    {
        if (Result is not null)
        {
            return;
        }

        var wentOut = seat.Hand.Count == 0;

        if (cards[0].Rank == Rank.Nine)
        {
            foreach (var _ in cards)
            {
                Reverse();
            }

            if (wentOut)
            {
                Win(seat.Id);
                return;
            }

            // An even number of reverses comes back to the player; in a 2-player game every 9 does.
            var again = seat.Status == PlayerStatus.Active && (ActiveCount == 2 || cards.Count % 2 == 0);
            StartTurn(again ? seat.Id : NextActive(seat.Id));
            return;
        }

        var effects = new List<AttackEffect>();
        var cursor = seat.Id;
        foreach (var card in cards)
        {
            var target = NextOpponent(cursor, seat.Id);
            var effect = EffectOf(card, target);
            if (effect is not null)
            {
                effects.Add(effect);
                cursor = target;
            }
        }

        if (effects.Count == 0)
        {
            if (wentOut)
            {
                Win(seat.Id);
            }
            else
            {
                StartTurn(NextActive(seat.Id));
            }

            return;
        }

        if (wentOut)
        {
            ApplyEffects(effects); // going out on a power card: it still hits, and can't be answered
            Win(seat.Id);
            return;
        }

        BeginAttack(effects);
    }

    private void BeginAttack(List<AttackEffect> effects)
    {
        _pending = effects;
        Phase = TurnPhase.AwaitingAnswer;
        CurrentPlayer = effects[^1].Target; // only the last player affected can answer
        var last = effects[^1];
        Emit(new AttackPending(last.Target, last.Kind, last.DrawCount));
    }

    private void ApplyEffects(IEnumerable<AttackEffect> effects)
    {
        foreach (var effect in effects)
        {
            var seat = _seats[effect.Target];
            if (seat.Status != PlayerStatus.Active)
            {
                continue;
            }

            if (effect.Kind == AttackKind.Skip)
            {
                Emit(new PlayerSkipped(seat.Id, SkipReason.SkipCard));
                continue;
            }

            for (var i = 0; i < effect.DrawCount; i++)
            {
                if (!DrawOne(seat, forced: true))
                {
                    break;
                }
            }

            seat.ReceivedAttackDraw = true;
            Emit(new PlayerSkipped(seat.Id, SkipReason.DrewFromAttack));
        }
    }

    private void StartTurn(int player)
    {
        while (Result is null)
        {
            var seat = _seats[player];
            CurrentPlayer = player;
            Phase = TurnPhase.AwaitingPlay;
            _drewThisTurn = false;
            _hadLegalPlayAtTurnStart = HasLegalPlay(player);
            Emit(new TurnStarted(player));

            if (_hadLegalPlayAtTurnStart || (PileHasCards && !IsCappedByHoarding(seat)))
            {
                return;
            }

            if (!PileHasCards)
            {
                // Nothing to play and nothing to draw.
                seat.StallSkips++;
                Emit(new PlayerSkipped(player, SkipReason.Stalled));
                if (seat.StallSkips >= _options.StallSkipsToCancelRound)
                {
                    Cancel();
                    return;
                }
            }
            else
            {
                // Hoarding cap stops them drawing, and they have no legal play: a forced pass.
                seat.ForcedPasses++;
                Emit(new PlayerSkipped(player, SkipReason.NoLegalPlay));
            }

            player = NextActive(player);
        }
    }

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

    private void Forfeit(Seat seat, ForfeitReason reason)
    {
        seat.Status = PlayerStatus.Forfeited;
        seat.Hoarding = null;
        seat.PointsLost = seat.Hand.Sum(c => c.Points) + (seat.Hand.Count * _options.ForfeitPenaltyPerCard);
        if (reason == ForfeitReason.Hoarding)
        {
            _hoardingForfeits.Add(seat.Id);
        }

        Emit(new PlayerForfeited(seat.Id, reason, seat.PointsLost));

        if (ActiveCount == 1)
        {
            Win(_seats.Values.Single(s => s.Status == PlayerStatus.Active).Id);
        }
    }

    private void Win(int winner)
    {
        foreach (var seat in _seats.Values.Where(s => s.Status == PlayerStatus.Active && s.Id != winner))
        {
            seat.PointsLost = seat.Hand.Sum(c => c.Points);
        }

        Finish(new RoundResult(RoundOutcome.Won, winner, PointsLostByPlayer(), _hoardingForfeits.ToList()));
    }

    private void Cancel()
    {
        // Players still in the round lose nothing; anyone who already forfeited keeps their loss.
        foreach (var seat in _seats.Values.Where(s => s.Status == PlayerStatus.Active))
        {
            seat.PointsLost = 0;
        }

        Finish(new RoundResult(RoundOutcome.Cancelled, null, PointsLostByPlayer(), _hoardingForfeits.ToList()));
    }

    private void Finish(RoundResult result)
    {
        _pending = null;
        Phase = TurnPhase.Finished;
        Result = result;
        Emit(new RoundEnded(result));
    }

    private Dictionary<int, int> PointsLostByPlayer() => _seats.Values.ToDictionary(s => s.Id, s => s.PointsLost);

    // ---------------------------------------------------------------- helpers

    private static AttackEffect? EffectOf(Card card, int target) => card.Rank switch
    {
        Rank.Seven => new AttackEffect(target, AttackKind.Draw, 2),
        Rank.Eight => new AttackEffect(target, AttackKind.Skip, 0),
        Rank.Joker => new AttackEffect(target, AttackKind.Draw, 5),
        _ => null,
    };

    private string? CheckOwned(Seat seat, IReadOnlyList<Card> cards)
    {
        if (cards.Distinct().Count() != cards.Count)
        {
            return "The same card can't be played twice.";
        }

        return cards.All(seat.Hand.Contains) ? null : "You don't hold that card.";
    }

    private string? CheckStack(IReadOnlyList<Card> cards)
    {
        if (!IsLegalSingle(cards[0]))
        {
            return "The first card must match the face-up card's suit or number.";
        }

        for (var i = 1; i < cards.Count; i++)
        {
            var previous = cards[i - 1];
            var card = cards[i];
            if (card.Rank == previous.Rank)
            {
                continue;
            }

            var mixable = _options.AllowMixedPowerStacks
                && previous.Rank is Rank.Seven or Rank.Eight
                && card.Rank is Rank.Seven or Rank.Eight
                && card.Suit == previous.Suit;
            if (!mixable)
            {
                return "Stacked cards must all be the same number or symbol.";
            }
        }

        return null;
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

    private void PutOnPile(Seat seat, IReadOnlyList<Card> cards, Suit? chosen, bool isAnswer)
    {
        foreach (var card in cards)
        {
            seat.Hand.Remove(card);
            _discard.Add(card);
        }

        ChosenSuit = cards[^1].IsWild ? chosen : null;
        Emit(new CardsPlayed(seat.Id, cards.ToList(), ChosenSuit, isAnswer));

        seat.ChosenPasses = 0;
        seat.ForcedPasses = 0;
        if (seat.Hoarding is not null)
        {
            seat.Hoarding.CardsPlayed += cards.Count;
            if (seat.Hoarding.CardsPlayed >= _options.HoardingCardsToPlay)
            {
                seat.Hoarding = null;
                Emit(new HoardingWarningCleared(seat.Id));
            }
        }
    }

    private bool DrawOne(Seat seat, bool forced)
    {
        if (_drawPile.Count == 0)
        {
            if (_discard.Count <= 1)
            {
                return false;
            }

            // Only the cards beneath the face-up card are reshuffled.
            var top = _discard[^1];
            var reshuffled = Deck.Shuffled(_discard.Take(_discard.Count - 1), _rng);
            _discard.Clear();
            _discard.Add(top);
            _drawPile.AddRange(reshuffled);
            Emit(new DiscardReshuffled(reshuffled.Count));
        }

        var card = _drawPile[0];
        _drawPile.RemoveAt(0);
        seat.Hand.Add(card);
        Emit(new CardDrawn(seat.Id, card, forced));
        return true;
    }

    private bool IsCappedByHoarding(Seat seat) => seat.Hoarding is not null && seat.Hand.Count >= seat.Hoarding.HandCap;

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
    private int NextOpponent(int from, int attacker)
    {
        var next = NextActive(from);
        return next == attacker ? NextActive(next) : next;
    }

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

        public int PointsLost { get; set; }
    }

    private sealed class HoardingWatch(int handCap, int turns)
    {
        public int HandCap { get; } = handCap;

        public int TurnsLeft { get; set; } = turns;

        public int CardsPlayed { get; set; }
    }
}
