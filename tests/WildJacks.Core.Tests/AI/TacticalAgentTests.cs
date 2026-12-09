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
    public void It_draws_rather_than_set_up_a_lock()
    {
        var r = Layout("QH", NeverLegalOn5H(), "QS 2D 3D", "QC 2C");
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
}
