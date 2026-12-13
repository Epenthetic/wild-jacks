using WildJacks.Core.AI;
using WildJacks.Core.Rules;

namespace WildJacks.Core.Play;

public enum TableStage
{
    /// <summary>The human deals next and must choose a deal size.</summary>
    ChoosingDealSize,
    Playing,
    RoundOver,
    GameOver,
}

/// <summary>How quickly computer players act at a live table.</summary>
/// <param name="WatchRoundBreak">Between rounds, once the human is out, how long the summary shows before the next round starts by itself.</param>
public sealed record TableTiming(TimeSpan Think, TimeSpan ReactMin, TimeSpan ReactMax, TimeSpan WatchRoundBreak)
{
    public static readonly TableTiming Default = new(
        TimeSpan.FromSeconds(0.9), TimeSpan.FromSeconds(0.8), TimeSpan.FromSeconds(2.5), TimeSpan.FromSeconds(6));

    /// <summary>No waiting: for tests and simulations.</summary>
    public static readonly TableTiming Instant = new(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero);
}

/// <summary>
/// A live game for one human seat against computer agents, driven by real time through <see cref="Update"/>.
/// The presentation layer calls <see cref="Update"/> every frame, sends the human's actions through <see cref="Apply"/>,
/// and draws <see cref="View"/>. Engine-agnostic, so it's tested without Godot.
/// </summary>
public sealed class LocalTable
{
    private readonly Random _rng;
    private readonly TableTiming _timing;
    private readonly Dictionary<int, IAgent> _agents;
    private readonly Dictionary<int, TimeSpan> _nextReactAt = new();
    private (int Player, TurnPhase Phase, bool Drew, TimeSpan Ready)? _moveKey;
    private TimeSpan _moveAt;
    private int _eventsRead;
    private TimeSpan _roundBreak;

    /// <summary>A table for the practice round: one fixed round with scripted opponents, guided by <see cref="Lesson"/>.</summary>
    public static LocalTable ForLesson(GameOptions options, Random rng, TableTiming? timing = null) =>
        new(options, Play.Lesson.Players, Play.Lesson.Student, rng, Play.Lesson.Opponent, timing, new Lesson());

    public LocalTable(GameOptions options, int playerCount, int humanSeat, Random rng, Func<int, IAgent>? makeAgent = null, TableTiming? timing = null)
        : this(options, playerCount, humanSeat, rng, makeAgent, timing, lesson: null)
    {
    }

    private LocalTable(GameOptions options, int playerCount, int humanSeat, Random rng, Func<int, IAgent>? makeAgent, TableTiming? timing, Lesson? lesson)
    {
        if (humanSeat < 0 || humanSeat >= playerCount)
        {
            throw new ArgumentOutOfRangeException(nameof(humanSeat));
        }

        Options = options;
        Lesson = lesson;
        HumanSeat = humanSeat;
        _rng = rng;
        _timing = timing ?? TableTiming.Default;
        Game = new Game(options, playerCount, rng);
        makeAgent ??= _ => new TacticalAgent(rng, attentiveness: 0.3, seesWholeStacks: !options.SneakCardsAllowed);
        _agents = Enumerable.Range(0, playerCount).Where(p => p != humanSeat).ToDictionary(p => p, makeAgent);
        BeginNextRound();
    }

    public GameOptions Options { get; }

    public Game Game { get; }

    public int HumanSeat { get; }

    /// <summary>The practice round's guide, or null in a real game.</summary>
    public Lesson? Lesson { get; }

    public TableStage Stage { get; private set; }

    /// <summary>The round in play, or the one that just ended (between rounds).</summary>
    public Round? Round => Game.CurrentRound;

    public RoundSummary? LastSummary { get; private set; }

    /// <summary>False once the human is out of the game: they watch the bots finish.</summary>
    public bool HumanInRound => Round?.Players.Contains(HumanSeat) == true;

    /// <summary>True once the human has lost all their life points (or been expelled). They can't rejoin; rounds then start by themselves.</summary>
    public bool HumanEliminated => Game.IsOut(HumanSeat);

    /// <summary>While watching, how long until the next round starts by itself.</summary>
    public TimeSpan? NextRoundIn => Stage == TableStage.RoundOver && HumanEliminated ? _timing.WatchRoundBreak - _roundBreak : null;

    public string NameOf(int player) => player == HumanSeat ? "You" : $"Bot {(player < HumanSeat ? player + 1 : player)}";

    public TableView? View() => Round is { } round ? TableView.For(Game, round, Options, HumanSeat, NameOf) : null;

    /// <summary>Log lines for the human for events since the last call.</summary>
    public IReadOnlyList<string> ReadNewLines()
    {
        if (Round is not { } round)
        {
            return Array.Empty<string>();
        }

        var text = new EventText(HumanSeat, NameOf, showOthersStacks: !Options.SneakCardsAllowed);
        var lines = round.Log.Skip(_eventsRead).Select(text.Describe).OfType<string>().ToList();
        _eventsRead = round.Log.Count;
        return lines;
    }

    /// <summary>The human's action. Fails (without changing anything) when it isn't allowed.</summary>
    public ApplyResult Apply(PlayerAction action)
    {
        if (Stage != TableStage.Playing || Round is null)
        {
            return ApplyResult.Fail("There's no round in play.");
        }

        if (action.Player != HumanSeat)
        {
            return ApplyResult.Fail("You can only act for your own seat.");
        }

        if (Lesson?.Refuse(action) is { } nudge)
        {
            return ApplyResult.Fail(nudge);
        }

        var result = Round.Apply(action);
        if (result.Succeeded)
        {
            Lesson?.Done(action);
            Lesson?.Update(Round);
        }

        SettleIfOver();
        return result;
    }

    /// <summary>The player has read the lesson's current note. After the last one, the practice round ends at once.</summary>
    public void ContinueLesson()
    {
        if (Lesson is null || Stage != TableStage.Playing || Round is not { } round)
        {
            return;
        }

        Lesson.Continue();
        Lesson.Update(round);
        if (Lesson.Finished && round.CooldownEndsAt is { } end)
        {
            round.Tick(end - round.Now);
            SettleIfOver();
        }
    }

    /// <summary>The human, as dealer, chooses the deal size.</summary>
    public void ChooseDealSize(int dealSize)
    {
        if (Stage != TableStage.ChoosingDealSize)
        {
            throw new InvalidOperationException("It's not your deal.");
        }

        Start(dealSize);
    }

    /// <summary>From the round-over screen: go on to the next round.</summary>
    public void NextRound()
    {
        if (Stage != TableStage.RoundOver)
        {
            throw new InvalidOperationException("The round isn't over.");
        }

        BeginNextRound();
    }

    /// <summary>Advances time: the round clock, computer reactions and computer moves.</summary>
    public void Update(TimeSpan elapsed)
    {
        if (Stage == TableStage.RoundOver && HumanEliminated)
        {
            // Nobody at the table needs to press "Next round" any more.
            _roundBreak += elapsed;
            if (_roundBreak >= _timing.WatchRoundBreak)
            {
                NextRound();
            }

            return;
        }

        if (Stage != TableStage.Playing || Round is not { } round)
        {
            return;
        }

        Lesson?.Update(round);
        if (Lesson?.Current?.HoldsTable == true)
        {
            return; // the player is reading
        }

        round.Tick(elapsed);
        if (SettleIfOver())
        {
            return;
        }

        foreach (var (player, agent) in _agents)
        {
            if (!round.Players.Contains(player) || round.StatusOf(player) != PlayerStatus.Active)
            {
                continue;
            }

            if (!_nextReactAt.TryGetValue(player, out var at) || round.Now >= at)
            {
                if (agent.React(round, player) is { } reaction)
                {
                    round.Apply(reaction);
                    if (SettleIfOver())
                    {
                        return;
                    }
                }

                _nextReactAt[player] = round.Now + Between(_timing.ReactMin, _timing.ReactMax);
            }
        }

        MoveAgent(round);
        SettleIfOver();
    }

    private void MoveAgent(Round round)
    {
        var current = round.CurrentPlayer;
        if (round.Phase is not (TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer) || !_agents.TryGetValue(current, out var agent))
        {
            _moveKey = null;
            return;
        }

        // Think for a moment after the turn's situation changes, and never act during the pause between turns.
        var key = (current, round.Phase, round.HasDrawnThisTurn, round.NextTurnActionAt);
        if (_moveKey != key)
        {
            _moveKey = key;
            _moveAt = (round.Now > round.NextTurnActionAt ? round.Now : round.NextTurnActionAt) + _timing.Think;
        }

        if (round.Now < _moveAt)
        {
            return;
        }

        var result = round.Apply(agent.ChooseAction(round, current));
        if (!result.Succeeded)
        {
            // An agent bug shouldn't freeze the table: fall back to the simplest legal move.
            Fallback(round, current);
        }
    }

    private static void Fallback(Round round, int player)
    {
        PlayerAction[] options = round.Phase == TurnPhase.AwaitingAnswer
            ? new PlayerAction[] { new AcceptAttack(player) }
            : new PlayerAction[] { new DrawCard(player), new EndTurn(player) };
        foreach (var action in options)
        {
            if (round.Apply(action).Succeeded)
            {
                return;
            }
        }
    }

    private bool SettleIfOver()
    {
        if (Stage != TableStage.Playing || Round?.Result is null)
        {
            return false;
        }

        LastSummary = Game.FinishRound();
        _roundBreak = TimeSpan.Zero;
        Stage = LastSummary.GameWinner is null ? TableStage.RoundOver : TableStage.GameOver;
        return true;
    }

    private void BeginNextRound()
    {
        if (Lesson is not null)
        {
            if (Round is not null)
            {
                throw new InvalidOperationException("The practice round is a single round.");
            }

            Game.StartPrepared(Lesson.Deal(Options, _rng));
            Stage = TableStage.Playing;
            return;
        }

        if (Game.UpcomingDealer == HumanSeat)
        {
            Stage = TableStage.ChoosingDealSize;
            return;
        }

        var allowed = Game.AllowedDealSizes;
        Start(allowed.Contains(DealSizes.Default) ? DealSizes.Default : allowed[0]);
    }

    private void Start(int dealSize)
    {
        Game.StartRound(dealSize);
        Stage = TableStage.Playing;
        LastSummary = null;
        _eventsRead = 0;
        _moveKey = null;
        _nextReactAt.Clear();
    }

    private TimeSpan Between(TimeSpan min, TimeSpan max) => min + ((max - min) * _rng.NextDouble());
}
