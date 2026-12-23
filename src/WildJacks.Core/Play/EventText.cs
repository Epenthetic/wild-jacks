using WildJacks.Core.Rules;

namespace WildJacks.Core.Play;

/// <summary>
/// Turns engine events into log lines for one viewer, hiding what that viewer isn't allowed to know (ADR 0011):
/// other players' drawn cards, hand order and inspected cards, and (in sneak games) all but the top card of others' stacks.
/// </summary>
public sealed class EventText(int viewer, Func<int, string> name, bool showOthersStacks = true)
{
    /// <summary>A log line, or null if the event isn't shown to this viewer.</summary>
    public string? Describe(GameEvent e) => e switch
    {
        RoundStarted s => $"{name(s.Dealer)} dealt {s.DealSize} cards each. Starting card: {CardText.Short(s.StartingCard)}.",
        TurnStarted t => $"{Possessive(t.Player)} turn.",
        CardDrawn d when d.Player == viewer => $"You drew {CardText.Short(d.Card)}{(d.Forced ? " (forced)" : "")}.",
        CardDrawn d => $"{name(d.Player)} drew a card{(d.Forced ? " (forced)" : "")}.",
        DiscardReshuffled r => $"The discard pile was reshuffled into the draw pile ({r.CardCount} cards).",
        CardsPlayed p => Played(p),
        DirectionChanged d => $"Play now goes {(d.Direction == Direction.Clockwise ? "clockwise" : "counterclockwise")}.",
        AttackPending a when a.Kind == AttackKind.Draw => $"{name(a.Target)} must draw {a.DrawCount}, or answer.",
        AttackPending a => $"{name(a.Target)} is skipped, unless they answer.",
        PlayerSkipped s => $"{name(s.Player)} {(s.Player == viewer ? "are" : "is")} skipped ({Reason(s.Reason)}).",
        PlayerForfeited f => $"{name(f.Player)} forfeited the round ({Reason(f.Reason)}) and {(f.Player == viewer ? "lose" : "loses")} {f.PointsLost} points.",
        HoardingWarningIssued h => $"{name(h.Player)} is warned for hoarding: play {h.CardsToPlay} cards within {h.Turns} turns.",
        HoardingWarningCleared h => $"{Possessive(h.Player)} hoarding warning is cleared.",
        Announced a => $"{name(a.Player)}: \"{(a.Kind == Announcement.Lock ? "Lock" : "Last card")}!\"",
        CalledOut c => $"{name(c.Caller)} called out {name(c.Target)}, who draws {c.CardsDrawn}.",
        WrongCallout w => $"{name(w.Caller)} wrongly called out {name(w.Target)} and draws {w.CardsDrawn}.",
        HandArranged => null,
        HandDisplayChanged h when h.Expired => $"{Possessive(h.Player)} hand display went back to Standard.",
        HandDisplayChanged h => $"{name(h.Player)} changed their hand display to {h.Display}.",
        PlayInspected i when i.Player == viewer => $"You inspect: {CardText.Short(i.Cards)}.",
        PlayInspected i => $"{name(i.Player)} is inspecting a play.",
        InspectingStopped => null,
        ReviewingPlays r when r.Player == viewer => "You're looking back at the pile.",
        ReviewingPlays r => $"{name(r.Player)} is looking back at the pile.",
        ReviewingStopped => null,
        SneakCaught s => $"{name(s.Challenger)} caught {name(s.Player)} sneaking! They take back {s.Cards.Count} cards, draw {s.CardsDrawn} and lose a turn.",
        WrongChallenge w => $"{name(w.Challenger)} challenged {name(w.Target)} wrongly and draws {w.CardsDrawn}.",
        PlayerWentOut o => $"{name(o.Player)} went out!",
        HandsSwapped s => $"{name(s.First)} and {name(s.Second)} swap hands.",
        RoundEnded r => Ended(r.Result),
        _ => null,
    };

    private string Played(CardsPlayed p)
    {
        var verb = p.IsAnswer ? "answered with" : "played";
        var suit = p.ChosenSuit is { } chosen ? $", calling {CardText.SuitSymbol(chosen)}" : "";
        if (p.Cards.Count > 1 && !showOthersStacks && p.Player != viewer)
        {
            return $"{name(p.Player)} {verb} a stack of {p.Cards.Count}, topped by {CardText.Short(p.Cards[^1])}{suit}.";
        }

        return $"{name(p.Player)} {verb} {CardText.Short(p.Cards)}{suit}.";
    }

    private string Ended(RoundResult result)
    {
        if (result.Outcome == RoundOutcome.Cancelled)
        {
            return "The round was cancelled.";
        }

        return $"{name(result.Winner!.Value)} won the round {HowWon(result.Reason)}.";
    }

    /// <summary>How a round was won, to follow "won the round".</summary>
    public static string HowWon(RoundEndReason reason) => reason switch
    {
        RoundEndReason.Lock => "with a Lock",
        RoundEndReason.Slam => "with a Slam",
        RoundEndReason.SlamReversal => "with a Slam reversal",
        RoundEndReason.LastPlayerStanding => "as the last player standing",
        _ => "by going out",
    };

    private string Possessive(int player) => player == viewer ? "Your" : $"{name(player)}'s";

    private static string Reason(Enum reason) => reason.ToString() switch
    {
        "SkipCard" => "skip card",
        "DrewFromAttack" => "drew from an attack",
        "PassedOverByAnswer" => "passed over by an answer",
        "Stalled" => "can't play or draw",
        "NoLegalPlay" => "no legal play",
        "CaughtSneaking" => "caught sneaking",
        "PassLimit" => "pass limit",
        "Hoarding" => "hoarding",
        "FalseLockCall" => "false Lock call",
        var other => other,
    };
}
