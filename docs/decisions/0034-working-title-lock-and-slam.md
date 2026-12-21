# 0034. Working title "Lock & Slam"

- **Status:** Accepted, amended by [0054](0054-game-name-and-the-v1-bar.md) ("Lock & Slam" is the game's name, no longer a working title)
- **Date:** 2026-12-09
- **Amends:** [0032](0032-cowboy-jacks-mascot-and-working-title.md)

## Context

An existing mobile card app already uses a name close to "Wild Jacks" (a different kind of game). The author picked "Lock & Slam" from a brainstorm as the working title for now. It isn't cleared as a trademark; the final name is still open.

## Decision

- Players see "Lock & Slam": `GameInfo.Title`, `config/name` in `project.godot`, `application/product_name` in the export preset, and the release title and zip names in `release.yml`.
- "Wild Jacks" stays the code name: namespaces, projects, solution, repo and docs.
- The `user://` folder is pinned to `wild-jacks` (`config/use_custom_user_dir`), so renaming the game again doesn't lose saved player settings.
- The mascot is called "Wild Jack" for now (`GameInfo.MascotName`), since the Jack is wild.
- Logos (`Ui.Logo`, the label on `MascotArt`) show the title large with "Jack's" (`GameInfo.LogoPrefix`) small at its top left and "Card Game" (`GameInfo.LogoSuffix`) in the same small size at its bottom right for balance, in a different color, so neither reads as part of the official name.
- Jack presents the game as his own: on the title screen he greets players in a speech bubble (`GameInfo.Greeting`, `MascotArt.Beside(..., says:)`), built from the title so it follows a rename.

## Consequences

- A later rename touches the same four places and nothing else.
- Settings saved by builds before this change (folder named after the old title) aren't carried over; only release candidates were affected.
