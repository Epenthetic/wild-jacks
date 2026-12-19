using WildJacks.Core.AI;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Play;

public class LocalTableTests
{
    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(100);

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    public void A_whole_game_runs_with_a_bot_standing_in_for_the_human(int players, int seed)
    {
        var table = new LocalTable(GameOptions.Quick, players, humanSeat: 0, new Random(seed), timing: TableTiming.Instant);
        var human = new SimpleAgent(new Random(seed + 100));

        for (var frames = 0; table.Stage != TableStage.GameOver; frames++)
        {
            Assert.True(frames < 200_000, "The game didn't finish.");
            switch (table.Stage)
            {
                case TableStage.ChoosingDealSize:
                    table.ChooseDealSize(DealSizes.Default);
                    break;
                case TableStage.RoundOver:
                    Assert.NotNull(table.LastSummary);
                    table.NextRound();
                    break;
                default:
                    ActAsHuman(table, human);
                    table.Update(Frame);
                    table.ReadNewLines();
                    break;
            }
        }

        Assert.NotNull(table.Game.Winner);
    }

    [Fact]
    public void Once_the_human_is_eliminated_rounds_start_by_themselves()
    {
        var timing = TableTiming.Instant with { WatchRoundBreak = TimeSpan.FromSeconds(6) };
        for (var seed = 0; seed < 200; seed++)
        {
            var table = new LocalTable(GameOptions.Custom(60), 4, humanSeat: 0, new Random(seed), timing: timing);
            var human = new SimpleAgent(new Random(seed));
            for (var frames = 0; frames < 100_000 && table.Stage != TableStage.GameOver; frames++)
            {
                if (table.Stage == TableStage.RoundOver && table.HumanEliminated)
                {
                    Assert.Equal(TimeSpan.FromSeconds(6), table.NextRoundIn);
                    table.Update(TimeSpan.FromSeconds(5));
                    Assert.Equal(TableStage.RoundOver, table.Stage);
                    table.Update(TimeSpan.FromSeconds(1));
                    Assert.Equal(TableStage.Playing, table.Stage);
                    Assert.False(table.HumanInRound);
                    Assert.Null(table.View()!.MyHand.FirstOrDefault());
                    return;
                }

                switch (table.Stage)
                {
                    case TableStage.ChoosingDealSize:
                        table.ChooseDealSize(DealSizes.Default);
                        break;
                    case TableStage.RoundOver:
                        table.NextRound();
                        break;
                    default:
                        ActAsHuman(table, human);
                        table.Update(Frame);
                        break;
                }
            }
        }

        Assert.Fail("No game had the human eliminated while bots played on.");
    }

    [Fact]
    public void Bots_think_before_moving()
    {
        var table = BotTurnTable(out var bot);
        var before = table.Round!.Log.Count;

        table.Update(TimeSpan.FromSeconds(0.5));
        Assert.DoesNotContain(table.Round.Log.Skip(before), e => e is CardsPlayed p && p.Player == bot || e is CardDrawn d && d.Player == bot);

        for (var i = 0; i < 40 && table.Round.CurrentPlayer == bot; i++)
        {
            table.Update(Frame);
        }

        Assert.NotEqual(bot, table.Round.CurrentPlayer);
    }

    [Fact]
    public void A_human_dealer_chooses_the_deal_size()
    {
        var table = Enumerable.Range(0, 50)
            .Select(seed => new LocalTable(GameOptions.Standard, 3, humanSeat: 0, new Random(seed)))
            .First(t => t.Stage == TableStage.ChoosingDealSize);
        Assert.Null(table.Round);
        Assert.False(table.Apply(new DrawCard(0)).Succeeded);

        table.ChooseDealSize(6);
        Assert.Equal(TableStage.Playing, table.Stage);
        Assert.Equal(0, table.Round!.Dealer);
        Assert.Equal(6, table.Round.HandOf(0).Count); // the dealer is never hit by the starting card
    }

    [Fact]
    public void The_human_can_only_act_for_their_own_seat()
    {
        var table = new LocalTable(GameOptions.Standard, 2, humanSeat: 0, new Random(3));
        if (table.Stage == TableStage.ChoosingDealSize)
        {
            table.ChooseDealSize(4);
        }

        Assert.False(table.Apply(new DrawCard(1)).Succeeded);
    }

    [Fact]
    public void Every_action_for_another_seat_is_rejected_and_changes_nothing()
    {
        // THREAT-MODEL I9. A sneak game with at least one play, so inspecting and challenging have something to act on.
        var options = Instant with { SneakCardsAllowed = true };
        var table = new LocalTable(options, 3, humanSeat: 0, new Random(7), timing: TableTiming.Instant);
        var human = new SimpleAgent(new Random(7), attentiveness: 0);
        for (var frames = 0; table.Stage != TableStage.Playing || table.Round!.ReviewablePlays.Count == 0; frames++)
        {
            Assert.True(frames < 10_000, "No play was made.");
            if (table.Stage == TableStage.ChoosingDealSize)
            {
                table.ChooseDealSize(DealSizes.Default);
                continue;
            }

            if (table.Stage == TableStage.RoundOver)
            {
                table.NextRound();
                continue;
            }

            ActAsHuman(table, human);
            table.Update(Frame);
        }

        var round = table.Round!;
        foreach (var bot in new[] { 1, 2 })
        {
            Assert.Equal(PlayerStatus.Active, round.StatusOf(bot));
            var hand = round.HandOf(bot).ToList();
            var others = new PlayerAction[]
            {
                new DrawCard(bot),
                new PlayCards(bot, hand.Take(1).ToList()),
                new EndTurn(bot),
                new AcceptAttack(bot),
                new Announce(bot, Announcement.LastCard),
                new Announce(bot, Announcement.Lock), // a false call would forfeit the bot
                new CallOut(bot, 0),
                new ArrangeHand(bot, Enumerable.Reverse(hand).ToList()),
                new Challenge(bot),
                new InspectPlay(bot),
                new StopInspecting(bot),
                new SetHandDisplay(bot, HandDisplay.Stacked),
            };

            foreach (var action in others)
            {
                var before = StateOf(round);
                var view = table.View()!;
                var result = table.Apply(action);

                Assert.False(result.Succeeded, $"{action} was accepted for another seat.");
                Assert.Equal("You can only act for your own seat.", result.Error);
                Assert.Equal(before, StateOf(round));
                Assert.Equal(view.Seats, table.View()!.Seats);
                Assert.Equal(view.MyHand, table.View()!.MyHand);
                Assert.Same(round, table.Round);
            }
        }
    }

    [Fact]
    public void A_viewer_who_forfeits_loses_the_inspected_view()
    {
        // THREAT-MODEL I8 (the ADR 0044 regression): InspectingOf is null once the viewer is no longer active.
        var options = Instant with { SneakCardsAllowed = true };
        var r = Layout(options, "5H", NeverLegalOn5H("2C 6S KD 3D 4D 6D 10D"), "6H 2C 6S KD", "3D 4D", "6D 10D");
        var game = new Game(options, 3, new Random(0));
        r.Play(0, "6H 2C 6S");
        r.Ok(new InspectPlay(2));
        Assert.Equal(Cs("6H 2C 6S"), TableView.For(game, r, options, 2, p => $"P{p}").RecentPlays[^1].Shown);

        r.Ok(new Announce(2, Announcement.Lock)); // a false call: player 2 forfeits, the round goes on
        Assert.Equal(PlayerStatus.Forfeited, r.StatusOf(2));
        Assert.Equal(TurnPhase.AwaitingPlay, r.Phase);

        Assert.Null(r.InspectingOf(2));
        var view = TableView.For(game, r, options, 2, p => $"P{p}");
        Assert.Equal(Cs("6S"), view.RecentPlays[^1].Shown);
        Assert.Equal(3, view.RecentPlays[^1].CardCount);
        Assert.False(TableView.For(game, r, options, 0, p => $"P{p}").Seats[2].IsInspecting);
        r.Fails(new InspectPlay(2)); // and can't inspect again
    }

    [Fact]
    public void An_inspected_play_that_leaves_the_reviewable_plays_takes_the_inspection_with_it()
    {
        // THREAT-MODEL I8 (ADR 0044): after 4 later plays the inspected play is gone, and no later stack is shown in full.
        var options = Instant with { SneakCardsAllowed = true };
        var r = Layout(
            options, "5H", NeverLegalOn5H("2C 6S KC QD 6C 4C 4D 3D QC 10D AS"), "6H 2C 6S KC QD", "6C 4C 4D 3D", "QC 10D AS");
        var game = new Game(options, 3, new Random(0));
        TableView ViewOf2() => TableView.For(game, r, options, 2, p => $"P{p}");

        r.Play(0, "6H 2C 6S");
        r.Play(1, "6C");
        r.Ok(new InspectPlay(2, PlaysBack: 1)); // not the latest play, so a plays-back index would drift
        Assert.Equal(Cs("6H 2C 6S"), ViewOf2().RecentPlays[0].Shown);
        r.Play(2, "QC");
        r.Play(0, "KC");

        Assert.Equal(3, r.InspectingOf(2)); // the oldest reviewable play, still inspected
        Assert.Equal(Cs("6H 2C 6S"), ViewOf2().RecentPlays[0].Shown);

        r.Play(1, "4C 4D");

        Assert.Null(r.InspectingOf(2));
        var view = ViewOf2();
        Assert.DoesNotContain(view.RecentPlays, p => p.Player == 0 && p.CardCount == 3);
        Assert.Equal(Cs("4D"), view.RecentPlays[^1].Shown); // a later stack: top card only
        Assert.Equal(2, view.RecentPlays[^1].CardCount);
        Assert.All(view.RecentPlays.Where(p => p.Player != 2), p => Assert.Single(p.Shown));
        Assert.False(TableView.For(game, r, options, 0, p => $"P{p}").Seats[2].IsInspecting);
    }

    [Fact]
    public void The_view_shows_opponents_counts_but_not_their_cards()
    {
        var table = new LocalTable(GameOptions.Standard, 3, humanSeat: 1, new Random(5));
        if (table.Stage == TableStage.ChoosingDealSize)
        {
            table.ChooseDealSize(4);
        }

        var view = table.View()!;
        Assert.Equal(table.Round!.HandOf(1), view.MyHand.Select(s => s.Card));
        Assert.All(view.MyHand, s => Assert.True(s.Visible));
        var opponent = view.Seats.Single(s => s.Player == 2);
        Assert.Equal(table.Round.HandOf(2).Count, opponent.SpreadCards);
        Assert.False(opponent.HasStack);
        Assert.Equal("You", view.Seats.Single(s => s.IsViewer).Name);
    }

    [Fact]
    public void A_stacked_hand_shows_only_its_top_card_to_everyone_including_its_owner()
    {
        var r = Layout("5H", NeverLegalOn5H(), "QH KH 2D", "3D 4D");
        var game = new Game(Instant, 2, new Random(0));
        r.Ok(new SetHandDisplay(0, HandDisplay.Stacked));

        var mine = TableView.For(game, r, Instant, 0, p => $"P{p}");
        Assert.Equal(new[] { true, false, false }, mine.MyHand.Select(s => s.Visible));
        var theirs = TableView.For(game, r, Instant, 1, p => $"P{p}").Seats[0];
        Assert.Equal((0, true), (theirs.SpreadCards, theirs.HasStack));
    }

    [Fact]
    public void In_sneak_games_others_see_only_the_top_of_a_stack_until_they_inspect()
    {
        var options = Instant with { SneakCardsAllowed = true };
        var r = Layout(options, "5H", NeverLegalOn5H(), "6H 2C 6S KD", "3D 4D");
        var game = new Game(options, 2, new Random(0));
        r.Play(0, "6H 2C 6S");

        Assert.Equal(Cs("6S"), TableView.For(game, r, options, 1, p => $"P{p}").RecentPlays[^1].Shown);
        Assert.Equal(Cs("6H 2C 6S"), TableView.For(game, r, options, 0, p => $"P{p}").RecentPlays[^1].Shown);

        r.Ok(new InspectPlay(1));
        var inspected = TableView.For(game, r, options, 1, p => $"P{p}");
        Assert.Equal(Cs("6H 2C 6S"), inspected.RecentPlays[^1].Shown);
        Assert.True(TableView.For(game, r, options, 0, p => $"P{p}").Seats[1].IsInspecting);
    }

    [Fact]
    public void An_inspected_play_stays_the_one_shown_when_later_plays_arrive()
    {
        var options = Instant with { SneakCardsAllowed = true };
        var r = Layout(options, "5H", NeverLegalOn5H(), "6H 2C 6S KD", "6D 2D 6C 4D", "3D");
        var game = new Game(options, 3, new Random(0));
        r.Play(0, "6H 2C 6S");
        r.Ok(new InspectPlay(2));

        r.Play(1, "6D 2D 6C"); // a later stack moves into the slot that was inspected

        Assert.Equal(1, r.InspectingOf(2));
        var view = TableView.For(game, r, options, 2, p => $"P{p}");
        Assert.Equal(Cs("6C"), view.RecentPlays[^1].Shown); // never inspected: top card only
        Assert.Equal(Cs("6H 2C 6S"), view.RecentPlays[^2].Shown);
    }

    [Fact]
    public void Log_lines_hide_other_players_draws_and_sneak_stacks()
    {
        var text = new EventText(viewer: 0, p => p == 0 ? "You" : $"Bot {p}", showOthersStacks: false);

        Assert.Equal("You drew 7♥.", text.Describe(new CardDrawn(0, C("7H"), Forced: false)));
        Assert.Equal("Bot 1 drew a card.", text.Describe(new CardDrawn(1, C("7H"), Forced: false)));
        Assert.Equal("You are skipped (skip card).", text.Describe(new PlayerSkipped(0, SkipReason.SkipCard)));
        Assert.Equal("Bot 1 is skipped (skip card).", text.Describe(new PlayerSkipped(1, SkipReason.SkipCard)));
        Assert.DoesNotContain("2♣", text.Describe(new CardsPlayed(1, Cs("6H 2C 6S"), null, false)));
        Assert.Contains("6♠", text.Describe(new CardsPlayed(1, Cs("6H 2C 6S"), null, false)));
        Assert.Null(text.Describe(new HandArranged(1, Cs("3D 4D"))));
        Assert.Equal("Bot 1 is inspecting a play.", text.Describe(new PlayInspected(1, 0, Cs("6H 2C 6S"))));
    }

    private static LocalTable BotTurnTable(out int bot)
    {
        for (var seed = 0; ; seed++)
        {
            var table = new LocalTable(Instant, 2, humanSeat: 0, new Random(seed));
            if (table.Stage == TableStage.Playing && table.Round!.CurrentPlayer == 1 && table.Round.Phase == TurnPhase.AwaitingPlay)
            {
                bot = 1;
                return table;
            }
        }
    }

    private static void ActAsHuman(LocalTable table, IAgent human)
    {
        var round = table.Round!;
        if (round.Phase == TurnPhase.Finished || !table.HumanInRound)
        {
            return;
        }

        if (human.React(round, table.HumanSeat) is { } reaction)
        {
            table.Apply(reaction);
        }

        if (table.Stage == TableStage.Playing && table.View() is { IsMyTurn: true, WaitRemaining.Ticks: 0 })
        {
            var result = table.Apply(human.ChooseAction(round, table.HumanSeat));
            Assert.True(result.Succeeded, result.Error);
        }
    }
}
