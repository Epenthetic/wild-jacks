using WildJacks.Core.AI;
using WildJacks.Core.Cards;
using WildJacks.Core.Rules;

namespace WildJacks.Core.Play;

/// <summary>One step of the practice round: something to read, or one action for the player to take.</summary>
/// <param name="Text">What the player reads.</param>
/// <param name="Ready">When the step starts; until then the previous step is over and the table plays on.</param>
/// <param name="Expected">The action that completes the step, or null for a step the player only reads.</param>
/// <param name="Nudge">Shown when the player tries something else.</param>
/// <param name="HoldsTable">The clock and the computer players wait while this step is current.</param>
public sealed record LessonStep(string Text, Func<Round, bool> Ready, PlayerAction? Expected = null, string Nudge = "", bool HoldsTable = false);

/// <summary>
/// The guided practice round (ADR 0046): a fixed deal for three players with scripted opponents, and steps that each accept
/// one action, so the round always unfolds the way the text describes. Pass one to <see cref="LocalTable"/>; it's used once.
/// The player is seat 0 and goes first. What the steps teach must agree with RULES.md.
/// </summary>
public sealed class Lesson
{
    public const int Players = 3;
    public const int Student = 0;

    private static readonly string[] Hands =
    {
        "3H 8S 4S 4D 7S QH",
        "8H KC 2D 6D KD 5C",
        "8C 2C 7D 10S QD AH",
    };

    private const string Start = "5H";
    private const string FirstDraw = "JH";

    private readonly IReadOnlyList<LessonStep> _steps = Steps();
    private int _index;

    /// <summary>The step to show now, or null while the other players move and once the lesson is over.</summary>
    public LessonStep? Current { get; private set; }

    public bool Finished => _index >= _steps.Count;

    /// <summary>The cards the current step asks for, in play order.</summary>
    public IReadOnlyList<Card> CardsToPlay => Current?.Expected is PlayCards play ? play.Cards : Array.Empty<Card>();

    /// <summary>The fixed deal. Cards nobody holds fill the draw pile, so all 54 are in play.</summary>
    internal static Round Deal(GameOptions options, Random rng)
    {
        var hands = Hands.Select((h, i) => (Seat: i, Cards: Cards(h))).ToDictionary(x => x.Seat, x => x.Cards);
        var start = Card.Parse(Start);
        var first = Card.Parse(FirstDraw);
        var used = hands.Values.SelectMany(h => h).Append(start).Append(first).ToHashSet();
        var drawPile = Deck.CreateStandard().Where(c => !used.Contains(c)).Prepend(first);
        return Round.FromLayout(options, dealer: Players - 1, hands, drawPile, start, rng);
    }

    internal static IAgent Opponent(int seat) => new ScriptedAgent(seat == 1
        ? new[] { Play(1, "8H"), Play(1, "KC"), Play(1, "2D"), Play(1, "6D") }
        : new[] { Play(2, "8C"), Play(2, "2C"), Play(2, "7D"), Play(2, "10S"), Play(2, "QD") with { Announce = Announcement.LastCard } });

    /// <summary>Moves on to the next step once the round has reached it.</summary>
    internal void Update(Round round)
    {
        if (Current is null && !Finished && _steps[_index].Ready(round))
        {
            Current = _steps[_index];
        }
    }

    /// <summary>Why the lesson doesn't want this action now, or null when it's fine. Rearranging the hand and looking back at the pile are always fine.</summary>
    internal string? Refuse(PlayerAction action) => action switch
    {
        ArrangeHand or SetHandDisplay or ReviewPlays or StopReviewing => null,
        _ when Current is null => "Watch the other players for a moment.",
        _ when Current.Expected is null => "Read the note first, then continue.",
        _ => Completes(action) ? null : Current.Nudge,
    };

    /// <summary>Called after an action succeeded.</summary>
    internal void Done(PlayerAction action)
    {
        if (action is ArrangeHand or SetHandDisplay or ReviewPlays or StopReviewing)
        {
            return;
        }

        Advance();
        if (action is PlayCards { Announce: Announcement.LastCard } && !Finished && _steps[_index].Expected is Announce)
        {
            Advance(); // already said it with the play
        }
    }

    /// <summary>The player has read a step that asks for nothing.</summary>
    internal void Continue()
    {
        if (Current is { Expected: null })
        {
            Advance();
        }
    }

    private void Advance()
    {
        _index++;
        Current = null;
    }

    private bool Completes(PlayerAction action) => (action, Current!.Expected) switch
    {
        (PlayCards played, PlayCards wanted) =>
            played.Cards.SequenceEqual(wanted.Cards)
            && played.ChosenSuit == wanted.ChosenSuit
            && (played.Announce == Announcement.None || (played.Announce == Announcement.LastCard && NextIsLastCard)),
        (DrawCard, DrawCard) => true,
        (Announce said, Announce wanted) => said.Kind == wanted.Kind,
        _ => false,
    };

    private bool NextIsLastCard => _index + 1 < _steps.Count && _steps[_index + 1].Expected is Announce;

    private static IReadOnlyList<LessonStep> Steps()
    {
        static Func<Round, bool> MyTurnOn(string top) =>
            r => r.CurrentPlayer == Student && r.Phase == TurnPhase.AwaitingPlay && r.TopCard == Card.Parse(top);

        return new LessonStep[]
        {
            new("This is a practice round, so nothing counts. Your cards are along the bottom and the pile is in the middle. Be the first to empty your hand.",
                _ => true, HoldsTable: true),
            new("Play a card that matches the pile's suit or number. The pile shows 5♥, so any heart fits. Pick your 3♥, then press Play selected.",
                MyTurnOn("5H"), Play(Student, "3H"), "Pick just the 3♥, then press Play selected."),
            new("Bot 1 played an 8, which skips the next player: Bot 2 lost their turn. Other power cards: a 7 makes the next player draw 2, and a 9 turns play around.",
                MyTurnOn("8H"), HoldsTable: true),
            new("Matching the number works too. Play your 8♠ on the 8♥, and skip Bot 1.",
                MyTurnOn("8H"), Play(Student, "8S"), "Pick just the 8♠, then press Play selected."),
            new("Bot 2 skipped you back! Now nothing in your hand matches the 2♣. Press the draw pile to draw a card.",
                MyTurnOn("2C"), new DrawCard(Student), "Nothing fits the 2♣. Press the draw pile."),
            new("You drew a Jack. Jacks are wild: they go on anything, and you pick the suit that comes next. Play your J♥, then call ♦.",
                r => r.CurrentPlayer == Student && r.HasDrawnThisTurn, Play(Student, "JH", Suit.Diamonds), "Play just the J♥, and call ♦ this time."),
            new("Bot 2 hit you with a 7: draw 2 and lose your turn. But you have a 7 too! Answer with your 7♠, and Bot 1 faces all 4 cards instead.",
                r => r.CurrentPlayer == Student && r.Phase == TurnPhase.AwaitingAnswer, Play(Student, "7S"), "Pass it on: pick just the 7♠, then press Play selected."),
            new("Cards with the same number can be played together. The first must fit the pile, and the last ends up on top. Pick 4♠, then 4♦, then play them.",
                MyTurnOn("10S"), Play(Student, "4S 4D"), "Pick the 4♠ first and the 4♦ second, then press Play selected."),
            new("One card left! Say so now: press \"Last card!\". If you forget, anyone can call you out for 10 seconds, and you draw 2.",
                _ => true, new Announce(Student, Announcement.LastCard), "First say \"Last card!\".", HoldsTable: true),
            new("Bot 2 is down to one card too, but it's your turn. Match the Q♦ with your Q♥ to go out!",
                MyTurnOn("QD"), Play(Student, "QH"), "Pick your Q♥, then press Play selected."),
            new("You won the round! The others lose points for the cards left in their hands. Run out of points and you're out of the game. The last player standing wins.",
                r => r.Phase == TurnPhase.Cooldown, HoldsTable: true),
            new("One more thing. Four cards of one number on top of the pile make a Lock. The first to call \"Lock!\" wins the round, but a wrong call forfeits it. Make one with your last card and it's a Slam!",
                _ => true, HoldsTable: true),
        };
    }

    private static IReadOnlyList<Card> Cards(string text) => text.Split(' ').Select(Card.Parse).ToList();

    private static PlayCards Play(int seat, string cards, Suit? suit = null) => new(seat, Cards(cards), suit);

    /// <summary>Makes its plays in order and accepts every attack. Never announces or calls anyone out on its own.</summary>
    private sealed class ScriptedAgent(IEnumerable<PlayCards> plays) : IAgent
    {
        private readonly Queue<PlayCards> _plays = new(plays);

        public PlayerAction ChooseAction(Round round, int player) =>
            round.Phase == TurnPhase.AwaitingAnswer ? new AcceptAttack(player)
            : _plays.TryDequeue(out var play) ? play
            : round.HasDrawnThisTurn ? new EndTurn(player)
            : new DrawCard(player);

        public PlayerAction? React(Round round, int player) => null;
    }
}
