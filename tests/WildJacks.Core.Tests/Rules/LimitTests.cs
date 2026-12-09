using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Rules;

public class PassLimitTests
{
    // A small limit keeps the scripts short; the standard value is checked separately.
    private static readonly GameOptions Options = Instant with { PassLimit = 3 };

    [Fact]
    public void Standard_pass_limit_is_10()
    {
        Assert.Equal(10, GameOptions.Standard.PassLimit);
    }

    [Fact]
    public void Passing_with_a_legal_play_past_the_limit_forfeits_with_a_per_card_penalty()
    {
        var r = Layout(Options, "5H", NeverLegalOn5H("2S"), "5C", "2S");
        for (var i = 0; i < 3; i++)
        {
            r.DrawAndPass(0);
            r.DrawAndPass(1);
        }

        r.Ok(new DrawCard(0));
        var hand = r.HandOf(0).ToList();
        var result = r.Ok(new EndTurn(0));

        var expected = hand.Sum(c => c.Points) + hand.Count;
        Assert.Contains(new PlayerForfeited(0, ForfeitReason.PassLimit, expected), result.Events);
        Assert.Equal(PlayerStatus.Forfeited, r.StatusOf(0));
        Assert.Equal(1, r.Result!.Winner); // only one player left in a 2-player round
        Assert.Equal(expected, r.Result.PointsLost[0]);
    }

    [Fact]
    public void Forced_passes_never_cause_a_forfeit()
    {
        var r = Layout(Options, "5H", NeverLegalOn5H("2S", "3S"), "2S", "3S");
        for (var i = 0; i < 6; i++)
        {
            r.DrawAndPass(0);
            r.DrawAndPass(1);
        }

        Assert.Equal(PlayerStatus.Active, r.StatusOf(0));
        Assert.Equal(PlayerStatus.Active, r.StatusOf(1));
    }

    [Fact]
    public void Playing_a_card_resets_the_count()
    {
        // Diamonds and spades only, so player 1 never gets a legal card on a 5H or 5C.
        const string pile = "AD 2D 3D 4D 6D 10D QD KD AS 3S 4S 6S 10S QS KS";
        var r = Layout(Options, "5H", pile, "5C 5D", "2S");
        for (var i = 0; i < 3; i++)
        {
            r.DrawAndPass(0);
            r.DrawAndPass(1);
        }

        r.Play(0, "5C");
        r.DrawAndPass(1);
        for (var i = 0; i < 3; i++)
        {
            r.DrawAndPass(0);
            r.DrawAndPass(1);
        }

        Assert.Equal(PlayerStatus.Active, r.StatusOf(0));
        r.DrawAndPass(0);
        Assert.Equal(PlayerStatus.Forfeited, r.StatusOf(0));
    }

    [Fact]
    public void Round_continues_for_everyone_else_after_a_forfeit()
    {
        var r = Layout(Options, "5H", NeverLegalOn5H("2S", "3S"), "5C", "2S", "3S");
        for (var i = 0; i < 3; i++)
        {
            r.DrawAndPass(0);
            r.DrawAndPass(1);
            r.DrawAndPass(2);
        }

        r.DrawAndPass(0);

        Assert.Equal(PlayerStatus.Forfeited, r.StatusOf(0));
        Assert.Null(r.Result);
        Assert.Equal(1, r.CurrentPlayer);
    }
}

public class HoardingTests
{
    // Small numbers keep the script short: limit 4 cards, 3 turns to play 2 cards.
    private static readonly GameOptions Options = Instant with
    {
        HoardingLimitByPlayerCount = new Dictionary<int, int> { [2] = 4 },
        HoardingWarningTurns = 3,
        HoardingCardsToPlay = 2,
    };

    // Diamonds and spades only: player 1 never gets a legal card on 5H or clubs.
    private const string Pile = "AD 2D 3D 4D 6D 10D QD KD AS 3S 4S 6S 10S QS KS";

    [Fact]
    public void Standard_hoarding_limits_depend_on_players_left()
    {
        var limits = GameOptions.Standard.HoardingLimitByPlayerCount;
        Assert.Equal(20, limits[4]);
        Assert.Equal(21, limits[3]);
        Assert.Equal(24, limits[2]);
    }

    [Fact]
    public void Hoarding_warning_then_not_playing_enough_forfeits()
    {
        var r = Layout(Options, "5H", Pile, "5C 6C 10C QC", "2S");

        var draw = r.Ok(new DrawCard(0));
        Assert.Contains(new HoardingWarningIssued(0, 3, 2), draw.Events);
        r.Ok(new EndTurn(0));
        r.DrawAndPass(1);

        r.Fails(new DrawCard(0)); // can't draw above the hand size at the warning
        r.Play(0, "5C");
        r.DrawAndPass(1);

        r.DrawAndPass(0); // third warned turn ends with only 1 card played

        Assert.Equal(PlayerStatus.Forfeited, r.StatusOf(0));
        Assert.Equal(new[] { 0 }, r.Result!.HoardingForfeits);
    }

    [Fact]
    public void Playing_enough_cards_clears_the_warning()
    {
        var r = Layout(Options, "5H", Pile, "5C 6C 10C QC", "2S");
        r.DrawAndPass(0);
        r.DrawAndPass(1);
        r.Play(0, "5C");
        r.DrawAndPass(1);

        var play = r.Play(0, "6C");

        Assert.Contains(new HoardingWarningCleared(0), play.Events);
        Assert.Equal(PlayerStatus.Active, r.StatusOf(0));
    }

    [Fact]
    public void No_warning_when_the_big_hand_came_from_attack_draws()
    {
        var r = Layout(Options, "7H", Pile, "6C 7C", "2S"); // starting 7: player 0 draws 2 (hand of 4)
        r.DrawAndPass(1);

        var draw = r.Ok(new DrawCard(0));

        Assert.DoesNotContain(draw.Events, e => e is HoardingWarningIssued);
    }

    [Fact]
    public void No_warning_when_drawing_because_there_is_no_legal_play()
    {
        var r = Layout(Options, "5H", Pile, "2D 3D 4D 6D", "2S");
        var draw = r.Ok(new DrawCard(0));
        Assert.DoesNotContain(draw.Events, e => e is HoardingWarningIssued);
    }

    [Fact]
    public void A_forfeited_hand_goes_under_the_pile_and_joins_the_next_reshuffle()
    {
        var r = Layout("5H", "2C", "3C 4C", "KD QD", "6S 9S");
        r.Ok(new Announce(2, Announcement.Lock)); // a false call: player 2 forfeits
        Assert.Equal(0, r.HandSize(2));

        r.DrawAndPass(0); // takes the last card of the draw pile
        var drew = r.Ok(new DrawCard(1));

        Assert.Contains(drew.Events, e => e is DiscardReshuffled { CardCount: 2 });
        Assert.Contains(drew.Events, e => e is CardDrawn { Player: 1, Card: var c } && (c == C("6S") || c == C("9S")));
    }
}
