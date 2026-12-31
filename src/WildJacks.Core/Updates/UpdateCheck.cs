using System.Text.Json;

namespace WildJacks.Core.Updates;

/// <summary>The platforms with a downloadable build, each with its own file on a release.</summary>
public enum UpdatePlatform
{
    Android,
    Windows,
    Linux,
}

/// <summary>What the update check found.</summary>
public abstract record UpdateResult
{
    private UpdateResult()
    {
    }

    /// <summary>No release is newer than the installed version (<paramref name="Installed"/>, as a tag).</summary>
    public sealed record UpToDate(string Installed) : UpdateResult;

    /// <summary>
    /// <paramref name="Tag"/> is newer. <paramref name="Url"/> is its file for this platform, or its release page when
    /// it has no such file (or the file's address isn't one we trust).
    /// </summary>
    public sealed record NewerAvailable(string Tag, string Url) : UpdateResult;

    /// <summary>The check couldn't decide (no answer, a bad answer); <paramref name="Reason"/> is for logs, not players.</summary>
    public sealed record Failed(string Reason) : UpdateResult;
}

/// <summary>
/// The update check's logic (Settings; the update path of ADR 0040): reads the GitHub releases API's answer, picks the newest <c>vX.Y.Z[-rcN]</c>
/// release and compares it with the installed version. The answer is untrusted input: its size is capped, the parse is
/// bounded, nothing throws out of here, and the only download addresses accepted are this repository's own release
/// files; anything else falls back to a release page address built from a tag that matched the version pattern.
/// </summary>
public static class UpdateCheck
{
    public const string Repository = "https://github.com/Epenthetic/wild-jacks";

    /// <summary>The releases API address the game asks (one GET, no token, nothing else sent).</summary>
    public const string ReleasesApiUrl = "https://api.github.com/repos/Epenthetic/wild-jacks/releases?per_page=20";

    /// <summary>Every accepted download address starts with exactly this.</summary>
    public const string DownloadPrefix = Repository + "/releases/download/";

    /// <summary>The largest answer read; GitHub's answer for 20 releases is far smaller.</summary>
    public const int MaxBodyBytes = 1024 * 1024;

    /// <summary>The most releases looked at in one answer, however many it holds.</summary>
    public const int MaxReleases = 100;

    /// <summary>The most files looked at on one release.</summary>
    public const int MaxAssets = 50;

    private const int MaxDepth = 16;

    /// <summary>The release page for <paramref name="version"/> (built from the parsed version, never from raw input).</summary>
    public static string ReleasePageUrl(ReleaseVersion version) => $"{Repository}/releases/tag/{version.Tag}";

    /// <summary>The file a release holds for <paramref name="platform"/>: <c>LockAndSlam-v0.1.0-rc15-android.apk</c>.</summary>
    public static string AssetName(ReleaseVersion version, UpdatePlatform platform) => platform switch
    {
        UpdatePlatform.Android => $"LockAndSlam-{version.Tag}-android.apk",
        UpdatePlatform.Windows => $"LockAndSlam-{version.Tag}-windows.zip",
        _ => $"LockAndSlam-{version.Tag}-linux.zip",
    };

    /// <summary>
    /// Compares the newest release in <paramref name="body"/> (the releases API's JSON answer) with
    /// <paramref name="installed"/>. An installed version that doesn't parse (<c>dev</c>, a dev build) is older than
    /// every release. <paramref name="platform"/> null (no build for this platform) offers the release page.
    /// </summary>
    public static UpdateResult Evaluate(string? installed, ReadOnlyMemory<byte> body, UpdatePlatform? platform)
    {
        if (body.Length > MaxBodyBytes)
        {
            return new UpdateResult.Failed($"the answer is larger than {MaxBodyBytes} bytes");
        }

        try
        {
            if (Newest(body, platform) is not { } newest)
            {
                return new UpdateResult.Failed("no release with a version tag");
            }

            if (ReleaseVersion.TryParse(installed, out var current) && current >= newest.Version)
            {
                return new UpdateResult.UpToDate(current.Tag);
            }

            return new UpdateResult.NewerAvailable(newest.Version.Tag, newest.Url);
        }
        catch (Exception e) // JsonException, or anything else a hostile answer might cause: never escapes
        {
            return new UpdateResult.Failed($"unreadable answer ({e.GetType().Name})");
        }
    }

    private readonly record struct Candidate(ReleaseVersion Version, string Url);

    private static Candidate? Newest(ReadOnlyMemory<byte> body, UpdatePlatform? platform)
    {
        // Parse (not ParseValue) so trailing content after the array fails too; comments and trailing commas are refused.
        using var document = JsonDocument.Parse(body, new JsonDocumentOptions { MaxDepth = MaxDepth, CommentHandling = JsonCommentHandling.Disallow });
        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        Candidate? best = null;
        var seen = 0;
        foreach (var release in document.RootElement.EnumerateArray())
        {
            if (++seen > MaxReleases)
            {
                break;
            }

            if (Read(release, platform) is { } candidate && (best is not { } b || candidate.Version > b.Version))
            {
                best = candidate;
            }
        }

        return best;
    }

    /// <summary>One release, or null when it doesn't count (a draft, no version tag, not an object).</summary>
    private static Candidate? Read(JsonElement release, UpdatePlatform? platform)
    {
        if (release.ValueKind != JsonValueKind.Object
            || !release.TryGetProperty("tag_name", out var tagName) || tagName.ValueKind != JsonValueKind.String
            || !ReleaseVersion.TryParseTag(tagName.GetString(), out var version))
        {
            return null; // skips "playtest" and anything else without a version tag
        }

        // A draft, or a draft flag that isn't plainly false, doesn't count. Prereleases do: every build so far is one.
        if (release.TryGetProperty("draft", out var draft) && draft.ValueKind != JsonValueKind.False)
        {
            return null;
        }

        return new Candidate(version, DownloadUrl(release, version, platform));
    }

    /// <summary>
    /// The release's file for this platform when its address is exactly this repository's address for that file
    /// (stricter than a prefix match: no other path can ride on the trusted start); else the release page.
    /// </summary>
    private static string DownloadUrl(JsonElement release, ReleaseVersion version, UpdatePlatform? platform)
    {
        if (platform is not { } p || !release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
        {
            return ReleasePageUrl(version);
        }

        var name = AssetName(version, p);
        var expected = $"{DownloadPrefix}{version.Tag}/{name}";
        var seen = 0;
        foreach (var asset in assets.EnumerateArray())
        {
            if (++seen > MaxAssets)
            {
                break;
            }

            if (asset.ValueKind == JsonValueKind.Object
                && asset.TryGetProperty("name", out var assetName) && assetName.ValueKind == JsonValueKind.String && assetName.ValueEquals(name)
                && asset.TryGetProperty("browser_download_url", out var url) && url.ValueKind == JsonValueKind.String
                && url.GetString() is { } address && address.StartsWith(DownloadPrefix, StringComparison.Ordinal)
                && string.Equals(address, expected, StringComparison.Ordinal))
            {
                return expected;
            }
        }

        return ReleasePageUrl(version);
    }

    /// <summary>
    /// Whether a result from <paramref name="ageSeconds"/> ago can still be shown instead of asking again: about ten
    /// minutes for an answer, one minute after a failure (so a player who comes back online can retry soon). Either
    /// way the game stays far below GitHub's 60 anonymous requests an hour.
    /// </summary>
    public static bool IsFresh(UpdateResult result, double ageSeconds) =>
        ageSeconds >= 0 && ageSeconds < (result is UpdateResult.Failed ? FailedCacheSeconds : CacheSeconds);

    public const double CacheSeconds = 600;

    public const double FailedCacheSeconds = 60;

    /// <summary>The line Settings shows for a result.</summary>
    public static string Describe(UpdateResult result) => result switch
    {
        UpdateResult.UpToDate up => $"You're up to date ({up.Installed})",
        UpdateResult.NewerAvailable newer => $"{newer.Tag} is available",
        _ => "Couldn't check for updates",
    };

    /// <summary>The download button's text for a newer release: "Download v0.1.0-rc16".</summary>
    public static string DownloadLabel(UpdateResult.NewerAvailable newer) => $"Download {newer.Tag}";

    public const string CheckingText = "Checking for updates…";
}
