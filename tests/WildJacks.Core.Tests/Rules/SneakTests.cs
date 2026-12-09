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

    private static List<Card> TopOfDrawPile(int count) => NeverLegalOn5H().Split(' ').Take(count).Select(C).ToList();

    private static SneakCaught Caught(ApplyResult result) => Assert.Single(result.Events.OfType<SneakCaught>());

    [Fact]
    public void Standard_sneak_values()
    {
        var o = GameOptions.Standard;
        Assert.False(o.SneakCardsAllowed);
        Assert.False(GameOptions.Quick.SneakCardsAllowed);
        Assert.Equal(1, o.SneakCardsPerPlay);
        Assert.Equal(4, o.SneakMinHandSize);
        Assert.Equal(3, o.SneakCaughtPenaltyDraw);
        Assert.Equal(2, o.WrongChallengePenaltyDraw);
        Assert.Equal(2, o.ChallengeTurns);
    }

    [Fact]
    public void Sneak_cards_are_off_in_standard_games()
    {
        var r = Layout("5H", NeverLegalOn5H(), "6H 2C 6S KD", "3D");
        r.PlayFails(0, "6H 2C 6S");
        r.Play(0, "6H 6S");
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
        Assert.Equal(0, r.OpenSneakPlaysBack);
        Assert.True(r.CanChallenge(2));
        Assert.False(r.CanChallenge(0));
    }

    [Fact]
    public void Stacks_take_one_sneak_card_and_must_end_on_a_real_card()
    {
        var r = Table("6H 2C 3C 6S 6C KD");
        Assert.Contains("At most 1", r.PlayFails(0, "6H 2C 3C 6S"));
        r.PlayFails(0, "6H 6S 2C");
        r.PlayFails(0, "2C 6H 6S"); // the first card must still be legal
        r.Play(0, "6H 2C 6S 6C");
    }

    [Fact]
    public void A_sneak_card_loses_its_power()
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
    public void Players_can_inspect_any_of_the_last_4_plays()
    {
        var r = Table("6H 2C 6S KD");
        r.Fails(new InspectPlay(1)); // nothing played yet
        r.Play(0, "6H 2C 6S");

        var result = r.Ok(new InspectPlay(2));
        Assert.Equal(Cs("6H 2C 6S"), Assert.Single(result.Events.OfType<PlayInspected>()).Cards);
        Assert.Equal(0, r.InspectingOf(2)); // everyone sees the indicator
        r.Ok(new InspectPlay(2)); // as often as they like
        r.Fails(new InspectPlay(2, PlaysBack: 1));

        Assert.Contains(new InspectingStopped(2), r.Ok(new StopInspecting(2)).Events);
        Assert.Null(r.InspectingOf(2));
        r.Fails(new StopInspecting(2));
        Assert.True(r.CanChallenge(2)); // inspecting doesn't use up the chance to challenge
    }

    [Fact]
    public void An_early_catch_undoes_the_play_and_the_player_draws_3_and_loses_the_turn()
    {
        var r = Table("6H 2C 6S KD");
        r.Play(0, "6H 2C 6S");
        r.Ok(new ArrangeHand(1, Cs("4D 3D")));
        r.Ok(new Announce(0, Announcement.LastCard)); // the sneaking player's own announcement
        var caught = Caught(r.Ok(new Challenge(2)));

        Assert.Equal((2, 0, 3, false), (caught.Challenger, caught.Player, caught.CardsDrawn, caught.Late));
        Assert.Equal(Cs("6H 2C 6S"), caught.Cards);
        Assert.Equal(C("5H"), r.TopCard);
        Assert.Equal(Cs("6H 2C 6S KD").Concat(TopOfDrawPile(3)), r.HandOf(0));
        Assert.Equal(1, r.CurrentPlayer);
        Assert.Equal(Cs("4D 3D"), r.HandOf(1)); // hand order kept
        Assert.False(r.CanChallenge(1));
    }

    [Fact]
    public void The_turn_lost_to_an_early_catch_counts_as_a_pass()
    {
        var r = Layout(Sneaky with { PassLimit = 0 }, "5H", NeverLegalOn5H(), "6H 2C 6S KD", "3D 4D", "6D 10D");
        r.Play(0, "6H 2C 6S");
        r.Ok(new Challenge(1));

        Assert.Equal(PlayerStatus.Forfeited, r.StatusOf(0));
    }

    [Fact]
    public void An_early_catch_undoes_power_effects()
    {
        // 7H 7S make P1 and P2 draw, and P2 may answer; the catch undoes the attack and P0 loses the turn.
        var r = Table("7H 2C 7S KD");
        r.Play(0, "7H 2C 7S");
        Assert.Equal(TurnPhase.AwaitingAnswer, r.Phase);

        r.Ok(new Challenge(1));
        Assert.Equal(TurnPhase.AwaitingPlay, r.Phase);
        Assert.Null(r.PendingAttack);
        Assert.Equal(1, r.CurrentPlayer);
        Assert.Equal(C("5H"), r.TopCard);
        Assert.Equal(7, r.HandSize(0));
    }

    [Fact]
    public void Sneaks_need_4_cards_in_hand_and_cant_go_out()
    {
        Assert.Contains("at least 4", Table("6H 2C 6S").PlayFails(0, "6H 2C 6S"));

        var r = Table("6H 2C 6S 6C");
        Assert.Contains("go out", r.PlayFails(0, "6H 2C 6S 6C"));
        r.Play(0, "6H 2C 6S");
    }

    [Fact]
    public void A_late_catch_takes_the_cards_back_and_skips_the_players_next_turn()
    {
        var r = Table("6H 2C 6S KD");
        r.Play(0, "6H 2C 6S");
        r.DrawAndPass(1); // P2's turn: the 2nd turn by another player
        var caught = Caught(r.Ok(new Challenge(2)));

        Assert.True(caught.Late);
        Assert.Equal(C("5H"), r.TopCard); // the stack was still on top
        Assert.Equal(7, r.HandSize(0));
        Assert.Equal(2, r.CurrentPlayer);

        r.Ok(new DrawCard(2));
        var result = r.Ok(new EndTurn(2));
        Assert.Contains(new PlayerSkipped(0, SkipReason.CaughtSneaking), result.Events);
        Assert.Equal(1, r.CurrentPlayer);
    }

    [Fact]
    public void An_older_play_can_be_challenged_after_others_played_on_it()
    {
        var r = Table("6H 2C 6S KD", p1: "6C 4D");
        r.Play(0, "6H 2C 6S");
        r.Play(1, "6C");
        var caught = Caught(r.Ok(new Challenge(2, PlaysBack: 1)));

        Assert.True(caught.Late);
        Assert.Equal(C("6C"), r.TopCard);
        Assert.Equal(7, r.HandSize(0));
        Assert.Equal(2, r.CurrentPlayer);
    }

    [Fact]
    public void A_play_can_be_challenged_only_until_2_other_players_have_had_a_turn()
    {
        var r = Table("6H 2C 6S KD");
        r.Play(0, "6H 2C 6S");
        r.DrawAndPass(1);
        Assert.True(r.CanChallenge(1));
        r.DrawAndPass(2);

        Assert.False(r.CanChallenge(1));
        r.Fails(new Challenge(1));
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
    public void Attentive_agents_challenge_sneaks()
    {
        var r = Table("6H 2C 6S KD");
        r.Play(0, "6H 2C 6S");
        Assert.Equal(new Challenge(1, 0), new SimpleAgent(new Random(0)).React(r, 1));
        Assert.Null(new SimpleAgent(new Random(0), attentiveness: 0).React(r, 1));
    }
}
