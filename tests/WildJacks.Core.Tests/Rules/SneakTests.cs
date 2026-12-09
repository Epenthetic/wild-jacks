using WildJacks.Core.AI;
using WildJacks.Core.Cards;
using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Rules;

public class SneakTests
{
    private static readonly GameOptions Sneaky = Instant with { SneakCardsAllowed = true };

    private static Round Table(string p0, string p1 = "3D 4D", string p2 = "6D 10D") =>
        Layout(Sneaky, "5H", NeverLegalOn5H(), p0, p1, p2);

    [Fact]
    public void Sneak_cards_are_off_in_standard_games()
    {
        Assert.False(GameOptions.Standard.SneakCardsAllowed);
        Assert.False(GameOptions.Quick.SneakCardsAllowed);
        var r = Layout("5H", NeverLegalOn5H(), "6H 2C 6S KD", "3D");
        r.PlayFails(0, "6H 2C 6S");
        Assert.False(r.CanChallenge(1));
        r.Fails(new Challenge(1));
    }

    [Fact]
    public void A_sneak_card_can_be_hidden_mid_stack()
    {
        var r = Table("6H 2C 6S KD");
        r.Play(0, "6H 2C 6S");

        Assert.Equal(C("6S"), r.TopCard);
        Assert.Equal(Cs("KD"), r.HandOf(0));
        Assert.Equal(1, r.CurrentPlayer);
        Assert.True(r.IsSneakOnPile);
        Assert.True(r.CanChallenge(2));
        Assert.False(r.CanChallenge(0));
    }

    [Fact]
    public void Stacks_take_at_most_one_sneak_card_and_must_end_on_a_real_card()
    {
        var r = Table("6H 2C 3C 6S 6C KD");
        Assert.Contains("At most 1", r.PlayFails(0, "6H 2C 3C 6S"));
        r.PlayFails(0, "6H 6S 2C");
        r.PlayFails(0, "2C 6H 6S"); // the first card must still be legal
        r.Play(0, "6H 2C 6S 6C");
    }

    [Fact]
    public void A_sneak_card_has_no_power()
    {
        var r = Table("6H 7C 6S KD");
        r.Play(0, "6H 7C 6S");

        Assert.Equal(TurnPhase.AwaitingPlay, r.Phase);
        Assert.Null(r.PendingAttack);
        Assert.Equal(2, r.HandSize(1));
    }

    [Fact]
    public void Sneak_cards_cant_be_played_from_a_stacked_hand()
    {
        var r = Table("6H 2C 6S KD");
        r.Ok(new SetHandDisplay(0, HandDisplay.Stacked));
        Assert.Contains("stacked", r.PlayFails(0, "6H 2C 6S"));
        r.Play(0, "6H 6S"); // honest stacks are fine
    }

    [Fact]
    public void A_caught_sneak_is_undone_and_the_player_draws_2_and_loses_the_turn()
    {
        var r = Table("6H 2C 6S KD");
        var drawPile = NeverLegalOn5H().Split(' ').Take(2).Select(C).ToList();
        r.Play(0, "6H 2C 6S");
        var result = r.Ok(new Challenge(2));

        var caught = Assert.Single(result.Events.OfType<SneakCaught>());
        Assert.Equal((2, 0, 2), (caught.Challenger, caught.Player, caught.CardsDrawn));
        Assert.Equal(Cs("6H 2C 6S"), caught.Cards);
        Assert.Equal(C("5H"), r.TopCard);
        Assert.Equal(Cs("6H 2C 6S KD").Concat(drawPile), r.HandOf(0));
        Assert.Equal(1, r.CurrentPlayer);
        Assert.False(r.CanChallenge(1));
    }

    [Fact]
    public void A_caught_sneak_undoes_its_power_effects()
    {
        // 8H 8S skip P1 and P2, and P2 may answer; the catch undoes the attack and P0 loses the turn.
        var r = Table("8H 2C 8S KD");
        r.Play(0, "8H 2C 8S");
        Assert.Equal(TurnPhase.AwaitingAnswer, r.Phase);

        r.Ok(new Challenge(1));
        Assert.Equal(TurnPhase.AwaitingPlay, r.Phase);
        Assert.Null(r.PendingAttack);
        Assert.Equal(1, r.CurrentPlayer);
        Assert.Equal(C("5H"), r.TopCard);
        Assert.Equal(6, r.HandSize(0));
    }

    [Fact]
    public void A_sneak_that_went_out_can_be_challenged_until_the_round_ends()
    {
        var r = Table("6H 2C 6S");
        r.Play(0, "6H 2C 6S");
        Assert.Equal(TurnPhase.Cooldown, r.Phase);

        r.Ok(new Challenge(1));
        Assert.Equal(TurnPhase.AwaitingPlay, r.Phase);
        Assert.Equal(5, r.HandSize(0));
        Assert.Equal(1, r.CurrentPlayer);
        Assert.Null(r.Result);
    }

    [Fact]
    public void Challenging_an_honest_play_costs_the_challenger_2_cards()
    {
        var r = Table("6H 6S KD");
        r.Play(0, "6H 6S");
        var result = r.Ok(new Challenge(2));

        Assert.Contains(new WrongChallenge(2, 0, 2), result.Events);
        Assert.Equal(4, r.HandSize(2));
        r.Fails(new Challenge(1)); // the play has been checked
    }

    [Fact]
    public void The_chance_to_challenge_ends_when_someone_else_acts()
    {
        var r = Table("6H 2C 6S KD");
        r.Play(0, "6H 2C 6S");
        r.Ok(new ArrangeHand(1, Cs("4D 3D")));
        r.Ok(new Announce(0, Announcement.LastCard)); // the sneaking player's own announcement
        Assert.True(r.CanChallenge(2));

        r.Ok(new DrawCard(1));
        Assert.False(r.CanChallenge(2));
        r.Fails(new Challenge(2));
    }

    [Fact]
    public void Attentive_agents_challenge_sneaks()
    {
        var r = Table("6H 2C 6S KD");
        r.Play(0, "6H 2C 6S");
        Assert.Equal(new Challenge(1), new SimpleAgent(new Random(0)).React(r, 1));
        Assert.Null(new SimpleAgent(new Random(0), attentiveness: 0).React(r, 1));
    }
}
