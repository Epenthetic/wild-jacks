using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using WildJacks.Core.Rules;

namespace WildJacks.Core.Tests.Play;

public class LessonTests
{
    private static readonly TimeSpan Frame = TimeSpan.FromSeconds(0.1);

    private static LocalTable Start() => LocalTable.ForLesson(GameOptions.Standard, new Random(1));

    /// <summary>Runs the table until the lesson wants something (or the round is over).</summary>
    private static void Wait(LocalTable table)
    {
        for (var i = 0; i < 1000 && table.Stage == TableStage.Playing && table.Lesson!.Current is null; i++)
        {
            table.Update(Frame);
        }
    }

    private static ApplyResult Do(LocalTable table, PlayerAction action)
    {
        var result = table.Apply(action);
        for (var i = 0; i < 100 && !result.Succeeded; i++)
        {
            table.Update(Frame); // the pause after the last play
            result = table.Apply(action);
        }

        return result;
    }

    /// <summary>Follows the lesson until <paramref name="stop"/>, checking every step's action is accepted.</summary>
    private static void Follow(LocalTable table, Func<LessonStep, bool>? stop = null)
    {
        for (var i = 0; i < 100 && table.Stage == TableStage.Playing; i++)
        {
            Wait(table);
            if (table.Lesson!.Current is not { } step || stop?.Invoke(step) == true)
            {
                return;
            }

            if (step.Expected is { } action)
            {
                Assert.True(Do(table, action).Succeeded, step.Text);
            }
            else
            {
                table.ContinueLesson();
            }
        }
    }

    [Fact]
    public void Following_the_steps_wins_the_round()
    {
        var table = Start();
        Follow(table);

        Assert.True(table.Lesson!.Finished);
        Assert.Equal(TableStage.RoundOver, table.Stage);
        Assert.Equal((Lesson.Student, RoundEndReason.WentOut), (table.LastSummary!.Result.Winner, table.LastSummary.Result.Reason));
    }

    [Fact]
    public void Opponents_follow_their_script_and_say_last_card()
    {
        var table = Start();
        Follow(table);

        var plays = table.Round!.PlayHistory.Select(p => $"{p.Player}:{string.Join('+', p.Cards.Select(CardText.Short))}");
        Assert.Equal("0:3♥ 1:8♥ 0:8♠ 2:8♣ 1:K♣ 2:2♣ 0:J♥ 1:2♦ 2:7♦ 0:7♠ 2:10♠ 0:4♠+4♦ 1:6♦ 2:Q♦ 0:Q♥", string.Join(' ', plays));
        Assert.Contains(new Announced(2, Announcement.LastCard), table.Round.Log);
        Assert.Equal(4, table.Round.Log.OfType<CardDrawn>().Count(e => e.Player == 1));
    }

    [Fact]
    public void Every_card_is_in_play_once()
    {
        var round = Start().Round!;
        var held = round.Players.SelectMany(round.HandOf).ToList();
        Assert.Equal(held.Count, held.Distinct().Count());
        Assert.Equal(Deck.Size, held.Count + 1 + round.DrawPileCount);
    }

    [Fact]
    public void Only_the_expected_action_is_accepted_but_the_hand_can_be_rearranged()
    {
        var table = Start();
        Assert.False(table.Apply(new DrawCard(0)).Succeeded); // reading comes first
        Follow(table, step => step.Expected is PlayCards);
        var step = table.Lesson!.Current!;

        foreach (var wrong in new PlayerAction[] { new DrawCard(0), new Announce(0, Announcement.Lock), new PlayCards(0, TestCards("QH")), new CallOut(0, 1) })
        {
            Assert.Equal(step.Nudge, table.Apply(wrong).Error);
        }

        Assert.True(table.Apply(new ArrangeHand(0, table.Round!.HandOf(0).Reverse().ToList())).Succeeded);
        Assert.Same(step, table.Lesson.Current);

        // Looking back at the pile is allowed at any point and doesn't count as a step.
        Assert.True(table.Apply(new ReviewPlays(0)).Succeeded);
        Assert.True(table.Apply(new StopReviewing(0)).Succeeded);
        Assert.Same(step, table.Lesson.Current);
    }

    [Fact]
    public void Saying_last_card_with_the_stack_skips_that_step()
    {
        var table = Start();
        Follow(table, step => step.Expected is PlayCards { Cards.Count: 2 });
        var stack = (PlayCards)table.Lesson!.Current!.Expected!;

        Assert.True(Do(table, stack with { Announce = Announcement.LastCard }).Succeeded);
        Wait(table);
        Assert.Equal(TestCards("QH"), table.Lesson.CardsToPlay);
    }

    [Fact]
    public void The_table_waits_while_the_player_reads()
    {
        var table = Start();
        table.Update(TimeSpan.FromMinutes(5));
        Assert.Equal(TimeSpan.Zero, table.Round!.Now);
        Follow(table, step => step.Expected is Announce);
        var plays = table.Round.PlayHistory.Count();
        table.Update(TimeSpan.FromMinutes(5));
        Assert.Equal(plays, table.Round.PlayHistory.Count());
    }

    private static List<Card> TestCards(string text) => text.Split(' ').Select(Card.Parse).ToList();
}
