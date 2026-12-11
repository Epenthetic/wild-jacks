using Godot;

namespace WildJacks.Game;

/// <summary>
/// Where players get a newer build (ADR 0040). For now: a fixed GitHub release ("playtest") whose files CI replaces on
/// every release, opened in the browser. Store builds must change this to the store's own update path.
/// </summary>
public static class Updates
{
    private const string Repo = "https://github.com/Epenthetic/wild-jacks";

    /// <summary>The version CI stamps into <c>application/config/version</c>: the release tag, or "dev-sha" for other builds.</summary>
    public static string InstalledVersion
    {
        get
        {
            var version = ProjectSettings.GetSetting("application/config/version").AsString();
            return string.IsNullOrEmpty(version) ? "dev" : version;
        }
    }

    /// <summary>The newest build for this platform, or null where there is none (for example macOS).</summary>
    public static string? LatestDownloadUrl => Asset is { } asset ? $"{Repo}/releases/download/playtest/{asset}" : null;

    public static string AllReleasesUrl => $"{Repo}/releases";

    private static string? Asset => OS.GetName() switch
    {
        "Android" => "LockAndSlam-android.apk",
        "Windows" => "LockAndSlam-windows.zip",
        "Linux" => "LockAndSlam-linux.zip",
        _ => null,
    };
}
