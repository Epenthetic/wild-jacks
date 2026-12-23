using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

public enum Direction
{
    Clockwise = 1,
    Counterclockwise = -1,
}

public enum TurnPhase
{
    /// <summary>The current player may draw (once), play, or end their turn after drawing.</summary>
    AwaitingPlay,

    /// <summary>The current player is the last target of an attack and must accept it or answer with one card.</summary>
    AwaitingAnswer,

    /// <summary>A player went out. The between-rounds window is open: only "Lock" can still be called. Advance with <c>Tick</c>.</summary>
    Cooldown,

    Finished,
}

public enum PlayerStatus
{
    Active,
    Forfeited,
}

public enum AttackKind
{
    Skip,
    Draw,
}

public enum SkipReason
{
    SkipCard,
    DrewFromAttack,
    PassedOverByAnswer,
    Stalled,
    NoLegalPlay,
    CaughtSneaking,
}

public enum ForfeitReason
{
    PassLimit,
    Hoarding,
    FalseLockCall,
}

[Flags]
public enum Announcement
{
    None = 0,
    LastCard = 1,
    Lock = 2,
}

public enum RoundEndReason
{
    WentOut,
    Lock,
    Slam,
    SlamReversal,
    LastPlayerStanding,
    Cancelled,
}

/// <summary>How a player's hand is shown to everyone, including themselves.</summary>
public enum HandDisplay
{
    /// <summary>All cards shown.</summary>
    Standard,

    /// <summary>All cards in one row; only a single card shows.</summary>
    Stacked,

    /// <summary>A stack of <c>SplitStackCount</c> cards on one side, the rest spread.</summary>
    Split,

    /// <summary>Forced when the hand is too big to show normally. Never chosen, and shows the real hand.</summary>
    Overflow,
}

public enum RoundOutcome
{
    Won,
    Cancelled,
}

public sealed record AttackEffect(int Target, AttackKind Kind, int DrawCount);

public sealed record RoundResult(
    RoundOutcome Outcome,
    RoundEndReason Reason,
    int? Winner,
    IReadOnlyDictionary<int, int> PointsLost,
    IReadOnlyList<int> HoardingForfeits);

// ---- Actions (intents sent by a player) ----

public abstract record PlayerAction(int Player);

public sealed record DrawCard(int Player) : PlayerAction(Player);

/// <summary>
/// Play one card or a stack (in order: first card goes down first). During an attack, this is an answer and must be one card.
/// <paramref name="Announce"/> makes announcements together with the play ("announce before playing your card").
/// </summary>
public sealed record PlayCards(int Player, IReadOnlyList<Card> Cards, Suit? ChosenSuit = null, Announcement Announce = Announcement.None)
    : PlayerAction(Player);

/// <summary>Say "Last card" or "Lock". Allowed at any time, even out of turn.</summary>
public sealed record Announce(int Player, Announcement Kind) : PlayerAction(Player);

/// <summary>Call out <paramref name="Target"/> for not announcing "Last card". Allowed at any time, even out of turn.</summary>
public sealed record CallOut(int Player, int Target) : PlayerAction(Player);

/// <summary>Rearrange your own hand. <paramref name="Order"/> must contain exactly the cards in hand. Allowed at any time.</summary>
public sealed record ArrangeHand(int Player, IReadOnlyList<Card> Order) : PlayerAction(Player);

/// <summary>Challenge a recent play for a sneak card (sneak games only). <paramref name="PlaysBack"/> 0 is the latest play. Allowed out of turn.</summary>
public sealed record Challenge(int Player, int PlaysBack = 0) : PlayerAction(Player);

/// <summary>Look at every card of a recent play (others only see a stack's top card in sneak games). Everyone sees that the player is inspecting.</summary>
public sealed record InspectPlay(int Player, int PlaysBack = 0) : PlayerAction(Player);

/// <summary>Close the inspect view.</summary>
public sealed record StopInspecting(int Player) : PlayerAction(Player);

/// <summary>
/// Look back at the pile: open the view of the reviewable plays (ADR 0014). Allowed at any time, even out of turn.
/// Everyone sees that the player is looking.
/// </summary>
public sealed record ReviewPlays(int Player) : PlayerAction(Player);

/// <summary>Close the view of the reviewable plays.</summary>
public sealed record StopReviewing(int Player) : PlayerAction(Player);

/// <summary>Choose how your hand is displayed. For <see cref="HandDisplay.Split"/>, <paramref name="SplitStackCount"/> cards go in the stack.</summary>
public sealed record SetHandDisplay(int Player, HandDisplay Display, int SplitStackCount = 0) : PlayerAction(Player);

/// <summary>End the turn without playing. Only allowed after drawing.</summary>
public sealed record EndTurn(int Player) : PlayerAction(Player);

/// <summary>Take the pending attack (draw and/or be skipped) instead of answering it.</summary>
public sealed record AcceptAttack(int Player) : PlayerAction(Player);

public sealed record ApplyResult(bool Succeeded, string? Error, IReadOnlyList<GameEvent> Events)
{
    internal static ApplyResult Fail(string error) => new(false, error, Array.Empty<GameEvent>());
}

// ---- Events (what happened, for UI, logs and replays) ----

public abstract record GameEvent;

public sealed record RoundStarted(int Dealer, int DealSize, Card StartingCard) : GameEvent;

public sealed record TurnStarted(int Player) : GameEvent;

/// <summary>A card moved from the draw pile to a hand. <see cref="Forced"/> is true when an attack caused it.</summary>
public sealed record CardDrawn(int Player, Card Card, bool Forced) : GameEvent;

public sealed record DiscardReshuffled(int CardCount) : GameEvent;

public sealed record CardsPlayed(int Player, IReadOnlyList<Card> Cards, Suit? ChosenSuit, bool IsAnswer) : GameEvent;

public sealed record DirectionChanged(Direction Direction) : GameEvent;

public sealed record AttackPending(int Target, AttackKind Kind, int DrawCount) : GameEvent;

public sealed record PlayerSkipped(int Player, SkipReason Reason) : GameEvent;

public sealed record PlayerForfeited(int Player, ForfeitReason Reason, int PointsLost) : GameEvent;

public sealed record HoardingWarningIssued(int Player, int Turns, int CardsToPlay) : GameEvent;

public sealed record HoardingWarningCleared(int Player) : GameEvent;

public sealed record Announced(int Player, Announcement Kind) : GameEvent;

public sealed record CalledOut(int Caller, int Target, int CardsDrawn) : GameEvent;

/// <summary>A callout against a player who couldn't be called out; the caller draws instead.</summary>
public sealed record WrongCallout(int Caller, int Target, int CardsDrawn) : GameEvent;

/// <summary>The player rearranged their hand. The new order is only for that player's eyes.</summary>
public sealed record HandArranged(int Player, IReadOnlyList<Card> Order) : GameEvent;

/// <summary>A player emptied their hand. The between-rounds window starts.</summary>
public sealed record PlayerWentOut(int Player) : GameEvent;

/// <summary>Public: everyone sees how the player's hand is now displayed.</summary>
/// <summary>A player's chosen display changed. <paramref name="Expired"/> is true when a timed display ran out and reverted to Standard.</summary>
public sealed record HandDisplayChanged(int Player, HandDisplay Display, int SplitStackCount, bool Expired = false) : GameEvent;

/// <summary>
/// A challenge caught a sneak card: the player took back <paramref name="Cards"/>, drew a penalty and lost a turn.
/// Early catches undo the play exactly; <paramref name="Late"/> catches leave later turns standing and skip the player's next turn.
/// </summary>
public sealed record SneakCaught(int Challenger, int Player, IReadOnlyList<Card> Cards, int CardsDrawn, bool Late) : GameEvent;

/// <summary>A player is inspecting a recent play. Everyone sees that they're inspecting; only they see <paramref name="Cards"/>.</summary>
public sealed record PlayInspected(int Player, int PlaysBack, IReadOnlyList<Card> Cards) : GameEvent;

/// <summary>A player closed the inspect view.</summary>
public sealed record InspectingStopped(int Player) : GameEvent;

/// <summary>Public: a player is looking back at the pile (the reviewable plays).</summary>
public sealed record ReviewingPlays(int Player) : GameEvent;

/// <summary>Public: a player stopped looking back at the pile.</summary>
public sealed record ReviewingStopped(int Player) : GameEvent;

/// <summary>A challenge found no sneak card; the challenger drew a penalty.</summary>
public sealed record WrongChallenge(int Challenger, int Target, int CardsDrawn) : GameEvent;

public sealed record HandsSwapped(int First, int Second) : GameEvent;

public sealed record RoundEnded(RoundResult Result) : GameEvent;
