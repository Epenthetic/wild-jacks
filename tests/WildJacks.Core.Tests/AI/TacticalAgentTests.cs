using WildJacks.Core.AI;
using WildJacks.Core.Cards;
using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.AI;

public class TacticalAgentTests
{
    private static TacticalAgent Agent() => new(new Random(1));

    [Fact]
    public void It_doesnt_leave_three_of_a_kind_for_the_next_player()
    {
        var r = Layout("QH", NeverLegalOn5H(), "QS 2D 3D", "QC 5S KD");
        r.Play(0, "QS"); // two queens on top

        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(r, 1));
        Assert.Equal(Cs("5S"), action.Cards);
    }

    [Fact]
    public void It_takes_a_lock_when_it_can()
    {
        var r = Layout("QH", NeverLegalOn5H(), "QS QD 2D 3D", "QC 5S 4D");
        r.Play(0, "QS QD"); // three queens on top

        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(r, 1));
        Assert.Equal(Cs("QC"), action.Cards);
        Assert.True(action.Announce.HasFlag(Announcement.Lock));

        r.Ok(action);
        Assert.Equal((RoundEndReason.Lock, 1), (r.Result!.Reason, r.Result.Winner));
    }

    [Fact]
    public void It_draws_rather_than_set_up_a_likely_lock()
    {
        // The last queen is unseen and most unseen cards are in the next player's hand.
        var r = Layout("QH", "AD KD AC", "QS 2D 3D 4D 6D 10D KH", "QC 2C");
        r.Play(0, "QS");

        Assert.IsType<DrawCard>(Agent().ChooseAction(r, 1));
        r.Ok(new DrawCard(1));
        Assert.IsType<EndTurn>(Agent().ChooseAction(r, 1)); // the drawn card didn't help
    }

    [Fact]
    public void It_saves_draw_cards_when_the_target_isnt_a_threat()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 4H KD QC", "2C 3C 4C 6C 10C QS", "2S 3S 4S");
        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(r, 0));
        Assert.Equal(Cs("4H"), action.Cards);
    }

    [Fact]
    public void It_attacks_a_player_close_to_going_out()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 4H KD QC", "2C", "2S 3S 4S");
        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(r, 0));
        Assert.Equal(Cs("7H"), action.Cards);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void Tactical_agents_only_make_legal_moves(int players)
    {
        for (var seed = 0; seed < 25; seed++)
        {
            var rng = new Random(seed);
            var seats = Enumerable.Range(0, players).ToList();
            var round = Round.Deal(GameOptions.Standard, seats, dealer: players - 1, dealSize: 6, rng);
            var agents = seats.ToDictionary(p => p, _ => (IAgent)new TacticalAgent(rng, attentiveness: 0.5));

            var result = RoundRunner.PlayOut(round, agents);
            Assert.NotNull(result);
            Assert.DoesNotContain(round.Log, e => e is PlayerForfeited { Reason: ForfeitReason.FalseLockCall });
        }
    }

    [Fact]
    public void It_takes_a_long_shot_when_the_last_card_is_unlikely_to_be_next()
    {
        // Two queens on top, the last one unseen among many cards, and the next player holds only two.
        var r = Layout("QH", NeverLegalOn5H("QD"), "QS 2D 3D", "QC 2C");
        r.Play(0, "QS");

        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(r, 1));
        Assert.Equal(Cs("QC"), action.Cards);
    }

    [Theory]
    [InlineData(2, 46)]
    [InlineData(3, 34)]
    [InlineData(4, 27)]
    public void It_holds_its_own_against_simple_agents(int players, int minWinPercent)
    {
        // Seeded, so the result is fixed; guards against tuning changes that make the table's default opponent weak (ADR 0024).
        const int rounds = 1000;
        var wins = 0;
        for (var seed = 0; seed < rounds; seed++)
        {
            var rng = new Random(seed);
            var seats = Enumerable.Range(0, players).ToList();
            var dealer = (seed / players) % players;
            var round = Round.Deal(GameOptions.Standard, seats, dealer, dealSize: 6, rng);
            var tactical = seed % players;
            var agents = seats.ToDictionary(p => p, p => p == tactical ? (IAgent)new TacticalAgent(rng) : new SimpleAgent(rng, 0.3));
            if (RoundRunner.PlayOut(round, agents).Winner == tactical)
            {
                wins++;
            }
        }

        Assert.True(wins * 100 >= minWinPercent * rounds, $"tactical won {wins} of {rounds}");
    }

    // ------------------------------------------------------------------ 7/8/9 mixes (RULES.md "Stacking power cards", ADR 0060)

    private static readonly GameOptions MixesOff = Instant with { AllowSevenEightNineStacks = false };

    [Fact]
    public void It_plays_an_8_then_a_7_to_make_the_player_after_next_draw_when_they_are_close_to_going_out()
    {
        var r = Layout("5H", NeverLegalOn5H(), "8H 7C KD QS 2S", "QC KC 2C 3C 4C 6C", "QD");
        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(r, 0));
        Assert.Equal(Cs("8H 7C"), action.Cards);

        r.Ok(action);
        Assert.Equal(new[] { new AttackEffect(1, AttackKind.Skip, 0), new AttackEffect(2, AttackKind.Draw, 2) }, r.PendingAttack);
    }

    [Fact]
    public void It_doesnt_use_the_mixes_when_the_switch_is_off()
    {
        var r = Layout(MixesOff, "5H", NeverLegalOn5H(), "8H 7C KD QS 2S", "QC KC 2C 3C 4C 6C", "QD");
        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(r, 0));
        Assert.Equal(Cs("8H"), action.Cards);
    }

    [Fact]
    public void It_doesnt_play_a_mix_that_comes_back_to_attack_itself()
    {
        // 2 players: an 8 then a 7 skips the opponent and makes the agent draw.
        var two = Layout("5H", NeverLegalOn5H(), "8H 7C KD QS 2S", "QC");
        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(two, 0));
        Assert.DoesNotContain(two.PreviewEffects(0, action.Cards), e => e.Target == 0);

        // 3 players: 8, 7, 7 would come round to the agent; 8, 7 stops in time.
        var three = Layout("5H", NeverLegalOn5H(), "8H 7C 7D KD QS", "QC KC 2C 3C 4C 6C", "QD");
        action = Assert.IsType<PlayCards>(Agent().ChooseAction(three, 0));
        Assert.Equal(Cs("8H 7C"), action.Cards);
    }

    [Fact]
    public void With_2_players_it_seals_a_draw_with_a_9_and_plays_again()
    {
        var r = Layout("5H", NeverLegalOn5H(), "7H 9C KD QS", "QC 2C");
        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(r, 0));
        Assert.Equal(Cs("7H 9C"), action.Cards);

        r.Ok(action);
        Assert.Null(r.PendingAttack);
        Assert.Equal((4, 0), (r.HandSize(1), r.CurrentPlayer));
    }

    [Fact]
    public void It_doesnt_hand_the_turn_back_to_a_player_close_to_going_out()
    {
        // An 8 then a 9 would give the skipped player, who holds one card, the next turn.
        var r = Layout("5H", NeverLegalOn5H(), "8H 9C KS 2S", "QC", "QD KD 2D 3D 4D 6D");
        var action = Assert.IsType<PlayCards>(Agent().ChooseAction(r, 0));
        Assert.Equal(Cs("8H"), action.Cards);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Tactical_agents_play_the_new_mixes_only_when_the_switch_is_on(bool on)
    {
        var options = GameOptions.Standard with { AllowSevenEightNineStacks = on };
        var mixes = 0;
        for (var seed = 0; seed < 50; seed++)
        {
            var rng = new Random(seed);
            var seats = Enumerable.Range(0, 4).ToList();
            var round = Round.Deal(options, seats, dealer: 3, dealSize: 6, rng);
            var agents = seats.ToDictionary(p => p, _ => (IAgent)new TacticalAgent(rng));
            RoundRunner.PlayOut(round, agents);
            mixes += round.Log.OfType<CardsPlayed>().Count(e => Round.IsSevenEightNineMix(e.Cards));
        }

        Assert.Equal(on, mixes > 0);
    }
}
