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

        if (_pending[^1].Kind == AttackKind.Draw)
        {
            if (card.Rank == Rank.Seven)
            {
                return TopCard.IsJoker && card.Suit != ChosenSuit ? "A 7 played on a Joker must match the chosen suit." : null;
            }

            return card.IsJoker ? null : "A Draw can only be answered with a 7 or a Joker.";
        }

        return card.Rank == Rank.Eight ? null : "A Skip can only be answered with an 8.";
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
        var last = previous[^1];
        _pending = null;

        if (play.Announce.HasFlag(Announcement.LastCard))
        {
            DeclareLastCard(seat, cardsAboutToPlay: 1);
        }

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

        if (play.Announce.HasFlag(Announcement.Lock) && ClaimLockWithPlay(seat, new List<AttackEffect> { next }))
        {
            return null;
        }

        FinishOwnTurn(seat, countsTowardHoarding: true);
        if (seat.Hand.Count == 0)
        {
            ApplyEffects(new[] { next }); // going out: the effect can't be answered
            GoOut(seat);
            return null;
        }

        if (Result is null)
        {
            BeginAttack(new List<AttackEffect> { next });
        }

        return null;
    }

    /// <summary>One effect per 7, 8 or Joker in the play, hitting successive opponents in order.</summary>
    private List<AttackEffect> BuildEffects(int attacker, IReadOnlyList<Card> cards)
    {
        var effects = new List<AttackEffect>();
        var cursor = attacker;
        foreach (var card in cards)
        {
            var target = NextOpponent(cursor, attacker);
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
}
