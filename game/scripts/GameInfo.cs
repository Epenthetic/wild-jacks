namespace WildJacks.Game;

/// <summary>
/// Player-facing names in one place. The title is a working title and may change (ADR 0032, 0034):
/// rename here, plus <c>config/name</c> in project.godot and <c>product_name</c> in export_presets.cfg.
/// Code names (namespaces, projects, repo, the user:// folder "wild-jacks") stay as they are, so saved settings survive a rename.
/// </summary>
public static class GameInfo
{
    public const string Title = "Lock & Slam";

    /// <summary>The cowboy mascot, who is also drawn on every Jack (the Jack is wild).</summary>
    public const string MascotName = "Wild Jack";

    /// <summary>
    /// Shown small beside the title in logos, so Jack presents the game without it becoming part of the name.
    /// Never join it to <see cref="Title"/> in one string meant as the game's name.
    /// </summary>
    public const string LogoPrefix = "Jack's";

    /// <summary>Shown small at the title's bottom right in logos, balancing <see cref="LogoPrefix"/>.</summary>
    public const string LogoSuffix = "Card Game";

    /// <summary>Jack introduces the game as his own on the title screen (author's direction).</summary>
    public static readonly string Greeting = $"Howdy, welcome to Jack's (that's me!) {Title.Replace(' ', '\u00A0')} Card Game!!"; // title kept on one line
}
