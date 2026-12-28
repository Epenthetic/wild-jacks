namespace WildJacks.Core.Play;

/// <summary>The screens a player passes through when the game starts, in order.</summary>
public enum LaunchScreen
{
    /// <summary>The welcome (title) screen: the logo and the mascot shown large, and Start. Shown at every launch.</summary>
    Welcome,

    /// <summary>The one-time first-launch screen (text size and orientation, ADR 0062): fresh installs only.</summary>
    FirstLaunch,

    /// <summary>The home screen (the new-game menu). Leaving a game returns here, not to the welcome screen.</summary>
    Home,
}

/// <summary>
/// The order of the screens at launch: the welcome screen, then the first-launch screen while it isn't done
/// (<see cref="Play.FirstLaunch"/>), then the home screen.
/// </summary>
public static class LaunchOrder
{
    /// <summary>The screen shown when the game starts.</summary>
    public const LaunchScreen First = LaunchScreen.Welcome;

    /// <summary>The screen after <paramref name="current"/> is left forward (its Start); the home screen stays put.</summary>
    public static LaunchScreen Next(LaunchScreen current, bool firstLaunchDone) => current switch
    {
        LaunchScreen.Welcome => firstLaunchDone ? LaunchScreen.Home : LaunchScreen.FirstLaunch,
        _ => LaunchScreen.Home,
    };
}
