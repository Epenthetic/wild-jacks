using WildJacks.Core.Play;
using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Rules;

/// <summary>Looking back at the pile: a public viewing state, never more than the reviewable plays (ADR 0014).</summary>
public class ReviewTests
{
    private static TableView ViewOf(Round r, GameOptions options, int viewer) =>
        TableView.For(new Game(options, r.Players.Count, new Random(0)), r, options, viewer, p => $"P{p}");

    [Fact]
    public void Looking_back_toggles_and_everyone_sees_it()
    {
        var r = Layout("5H", NeverLegalOn5H(), "QH KD", "4H 3D", "6D 10D");
        r.Play(0, "QH");

        var started = r.Ok(new ReviewPlays(2)); // out of turn: player 1 is up
        Assert.Equal(new GameEvent[] { new ReviewingPlays(2) }, started.Events);
        Assert.True(r.IsReviewing(2));
        Assert.False(r.IsReviewing(0));
        Assert.True(ViewOf(r, Instant, 0).Seats[2].IsReviewing); // public: other players see it
        Assert.True(ViewOf(r, Instant, 2).Seats[2].IsReviewing);
        Assert.False(ViewOf(r, Instant, 0).Seats[1].IsReviewing);
        Assert.Contains("already", r.Fails(new ReviewPlays(2)));

        var stopped = r.Ok(new StopReviewing(2));
        Assert.Equal(new GameEvent[] { new ReviewingStopped(2) }, stopped.Events);
        Assert.False(r.IsReviewing(2));
        Assert.False(ViewOf(r, Instant, 0).Seats[2].IsReviewing);
        r.Fails(new StopReviewing(2));
    }

    [Fact]
    public void Looking_back_changes_nothing_else_and_does_not_pause_the_round()
    {
        var options = GameOptions.Standard; // with the pause between turns
        var r = Layout(options, "5H", NeverLegalOn5H(), "QH KD", "4H 3D", "6D 10D");
        r.Play(0, "QH");
        var before = StateOf(r);

        r.Ok(new ReviewPlays(1)); // even the player whose turn it is
        r.Ok(new StopReviewing(1));

        var after = StateOf(r).Split('\n');
        var expected = before.Split('\n');
        Assert.Equal(expected.Where(l => !l.StartsWith("log=")), after.Where(l => !l.StartsWith("log=")));

        r.Ok(new ReviewPlays(1));
        Assert.Contains("Wait", r.PlayFails(1, "4H")); // the pause between turns runs as usual
        r.Tick(options.TurnReactionDelay);
        r.Play(1, "4H"); // and the viewer can play while looking
        Assert.True(r.IsReviewing(1));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(2)]
    public void The_view_never_holds_more_than_the_reviewable_plays(int reviewable)
    {
        var options = Instant with { ReviewablePlays = reviewable };
        var r = Layout(options, "5H", NeverLegalOn5H(), "QH KH AH 2D", "4H 6H 3D");
        r.Ok(new ReviewPlays(1));
        Assert.Empty(ViewOf(r, options, 1).RecentPlays); // nothing played yet: the view can still open

        foreach (var (player, card) in new[] { (0, "QH"), (1, "4H"), (0, "KH"), (1, "6H"), (0, "AH") })
        {
            r.Play(player, card);
            var view = ViewOf(r, options, 1);
            Assert.True(view.RecentPlays.Count <= reviewable);
            Assert.Equal(r.ReviewablePlays.Select(p => p.Cards), view.RecentPlays.Select(p => p.Shown));
        }

        Assert.Equal(5, r.PlayHistory.Count());
        Assert.Equal(reviewable, ViewOf(r, options, 1).RecentPlays.Count);
        Assert.True(r.IsReviewing(1));
    }

    [Fact]
    public void Looking_back_shows_only_the_top_of_a_sneak_stack()
    {
        var options = Instant with { SneakCardsAllowed = true };
        var r = Layout(options, "5H", NeverLegalOn5H(), "6H 2C 6S KD", "3D 4D", "6D 10D");
        r.Play(0, "6H 2C 6S");

        r.Ok(new ReviewPlays(1));
        Assert.Equal(Cs("6S"), ViewOf(r, options, 1).RecentPlays[^1].Shown); // inspecting is still needed to see a whole stack
        r.Ok(new InspectPlay(1));
        Assert.Equal(Cs("6H 2C 6S"), ViewOf(r, options, 1).RecentPlays[^1].Shown);
        Assert.True(r.IsReviewing(1)); // inspecting from the view keeps it open
    }

    [Fact]
    public void Looking_back_keeps_a_sneak_play_open_to_an_early_catch()
    {
        var options = Instant with { SneakCardsAllowed = true };
        var r = Layout(options, "5H", NeverLegalOn5H(), "6H 2C 6S KD", "3D 4D", "6D 10D");
        r.Play(0, "6H 2C 6S");

        r.Ok(new ReviewPlays(2));
        r.Ok(new StopReviewing(2));

        var caught = Assert.Single(r.Ok(new Challenge(1)).Events.OfType<SneakCaught>());
        Assert.False(caught.Late); // viewing isn't a move: the play is still undone exactly
    }

    [Fact]
    public void A_player_who_forfeits_stops_looking_back()
    {
        var r = Layout("5H", NeverLegalOn5H(), "QH KD", "4H 3D", "6D 10D");
        r.Ok(new ReviewPlays(2));
        r.Ok(new Announce(2, Announcement.Lock)); // a false call: player 2 forfeits

        Assert.False(r.IsReviewing(2));
        Assert.False(ViewOf(r, Instant, 0).Seats[2].IsReviewing);
        r.Fails(new ReviewPlays(2));
        r.Fails(new StopReviewing(2));
    }

    [Fact]
    public void The_log_says_who_is_looking_back()
    {
        var text = new EventText(viewer: 0, p => p == 0 ? "You" : $"Bot {p}");

        Assert.Equal("Bot 1 is looking back at the pile.", text.Describe(new ReviewingPlays(1)));
        Assert.Equal("You're looking back at the pile.", text.Describe(new ReviewingPlays(0)));
        Assert.Null(text.Describe(new ReviewingStopped(1)));
    }

    [Fact]
    public void Computer_players_never_look_back()
    {
        var table = new LocalTable(GameOptions.Quick, 3, humanSeat: 0, new Random(4), timing: TableTiming.Instant);
        var human = new WildJacks.Core.AI.SimpleAgent(new Random(9));
        for (var frames = 0; table.Stage != TableStage.GameOver; frames++)
        {
            Assert.True(frames < 200_000, "The game didn't finish.");
            switch (table.Stage)
            {
                case TableStage.ChoosingDealSize:
                    table.ChooseDealSize(DealSizes.Default);
                    break;
                case TableStage.RoundOver:
                    Assert.DoesNotContain(table.Round!.Log, e => e is ReviewingPlays or ReviewingStopped);
                    table.NextRound();
                    break;
                default:
                    var round = table.Round!;
                    if (table.HumanInRound && round.CurrentPlayer == table.HumanSeat && round.Phase is TurnPhase.AwaitingPlay or TurnPhase.AwaitingAnswer)
                    {
                        table.Apply(human.ChooseAction(round, table.HumanSeat));
                    }

                    table.Update(TimeSpan.FromMilliseconds(100));
                    break;
            }
        }

        Assert.DoesNotContain(table.Round!.Log, e => e is ReviewingPlays or ReviewingStopped);
        Assert.NotNull(table.Game.Winner);
    }
}
