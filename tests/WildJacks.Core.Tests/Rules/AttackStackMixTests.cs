using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Rules;

/// <summary>
/// 7s and 8s in any order, and 9s ending an attack stack (RULES.md "Stacking power cards", appendix AC). Case letters follow
/// the appendix: P1 there is player 0 here, P2 is player 1, and so on.
/// </summary>
public class AttackStackMixTests
{
    private const string Others = "QC KC";

    private static Round Four(string p0, GameOptions? options = null) =>
        Layout(options ?? Instant, "5H", NeverLegalOn5H(), p0, Others, "QD KD", "QS KS");

    private static Round Two(string p0, GameOptions? options = null) =>
        Layout(options ?? Instant, "5H", NeverLegalOn5H(), p0, Others);

    private static readonly GameOptions Off = Instant with { AllowSevenEightNineStacks = false };

    [Fact]
    public void The_new_mixes_are_on_in_standard_games()
    {
        Assert.True(GameOptions.Standard.AllowSevenEightNineStacks);
        Assert.True(GameOptions.Quick.AllowSevenEightNineStacks);
        Assert.True(GameOptions.Long.AllowSevenEightNineStacks);
    }

    // ------------------------------------------------------------------ A: 8 then 7

    [Fact]
    public void A_8_then_7_skips_P2_and_P3_draws_and_can_answer()
    {
        var r = Four("8H 7C 2D", Instant);
        r.Play(0, "8H 7C");

        Assert.Equal(new[] { new AttackEffect(1, AttackKind.Skip, 0), new AttackEffect(2, AttackKind.Draw, 2) }, r.PendingAttack);
        Assert.Equal((2, TurnPhase.AwaitingAnswer), (r.CurrentPlayer, r.Phase));
        r.Ok(new AcceptAttack(2));
        Assert.Equal((2, 4), (r.HandSize(1), r.HandSize(2)));
        Assert.Equal(3, r.CurrentPlayer);
    }

    [Fact]
    public void A_8_then_7_answered_by_P3_moves_the_draw_on()
    {
        var r = Layout("5H", NeverLegalOn5H(), "8H 7C 2D", Others, "QD 7D", "QS KS");
        r.Play(0, "8H 7C");
        r.Play(2, "7D");
        r.Ok(new AcceptAttack(3));
        Assert.Equal(6, r.HandSize(3));
    }

    [Fact]
    public void A_8_then_7_with_2_players_comes_back_to_the_attacker_last()
    {
        var r = Two("8H 7C 2D");
        r.Play(0, "8H 7C");
        Assert.Equal(new[] { new AttackEffect(1, AttackKind.Skip, 0), new AttackEffect(0, AttackKind.Draw, 2) }, r.PendingAttack);
        Assert.Equal(0, r.CurrentPlayer);
    }

    // ------------------------------------------------------------------ B: 7 then 8

    [Fact]
    public void B_7_then_8_makes_P2_draw_and_skips_P3_and_nobody_can_answer()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 8C 2D", "QC 7D", "QD KD", "QS KS");
        r.Play(0, "7H 8C");

        Assert.Null(r.PendingAttack);
        Assert.Equal(4, r.HandSize(1));
        Assert.Equal(3, r.CurrentPlayer);
        Assert.Equal(new[] { 1, 2 }, r.Log.OfType<PlayerSkipped>().Select(e => e.Player));
    }

    [Fact]
    public void B_7_then_8_with_2_players()
    {
        var r = Two("7H 8C 2D");
        r.Play(0, "7H 8C");
        Assert.Null(r.PendingAttack);
        Assert.Equal(4, r.HandSize(1));
        Assert.Equal(1, r.CurrentPlayer); // P2 draws, then P1 is skipped by their own 8
    }

    [Fact]
    public void Sevens_and_eights_mix_in_any_order_and_number()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 8C 7C 8D 2D", Others, "QD KD", "QS KS", "QH KH");
        r.Play(0, "7H 8C 7C 8D");
        Assert.Equal((4, 2, 4, 2), (r.HandSize(1), r.HandSize(2), r.HandSize(3), r.HandSize(4)));
        Assert.Equal(0, r.CurrentPlayer);
    }

    // ------------------------------------------------------------------ C and D: one ending 9

    [Fact]
    public void C_7_then_9_P2_draws_then_plays_in_the_new_direction()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 9C 2D", "QC 7D 9D", "QD KD", "QS KS");
        r.Play(0, "7H 9C");

        Assert.Null(r.PendingAttack); // the 9 covers the 7: no answer
        Assert.Equal((TurnPhase.AwaitingPlay, 1), (r.Phase, r.CurrentPlayer));
        Assert.Equal(5, r.HandSize(1));
        Assert.Equal(Direction.Counterclockwise, r.Direction);

        r.Play(1, "9D"); // a normal turn: P2 reverses back
        Assert.Equal(2, r.CurrentPlayer);
    }

    [Fact]
    public void C_7_then_9_P2_plays_toward_P1()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 9C 2D", "QC 7C", "QD KD", "QS KS");
        r.Play(0, "7H 9C");
        r.Play(1, "7C"); // P2 attacks back
        Assert.Equal(new[] { new AttackEffect(0, AttackKind.Draw, 2) }, r.PendingAttack);
    }

    [Fact]
    public void C_7_then_9_with_2_players_P2_draws_and_P1_plays_again()
    {
        var r = Two("7H 9C 2D");
        r.Play(0, "7H 9C");
        Assert.Null(r.PendingAttack);
        Assert.Equal(4, r.HandSize(1));
        Assert.Equal(0, r.CurrentPlayer);
    }

    [Fact]
    public void D_8_then_9_P2_is_skipped_then_plays_in_the_new_direction()
    {
        var r = Four("8H 9C 2D");
        r.Play(0, "8H 9C");
        Assert.Equal((1, Direction.Counterclockwise), (r.CurrentPlayer, r.Direction));
        Assert.Equal(PlayerSkipped(1), r.Log.OfType<PlayerSkipped>().Single());
    }

    [Fact]
    public void D_8_then_9_with_2_players_P1_plays_again()
    {
        var r = Two("8H 9C 2D");
        r.Play(0, "8H 9C");
        Assert.Equal(0, r.CurrentPlayer);
    }

    // ------------------------------------------------------------------ E and F: more 9s

    [Fact]
    public void E_8_9_9_cancels_out_and_P3_plays_next_clockwise()
    {
        var r = Four("8H 9C 9D 2D");
        r.Play(0, "8H 9C 9D");
        Assert.Equal((2, Direction.Clockwise), (r.CurrentPlayer, r.Direction));
    }

    [Fact]
    public void E_8_9_9_with_2_players_P1_plays_again()
    {
        var r = Two("8H 9C 9D 2D");
        r.Play(0, "8H 9C 9D");
        Assert.Equal(0, r.CurrentPlayer);
    }

    [Fact]
    public void F_8_9_9_9_works_like_8_9()
    {
        var r = Four("8H 9C 9D 9S 2D");
        r.Play(0, "8H 9C 9D 9S");
        Assert.Equal((1, Direction.Counterclockwise), (r.CurrentPlayer, r.Direction));
    }

    [Fact]
    public void F_8_9_9_9_with_2_players_P1_plays_again()
    {
        var r = Two("8H 9C 9D 9S 2D");
        r.Play(0, "8H 9C 9D 9S");
        Assert.Equal(0, r.CurrentPlayer);
    }

    // ------------------------------------------------------------------ G and H: invalid

    [Fact]
    public void G_nothing_but_9s_may_follow_a_9()
    {
        foreach (var r in new[] { Four("8H 9C 8C 7C 2D"), Two("8H 9C 8C 7C 2D") })
        {
            r.PlayFails(0, "8H 9C 8C");
            r.PlayFails(0, "8H 9C 7C");
            r.PlayFails(0, "8H 9C 9C"); // the same card twice
        }
    }

    [Fact]
    public void H_a_9_cannot_start_a_mixed_stack()
    {
        foreach (var r in new[] { Four("9H 7C 8C 2D"), Two("9H 7C 8C 2D") })
        {
            r.PlayFails(0, "9H 7C");
            r.PlayFails(0, "9H 8C");
        }
    }

    [Fact]
    public void Nines_only_follow_attack_cards()
    {
        var r = Four("5C 9C 2D");
        r.PlayFails(0, "5C 9C");
        var jack = Four("JC 9C 2D");
        jack.PlayFails(0, "JC 9C");
    }

    // ------------------------------------------------------------------ 7, 7, 9 and Jokers

    [Fact]
    public void Seven_seven_nine_P2_and_P3_draw_then_P3_plays_toward_P2()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 7C 9C 2D", Others, "QD 9D", "QS KS");
        r.Play(0, "7H 7C 9C");
        Assert.Null(r.PendingAttack);
        Assert.Equal((4, 4), (r.HandSize(1), r.HandSize(2)));
        Assert.Equal((2, Direction.Counterclockwise), (r.CurrentPlayer, r.Direction));

        r.Play(2, "9D"); // P3 reverses: clockwise again, toward P4
        Assert.Equal(3, r.CurrentPlayer);
    }

    [Fact]
    public void Seven_seven_nine_with_2_players_comes_back_and_P1_plays_again()
    {
        var r = Two("7H 7C 9C 2D");
        r.Play(0, "7H 7C 9C");
        Assert.Equal((4, 3), (r.HandSize(1), r.HandSize(0))); // P1's own second 7 came back
        Assert.Equal(0, r.CurrentPlayer);
    }

    [Fact]
    public void Joker_then_9_P2_draws_5_then_plays_in_the_new_direction()
    {
        var r = Four("JokerA 9C 2D");
        r.Play(0, "JokerA 9C");
        Assert.Null(r.ChosenSuit); // the 9 is on top
        Assert.Equal(7, r.HandSize(1));
        Assert.Equal((1, Direction.Counterclockwise), (r.CurrentPlayer, r.Direction));
    }

    [Fact]
    public void Joker_then_9_with_2_players()
    {
        var r = Two("JokerA 9C 2D");
        r.Play(0, "JokerA 9C");
        Assert.Equal(7, r.HandSize(1));
        Assert.Equal(0, r.CurrentPlayer);
    }

    [Fact]
    public void Seven_joker_nine_P2_draws_2_P3_draws_5_then_P3_plays()
    {
        var r = Four("7H JokerA 9C 2D");
        r.Play(0, "7H JokerA 9C");
        Assert.Equal((4, 7), (r.HandSize(1), r.HandSize(2)));
        Assert.Equal((2, Direction.Counterclockwise), (r.CurrentPlayer, r.Direction));
    }

    [Fact]
    public void Seven_joker_nine_with_2_players()
    {
        var r = Two("7H JokerA 9C 2D");
        r.Play(0, "7H JokerA 9C");
        Assert.Equal((4, 6), (r.HandSize(1), r.HandSize(0))); // the Joker came back to P1
        Assert.Equal(0, r.CurrentPlayer);
    }

    // ------------------------------------------------------------------ the switch

    [Fact]
    public void Switched_off_the_old_rules_apply()
    {
        foreach (var r in new[] { Four("7H 8C 9C JokerA 2D", Off), Two("7H 8C 9C JokerA 2D", Off) })
        {
            r.PlayFails(0, "7H 8C");
            r.PlayFails(0, "7H 9C");
            r.PlayFails(0, "JokerA 9C");
            r.PlayFails(0, "7H JokerA 9C");
        }

        var eight = Four("8H 7C 2D", Off);
        eight.PlayFails(0, "8H 7C");
        var joker = Four("8H JokerA 7C 2D", Off);
        joker.Play(0, "8H JokerA 7C"); // Jokers still mix: that's the other setting
    }

    [Fact]
    public void The_two_mixing_settings_are_independent()
    {
        var noJokers = Instant with { AllowMixedPowerStacks = false };
        Four("7H JokerA 2D", noJokers).PlayFails(0, "7H JokerA");
        Four("7H 8C 9C 2D", noJokers).Play(0, "7H 8C 9C");
        Four("JokerA 9C 2D", noJokers).Play(0, "JokerA 9C");
    }

    // ------------------------------------------------------------------ going out, Lock, preview, sneak, tip

    [Fact]
    public void Going_out_on_a_stack_ending_in_a_9_still_hits()
    {
        var r = Four("7H 9C");
        r.Play(0, "7H 9C");
        Assert.Equal(TurnPhase.Cooldown, r.Phase);
        r.Settle();
        Assert.Equal(RoundEndReason.WentOut, r.Result!.Reason);
        Assert.Equal(4, r.HandSize(1));
    }

    [Fact]
    public void A_stack_ending_in_a_9_that_makes_you_draw_cancels_going_out_and_you_play_next()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 7C 7D 9C", Others, "QD KD");
        r.Play(0, "7H 7C 7D 9C");
        Assert.Null(r.Result);
        Assert.Equal((2, 4, 4), (r.HandSize(0), r.HandSize(1), r.HandSize(2)));
        Assert.Equal((0, Direction.Counterclockwise), (r.CurrentPlayer, r.Direction)); // the last player hit
    }

    [Fact]
    public void Preview_matches_what_a_stack_ending_in_9s_does()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 7C 9C 2D", Others, "QD KD");
        var preview = r.PreviewEffects(0, Cs("7H 7C 9C"));
        Assert.Equal(new[] { new AttackEffect(1, AttackKind.Draw, 2), new AttackEffect(2, AttackKind.Draw, 2) }, preview);

        var wraps = r.PreviewEffects(0, Cs("7H 7C 7D 9C"));
        Assert.Equal(0, wraps[^1].Target); // comes back to the attacker: assisted mode warns

        r.Play(0, "7H 7C 9C");
        Assert.Equal((4, 4), (r.HandSize(1), r.HandSize(2)));
    }

    [Fact]
    public void Ending_nines_are_counted_only_after_attack_cards()
    {
        Assert.Equal(1, Round.EndingNines(Cs("7H 9C")));
        Assert.Equal(3, Round.EndingNines(Cs("8H 9C 9D 9S")));
        Assert.Equal(0, Round.EndingNines(Cs("9H 9C")));
        Assert.Equal(0, Round.EndingNines(Cs("7H 8C")));
    }

    [Fact]
    public void A_sneak_card_in_a_stack_ending_in_a_9_replays_and_restores_the_same_order()
    {
        var sneaky = Instant with { SneakCardsAllowed = true };
        var r = Layout(sneaky, "5H", NeverLegalOn5H(), "7H 2C 9C KD QS", Others, "QD KD");
        r.Play(0, "7H 2C 9C");
        Assert.Equal((1, Direction.Counterclockwise, 4), (r.CurrentPlayer, r.Direction, r.HandSize(1)));

        var inspected = Assert.Single(r.Ok(new InspectPlay(2)).Events.OfType<PlayInspected>());
        Assert.Equal(Cs("7H 2C 9C"), inspected.Cards);

        r.Ok(new Challenge(2)); // early catch: everything goes back
        Assert.Equal(Direction.Clockwise, r.Direction);
        Assert.Equal(C("5H"), r.TopCard);
        Assert.Equal(2, r.HandSize(1));
        Assert.Equal(8, r.HandSize(0));
        Assert.Equal(1, r.CurrentPlayer);
    }

    [Fact]
    public void A_one_time_tip_explains_the_turn_going_back()
    {
        var others = Enum.GetValues<Tip>().Where(t => t != Tip.NinesTurnBack).ToHashSet();

        var r = Four("7H 9C 2D");
        Assert.Null(Tips.Next(r, Instant, 0, others));
        r.Play(0, "7H 9C");
        Assert.Equal(Tip.NinesTurnBack, Tips.Next(r, Instant, 0, others));
        Assert.Null(Tips.Next(r, Instant, 1, others)); // only for the player who played it

        var even = Four("8H 9C 9D 2D");
        even.Play(0, "8H 9C 9D");
        Assert.Null(Tips.Next(even, Instant, 0, others));

        var two = Two("7H 9C 2D");
        two.Play(0, "7H 9C");
        Assert.Null(Tips.Next(two, Instant, 0, others));
    }

    [Fact]
    public void The_turn_back_tip_says_9s_when_more_than_one_9_ended_the_play()
    {
        var one = Four("7H 9C 2D");
        one.Play(0, "7H 9C");
        Assert.StartsWith("Your 9 hands the turn back", Tips.Text(Tip.NinesTurnBack, Instant, one, 0));

        var three = Four("8H 9C 9D 9S 2D");
        three.Play(0, "8H 9C 9D 9S");
        Assert.StartsWith("Your 9s hand the turn back", Tips.Text(Tip.NinesTurnBack, Instant, three, 0));

        Assert.StartsWith("Your 9 hands the turn back", Tips.Text(Tip.NinesTurnBack, Instant)); // no round: singular
    }

    [Fact]
    public void Seven_eight_nine_mixes_are_recognised()
    {
        Assert.True(Round.IsSevenEightNineMix(Cs("8H 7C")));
        Assert.False(Round.IsSevenEightNineMix(Cs("7H JokerA 8C"))); // the Joker mix is the other setting
        Assert.True(Round.IsSevenEightNineMix(Cs("JokerA 9C")));
        Assert.True(Round.IsSevenEightNineMix(Cs("7H 7C 9C 9D")));
        Assert.False(Round.IsSevenEightNineMix(Cs("9H 9C")));
        Assert.False(Round.IsSevenEightNineMix(Cs("7H 7C JokerA")));
        Assert.False(Round.IsSevenEightNineMix(Cs("5H")));
    }

    private static PlayerSkipped PlayerSkipped(int player) => new(player, SkipReason.SkipCard);
}
