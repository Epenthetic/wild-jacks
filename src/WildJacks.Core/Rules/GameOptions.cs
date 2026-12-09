namespace WildJacks.Core.Rules;

/// <summary>
/// Every tunable rule lives here. Defaults are the standard game; custom games override values.
/// </summary>
public sealed record GameOptions
{
    public const int MaxLifePoints = 2000;

    public int StartingLifePoints { get; init; } = 500;

    /// <summary>Largest deal the dealer may choose, keyed by players still in the game.</summary>
    public IReadOnlyDictionary<int, int> MaxDealByPlayerCount { get; init; } = new Dictionary<int, int>
    {
        [2] = 16,
        [3] = 12,
        [4] = 10,
    };

    /// <summary>Chosen passes (drawing while holding a legal play) allowed in a row before a forfeit.</summary>
    public int PassLimit { get; init; } = 10;

    /// <summary>Extra points lost per card in hand when a player forfeits.</summary>
    public int ForfeitPenaltyPerCard { get; init; } = 1;

    /// <summary>Allow stacking 7s and 8s of the same suit together (e.g. 8♠ 8♥ 7♥). Can be turned off in custom games.</summary>
    public bool AllowMixedPowerStacks { get; init; } = true;

    /// <summary>Hand size at which a chosen draw triggers a hoarding warning, keyed by players still in the round.</summary>
    public IReadOnlyDictionary<int, int> HoardingLimitByPlayerCount { get; init; } = new Dictionary<int, int>
    {
        [2] = 24,
        [3] = 21,
        [4] = 20,
    };

    public int HoardingWarningTurns { get; init; } = 10;

    public int HoardingCardsToPlay { get; init; } = 5;

    /// <summary>Hoarding forfeits in one game that get a player expelled.</summary>
    public int HoardingForfeitsBeforeExpulsion { get; init; } = 2;

    /// <summary>Times one player can be skipped for having no play and nothing to draw before the round is cancelled.</summary>
    public int StallSkipsToCancelRound { get; init; } = 3;

    public static GameOptions Quick => new() { StartingLifePoints = 250 };

    public static GameOptions Standard => new();

    public static GameOptions Long => new() { StartingLifePoints = 750 };

    public static GameOptions Custom(int lifePoints)
    {
        if (lifePoints is < 1 or > MaxLifePoints)
        {
            throw new ArgumentOutOfRangeException(nameof(lifePoints), $"Life points must be between 1 and {MaxLifePoints}.");
        }

        return new GameOptions { StartingLifePoints = lifePoints };
    }

    internal int HoardingLimit(int playersInRound) =>
        HoardingLimitByPlayerCount.TryGetValue(playersInRound, out var limit)
            ? limit
            : throw new InvalidOperationException($"No hoarding limit is defined for {playersInRound} players.");
}
