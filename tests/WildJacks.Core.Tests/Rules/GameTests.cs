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
    public void A_game_has_at_most_six_players()
    {
        Assert.Equal(6, new Game(GameOptions.Standard, 6, new Random(0)).PlayerCount);
        Assert.Throws<ArgumentOutOfRangeException>(() => new Game(GameOptions.Standard, 7, new Random(0)));
    }

    [Theory]
    [InlineData(5, 8, 19)]
    [InlineData(6, 6, 18)]
    public void Limits_for_five_and_six_players(int players, int largestDeal, int hoardingLimit)
    {
        Assert.Equal(largestDeal, DealSizes.Allowed(GameOptions.Standard, players).Max());
        Assert.Equal(hoardingLimit, GameOptions.Standard.HoardingLimit(players));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public void Five_and_six_player_rounds_play_out(int players)
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var game = new Game(GameOptions.Standard, players, new Random(seed));
            var round = game.StartRound(DealSizes.Allowed(GameOptions.Standard, players).Max());
            Assert.NotNull(RoundRunner.PlayOut(round, round.Bots(seed)));
        }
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
            foreach (var (player, lost) in round.Result!.PointsLost)
            {
                Assert.Equal(before[player] - lost, game.LifePoints[player]);
            }
        }

        Assert.Single(game.PlayersInGame);
        Assert.True(game.LifePoints[game.Winner.Value] > 0);
    }
}
