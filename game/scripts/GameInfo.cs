namespace WildJacks.Game;

/// <summary>
/// Player-facing names in one place. "Wild Jacks" is a working title and may change (ADR 0032):
/// rename here, plus <c>config/name</c> in project.godot and <c>product_name</c> in export_presets.cfg.
/// Code names (namespaces, projects, repo) stay as they are.
/// </summary>
public static class GameInfo
{
    public const string Title = "Wild Jacks";

    /// <summary>The cowboy mascot, who is also drawn on every Jack.</summary>
    public const string MascotName = "The Wild Jack";
}
