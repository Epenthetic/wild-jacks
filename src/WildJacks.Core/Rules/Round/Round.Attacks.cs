using WildJacks.Core.Cards;

namespace WildJacks.Core.Rules;

/// <summary>Power-card attacks: building effects from a play, answering with one card, and accepting.</summary>
public sealed partial class Round
{
    private List<AttackEffect>? _pending;

    /// <summary>Checks an answer to the pending attack without playing it: null if legal, otherwise the reason.</summary>
    public string? CheckAnswer(Card card)
    {
        if (_pending is null)
        {
            return "There's no attack to answer.";
        }

        if (card.Rank == Rank.Jack)
        {
            return "A Jack can't be used to answer.";
        }

        // Only answerable attacks reach this point (see BeginAttack).
        if (card.Rank == Rank.Seven)
        {
            return TopCard.IsJoker && card.Suit != ChosenSuit ? "A 7 played on a Joker must match the chosen suit." : null;
        }

        return card.IsJoker ? null : "A Draw can only be answered with a 7 or a Joker.";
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
        var error = CheckOwned(seat, play.Cards) ?? CheckAnswer(card) ?? CheckSuitChoice(card, play.ChosenSuit);
        if (error is not null)
        {
            return error;
        }

        var previous = _pending!;
        _pending = null;

        if (play.Announce.HasFlag(Announcement.LastCard))
        {
            DeclareLastCard(seat, cardsAboutToPlay: 1);
        }

        PutOnPile(seat, play.Cards, play.ChosenSuit, isAnswer: true);

        // The whole draw moves on; earlier targets draw nothing but have still lost their turns.
        var total = previous.Where(e => e.Kind == AttackKind.Draw).Sum(e => e.DrawCount) + (card.IsJoker ? 5 : 2);
        foreach (var e in previous.Take(previous.Count - 1))
        {
            Emit(new PlayerSkipped(e.Target, SkipReason.PassedOverByAnswer));
        }

        var next = new AttackEffect(NextActive(seat.Id), AttackKind.Draw, total);

        if (play.Announce.HasFlag(Announcement.Lock) && ClaimLockWithPlay(seat, new List<AttackEffect> { next }))
        {
            return null;
        }

        FinishOwnTurn(seat, countsTowardHoarding: true);
        if (seat.Hand.Count == 0 && seat.Status == PlayerStatus.Active)
        {
            ApplyEffects(new[] { next }); // going out: the effect can't be answered
            GoOut(seat);
            return null;
        }

        if (Result is null)
        {
            BeginAttack(seat.Id, new List<AttackEffect> { next });
        }

        return null;
    }

    /// <summary>One effect per power card in the play, for successive players in turn order (ADR 0029).</summary>
    private List<AttackEffect> BuildEffects(int attacker, IReadOnlyList<Card> cards)
    {
        var effects = new List<AttackEffect>();
        var cursor = attacker;
        foreach (var card in cards)
        {
            var target = NextActive(cursor);
            var effect = EffectOf(card, target);
            if (effect is not null)
            {
                effects.Add(effect);
                cursor = target;
            }
        }

        return effects;
    }

    private static AttackEffect? EffectOf(Card card, int target) => card.Rank switch
    {
        Rank.Seven => new AttackEffect(target, AttackKind.Draw, 2),
        Rank.Eight => new AttackEffect(target, AttackKind.Skip, 0),
        Rank.Joker => new AttackEffect(target, AttackKind.Draw, 5),
        _ => null,
    };

    /// <summary>
    /// The effects a play would have, in order, without playing it. For assisted mode (warning when a stack comes back
    /// to its player) and agents. Sneak cards aren't considered.
    /// </summary>
    public IReadOnlyList<AttackEffect> PreviewEffects(int player, IReadOnlyList<Card> cards) => BuildEffects(player, cards);

    /// <summary>True when a play's own effects make the attacker draw, which stops them going out (RULES.md; ADR 0029).</summary>
    private static bool DrawsOwnCards(int attacker, IEnumerable<AttackEffect> effects) =>
        effects.Any(e => e.Target == attacker && e.Kind == AttackKind.Draw);

    /// <summary>Answerable attacks wait for the last target to answer or accept; the others resolve at once (RULES.md).</summary>
    private void BeginAttack(int attacker, List<AttackEffect> effects)
    {
        if (effects[^1].Kind == AttackKind.Skip)
        {
            ApplyEffects(effects);
            StartTurn(NextActive(effects[^1].Target));
            return;
        }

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
}
