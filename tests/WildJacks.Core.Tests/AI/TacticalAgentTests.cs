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
}
