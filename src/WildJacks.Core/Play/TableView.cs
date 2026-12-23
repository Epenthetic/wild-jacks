using WildJacks.Core.Cards;
using WildJacks.Core.Rules;

namespace WildJacks.Core.Play;

/// <summary>One card slot in the viewer's own hand. <see cref="Visible"/> is false for cards tucked into a stacked display.</summary>
public sealed record HandSlot(Card Card, bool Visible);

/// <summary>What the viewer can see of one seat.</summary>
/// <param name="SpreadCards">Cards shown spread out (backs, for opponents).</param>
/// <param name="HasStack">True when some cards are stacked, so the exact count isn't visible.</param>
/// <param name="IsReviewing">True while the player is looking back at the pile; everyone sees it.</param>
public sealed record SeatView(
    int Player,
    string Name,
    bool IsViewer,
    int LifePoints,
    bool InGame,
    PlayerStatus? Status,
    HandDisplay Display,
    int SpreadCards,
    bool HasStack,
    bool IsCurrent,
    bool IsDealer,
    bool IsInspecting,
    bool IsReviewing);

/// <summary>A reviewable play as the viewer sees it. <see cref="Shown"/> may be only the top card (sneak games).</summary>
public sealed record PlayView(int PlaysBack, int Player, IReadOnlyList<Card> Shown, int CardCount, bool IsAnswer, Suit? ChosenSuit);

/// <summary>Everything one player may see of the table. Built only from public state and the viewer's own hand (ADR 0011).</summary>
public sealed record TableView(
    int Viewer,
    TurnPhase Phase,
    int CurrentPlayer,
    Direction Direction,
    Card TopCard,
    Suit? ChosenSuit,
    int DrawPileCount,
    IReadOnlyList<AttackEffect>? PendingAttack,
    IReadOnlyList<SeatView> Seats,
    IReadOnlyList<HandSlot> MyHand,
    IReadOnlyList<PlayView> RecentPlays,
    TimeSpan WaitRemaining,
    TimeSpan? CooldownRemaining,
    bool HasDrawnThisTurn)
{
    public bool IsMyTurn => CurrentPlayer == Viewer && Phase is TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer;

    public static TableView For(Game game, Round round, GameOptions options, int viewer, Func<int, string> name)
    {
        var seats = Enumerable.Range(0, game.PlayerCount).Select(p => Seat(game, round, viewer, p, name)).ToList();
        var plays = round.ReviewablePlays;
        var inspecting = round.Players.Contains(viewer) ? round.InspectingOf(viewer) : null;
        var recent = plays
            .Select((play, i) => (play, back: plays.Count - 1 - i))
            .Select(x => new PlayView(
                x.back,
                x.play.Player,
                options.SneakCardsAllowed && x.play.Player != viewer && inspecting != x.back ? new[] { x.play.Cards[^1] } : x.play.Cards,
                x.play.Cards.Count,
                x.play.IsAnswer,
                x.play.ChosenSuit))
            .ToList();

        return new TableView(
            viewer,
            round.Phase,
            round.CurrentPlayer,
            round.Direction,
            round.TopCard,
            round.ChosenSuit,
            round.DrawPileCount,
            round.PendingAttack,
            seats,
            round.Players.Contains(viewer) ? OwnHand(round, viewer) : Array.Empty<HandSlot>(),
            recent,
            Max(round.NextTurnActionAt - round.Now),
            round.CooldownEndsAt is { } end ? Max(end - round.Now) : null,
            round.HasDrawnThisTurn);
    }

    private static SeatView Seat(Game game, Round round, int viewer, int player, Func<int, string> name)
    {
        var inRound = round.Players.Contains(player);
        var count = inRound ? round.HandOf(player).Count : 0;
        var (display, stack) = inRound ? round.DisplayOf(player) : (HandDisplay.Standard, 0);
        var stacked = display switch
        {
            HandDisplay.Stacked => count,
            HandDisplay.Split => Math.Min(stack, count),
            _ => 0,
        };

        return new SeatView(
            player,
            name(player),
            player == viewer,
            game.LifePoints[player],
            !game.IsOut(player),
            inRound ? round.StatusOf(player) : null,
            display,
            count - stacked,
            stacked > 0,
            inRound && round.CurrentPlayer == player && round.Phase is TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer,
            round.Dealer == player,
            inRound && round.InspectingOf(player) is not null,
            inRound && round.IsReviewing(player));
    }

    /// <summary>The viewer sees only the top card of whatever part of their hand is stacked.</summary>
    private static IReadOnlyList<HandSlot> OwnHand(Round round, int viewer)
    {
        var hand = round.HandOf(viewer);
        var (display, stack) = round.DisplayOf(viewer);
        var hidden = display switch
        {
            HandDisplay.Stacked => hand.Count,
            HandDisplay.Split => Math.Min(stack, hand.Count),
            _ => 0,
        };
        return hand.Select((card, i) => new HandSlot(card, i >= hidden || i == 0)).ToList();
    }

    private static TimeSpan Max(TimeSpan span) => span > TimeSpan.Zero ? span : TimeSpan.Zero;
}
