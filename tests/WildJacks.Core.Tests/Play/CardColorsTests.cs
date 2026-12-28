using System.Text;
using WildJacks.Core.Cards;
using WildJacks.Core.Play;
using Xunit.Abstractions;

namespace WildJacks.Core.Tests.Play;

/// <summary>
/// Measures the card color palettes under simulated color vision (the acceptance gate for the card color modes):
/// Machado, Oliveira and Fernandes (2009) matrices at full severity for protanopia, deuteranopia and tritanopia, and
/// relative luminance for achromatopsia. Differences are CIEDE2000 between the four suit colors, and from each suit
/// to the card face.
/// </summary>
public class CardColorsTests
{
    /// <summary>
    /// Minimum CIEDE2000 difference a mode must keep under the vision types it targets, between any two suits and
    /// between each suit and the card face. About 1 is a just-noticeable difference for large patches side by side;
    /// suits are small pips and indices seen at a glance, and the simulation is an approximation, so we ask for many
    /// times that. 20 keeps every targeted pair clearly apart, and fails the four-color deck under deutan vision
    /// (hearts against clubs, about 7), the case that started this.
    /// </summary>
    private const double Threshold = 20;

    public enum Vision { Normal, Protan, Deutan, Tritan, Achromat }

    private static readonly Dictionary<CardColors, Vision[]> Targets = new()
    {
        [CardColors.RedGreen] = new[] { Vision.Normal, Vision.Protan, Vision.Deutan },
        [CardColors.BlueYellow] = new[] { Vision.Normal, Vision.Tritan },
        [CardColors.Monochrome] = new[] { Vision.Achromat },
    };

    private static readonly Suit[] Suits = { Suit.Hearts, Suit.Diamonds, Suit.Clubs, Suit.Spades };

    private readonly ITestOutputHelper _output;

    public CardColorsTests(ITestOutputHelper output) => _output = output;

    // ------------------------------------------------------------------ the gate

    public static TheoryData<CardColors, bool> TargetedPalettes()
    {
        var data = new TheoryData<CardColors, bool>();
        foreach (var mode in new[] { CardColors.RedGreen, CardColors.BlueYellow, CardColors.Monochrome })
        {
            data.Add(mode, false);
            data.Add(mode, true);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(TargetedPalettes))]
    public void Suits_stay_apart_under_the_vision_types_the_mode_targets(CardColors mode, bool highContrast)
    {
        var palette = CardPalettes.For(mode, highContrast);
        var face = highContrast ? CardPalettes.ContrastFace : CardPalettes.Face;
        foreach (var vision in Targets[mode])
        {
            foreach (var (a, b) in Pairs())
            {
                var difference = Difference(palette.For(a), palette.For(b), vision);
                // Monochrome may rely on its hollow pips for two suits at the same lightness.
                var cue = palette.Hollow.Contains(a) != palette.Hollow.Contains(b);
                Assert.True(difference >= Threshold || (mode == CardColors.Monochrome && cue),
                    $"{mode} (high contrast {highContrast}), {vision}: {a} and {b} differ by {difference:F1}, under {Threshold}");
            }

            foreach (var suit in Suits)
            {
                var difference = Difference(palette.For(suit), face, vision);
                Assert.True(difference >= Threshold, $"{mode} (high contrast {highContrast}), {vision}: {suit} against the card differs by {difference:F1}");
            }
        }
    }

    [Fact]
    public void Monochrome_has_hollow_pips_on_two_suits_and_the_other_modes_have_none()
    {
        foreach (var highContrast in new[] { false, true })
        {
            Assert.Equal(new[] { Suit.Diamonds, Suit.Clubs }.ToHashSet(), CardPalettes.For(CardColors.Monochrome, highContrast).Hollow.ToHashSet());
            foreach (var mode in CardPalettes.Modes.Where(m => m != CardColors.Monochrome))
            {
                Assert.Empty(CardPalettes.For(mode, highContrast).Hollow);
            }
        }
    }

    [Fact]
    public void Every_palette_keeps_its_contrast_on_the_card()
    {
        foreach (var mode in CardPalettes.Modes)
        {
            foreach (var highContrast in new[] { false, true })
            {
                var palette = CardPalettes.For(mode, highContrast);
                var face = highContrast ? CardPalettes.ContrastFace : CardPalettes.Face;
                var needed = highContrast ? 7.0 : 4.5; // ADR 0047 for high contrast; WCAG AA text otherwise
                foreach (var suit in Suits)
                {
                    var ratio = ContrastRatio(palette.For(suit), face);
                    Assert.True(ratio >= needed - 0.005, $"{mode} (high contrast {highContrast}) {suit}: {ratio:F2}:1, needs {needed}:1");
                }
            }
        }
    }

    /// <summary>The full table, mode by vision type: the smallest suit-to-suit difference (the pair) and suit-to-card.</summary>
    [Fact]
    public void Report_the_measured_table()
    {
        var text = new StringBuilder();
        text.AppendLine($"Minimum CIEDE2000 between suits (pair) / suit to card; threshold {Threshold} for targeted visions (*).");
        text.AppendLine("| Mode | Contrast | " + string.Join(" | ", Enum.GetValues<Vision>()) + " |");
        text.AppendLine("|---|---|" + string.Concat(Enum.GetValues<Vision>().Select(_ => "---|")));
        foreach (var mode in CardPalettes.Modes)
        {
            foreach (var highContrast in new[] { false, true })
            {
                var palette = CardPalettes.For(mode, highContrast);
                var face = highContrast ? CardPalettes.ContrastFace : CardPalettes.Face;
                var cells = Enum.GetValues<Vision>().Select(vision =>
                {
                    var (min, a, b) = Pairs().Select(p => (Difference(palette.For(p.A), palette.For(p.B), vision), p.A, p.B)).Min();
                    var card = Suits.Min(s => Difference(palette.For(s), face, vision));
                    var targeted = Targets.TryGetValue(mode, out var visions) && visions.Contains(vision) ? "*" : "";
                    var cue = palette.Hollow.Contains(a) != palette.Hollow.Contains(b) ? " hollow" : "";
                    // With hollow pips, also the closest pair that the hollow cue doesn't separate (same fill).
                    var sameFill = palette.Hollow.Count == 0 ? ""
                        : $", same fill {Pairs().Where(p => palette.Hollow.Contains(p.A) == palette.Hollow.Contains(p.B)).Min(p => Difference(palette.For(p.A), palette.For(p.B), vision)):F1}";
                    return $"{min:F1} ({a.ToString()[0]}{b.ToString()[0]}{cue}{sameFill}) / {card:F1}{targeted}";
                });
                text.AppendLine($"| {CardPalettes.DisplayName(mode)} | {(highContrast ? "high" : "normal")} | {string.Join(" | ", cells)} |");
            }
        }

        _output.WriteLine(text.ToString());
        if (Environment.GetEnvironmentVariable("WILDJACKS_COLOR_TABLE") is { Length: > 0 } path)
        {
            File.WriteAllText(path, text.ToString());
        }
    }

    // ------------------------------------------------------------------ saved setting and flag

    [Theory]
    [InlineData(null, null, CardColors.Standard)]
    [InlineData(null, false, CardColors.Standard)]
    [InlineData(null, true, CardColors.FourColor)]
    [InlineData("monochrome", true, CardColors.Monochrome)]
    [InlineData("red-green", null, CardColors.RedGreen)]
    [InlineData("standard", true, CardColors.Standard)]
    [InlineData("nonsense", true, CardColors.FourColor)]
    [InlineData("nonsense", null, CardColors.Standard)]
    public void A_saved_four_color_deck_becomes_the_four_color_mode(string? saved, bool? fourColorDeck, CardColors expected) =>
        Assert.Equal(expected, CardPalettes.FromSaved(saved, fourColorDeck));

    [Fact]
    public void Every_mode_has_a_key_name_hint_and_both_palettes()
    {
        foreach (var mode in CardPalettes.Modes)
        {
            Assert.True(CardPalettes.TryParse(CardPalettes.Key(mode), out var parsed));
            Assert.Equal(mode, parsed);
            Assert.False(string.IsNullOrWhiteSpace(CardPalettes.DisplayName(mode)));
            Assert.False(string.IsNullOrWhiteSpace(CardPalettes.Hint(mode)));
            Assert.NotNull(CardPalettes.For(mode, false));
            Assert.NotNull(CardPalettes.For(mode, true));
        }

        Assert.False(CardPalettes.TryParse("purple", out _));
    }

    [Fact]
    public void The_four_color_and_standard_palettes_keep_the_old_colors()
    {
        // ADR 0042 and 0047 values, so players who used them see no change.
        Assert.Equal(new[] { "b5322b", "1f5fa8", "2b7a3d", "2a2420" }, Hex(CardPalettes.For(CardColors.FourColor, false)));
        Assert.Equal(new[] { "a80000", "0b3fa0", "0a5c1f", "000000" }, Hex(CardPalettes.For(CardColors.FourColor, true)));
        Assert.Equal(new[] { "b5322b", "b5322b", "2a2420", "2a2420" }, Hex(CardPalettes.For(CardColors.Standard, false)));
        Assert.Equal(new[] { "a80000", "a80000", "000000", "000000" }, Hex(CardPalettes.For(CardColors.Standard, true)));
    }

    // ------------------------------------------------------------------ the measuring tools are right

    /// <summary>Reference pairs from Sharma, Wu and Dalal (2005), "The CIEDE2000 color-difference formula".</summary>
    [Theory]
    [InlineData(50.0, 2.6772, -79.7751, 50.0, 0.0, -82.7485, 2.0425)]
    [InlineData(50.0, 0.0, 0.0, 50.0, -1.0, 2.0, 2.3669)]
    [InlineData(50.0, 2.5, 0.0, 73.0, 25.0, -18.0, 27.1492)]
    [InlineData(60.2574, -34.0099, 36.2677, 60.4626, -34.1751, 39.4387, 1.2644)]
    [InlineData(22.7233, 20.0904, -46.6940, 23.0331, 14.9730, -42.5619, 2.0373)]
    public void Ciede2000_matches_the_published_test_data(double l1, double a1, double b1, double l2, double a2, double b2, double expected) =>
        Assert.Equal(expected, Ciede2000((l1, a1, b1), (l2, a2, b2)), 3);

    [Fact]
    public void Simulations_keep_white_and_black_and_grey_out_colors()
    {
        foreach (var vision in Enum.GetValues<Vision>())
        {
            Assert.True(Difference("ffffff", "ffffff", vision) < 1e-6);
            Assert.True(Difference("000000", "000000", vision) < 1e-6);
            Assert.True(Ciede2000(Lab(Simulate(Linear("ffffff"), vision)), (100, 0, 0)) < 0.5, $"{vision} white");
        }

        // Classic confusions: red and green nearly merge for deutan vision, far less for normal vision.
        Assert.True(Difference("b5322b", "2b7a3d", Vision.Deutan) < Difference("b5322b", "2b7a3d", Vision.Normal) / 3);
        Assert.Equal(0, Lab(Simulate(Linear("b5322b"), Vision.Achromat)).A, 3);
    }

    // ------------------------------------------------------------------ color science (test code only)

    private static IEnumerable<(Suit A, Suit B)> Pairs()
    {
        for (var i = 0; i < Suits.Length; i++)
        {
            for (var j = i + 1; j < Suits.Length; j++)
            {
                yield return (Suits[i], Suits[j]);
            }
        }
    }

    private static string[] Hex(SuitPalette p) => new[] { p.Hearts, p.Diamonds, p.Clubs, p.Spades };

    private static double Difference(string a, string b, Vision vision) =>
        Ciede2000(Lab(Simulate(Linear(a), vision)), Lab(Simulate(Linear(b), vision)));

    private static double[] Linear(string hex)
    {
        var rgb = new double[3];
        for (var i = 0; i < 3; i++)
        {
            var c = Convert.ToInt32(hex.Substring(i * 2, 2), 16) / 255.0;
            rgb[i] = c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return rgb;
    }

    private static double Luminance(double[] rgb) => (0.2126 * rgb[0]) + (0.7152 * rgb[1]) + (0.0722 * rgb[2]);

    private static double ContrastRatio(string a, string b)
    {
        var (la, lb) = (Luminance(Linear(a)), Luminance(Linear(b)));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    /// <summary>Machado, Oliveira and Fernandes (2009), severity 1.0, applied to linear RGB.</summary>
    private static readonly Dictionary<Vision, double[,]> Machado = new()
    {
        [Vision.Protan] = new[,] { { 0.152286, 1.052583, -0.204868 }, { 0.114503, 0.786281, 0.099216 }, { -0.003882, -0.048116, 1.051998 } },
        [Vision.Deutan] = new[,] { { 0.367322, 0.860646, -0.227968 }, { 0.280085, 0.672501, 0.047413 }, { -0.011820, 0.042940, 0.968881 } },
        [Vision.Tritan] = new[,] { { 1.255528, -0.076749, -0.178779 }, { -0.078411, 0.930809, 0.147602 }, { 0.004733, 0.691367, 0.303900 } },
    };

    private static double[] Simulate(double[] rgb, Vision vision)
    {
        if (vision == Vision.Normal)
        {
            return rgb;
        }

        if (vision == Vision.Achromat)
        {
            var y = Luminance(rgb);
            return new[] { y, y, y };
        }

        var m = Machado[vision];
        var result = new double[3];
        for (var i = 0; i < 3; i++)
        {
            result[i] = Math.Clamp((m[i, 0] * rgb[0]) + (m[i, 1] * rgb[1]) + (m[i, 2] * rgb[2]), 0, 1);
        }

        return result;
    }

    /// <summary>Linear sRGB to CIELAB, D65 white.</summary>
    private static (double L, double A, double B) Lab(double[] rgb)
    {
        var x = (0.4124564 * rgb[0]) + (0.3575761 * rgb[1]) + (0.1804375 * rgb[2]);
        var y = (0.2126729 * rgb[0]) + (0.7151522 * rgb[1]) + (0.0721750 * rgb[2]);
        var z = (0.0193339 * rgb[0]) + (0.1191920 * rgb[1]) + (0.9503041 * rgb[2]);
        static double F(double t) => t > 216.0 / 24389 ? Math.Cbrt(t) : ((24389.0 / 27 * t) + 16) / 116;
        var (fx, fy, fz) = (F(x / 0.95047), F(y / 1.0), F(z / 1.08883));
        return ((116 * fy) - 16, 500 * (fx - fy), 200 * (fy - fz));
    }

    private static double Ciede2000((double L, double A, double B) one, (double L, double A, double B) two)
    {
        static double Rad(double deg) => deg * Math.PI / 180;
        static double Deg(double rad) => rad * 180 / Math.PI;
        var c1 = Math.Sqrt((one.A * one.A) + (one.B * one.B));
        var c2 = Math.Sqrt((two.A * two.A) + (two.B * two.B));
        var cBar7 = Math.Pow((c1 + c2) / 2, 7);
        var g = 0.5 * (1 - Math.Sqrt(cBar7 / (cBar7 + Math.Pow(25, 7))));
        var a1 = (1 + g) * one.A;
        var a2 = (1 + g) * two.A;
        var c1p = Math.Sqrt((a1 * a1) + (one.B * one.B));
        var c2p = Math.Sqrt((a2 * a2) + (two.B * two.B));
        var h1 = c1p == 0 ? 0 : (Deg(Math.Atan2(one.B, a1)) + 360) % 360;
        var h2 = c2p == 0 ? 0 : (Deg(Math.Atan2(two.B, a2)) + 360) % 360;

        var dL = two.L - one.L;
        var dC = c2p - c1p;
        var dh = c1p * c2p == 0 ? 0 : h2 - h1 > 180 ? h2 - h1 - 360 : h2 - h1 < -180 ? h2 - h1 + 360 : h2 - h1;
        var dH = 2 * Math.Sqrt(c1p * c2p) * Math.Sin(Rad(dh / 2));

        var lBar = (one.L + two.L) / 2;
        var cBarP = (c1p + c2p) / 2;
        var hBar = c1p * c2p == 0 ? h1 + h2
            : Math.Abs(h1 - h2) <= 180 ? (h1 + h2) / 2
            : h1 + h2 < 360 ? (h1 + h2 + 360) / 2
            : (h1 + h2 - 360) / 2;
        var t = 1 - (0.17 * Math.Cos(Rad(hBar - 30))) + (0.24 * Math.Cos(Rad(2 * hBar))) + (0.32 * Math.Cos(Rad((3 * hBar) + 6))) - (0.20 * Math.Cos(Rad((4 * hBar) - 63)));
        var dTheta = 30 * Math.Exp(-Math.Pow((hBar - 275) / 25, 2));
        var cBarP7 = Math.Pow(cBarP, 7);
        var rC = 2 * Math.Sqrt(cBarP7 / (cBarP7 + Math.Pow(25, 7)));
        var sL = 1 + (0.015 * Math.Pow(lBar - 50, 2) / Math.Sqrt(20 + Math.Pow(lBar - 50, 2)));
        var sC = 1 + (0.045 * cBarP);
        var sH = 1 + (0.015 * cBarP * t);
        var rT = -Math.Sin(Rad(2 * dTheta)) * rC;
        return Math.Sqrt(Math.Pow(dL / sL, 2) + Math.Pow(dC / sC, 2) + Math.Pow(dH / sH, 2) + (rT * (dC / sC) * (dH / sH)));
    }
}
