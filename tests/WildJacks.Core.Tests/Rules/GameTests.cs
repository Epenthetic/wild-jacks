using WildJacks.Core.AI;
using WildJacks.Core.Cards;
using WildJacks.Core.Rules;

namespace WildJacks.Core.Tests.Rules;

public class GameTests
{
    [Fact]
    public void Game_length_presets()
    {
        Assert.Equal(250, GameOptions.Quick.StartingLifePoints);
        Assert.Equal(500, GameOptions.Standard.StartingLifePoints);
        Assert.Equal(750, GameOptions.Long.StartingLifePoints);
        Assert.Equal(2000, GameOptions.Custom(2000).StartingLifePoints);
        Assert.Throws<ArgumentOutOfRangeException>(() => GameOptions.Custom(2001));
    }

    [Theory]
    [InlineData(4, 10)]
    [InlineData(3, 12)]
    [InlineData(2, 16)]
    public void Deal_sizes_are_even_up_to_the_limit_for_players_left(int players, int max)
    {
        var allowed = DealSizes.Allowed(GameOptions.Standard, players);
        Assert.Equal(Enumerable.Range(1, max / 2).Select(i => i * 2), allowed);
    }

    [Fact]
    public void Deal_size_names()
    {
        var names = new[] { 2, 4, 6, 8, 10, 12, 14, 16 }.Select(DealSizes.Name);
        Assert.Equal(new[] { "Safe", "Standard", "Risky", "Dangerous", "Gamble", "Deep Waters", "Luck", "Thin Ice" }, names);
        Assert.Equal(4, DealSizes.Default);
    }

    [Fact]
    public void Five_or_more_players_wait_for_hoarding_limits()
    {
        // Deal limits for 5-7 players are settled; hoarding limits are still an open question, so the game fails loudly.
        Assert.Throws<InvalidOperationException>(() => new Game(GameOptions.Standard, 5, new Random(0)));
    }

    [Theory]
    [InlineData(5, 8)]
    [InlineData(6, 6)]
    [InlineData(7, 6)]
    public void Deal_limits_for_five_to_seven_players(int players, int largest)
    {
        Assert.Equal(largest, DealSizes.Allowed(GameOptions.Standard, players).Max());
    }

    [Fact]
    public void Deal_gives_everyone_the_chosen_number_and_keeps_all_54_cards()
    {
        var game = new Game(GameOptions.Standard, 4, new Random(7));
        Assert.Throws<ArgumentOutOfRangeException>(() => game.StartRound(12));

        var round = game.StartRound(10);
        var inHands = round.Players.Sum(p => round.HandOf(p).Count);
        Assert.Equal(Deck.Size, inHands + round.DrawPileCount + 1);
    }

    [Fact]
    public void Most_points_lost_deals_next_with_ties_going_clockwise_from_the_last_dealer()
    {
        var players = new[] { 0, 1, 2, 3 };
        var lost = new Dictionary<int, int> { [0] = 0, [1] = 30, [2] = 10, [3] = 30 };

        Assert.Equal(1, Game.PickNextDealer(players, lost, previousDealer: 0, playerCount: 4));
        Assert.Equal(3, Game.PickNextDealer(players, lost, previousDealer: 2, playerCount: 4));

        var tiedWithDealer = new Dictionary<int, int> { [0] = 30, [1] = 30 };
        Assert.Equal(1, Game.PickNextDealer(new[] { 0, 1 }, tiedWithDealer, previousDealer: 0, playerCount: 2));
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    public void Bots_can_play_a_whole_game_to_a_single_winner(int players, int seed)
    {
        var game = new Game(GameOptions.Quick, players, new Random(seed));

        for (var rounds = 0; game.Winner is null; rounds++)
        {
            Assert.True(rounds < 500, "Game did not finish.");
            var round = game.StartRound(game.AllowedDealSizes[^1]);
            RoundRunner.PlayOut(round, round.Bots(seed));

            var before = game.LifePoints.ToArray();
            game.FinishRound();
            foreach (var (player, lost) in round.Result.PointsLost)
            {
                Assert.Equal(before[player] - lost, game.LifePoints[player]);
            }
        }

        Assert.Single(game.PlayersInGame);
        Assert.True(game.LifePoints[game.Winner.Value] > 0);
    }
}
