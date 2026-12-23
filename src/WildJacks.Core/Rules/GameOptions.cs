namespace WildJacks.Core.Rules;

/// <summary>
/// Every tunable rule lives here. Defaults are the standard game; custom games override values.
/// </summary>
public sealed record GameOptions
{
    public const int MaxLifePoints = 2000;

    /// <summary>Most players in one game.</summary>
    public const int MaxPlayers = 6;

    public int StartingLifePoints { get; init; } = 500;

    /// <summary>Largest deal the dealer may choose, keyed by players still in the game.</summary>
    public IReadOnlyDictionary<int, int> MaxDealByPlayerCount { get; init; } = new Dictionary<int, int>
    {
        [2] = 16,
        [3] = 12,
        [4] = 10,
        [5] = 8,
        [6] = 6,
    };

    /// <summary>Chosen passes (drawing while holding a legal play) allowed in a row before a forfeit.</summary>
    public int PassLimit { get; init; } = 10;

    /// <summary>Extra points lost per card in hand when a player forfeits.</summary>
    public int ForfeitPenaltyPerCard { get; init; } = 1;

    /// <summary>Allow mixed power-card stacks (which mixes: see RULES.md). Can be turned off in custom games.</summary>
    public bool AllowMixedPowerStacks { get; init; } = true;

    /// <summary>
    /// Allow 7s and 8s to stack directly in any order, and attack stacks to end in 9s (RULES.md "Stacking power cards").
    /// Separate from <see cref="AllowMixedPowerStacks"/>; can be turned off in custom games. Default pending the author (RULES.md
    /// "Engine choices to confirm").
    /// </summary>
    public bool AllowSevenEightNineStacks { get; init; } = true;

    /// <summary>Hand size at which a chosen draw triggers a hoarding warning, keyed by players still in the round.</summary>
    public IReadOnlyDictionary<int, int> HoardingLimitByPlayerCount { get; init; } = new Dictionary<int, int>
    {
        [2] = 24,
        [3] = 21,
        [4] = 20,
        [5] = 19,
        [6] = 18,
    };

    public int HoardingWarningTurns { get; init; } = 10;

    public int HoardingCardsToPlay { get; init; } = 5;

    /// <summary>Hoarding forfeits in one game that get a player expelled.</summary>
    public int HoardingForfeitsBeforeExpulsion { get; init; } = 2;

    /// <summary>Times one player can be skipped for having no play and nothing to draw before the round is cancelled.</summary>
    public int StallSkipsToCancelRound { get; init; } = 3;

    /// <summary>How long others have to call out a missing "Last card", and the length of the between-rounds window.</summary>
    public TimeSpan CalloutWindow { get; init; } = TimeSpan.FromSeconds(10);

    /// <summary>Cards drawn by a player called out for not announcing "Last card".</summary>
    public int LastCardPenaltyDraw { get; init; } = 2;

    /// <summary>Cards drawn by a player who calls someone out wrongly.</summary>
    public int WrongCalloutPenaltyDraw { get; init; } = 2;

    /// <summary>
    /// Pause after a card is played before the next turn action is accepted, so players can react (e.g. call a Lock)
    /// before it's covered. Provisional value, to be tuned in playtesting.
    /// </summary>
    public TimeSpan TurnReactionDelay { get; init; } = TimeSpan.FromSeconds(3);

    /// <summary>Shortest pause between plays a player can choose in the menus.</summary>
    public static readonly TimeSpan MinTurnReactionDelay = TimeSpan.FromSeconds(3);

    /// <summary>Longest pause between plays a player can choose in the menus.</summary>
    public static readonly TimeSpan MaxTurnReactionDelay = TimeSpan.FromSeconds(10);

    /// <summary>How many of the most recent plays players may review.</summary>
    public int ReviewablePlays { get; init; } = 4;

    /// <summary>Players may choose how their hand is displayed to everyone (draft mechanic).</summary>
    public bool HandDisplaysEnabled { get; init; } = true;

    /// <summary>Own turns per round a player may have Stacked in use, and separately Split (Standard is free); null means unlimited.</summary>
    public int? HandDisplayTurnsPerRound { get; init; } = 3;

    /// <summary>Own turns a Stacked display lasts before reverting to Standard (the turn it's chosen in counts); null means no limit.</summary>
    public int? StackedDisplayTurns { get; init; } = 2;

    /// <summary>Own turns a Split display lasts before reverting to Standard (the turn it's chosen in counts); null means no limit.</summary>
    public int? SplitDisplayTurns { get; init; } = 3;

    /// <summary>Hand size at which the forced Overflow display takes over; smaller hands may be stacked or split.</summary>
    public int OverflowHandSize { get; init; } = 10;

    /// <summary>Experienced-player mode: invalid cards may be hidden mid-stack and plays can be challenged. Off in standard and casual games.</summary>
    public bool SneakCardsAllowed { get; init; }

    /// <summary>Smallest hand a sneak can be played from. A sneak play can never be used to go out.</summary>
    public int SneakMinHandSize { get; init; } = 4;

    /// <summary>Most sneak cards hidden in one stack.</summary>
    public int SneakCardsPerPlay { get; init; } = 1;

    /// <summary>Cards drawn by a player caught with a sneak card (after taking the stack back).</summary>
    public int SneakCaughtPenaltyDraw { get; init; } = 3;

    /// <summary>Turns by other players during which a play can still be challenged (after the pause between turns).</summary>
    public int ChallengeTurns { get; init; } = 2;

    /// <summary>Cards drawn by a player whose challenge finds no sneak card.</summary>
    public int WrongChallengePenaltyDraw { get; init; } = 2;

    /// <summary>Extra points every losing player loses when a round ends in a Slam or Slam reversal.</summary>
    public int SlamPenalty { get; init; } = 25;

    /// <summary>Assisted/casual mode: the game reminds players to announce. Off in standard play.</summary>
    public bool AnnouncementReminders { get; init; }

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
