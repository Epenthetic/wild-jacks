using System;
using System.Collections.Generic;
using System.Linq;
using WildJacks.Core.Cards;

namespace WildJacks.Core.Play;

/// <summary>
/// The "Card colors" setting: which colors the suits are drawn in (it replaced ADR 0042's four-color switch). Each mode
/// has one palette, with a normal and a high-contrast variant, in <see cref="CardPalettes"/>.
/// </summary>
public enum CardColors
{
    /// <summary>Red hearts and diamonds, black clubs and spades.</summary>
    Standard,

    /// <summary>The first four-color deck (ADR 0042): diamonds blue and clubs green.</summary>
    FourColor,

    /// <summary>Four colors that stay apart without red-green discrimination (protanopia, deuteranopia).</summary>
    RedGreen,

    /// <summary>Four colors that stay apart without blue-yellow discrimination (tritanopia).</summary>
    BlueYellow,

    /// <summary>Two greys, and hollow pips on diamonds and clubs, for no color vision (achromatopsia).</summary>
    Monochrome,
}

/// <summary>The four suit colors of one palette, as sRGB hex (<c>rrggbb</c>), and which suits draw hollow pips.</summary>
public sealed record SuitPalette(string Hearts, string Diamonds, string Clubs, string Spades, IReadOnlySet<Suit> Hollow)
{
    public string For(Suit suit) => suit switch
    {
        Suit.Hearts => Hearts,
        Suit.Diamonds => Diamonds,
        Suit.Clubs => Clubs,
        Suit.Spades => Spades,
        _ => throw new ArgumentOutOfRangeException(nameof(suit), suit, null),
    };
}

/// <summary>
/// Every card color mode's palette, as data. The game turns these into colors in <c>Art.SuitColor</c>; the tests
/// measure them under simulated color vision deficiencies. Normal palettes keep at least 4.5:1 contrast on
/// <see cref="Face"/>, high-contrast ones at least 7:1 on <see cref="ContrastFace"/> (ADR 0047).
/// </summary>
public static class CardPalettes
{
    /// <summary>The normal card face (<c>Art.Paper</c>).</summary>
    public const string Face = "fbf6ea";

    /// <summary>The high-contrast card face (ADR 0047).</summary>
    public const string ContrastFace = "ffffff";

    private static readonly IReadOnlySet<Suit> NoHollow = new HashSet<Suit>();
    private static readonly IReadOnlySet<Suit> HollowDiamondsAndClubs = new HashSet<Suit> { Suit.Diamonds, Suit.Clubs };

    private static readonly Dictionary<(CardColors Mode, bool HighContrast), SuitPalette> Table = new()
    {
        // Mode                            Hearts    Diamonds  Clubs     Spades
        [(CardColors.Standard, false)] = new("b5322b", "b5322b", "2a2420", "2a2420", NoHollow),
        [(CardColors.Standard, true)] = new("a80000", "a80000", "000000", "000000", NoHollow),
        [(CardColors.FourColor, false)] = new("b5322b", "1f5fa8", "2b7a3d", "2a2420", NoHollow),
        [(CardColors.FourColor, true)] = new("a80000", "0b3fa0", "0a5c1f", "000000", NoHollow),
        // Vermilion, blue and black after Okabe and Ito's color-universal palette, plus a deep violet; tuned by the
        // measured test so every pair stays apart for protan and deutan vision.
        [(CardColors.RedGreen, false)] = new("cc2200", "2266ee", "440066", "2a2420", NoHollow),
        [(CardColors.RedGreen, true)] = new("aa2222", "2244dd", "330055", "000000", NoHollow),
        // Red, violet, green and black: tritan vision keeps the red-green axis, so diamonds move off blue.
        [(CardColors.BlueYellow, false)] = new("c0281e", "9a2ccc", "1e7a3a", "2a2420", NoHollow),
        [(CardColors.BlueYellow, true)] = new("aa2211", "7722cc", "116633", "000000", NoHollow),
        // Two lightness levels (light for the red suits, dark for the black ones), told apart within each level by
        // hollow pips on diamonds and clubs.
        [(CardColors.Monochrome, false)] = new("6e6862", "6e6862", "2a2420", "2a2420", HollowDiamondsAndClubs),
        [(CardColors.Monochrome, true)] = new("595959", "595959", "000000", "000000", HollowDiamondsAndClubs),
    };

    public static IReadOnlyList<CardColors> Modes { get; } = Enum.GetValues<CardColors>();

    public static SuitPalette For(CardColors mode, bool highContrast) =>
        Table.TryGetValue((mode, highContrast), out var palette)
            ? palette
            : throw new ArgumentOutOfRangeException(nameof(mode), mode, "no palette for this card color mode");

    /// <summary>The name shown in Settings.</summary>
    public static string DisplayName(CardColors mode) => mode switch
    {
        CardColors.Standard => "Standard",
        CardColors.FourColor => "Four-color",
        CardColors.RedGreen => "Red-green friendly",
        CardColors.BlueYellow => "Blue-yellow friendly",
        CardColors.Monochrome => "Monochrome",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };

    /// <summary>The hint under the setting.</summary>
    public static string Hint(CardColors mode) => mode switch
    {
        CardColors.Standard => "Red hearts and diamonds, black clubs and spades.",
        CardColors.FourColor => "Diamonds blue and clubs green, so no two suits share a color.",
        CardColors.RedGreen => "Four colors that stay apart for red-green color blindness (protanopia, deuteranopia).",
        CardColors.BlueYellow => "Four colors that stay apart for blue-yellow color blindness (tritanopia).",
        CardColors.Monochrome => "Two shades of grey, with hollow diamonds and clubs, for no color vision.",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };

    /// <summary>The name for the <c>--card-colors=</c> dev flag and the saved setting's value.</summary>
    public static string Key(CardColors mode) => mode switch
    {
        CardColors.Standard => "standard",
        CardColors.FourColor => "four-color",
        CardColors.RedGreen => "red-green",
        CardColors.BlueYellow => "blue-yellow",
        CardColors.Monochrome => "monochrome",
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
    };

    public static bool TryParse(string? key, out CardColors mode)
    {
        foreach (var candidate in Modes)
        {
            if (string.Equals(Key(candidate), key?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                mode = candidate;
                return true;
            }
        }

        mode = CardColors.Standard;
        return false;
    }

    /// <summary>
    /// The mode from saved settings: the <c>card_colors</c> value when it names a mode, otherwise the older
    /// <c>four_color_deck</c> switch (true means <see cref="CardColors.FourColor"/>), otherwise Standard.
    /// </summary>
    public static CardColors FromSaved(string? savedKey, bool? fourColorDeck) =>
        TryParse(savedKey, out var mode) ? mode
        : fourColorDeck == true ? CardColors.FourColor
        : CardColors.Standard;

    /// <summary>All keys, for error messages.</summary>
    public static string Keys => string.Join(", ", Modes.Select(Key));
}
