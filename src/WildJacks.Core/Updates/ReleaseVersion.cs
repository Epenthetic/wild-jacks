using System.Text.RegularExpressions;

namespace WildJacks.Core.Updates;

/// <summary>
/// A release version such as <c>v0.1.0-rc15</c> or <c>0.1.0</c>: major, minor, patch and an optional release-candidate
/// number. Ordered so that rc2 &lt; rc10 &lt; rc15 &lt; the final 0.1.0 &lt; 0.1.1. Anything else (<c>dev</c>,
/// <c>dev-sha</c>, <c>playtest</c>, other suffixes) doesn't parse, and so never counts as newer than anything.
/// </summary>
public readonly record struct ReleaseVersion(int Major, int Minor, int Patch, int? ReleaseCandidate) : IComparable<ReleaseVersion>
{
    // ASCII digits only, at most six per part, so int parsing can't overflow; \z (not $) so a trailing newline fails;
    // the timeout bounds any input.
    private static readonly Regex Pattern = new(
        @"\A(v?)([0-9]{1,6})\.([0-9]{1,6})\.([0-9]{1,6})(?:-rc([0-9]{1,6}))?\z",
        RegexOptions.CultureInvariant,
        TimeSpan.FromMilliseconds(100));

    /// <summary>Longest text worth looking at; longer can't be a version.</summary>
    private const int MaxLength = 40;

    /// <summary>The tag for this version, as releases are tagged: <c>v0.1.0-rc15</c>, <c>v0.1.0</c>.</summary>
    public string Tag => ReleaseCandidate is { } rc ? $"v{Major}.{Minor}.{Patch}-rc{rc}" : $"v{Major}.{Minor}.{Patch}";

    public override string ToString() => Tag;

    /// <summary>Reads a version with or without the leading <c>v</c>. False for anything else, never throws.</summary>
    public static bool TryParse(string? text, out ReleaseVersion version) => TryParse(text, requireV: false, out version);

    /// <summary>Reads a release tag: like <see cref="TryParse(string?, out ReleaseVersion)"/> but the <c>v</c> is required.</summary>
    public static bool TryParseTag(string? text, out ReleaseVersion version) => TryParse(text, requireV: true, out version);

    private static bool TryParse(string? text, bool requireV, out ReleaseVersion version)
    {
        version = default;
        if (string.IsNullOrEmpty(text) || text.Length > MaxLength)
        {
            return false;
        }

        Match match;
        try
        {
            match = Pattern.Match(text);
        }
        catch (RegexMatchTimeoutException)
        {
            return false;
        }

        if (!match.Success || (requireV && match.Groups[1].Length == 0))
        {
            return false;
        }

        version = new ReleaseVersion(
            int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture),
            int.Parse(match.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture),
            int.Parse(match.Groups[4].Value, System.Globalization.CultureInfo.InvariantCulture),
            match.Groups[5].Success ? int.Parse(match.Groups[5].Value, System.Globalization.CultureInfo.InvariantCulture) : null);
        return true;
    }

    /// <summary>Numeric order by major, minor and patch; a release candidate comes before its final release.</summary>
    public int CompareTo(ReleaseVersion other)
    {
        var order = (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch));
        if (order != 0)
        {
            return order;
        }

        return (ReleaseCandidate, other.ReleaseCandidate) switch
        {
            (null, null) => 0,
            (null, _) => 1, // the final release is newer than any of its candidates
            (_, null) => -1,
            ({ } a, { } b) => a.CompareTo(b),
        };
    }

    public static bool operator <(ReleaseVersion a, ReleaseVersion b) => a.CompareTo(b) < 0;

    public static bool operator >(ReleaseVersion a, ReleaseVersion b) => a.CompareTo(b) > 0;

    public static bool operator <=(ReleaseVersion a, ReleaseVersion b) => a.CompareTo(b) <= 0;

    public static bool operator >=(ReleaseVersion a, ReleaseVersion b) => a.CompareTo(b) >= 0;
}
