using WildJacks.Core.Cards;
using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Rules;

public class PowerCardTests
{
    private static readonly string Pile = NeverLegalOn5H("2D", "3D", "4S", "6S", "3S", "4D");

    [Fact]
    public void Seven_makes_the_next_player_draw_2_and_lose_their_turn()
    {
        var r = Layout("5H", Pile, "7H 2D", "3D", "4S", "6S");
        r.Play(0, "7H");
        Assert.Equal(TurnPhase.AwaitingAnswer, r.Phase);
        Assert.Equal(1, r.CurrentPlayer);

        r.Ok(new AcceptAttack(1));
        Assert.Equal(3, r.HandSize(1));
        Assert.Equal(2, r.CurrentPlayer);
    }

    [Fact]
    public void Eight_skips_the_next_player()
    {
        var r = Layout("5H", Pile, "8H 2D", "3D", "4S", "6S");
        var result = r.Play(0, "8H");

        Assert.Contains(new PlayerSkipped(1, SkipReason.SkipCard), result.Events);
        Assert.Equal(1, r.HandSize(1));
        Assert.Equal(TurnPhase.AwaitingPlay, r.Phase);
        Assert.Equal(2, r.CurrentPlayer);
    }

    [Fact]
    public void Nine_reverses_direction()
    {
        var r = Layout("5H", Pile, "9H 2D", "3D", "4S", "6S");
        r.Play(0, "9H");
        Assert.Equal(Direction.Counterclockwise, r.Direction);
        Assert.Equal(3, r.CurrentPlayer);
    }

    [Fact]
    public void Nine_in_a_2_player_game_works_like_a_skip()
    {
        var r = Layout("5H", Pile, "9H 2D", "3D");
        r.Play(0, "9H");
        Assert.Equal(0, r.CurrentPlayer);
    }

    [Fact]
    public void Two_nines_give_the_player_another_turn()
    {
        var r = Layout("5H", Pile, "9H 9C 2D", "3D", "4S", "6S");
        r.Play(0, "9H 9C");
        Assert.Equal(Direction.Clockwise, r.Direction);
        Assert.Equal(0, r.CurrentPlayer);
    }

    [Fact]
    public void Two_nines_in_a_2_player_game_are_still_the_same_players_turn()
    {
        var r = Layout("5H", Pile, "9H 9C 2D", "3D");
        r.Play(0, "9H 9C");
        Assert.Equal(0, r.CurrentPlayer);
    }

    [Fact]
    public void Two_eights_skip_the_next_two_players()
    {
        var r = Layout("5H", Pile, "8H 8C 2D", "3D", "4S", "6S");
        r.Play(0, "8H 8C");
        Assert.Equal(TurnPhase.AwaitingPlay, r.Phase);
        Assert.Equal(3, r.CurrentPlayer);
    }

    [Fact]
    public void Two_sevens_make_each_of_the_next_two_players_draw_2_and_only_the_last_can_answer()
    {
        var r = Layout("5H", Pile, "7H 7C 2D", "3D", "4S", "6S");
        r.Play(0, "7H 7C");

        r.Fails(new AcceptAttack(1)); // P2 in the rules: affected, but can't act
        r.Ok(new AcceptAttack(2));

        Assert.Equal(3, r.HandSize(1));
        Assert.Equal(3, r.HandSize(2));
        Assert.Equal(3, r.CurrentPlayer);
    }

    [Fact]
    public void Ultimate_punish_moves_the_whole_draw_to_the_next_player()
    {
        var r = Layout("5H", Pile, "7H 7C 2D", "3D", "7D 4S", "6S");
        r.Play(0, "7H 7C");
        r.Play(2, "7D");

        Assert.Equal(new[] { new AttackEffect(3, AttackKind.Draw, 6) }, r.PendingAttack);
        r.Ok(new AcceptAttack(3));

        Assert.Equal(1, r.HandSize(1)); // passed over, drew nothing
        Assert.Equal(1, r.HandSize(2)); // answered with their 7
        Assert.Equal(7, r.HandSize(3));
        Assert.Equal(0, r.CurrentPlayer);
    }
}

public class AnswerTests
{
    private static readonly string Pile = NeverLegalOn5H("2D", "3D", "4S", "6S", "3S", "4D");

    [Fact]
    public void Seven_on_a_seven_passes_the_draw_on_and_adds_2()
    {
        var r = Layout("5H", Pile, "7H 2D", "7C 3D", "4S", "6S");
        r.Play(0, "7H");
        r.Play(1, "7C");
        Assert.Equal(new[] { new AttackEffect(2, AttackKind.Draw, 4) }, r.PendingAttack);
        Assert.Equal(1, r.HandSize(1)); // answering was their turn; they don't draw
    }

    [Fact]
    public void Joker_on_a_seven_adds_5()
    {
        var r = Layout("5H", Pile, "7H 2D", "JokerA 3D", "4S", "6S");
        r.Play(0, "7H");
        r.Play(1, "JokerA", Suit.Spades);
        Assert.Equal(new[] { new AttackEffect(2, AttackKind.Draw, 7) }, r.PendingAttack);
    }

    [Fact]
    public void Joker_on_a_joker_makes_the_next_player_draw_10()
    {
        var r = Layout("5H", Pile, "JokerA 2D", "JokerB 3D", "4S", "6S");
        r.Play(0, "JokerA", Suit.Hearts);
        r.Play(1, "JokerB", Suit.Spades);
        r.Ok(new AcceptAttack(2));
        Assert.Equal(11, r.HandSize(2));
    }

    [Fact]
    public void Seven_on_a_joker_must_match_the_chosen_suit_and_adds_2()
    {
        var r = Layout("5H", Pile, "JokerA 2D", "7C 7H 3D", "4S", "6S");
        r.Play(0, "JokerA", Suit.Hearts);
        r.PlayFails(1, "7C");
        r.Play(1, "7H");
        Assert.Equal(new[] { new AttackEffect(2, AttackKind.Draw, 7) }, r.PendingAttack);
    }

    [Fact]
    public void A_jack_cannot_answer()
    {
        var r = Layout("5H", Pile, "7H 2D", "JC 3D", "4S", "6S");
        r.Play(0, "7H");
        r.PlayFails(1, "JC", Suit.Clubs);
    }

    [Fact]
    public void An_answer_is_always_a_single_card()
    {
        var r = Layout("5H", Pile, "7H 2D", "7C 7D 3D", "4S", "6S");
        r.Play(0, "7H");
        r.PlayFails(1, "7C 7D");
    }

    [Fact]
    public void A_skip_is_final_and_cannot_be_answered()
    {
        var r = Layout("5H", Pile, "8H 2D", "8C 7C 3D", "4S", "6S");
        r.Play(0, "8H");

        Assert.Null(r.PendingAttack);
        r.PlayFails(1, "8C");
        r.Fails(new AcceptAttack(1));
        Assert.Equal(2, r.CurrentPlayer);
    }

    [Fact]
    public void A_draw_cannot_be_answered_with_an_8()
    {
        var draw = Layout("5H", Pile, "7H 2D", "8C 3D", "4S", "6S");
        draw.Play(0, "7H");
        draw.PlayFails(1, "8C");
    }
}

public class GoingOutTests
{
    private static readonly string Pile = NeverLegalOn5H("3D", "4D", "KS", "2D");

    [Fact]
    public void Emptying_your_hand_wins_and_everyone_else_loses_their_hand_total()
    {
        var r = Layout("5H", Pile, "QH", "3D 4D", "KS");
        r.Play(0, "QH");
        Assert.Equal(TurnPhase.Cooldown, r.Phase);
        Assert.Null(r.Result);

        r.Settle();
        Assert.Equal(TurnPhase.Finished, r.Phase);
        Assert.Equal(RoundEndReason.WentOut, r.Result!.Reason);
        Assert.Equal(0, r.Result!.Winner);
        Assert.Equal(0, r.Result.PointsLost[0]);
        Assert.Equal(7, r.Result.PointsLost[1]);
        Assert.Equal(40, r.Result.PointsLost[2]);
        r.Fails(new DrawCard(1));
    }

    [Fact]
    public void Going_out_on_a_7_still_makes_the_next_player_draw_and_it_cannot_be_answered()
    {
        var r = Layout("5H", Pile, "7H", "3D 7C", "4D");
        r.Play(0, "7H");
        r.Fails(new AcceptAttack(1));
        r.Settle();

        Assert.Equal(TurnPhase.Finished, r.Phase);
        Assert.Equal(4, r.HandSize(1));
        Assert.Equal(r.HandOf(1).Sum(c => c.Points), r.Result!.PointsLost[1]);
    }

    [Fact]
    public void Going_out_with_an_answer_wins_and_the_answer_still_hits()
    {
        var r = Layout("5H", Pile, "7H 2D", "7C", "4D");
        r.Play(0, "7H");
        r.Play(1, "7C");
        r.Settle();

        Assert.Equal(1, r.Result!.Winner);
        Assert.Equal(5, r.HandSize(2));
    }

    [Fact]
    public void Stack_effects_come_back_around_to_the_player_who_played_them()
    {
        // Two players: the second 8 skips the player who played it, so the opponent plays next.
        var r = Layout("5H", Pile, "8H 8C 2D", "3D");
        r.Play(0, "8H 8C");
        Assert.Equal(TurnPhase.AwaitingPlay, r.Phase);
        Assert.Equal(1, r.CurrentPlayer);
        Assert.Contains(r.Log, e => e is PlayerSkipped { Player: 0, Reason: SkipReason.SkipCard });
    }

    [Fact]
    public void A_draw_that_comes_back_last_can_be_answered_by_the_attacker()
    {
        var r = Layout("5H", Pile, "7H 7C 7D 7S 2D", "3D", "4S");
        r.Play(0, "7H 7C 7D");
        Assert.Equal(TurnPhase.AwaitingAnswer, r.Phase);
        Assert.Equal(0, r.CurrentPlayer);

        r.Play(0, "7S"); // the attacker answers their own attack: the whole draw moves on
        Assert.Equal(new[] { new AttackEffect(1, AttackKind.Draw, 8) }, r.PendingAttack);
    }

    [Fact]
    public void Preview_shows_when_a_stack_comes_back_to_its_player()
    {
        var r = Layout("5H", Pile, "7H 7C 7D 2D", "3D", "4S");
        var effects = r.PreviewEffects(0, Cs("7H 7C 7D"));
        Assert.Equal(new[] { 1, 2, 0 }, effects.Select(e => e.Target));
        Assert.Equal(4, r.HandSize(0)); // nothing was played
    }

    [Fact]
    public void Going_out_on_a_stack_that_makes_you_draw_cancels_going_out()
    {
        var r = Layout("5H", Pile, "7H 7C", "3D");
        r.Play(0, "7H 7C");

        Assert.Equal(3, r.HandSize(1));
        Assert.Equal(2, r.HandSize(0)); // drew from their own 7, so they're not out
        Assert.Equal(TurnPhase.AwaitingPlay, r.Phase);
        Assert.Equal(1, r.CurrentPlayer);
        Assert.DoesNotContain(r.Log, e => e is PlayerWentOut);
    }

    [Fact]
    public void Going_out_on_a_stack_whose_skip_comes_back_still_goes_out()
    {
        var r = Layout("5H", Pile, "8H 8C", "3D");
        r.Play(0, "8H 8C");

        Assert.Equal(TurnPhase.Cooldown, r.Phase);
        Assert.Contains(r.Log, e => e is PlayerWentOut { Player: 0 });
    }

    [Fact]
    public void A_false_lock_call_with_a_play_forfeits_and_never_counts_as_going_out()
    {
        var r = Layout("5H", Pile, "6H 2D", "3D", "4S");
        r.Ok(new PlayCards(0, Cs("6H"), null, Announcement.Lock));

        Assert.Equal(PlayerStatus.Forfeited, r.StatusOf(0));
        Assert.DoesNotContain(r.Log, e => e is PlayerWentOut);
        Assert.Equal(1, r.CurrentPlayer);
    }
}
