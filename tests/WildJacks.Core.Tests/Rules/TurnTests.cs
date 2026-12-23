using WildJacks.Core.Cards;
using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Rules;

public class MatchingTests
{
    [Fact]
    public void Same_suit_single_card_is_legal()
    {
        var r = Layout("5H", "", "QH 2C", "3S");
        r.Play(0, "QH");
        Assert.Equal(C("QH"), r.TopCard);
        Assert.Equal(1, r.CurrentPlayer);
    }

    [Fact]
    public void Same_number_is_legal()
    {
        var r = Layout("5H", "", "5C 2D", "3S");
        r.Play(0, "5C");
        Assert.Equal(C("5C"), r.TopCard);
    }

    [Fact]
    public void Card_matching_neither_suit_nor_number_is_rejected()
    {
        var r = Layout("5H", "", "2C QH", "3S");
        r.PlayFails(0, "2C");
    }

    [Fact]
    public void Jack_is_wild_needs_a_suit_and_play_follows_that_suit()
    {
        var r = Layout("5H", "", "JC 2D", "3S 4D");
        r.PlayFails(0, "JC");
        r.Play(0, "JC", Suit.Spades);
        Assert.Equal(Suit.Spades, r.ChosenSuit);
        r.PlayFails(1, "4D");
        r.Play(1, "3S");
    }

    [Fact]
    public void Suit_can_only_be_picked_for_a_wild_card()
    {
        var r = Layout("5H", "", "QH 2D", "3S");
        r.PlayFails(0, "QH", Suit.Clubs);
    }

    [Fact]
    public void Cards_not_in_hand_and_out_of_turn_actions_are_rejected()
    {
        var r = Layout("5H", "2C", "QH 2D", "3S");
        r.PlayFails(0, "KH");
        r.Fails(new DrawCard(1));
    }
}

public class StackingTests
{
    [Fact]
    public void Same_number_stack_first_card_matches_and_last_card_is_on_top()
    {
        var r = Layout("4C", "", "QC QH 2D", "3H 3S");
        r.Play(0, "QC QH");
        Assert.Equal(C("QH"), r.TopCard);
        r.PlayFails(1, "3S");
        r.Play(1, "3H");
    }

    [Fact]
    public void Stack_must_start_with_the_matching_card()
    {
        var r = Layout("4C", "", "QH QC", "3S");
        r.PlayFails(0, "QH QC");
    }

    [Fact]
    public void Same_suit_different_numbers_cannot_be_stacked_but_one_is_fine()
    {
        var r = Layout("2H", "", "3H 6H", "3S");
        r.PlayFails(0, "3H 6H");
        r.Play(0, "3H");
    }

    [Fact]
    public void Sevens_and_a_joker_stack_into_a_targeted_attack()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H JokerA 7C 2D", "QC", "QD", "KD");
        r.Play(0, "7H JokerA 7C");

        Assert.Equal(
            new[] { new AttackEffect(1, AttackKind.Draw, 2), new AttackEffect(2, AttackKind.Draw, 5), new AttackEffect(3, AttackKind.Draw, 2) },
            r.PendingAttack);
        Assert.Equal(3, r.CurrentPlayer);

        r.Ok(new AcceptAttack(3));
        Assert.Equal((3, 6, 3), (r.HandSize(1), r.HandSize(2), r.HandSize(3)));
        Assert.Equal(0, r.CurrentPlayer);
    }

    [Fact]
    public void Eights_and_a_joker_stack_and_the_joker_can_be_answered()
    {
        var r = Layout("5H", NeverLegalOn5H(), "8H JokerA 2D", "QC", "QD 7D", "KD");
        r.Play(0, "8H JokerA", Suit.Diamonds);

        Assert.Equal(new[] { new AttackEffect(1, AttackKind.Skip, 0), new AttackEffect(2, AttackKind.Draw, 5) }, r.PendingAttack);
        r.Play(2, "7D"); // P3 now draws 7
        r.Ok(new AcceptAttack(3));
        Assert.Equal(8, r.HandSize(3));
    }

    [Fact]
    public void A_stack_ending_in_a_skip_is_final()
    {
        var r = Layout("5H", NeverLegalOn5H(), "JokerA 8H 2D", "QC", "QD", "KD");
        r.Play(0, "JokerA 8H");

        Assert.Null(r.PendingAttack);
        Assert.Equal(6, r.HandSize(1)); // drew 5 at once
        Assert.Equal(3, r.CurrentPlayer); // P2 skipped
    }

    [Fact]
    public void With_the_7_8_9_mixes_off_sevens_never_stack_directly_with_eights()
    {
        var options = Instant with { AllowSevenEightNineStacks = false };
        var r = Layout(options, "5H", NeverLegalOn5H(), "8H 7H 8C 2D", "QC", "QD", "KD");
        r.PlayFails(0, "8H 7H");
        r.PlayFails(0, "7H 8H");
    }

    [Fact]
    public void A_joker_between_a_7_and_an_8_is_allowed()
    {
        var r = Layout("5H", NeverLegalOn5H(), "8H JokerA 7C 2D", "QC", "QD", "KD");
        r.Play(0, "8H JokerA 7C");
        Assert.Equal(3, r.CurrentPlayer);
    }

    [Fact]
    public void Jokers_in_power_stacks_can_be_turned_off()
    {
        var options = Instant with { AllowMixedPowerStacks = false };
        var r = Layout(options, "5H", NeverLegalOn5H(), "7H JokerA 7C 2D", "QC", "QD", "KD");
        r.PlayFails(0, "7H JokerA 7C");
    }
}

public class DrawingTests
{
    [Fact]
    public void Only_one_card_can_be_drawn_per_turn()
    {
        var r = Layout("5H", "2C 3C", "QH", "4D");
        r.Ok(new DrawCard(0));
        r.Fails(new DrawCard(0));
    }

    [Fact]
    public void After_drawing_any_legal_card_can_be_played()
    {
        var r = Layout("5H", "2C", "QH", "4D");
        r.Ok(new DrawCard(0));
        r.Play(0, "QH");
    }

    [Fact]
    public void Turn_can_only_be_ended_after_drawing()
    {
        var r = Layout("5H", "2C 3C", "QH", "4D");
        r.Fails(new EndTurn(0));
        r.Ok(new DrawCard(0));
        r.Ok(new EndTurn(0));
        Assert.Equal(1, r.CurrentPlayer);
    }

    [Fact]
    public void Reshuffle_uses_only_cards_beneath_the_face_up_card()
    {
        var r = Layout("5H", "", "QH 3C", "4D 6S");
        r.Play(0, "QH");

        var result = r.Ok(new DrawCard(1));

        Assert.Contains(new DiscardReshuffled(1), result.Events);
        Assert.Contains(C("5H"), r.HandOf(1));
        Assert.Equal(C("QH"), r.TopCard);
    }

    [Fact]
    public void With_nothing_to_draw_a_player_with_a_legal_card_must_play()
    {
        var r = Layout("5H", "", "QH 2C", "3D");
        r.Fails(new DrawCard(0));
        r.Fails(new EndTurn(0));
        r.Play(0, "QH");
    }
}

public class StartingCardTests
{
    private static readonly string Pile = NeverLegalOn5H("2D", "3D", "4D", "6D");

    [Fact]
    public void Starting_7_makes_the_first_player_draw_2_and_lose_their_turn()
    {
        var r = Layout("7H", Pile, "2D", "3D", "4D", "6D");
        Assert.Equal(3, r.HandSize(0));
        Assert.Equal(1, r.CurrentPlayer);
    }

    [Fact]
    public void Starting_8_skips_the_first_player()
    {
        var r = Layout("8H", Pile, "2D", "3D", "4D", "6D");
        Assert.Contains(new PlayerSkipped(0, SkipReason.SkipCard), r.Log);
        Assert.Equal(1, r.CurrentPlayer);
    }

    [Fact]
    public void Starting_Joker_makes_the_first_player_draw_5_and_the_next_player_may_play_any_suit()
    {
        var r = Layout("JokerA", Pile, "2D", "3D", "4D", "6D");
        Assert.Equal(6, r.HandSize(0));
        Assert.Equal(1, r.CurrentPlayer);
        Assert.Null(r.ChosenSuit);
        r.Play(1, "3D");
    }

    [Fact]
    public void Starting_Jack_lets_the_first_player_play_any_suit()
    {
        var r = Layout("JH", Pile, "2D", "3D", "4D", "6D");
        Assert.Equal(0, r.CurrentPlayer);
        r.Play(0, "2D");
    }

    [Fact]
    public void Starting_9_reverses_play_so_the_dealer_goes_first()
    {
        var r = Layout("9H", Pile, "2D", "3D", "4D", "6D");
        Assert.Equal(Direction.Counterclockwise, r.Direction);
        Assert.Equal(3, r.CurrentPlayer);
    }

    [Fact]
    public void Starting_9_in_a_2_player_game_also_lets_the_dealer_go_first()
    {
        var r = Layout("9H", Pile, "2D", "3D");
        Assert.Equal(1, r.CurrentPlayer);
    }
}

public class StallTests
{
    [Fact]
    public void Round_is_cancelled_when_a_player_cannot_play_or_draw_three_times()
    {
        var r = Layout("5H", "", "2S", "3S");
        Assert.NotNull(r.Result);
        Assert.Equal(RoundOutcome.Cancelled, r.Result!.Outcome);
        Assert.All(r.Result.PointsLost.Values, lost => Assert.Equal(0, lost));
    }
}
