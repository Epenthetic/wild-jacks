using WildJacks.Core.Play;
using WildJacks.Core.Rules;
using WildJacks.Core.Tests.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Play;

public class TipsTests
{
    private static Tip? Next(Round round, int player = 0, params Tip[] seen) => Tips.Next(round, Instant, player, seen.ToHashSet());

    [Theory]
    [InlineData("6C 10D 2S", Tip.NoLegalPlay)]
    [InlineData("JC 10D 2S", Tip.WildCard)]
    [InlineData("6H 6D 2S", Tip.Stacking)]
    [InlineData("6H 10D", Tip.LastCard)]
    public void A_tip_comes_up_when_it_first_matters(string hand, Tip expected)
    {
        var round = Layout("5H", NeverLegalOn5H(hand), hand, "3D 4D");
        Assert.Equal(expected, Next(round));
        Assert.Null(Next(round, player: 0, expected)); // once only
        Assert.Null(Next(round, player: 1)); // not their turn
    }

    [Fact]
    public void Attacks_drawing_and_the_end_of_a_round_have_tips()
    {
        var attacked = Layout("5H", NeverLegalOn5H(), "7H 2C 3C", "3D 4D 7D");
        attacked.Play(0, "7H");
        Assert.Equal(Tip.Attacked, Next(attacked, player: 1));

        var drew = Layout("5H", "6H 2C 3C", "4C 10D 2S", "3D 4D");
        drew.Ok(new DrawCard(0));
        Assert.Equal(Tip.AfterDrawing, Next(drew));

        var ending = Layout("5H", NeverLegalOn5H(), "6H", "3D 4D");
        ending.Play(0, "6H");
        Assert.Equal(Tip.RoundEnding, Next(ending, player: 1));
    }

    [Fact]
    public void No_tip_gives_away_a_lock_on_the_pile()
    {
        var round = Layout("5H", NeverLegalOn5H("5C 5D 5S"), "5C 5D 5S 2C 3C", "3D 4D");
        round.Play(0, "5C 5D 5S");
        Assert.True(round.IsLockOnPile);
        Assert.DoesNotContain("Lock", Next(round, player: 1) is { } tip ? Tips.Text(tip, Instant) : "");
    }

    [Fact]
    public void Every_tip_has_text()
    {
        foreach (var tip in Enum.GetValues<Tip>())
        {
            Assert.NotEmpty(Tips.Text(tip, Instant));
        }
    }
}
