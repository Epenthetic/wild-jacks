using WildJacks.Core.Cards;
using WildJacks.Core.Rules;
using static WildJacks.Core.Tests.Rules.TestKit;

namespace WildJacks.Core.Tests.Rules;

/// <summary>
/// THREAT-MODEL I10: an action that isn't allowed changes nothing. <see cref="TestKit.Fails"/> checks the public state of the
/// round before and after every rejection; these tests run every action type through it in states with something to lose.
/// </summary>
public class RejectedActionTests
{
    private static readonly GameOptions Sneaky = Instant with { SneakCardsAllowed = true };

    [Fact]
    public void Rejected_actions_of_every_type_leave_the_round_and_its_challenge_windows_unchanged()
    {
        var r = Layout(Sneaky, "5H", NeverLegalOn5H("2C 6S KD QD 3D 4D 6D 10D"), "6H 2C 6S KD QD", "3D 4D", "6D 10D");
        r.Play(0, "6H 2C 6S"); // a sneak play: an early catch would undo it from the snapshot
        r.Ok(new InspectPlay(2));

        r.Fails(new DrawCard(0)); // not their turn
        r.Fails(new DrawCard(2));
        r.Fails(new DrawCard(5)); // not in the round
        r.Fails(new PlayCards(1, Cs("KD"))); // not held
        r.Fails(new PlayCards(1, Cs("3D"))); // not legal on the face-up card
        r.Fails(new PlayCards(1, Cs("3D 3D"))); // the same card twice
        r.Fails(new PlayCards(2, Cs("6D"))); // legal card, wrong turn
        r.Fails(new EndTurn(1)); // must draw or play first
        r.Fails(new AcceptAttack(1)); // no attack pending
        r.Fails(new Challenge(0)); // own play
        r.Fails(new Challenge(1, PlaysBack: 1)); // no play there
        r.Fails(new Challenge(1, PlaysBack: 9));
        r.Fails(new InspectPlay(1, PlaysBack: 3));
        r.Fails(new InspectPlay(1, PlaysBack: -1));
        r.Fails(new StopInspecting(1));
        r.Fails(new CallOut(1, 1)); // themselves
        r.Fails(new CallOut(1, 7)); // nobody
        r.Fails(new ArrangeHand(1, Cs("3D 4D 6D"))); // not exactly their hand
        r.Fails(new ArrangeHand(1, Cs("3D 3D")));
        r.Fails(new SetHandDisplay(1, HandDisplay.Overflow));
        r.Fails(new SetHandDisplay(1, HandDisplay.Split, SplitStackCount: 0));
        r.Fails(new SetHandDisplay(1, HandDisplay.Stacked, SplitStackCount: 2));
        r.Fails(new Announce(1, Announcement.None));
        r.Fails(new Announce(1, Announcement.LastCard | Announcement.Lock));

        // Nothing aged the challenge window: the catch is still early and undoes the play exactly.
        var caught = Assert.Single(r.Ok(new Challenge(1)).Events.OfType<SneakCaught>());
        Assert.False(caught.Late);
        Assert.Equal(C("5H"), r.TopCard);
    }

    [Fact]
    public void Actions_from_a_forfeited_player_or_after_the_round_change_nothing()
    {
        var r = Layout(Sneaky, "5H", NeverLegalOn5H("2C 6S KD 3D 4D 6D 10D"), "6H 2C 6S KD", "3D 4D", "6D 10D");
        r.Play(0, "6H 2C 6S");
        r.Ok(new Announce(2, Announcement.Lock)); // a false call: player 2 forfeits
        Assert.Equal(PlayerStatus.Forfeited, r.StatusOf(2));

        r.Fails(new DrawCard(2));
        r.Fails(new InspectPlay(2));
        r.Fails(new Challenge(2));
        r.Fails(new CallOut(2, 1));
        r.Fails(new Announce(2, Announcement.Lock));
        r.Fails(new SetHandDisplay(2, HandDisplay.Stacked));

        r.Ok(new Announce(1, Announcement.Lock)); // player 1 forfeits too: player 0 is the last one standing
        Assert.Equal(TurnPhase.Finished, r.Phase);

        r.Fails(new DrawCard(0));
        r.Fails(new PlayCards(0, Cs("KD")));
        r.Fails(new Announce(0, Announcement.Lock));
        r.Fails(new ArrangeHand(0, Cs("KD")));
        r.Fails(new InspectPlay(0));
    }
}
