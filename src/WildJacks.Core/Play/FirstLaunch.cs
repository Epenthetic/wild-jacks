namespace WildJacks.Core.Play;

/// <summary>
/// The one-time first-launch screen (text size and orientation, ADR 0062): whether it has been dealt with. It shows on a
/// fresh install only. Players who already have saved settings from an earlier version never see it.
/// </summary>
public static class FirstLaunch
{
    /// <summary>
    /// True when the first-launch screen should no longer show. <paramref name="savedFlag"/> is the saved "first launch
    /// done" value, or null when it was never saved: then a settings file from an earlier version means an existing
    /// player (done), and no settings file means a fresh install (not done).
    /// </summary>
    public static bool IsDone(bool settingsFileExists, bool? savedFlag) => savedFlag ?? settingsFileExists;
}
