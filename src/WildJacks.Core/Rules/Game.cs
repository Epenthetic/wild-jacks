namespace WildJacks.Core.Rules;

public sealed record RoundSummary(
    RoundResult Result,
    IReadOnlyList<int> Eliminated,
    IReadOnlyList<int> Expelled,
    int? NextDealer,
    int? GameWinner);

/// <summary>
/// A whole game: life points, rounds, eliminations and who deals next. Players are seat ids 0..n-1, clockwise.
/// </summary>
public sealed class Game
{
    private readonly GameOptions _options;
    private readonly Random _rng;
    private readonly int[] _life;
    private readonly bool[] _out;
    private readonly int[] _hoardingForfeits;
    private int? _nextDealer;
    private bool _roundSettled = true;

    public Game(GameOptions options, int playerCount, Random rng)
    {
        if (playerCount < 2)
        {
            throw new ArgumentOutOfRangeException(nameof(playerCount), "A game needs at least 2 players.");
        }

        if (playerCount > GameOptions.MaxPlayers)
        {
            throw new ArgumentOutOfRangeException(nameof(playerCount), $"A game has at most {GameOptions.MaxPlayers} players.");
        }

        if (options.StartingLifePoints is < 1 or > GameOptions.MaxLifePoints)
        {
            throw new ArgumentOutOfRangeException(nameof(options), $"Life points must be between 1 and {GameOptions.MaxLifePoints}.");
        }

        for (var n = 2; n <= playerCount; n++)
        {
            _ = DealSizes.Allowed(options, n); // fail loudly if a deal limit is missing
            _ = options.HoardingLimit(n);
        }

        _options = options;
        _rng = rng;
        PlayerCount = playerCount;
        _life = Enumerable.Repeat(options.StartingLifePoints, playerCount).ToArray();
        _out = new bool[playerCount];
        _hoardingForfeits = new int[playerCount];
    }

    public int PlayerCount { get; }

    public IReadOnlyList<int> LifePoints => _life;

    public int? Dealer { get; private set; }

    public Round? CurrentRound { get; private set; }

    public int? Winner { get; private set; }

    /// <summary>Who deals the next round, once known (null before the first round: it's chosen at random).</summary>
    public int? NextDealer => _nextDealer;

    /// <summary>Who deals the next round. Before the first round this picks the random first dealer (once), so they can choose the deal size.</summary>
    public int UpcomingDealer
    {
        get
        {
            if (Winner is not null)
            {
                throw new InvalidOperationException("The game is over.");
            }

            var players = PlayersInGame;
            return _nextDealer ??= players[_rng.Next(players.Count)];
        }
    }

    public IReadOnlyList<int> PlayersInGame => Enumerable.Range(0, PlayerCount).Where(p => !_out[p]).ToList();

    public IReadOnlyList<int> AllowedDealSizes => DealSizes.Allowed(_options, PlayersInGame.Count);

    public bool IsOut(int player) => _out[player];

    public Round StartRound(int dealSize)
    {
        if (Winner is not null)
        {
            throw new InvalidOperationException("The game is over.");
        }

        if (!_roundSettled)
        {
            throw new InvalidOperationException("Finish the current round first.");
        }

        if (!AllowedDealSizes.Contains(dealSize))
        {
            throw new ArgumentOutOfRangeException(nameof(dealSize), $"{dealSize} cards isn't allowed with {PlayersInGame.Count} players.");
        }

        Dealer = UpcomingDealer;
        CurrentRound = Round.Deal(_options, PlayersInGame, Dealer.Value, dealSize, _rng);
        _roundSettled = false;
        return CurrentRound;
    }

    /// <summary>Starts the game with a prepared round (see <see cref="Round.FromLayout"/>) instead of a shuffled deal. For the practice round.</summary>
    internal void StartPrepared(Round round)
    {
        if (CurrentRound is not null || !round.Players.SequenceEqual(PlayersInGame))
        {
            throw new InvalidOperationException("A prepared round must be the first one, with every player in it.");
        }

        Dealer = round.Dealer;
        CurrentRound = round;
        _roundSettled = false;
    }

    /// <summary>Applies the finished round's points, eliminations and expulsions, and picks the next dealer.</summary>
    public RoundSummary FinishRound()
    {
        if (_roundSettled || CurrentRound?.Result is not { } result)
        {
            throw new InvalidOperationException("There's no finished round to settle.");
        }

        foreach (var (player, lost) in result.PointsLost)
        {
            _life[player] -= lost;
        }

        var expelled = new List<int>();
        foreach (var player in result.HoardingForfeits)
        {
            _hoardingForfeits[player]++;
            if (_hoardingForfeits[player] >= _options.HoardingForfeitsBeforeExpulsion && !_out[player])
            {
                _out[player] = true;
                expelled.Add(player);
            }
        }

        var eliminated = new List<int>();
        foreach (var player in CurrentRound.Players.Where(p => !_out[p] && _life[p] <= 0))
        {
            _out[player] = true;
            eliminated.Add(player);
        }

        _roundSettled = true;
        var remaining = PlayersInGame;
        if (remaining.Count == 1)
        {
            Winner = remaining[0];
            _nextDealer = null;
        }
        else
        {
            _nextDealer = PickNextDealer(remaining, result.PointsLost, Dealer!.Value, PlayerCount);
        }

        return new RoundSummary(result, eliminated, expelled, _nextDealer, Winner);
    }

    /// <summary>The player who lost the most points deals; ties go to the tied player closest clockwise after the previous dealer.</summary>
    internal static int PickNextDealer(IReadOnlyList<int> remaining, IReadOnlyDictionary<int, int> pointsLost, int previousDealer, int playerCount)
    {
        int Lost(int p) => pointsLost.TryGetValue(p, out var lost) ? lost : 0;
        int ClockwiseDistance(int p) => p == previousDealer ? playerCount : (p - previousDealer + playerCount) % playerCount;

        var most = remaining.Max(Lost);
        return remaining.Where(p => Lost(p) == most).OrderBy(ClockwiseDistance).First();
    }
}
