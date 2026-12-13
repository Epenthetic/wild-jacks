using WildJacks.Core.AI;
using WildJacks.Core.Cards;
using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Rules;

public class LastCardTests
{
    private static readonly string Pile = NeverLegalOn5H("2D", "3D", "4D", "6S");

    [Fact]
    public void Last_card_said_with_a_play_is_heard_by_everyone()
    {
        var play = Layout("5H", NeverLegalOn5H(), "6H QH", "3D 4D");
        var events = play.Ok(new PlayCards(0, Cs("6H"), Announce: Announcement.LastCard)).Events;
        Assert.Single(events, new Announced(0, Announcement.LastCard));

        var answer = Layout("5H", NeverLegalOn5H(), "7H 2C 3C", "7D 4D", "3S 4S");
        answer.Play(0, "7H");
        events = answer.Ok(new PlayCards(1, Cs("7D"), Announce: Announcement.LastCard)).Events;
        Assert.Single(events, new Announced(1, Announcement.LastCard));
    }

    [Fact]
    public void Not_announcing_last_card_can_be_called_out_by_anyone_for_2_cards()
    {
        var r = Layout("5H", Pile, "QH 2D", "3D", "4D 6S");
        r.Play(0, "QH");

        var result = r.Ok(new CallOut(2, 0)); // out of turn: it's player 1's turn

        Assert.Contains(new CalledOut(2, 0, 2), result.Events);
        Assert.Equal(3, r.HandSize(0));
    }

    [Fact]
    public void Announcing_with_the_play_is_safe()
    {
        var r = Layout("5H", Pile, "QH 2D", "3D", "4D 6S");
        r.Ok(new PlayCards(0, Cs("QH"), Announce: Announcement.LastCard));
        Assert.False(r.CanCallOut(0));
    }

    [Fact]
    public void Announcing_right_after_playing_is_risky_but_counts()
    {
        var r = Layout("5H", Pile, "QH 2D", "3D", "4D 6S");
        r.Play(0, "QH");
        r.Ok(new Announce(0, Announcement.LastCard));
        Assert.False(r.CanCallOut(0));
    }

    [Fact]
    public void Callout_window_is_10_seconds()
    {
        var r = Layout("5H", Pile, "QH 2D", "3D", "4D 6S");
        r.Play(0, "QH");
        r.Tick(TimeSpan.FromSeconds(10));
        Assert.True(r.CanCallOut(0));

        r.Tick(TimeSpan.FromSeconds(1));
        Assert.False(r.CanCallOut(0));
    }

    [Fact]
    public void A_wrong_callout_makes_the_caller_draw_2()
    {
        var r = Layout("5H", Pile, "QH 2D 4S", "3D", "6S");
        r.Play(0, "QH");

        var result = r.Ok(new CallOut(2, 0)); // player 0 still holds 2 cards

        Assert.Contains(new WrongCallout(2, 0, 2), result.Events);
        Assert.Equal(3, r.HandSize(2));
        Assert.Equal(2, r.HandSize(0));
    }

    [Fact]
    public void You_cannot_be_called_out_during_your_turn_before_playing()
    {
        // Player 1 has had one card since the deal; nothing has been played, so a callout is wrong.
        var r = Layout("5H", Pile, "QH 2D", "3D", "6S");
        Assert.False(r.CanCallOut(1));
        r.Ok(new CallOut(0, 1));
        Assert.Equal(4, r.HandSize(0));
    }

    [Fact]
    public void Calling_out_yourself_or_an_unknown_player_is_rejected()
    {
        var r = Layout("5H", Pile, "QH 2D", "3D", "6S");
        r.Fails(new CallOut(0, 0));
        r.Fails(new CallOut(0, 9));
    }
}

public class LockTests
{
    // Three 6s go down (starting 6H, then 6C 6D stacked); player 1 holds the fourth 6.
    private static readonly string Pile = NeverLegalOn5H("2C", "3D", "4S", "5S", "2S", "KD");

    [Fact]
    public void Any_player_can_call_a_lock_and_wins_with_no_extra_penalty()
    {
        var r = Layout("6H", Pile, "6C 6D 2C", "6S 3D", "4S 2S");
        r.Play(0, "6C 6D");
        r.Play(1, "6S");
        Assert.True(r.IsLockOnPile);

        r.Ok(new Announce(0, Announcement.Lock)); // not their turn, and they didn't complete it

        Assert.Equal(RoundEndReason.Lock, r.Result!.Reason);
        Assert.Equal(0, r.Result.Winner);
        Assert.Equal(3, r.Result.PointsLost[1]);
        Assert.Equal(6, r.Result.PointsLost[2]);
    }

    [Fact]
    public void Lock_can_be_announced_with_the_play_that_completes_it()
    {
        var r = Layout("6H", Pile, "6C 6D 2C", "6S 3D", "4S 2S");
        r.Play(0, "6C 6D");
        r.Ok(new PlayCards(1, Cs("6S"), Announce: Announcement.Lock));

        Assert.Equal(RoundEndReason.Lock, r.Result!.Reason);
        Assert.Equal(1, r.Result.Winner);
    }

    [Fact]
    public void Going_out_with_a_stack_needs_no_last_card()
    {
        var r = Layout("5H", NeverLegalOn5H(), "3H 3C", "KD", "QD");
        r.Play(0, "3H 3C"); // straight from two cards to none, without announcing

        Assert.Equal(TurnPhase.Cooldown, r.Phase);
        Assert.False(r.CanCallOut(0));
        r.Fails(new CallOut(1, 0));
    }

    [Fact]
    public void A_false_lock_call_forfeits_and_the_round_continues()
    {
        var r = Layout("5H", Pile, "QH 2D", "3D", "4D 6S");
        var result = r.Ok(new Announce(2, Announcement.Lock));

        Assert.Contains(result.Events, e => e is PlayerForfeited { Player: 2, Reason: ForfeitReason.FalseLockCall });
        Assert.Null(r.Result);
        Assert.Equal(0, r.CurrentPlayer);
    }

    [Fact]
    public void A_false_lock_call_on_your_own_turn_passes_play_on()
    {
        var r = Layout("5H", Pile, "QH 2D", "3D", "4D 6S");
        r.Ok(new Announce(0, Announcement.Lock));
        Assert.Equal(1, r.CurrentPlayer);
    }

    [Fact]
    public void A_lock_can_no_longer_be_called_once_another_card_is_played_on_it()
    {
        var r = Layout("6H", Pile, "6C 6D 2C", "6S 3D", "4S 2S");
        r.Play(0, "6C 6D");
        r.Play(1, "6S");
        r.Play(2, "4S");

        r.Ok(new Announce(0, Announcement.Lock));
        Assert.Equal(PlayerStatus.Forfeited, r.StatusOf(0));
    }

    [Fact]
    public void Jokers_never_form_a_lock()
    {
        var r = Layout("5H", NeverLegalOn5H(), "JokerA 2D", "JokerB 3D", "4S");
        r.Play(0, "JokerA", Suit.Hearts);
        r.Play(1, "JokerB", Suit.Hearts);
        Assert.False(r.IsLockOnPile);
    }
}

public class SlamTests
{
    private static readonly string Pile = NeverLegalOn5H("2C", "4S", "5S", "3D");

    private static Round SlamSetup()
    {
        // Player 1's only card is the fourth 6.
        var r = Layout("6H", Pile, "6C 6D 2C", "6S", "4S 5S");
        r.Play(0, "6C 6D");
        return r;
    }

    [Fact]
    public void Slam_announced_with_the_last_card_costs_every_loser_25_extra()
    {
        var r = SlamSetup();
        r.Ok(new PlayCards(1, Cs("6S"), Announce: Announcement.Lock));

        Assert.Equal(RoundEndReason.Slam, r.Result!.Reason);
        Assert.Equal(1, r.Result.Winner);
        Assert.Equal(2 + 25, r.Result.PointsLost[0]);
        Assert.Equal(9 + 25, r.Result.PointsLost[2]);
    }

    [Fact]
    public void Slam_announced_late_by_the_player_still_counts()
    {
        var r = SlamSetup();
        r.Play(1, "6S");
        Assert.Equal(TurnPhase.Cooldown, r.Phase);

        r.Ok(new Announce(1, Announcement.Lock));
        Assert.Equal(RoundEndReason.Slam, r.Result!.Reason);
    }

    [Fact]
    public void Slam_reversal_swaps_hands_and_the_caller_wins()
    {
        var r = SlamSetup();
        r.Play(1, "6S");

        var result = r.Ok(new Announce(2, Announcement.Lock));

        Assert.Contains(new HandsSwapped(2, 1), result.Events);
        Assert.Equal(RoundEndReason.SlamReversal, r.Result!.Reason);
        Assert.Equal(2, r.Result.Winner);
        Assert.Empty(r.HandOf(2));
        Assert.Equal(9 + 25, r.Result.PointsLost[1]); // player 2's old cards plus the penalty
        Assert.Equal(2 + 25, r.Result.PointsLost[0]);
    }

    [Fact]
    public void Unannounced_slam_is_an_ordinary_win_when_nobody_calls_it()
    {
        var r = SlamSetup();
        r.Play(1, "6S");
        r.Settle();

        Assert.Equal(RoundEndReason.WentOut, r.Result!.Reason);
        Assert.Equal(2, r.Result.PointsLost[0]);
    }

    [Fact]
    public void A_lock_call_in_the_window_without_a_slam_forfeits_the_caller()
    {
        var r = Layout("5H", NeverLegalOn5H("3D", "4D"), "QH", "3D", "4D");
        r.Play(0, "QH");

        r.Ok(new Announce(1, Announcement.Lock));
        r.Settle();

        Assert.Equal(0, r.Result!.Winner);
        Assert.Equal(3 + 1, r.Result.PointsLost[1]);
        Assert.Equal(4, r.Result.PointsLost[2]);
    }
}

public class ReminderTests
{
    [Fact]
    public void Standard_play_never_reminds()
    {
        var r = Layout("6H", NeverLegalOn5H(), "6C 6D 2C", "6S 3D", "4S 2S");
        r.Play(0, "6C 6D");
        r.Play(1, "6S");
        Assert.Equal(Announcement.None, r.Reminders(2));
    }

    [Fact]
    public void Assisted_mode_reminds_about_locks_and_last_card()
    {
        var options = Instant with { AnnouncementReminders = true };
        var r = Layout(options, "6H", NeverLegalOn5H(), "6C 6D 2C", "6S 3D", "4S 2S");
        Assert.Equal(Announcement.None, r.Reminders(0));

        r.Play(0, "6C 6D");
        Assert.Equal(Announcement.LastCard, r.Reminders(0)); // down to one card, not announced
        r.Play(1, "6S");
        Assert.True(r.Reminders(2).HasFlag(Announcement.Lock));
    }
}

public class AgentTests
{
    [Fact]
    public void Simple_agent_answers_an_attack_when_it_can()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 2D", "7C 3D", "4S");
        r.Play(0, "7H");
        var action = new SimpleAgent(new Random(0)).ChooseAction(r, 1);
        Assert.Equal(Cs("7C"), ((PlayCards)action).Cards);
    }

    [Fact]
    public void Attentive_agent_calls_a_lock()
    {
        var r = Layout("6H", NeverLegalOn5H(), "6C 6D 2C", "6S 3D", "4S 2S");
        r.Play(0, "6C 6D");
        r.Play(1, "6S");
        Assert.Equal(new Announce(2, Announcement.Lock), new SimpleAgent(new Random(0)).React(r, 2));
    }

    [Fact]
    public void Inattentive_agent_never_calls()
    {
        var r = Layout("6H", NeverLegalOn5H(), "6C 6D 2C", "6S 3D", "4S 2S");
        r.Play(0, "6C 6D");
        r.Play(1, "6S");
        Assert.Null(new SimpleAgent(new Random(0), attentiveness: 0).React(r, 2));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Agents_finish_many_random_rounds_without_illegal_moves(int players)
    {
        for (var seed = 0; seed < 50; seed++)
        {
            var rng = new Random(seed);
            var round = Round.Deal(GameOptions.Standard, Enumerable.Range(0, players).ToList(), dealer: 0, dealSize: 8, rng);
            var agents = round.Players.ToDictionary(p => p, _ => (IAgent)new SimpleAgent(rng, attentiveness: 0.3));
            RoundRunner.PlayOut(round, agents);
        }
    }
}

public class HandAndTableTests
{
    [Fact]
    public void Players_can_rearrange_their_hand_at_any_time()
    {
        var r = Layout("5H", NeverLegalOn5H(), "QH 2D", "3D 4D 6S", "KS");
        r.Ok(new ArrangeHand(1, Cs("6S 3D 4D"))); // not their turn
        Assert.Equal(Cs("6S 3D 4D"), r.HandOf(1));

        r.Fails(new ArrangeHand(1, Cs("6S 3D")));
        r.Fails(new ArrangeHand(1, Cs("6S 3D QH")));
    }

    [Fact]
    public void Play_history_lists_every_play_in_order()
    {
        var r = Layout("5H", NeverLegalOn5H(), "QH 2D", "QC 3D", "KS");
        r.Play(0, "QH");
        r.Play(1, "QC");
        Assert.Equal(new[] { 0, 1 }, r.PlayHistory.Select(p => p.Player));
    }

    [Fact]
    public void Reaction_delay_holds_the_next_turn_action_but_not_lock_calls()
    {
        var options = Instant with { TurnReactionDelay = TimeSpan.FromSeconds(2) };
        var r = Layout(options, "6H", NeverLegalOn5H(), "6C 6D 2C", "6S 3D", "4S 2S");
        r.Play(0, "6C 6D");
        r.PlayFails(1, "6S");

        r.Tick(TimeSpan.FromSeconds(2));
        r.Play(1, "6S");
        r.PlayFails(2, "4S");
        r.Ok(new Announce(0, Announcement.Lock));
        Assert.Equal(0, r.Result!.Winner);
    }

    [Fact]
    public void Agents_cope_with_a_reaction_delay()
    {
        var options = Instant with { TurnReactionDelay = TimeSpan.FromSeconds(1.5) };
        var rng = new Random(3);
        var round = Round.Deal(options, new[] { 0, 1, 2 }, dealer: 0, dealSize: 6, rng);
        RoundRunner.PlayOut(round, round.Bots());
        Assert.NotNull(round.Result);
    }
}

public class ReviewAndDisplayTests
{
    [Fact]
    public void Standard_pause_between_turns_is_3_seconds_and_review_is_the_last_4_plays()
    {
        Assert.Equal(TimeSpan.FromSeconds(3), GameOptions.Standard.TurnReactionDelay);
        Assert.Equal(4, GameOptions.Standard.ReviewablePlays);
    }

    [Fact]
    public void Players_can_review_only_the_last_4_plays()
    {
        // Hearts back and forth: QH, 4H, KH, 6H, AH.
        var r = Layout("5H", NeverLegalOn5H(), "QH KH AH 2D", "4H 6H 3D");
        r.Play(0, "QH");
        r.Play(1, "4H");
        r.Play(0, "KH");
        r.Play(1, "6H");
        r.Play(0, "AH");

        Assert.Equal(5, r.PlayHistory.Count());
        Assert.Equal(Cs("4H KH 6H AH"), r.ReviewablePlays.Select(p => p.Cards[0]));
    }

    [Fact]
    public void Hand_display_is_public_and_can_be_changed_any_time()
    {
        var r = Layout("5H", NeverLegalOn5H(), "QH 2D", "3D 4D 6S", "KS");
        var result = r.Ok(new SetHandDisplay(1, HandDisplay.Split, 2));

        Assert.Contains(new HandDisplayChanged(1, HandDisplay.Split, 2), result.Events);
        Assert.Equal((HandDisplay.Split, 2), r.DisplayOf(1));
        r.Fails(new SetHandDisplay(1, HandDisplay.Split, 0));
        r.Fails(new SetHandDisplay(1, HandDisplay.Stacked, 2));
    }

    [Fact]
    public void Standard_display_limits()
    {
        var o = GameOptions.Standard;
        Assert.Equal(3, o.HandDisplayTurnsPerRound);
        Assert.Equal(2, o.StackedDisplayTurns);
        Assert.Equal(3, o.SplitDisplayTurns);
        Assert.Equal(10, o.OverflowHandSize);
    }

    [Fact]
    public void Switching_displays_within_one_turn_uses_that_turn_once_and_standard_is_free()
    {
        var r = Layout("5H", NeverLegalOn5H(), "QH 2D", "3D");
        r.Ok(new SetHandDisplay(0, HandDisplay.Stacked));
        r.Ok(new SetHandDisplay(0, HandDisplay.Standard));
        r.Ok(new SetHandDisplay(0, HandDisplay.Split, 1));
        r.Ok(new SetHandDisplay(0, HandDisplay.Stacked));
        r.Ok(new SetHandDisplay(0, HandDisplay.Standard));
    }

    [Fact]
    public void Stacked_and_split_each_have_3_turns_a_round()
    {
        var r = Layout("5H", NeverLegalOn5H(), "2D", "3D");
        r.Ok(new SetHandDisplay(0, HandDisplay.Stacked)); // P0's turn 1: Stacked 1 of 3
        r.DrawAndPass(0);
        r.DrawAndPass(1); // turn 2: Stacked 2 of 3
        r.DrawAndPass(0);
        r.DrawAndPass(1); // turn 3: Stacked has run 2 in a row and reverts
        Assert.Equal((HandDisplay.Standard, 0), r.DisplayOf(0));

        r.Ok(new SetHandDisplay(0, HandDisplay.Stacked)); // Stacked 3 of 3
        r.DrawAndPass(0);
        r.DrawAndPass(1); // turn 4: Stacked's budget is spent
        Assert.Equal((HandDisplay.Standard, 0), r.DisplayOf(0));
        r.Fails(new SetHandDisplay(0, HandDisplay.Stacked));

        r.Ok(new SetHandDisplay(0, HandDisplay.Split, 1)); // Split has its own 3
    }

    [Fact]
    public void Hand_displays_can_be_turned_off()
    {
        var off = Layout(Instant with { HandDisplaysEnabled = false }, "5H", NeverLegalOn5H(), "QH 2D", "3D");
        off.Fails(new SetHandDisplay(0, HandDisplay.Stacked));
    }

    [Fact]
    public void Stacked_reverts_to_standard_after_2_of_the_players_turns()
    {
        var r = Layout("5H", NeverLegalOn5H(), "QH KH AH 2D", "4H 6H 3D");
        r.Ok(new SetHandDisplay(1, HandDisplay.Stacked)); // chosen outside P1's turn
        r.Play(0, "QH"); // P1's turn 1
        r.Play(1, "4H");
        r.Play(0, "KH"); // P1's turn 2
        Assert.Equal((HandDisplay.Stacked, 0), r.DisplayOf(1));
        r.Play(1, "6H");
        var result = r.Play(0, "AH"); // P1's turn 3

        Assert.Contains(new HandDisplayChanged(1, HandDisplay.Standard, 0, Expired: true), result.Events);
        Assert.Equal((HandDisplay.Standard, 0), r.DisplayOf(1));
    }

    [Fact]
    public void Split_reverts_after_3_turns_counting_the_turn_it_was_chosen_in()
    {
        var r = Layout("5H", NeverLegalOn5H(), "QH KH AH 2D", "4H 6H 3H 3D");
        r.Ok(new SetHandDisplay(0, HandDisplay.Split, 1)); // during P0's turn 1
        r.Play(0, "QH");
        r.Play(1, "4H"); // P0's turn 2
        r.Play(0, "KH");
        r.Play(1, "6H"); // P0's turn 3
        Assert.Equal((HandDisplay.Split, 1), r.DisplayOf(0));
        r.Play(0, "AH");
        r.Play(1, "3H"); // P0's turn 4

        Assert.Equal((HandDisplay.Standard, 0), r.DisplayOf(0));
    }

    [Fact]
    public void Overflow_is_forced_on_big_hands_and_cant_be_chosen_or_bluffed()
    {
        var r = Layout(Instant with { OverflowHandSize = 3 }, "5H", NeverLegalOn5H(), "QH 2D", "3D 4D 6D");
        r.Fails(new SetHandDisplay(0, HandDisplay.Overflow));
        r.Ok(new SetHandDisplay(0, HandDisplay.Stacked));

        Assert.Equal((HandDisplay.Overflow, 0), r.DisplayOf(1));
        r.Fails(new SetHandDisplay(1, HandDisplay.Stacked));
        r.Fails(new SetHandDisplay(1, HandDisplay.Split, 1));
        r.Ok(new SetHandDisplay(1, HandDisplay.Standard));

        r.DrawAndPass(0); // P0 reaches 3 cards: Overflow overrides Stacked
        Assert.Equal((HandDisplay.Overflow, 0), r.DisplayOf(0));
    }
}
