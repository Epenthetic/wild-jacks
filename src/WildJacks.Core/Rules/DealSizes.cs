namespace WildJacks.Core.Rules;

public static class DealSizes
{
    /// <summary>The option highlighted by default in the deal menu.</summary>
    public const int Default = 4;

    public static string Name(int cards) => cards switch
    {
        2 => "Safe",
        4 => "Standard",
        6 => "Risky",
        8 => "Dangerous",
        10 => "Gamble",
        12 => "Deep Waters",
        14 => "Luck",
        16 => "Thin Ice",
        _ => $"{cards} cards",
    };

    /// <summary>Even deal sizes from 2 up to the limit for the players still in the game.</summary>
    public static IReadOnlyList<int> Allowed(GameOptions options, int playersInGame)
    {
        if (!options.MaxDealByPlayerCount.TryGetValue(playersInGame, out var max))
        {
            throw new ArgumentOutOfRangeException(nameof(playersInGame), $"No deal limit is defined for {playersInGame} players.");
        }

        return Enumerable.Range(1, max / 2).Select(i => i * 2).ToList();
    }
}
