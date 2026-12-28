# 0032. Cowboy Jacks, the mascot everywhere, and a working title

- **Status:** Accepted
- **Date:** 2026-12-09
- **Amends:** [0028](0028-southern-modern-art-drawn-in-code.md) (Jack art)
- **Amended by:** [0034](0034-working-title-lock-and-slam.md) (the working title), [0054](0054-game-name-and-the-v1-bar.md) (Lock & Slam is the game's name, no longer a working title); see [0064](0064-welcome-screen-at-launch.md) (the welcome screen at launch is the title screen, with the mascot shown large)

## Context

ADR 0028 drew the Jack as a donkey and kept the cowboy for the title screen only. The author has now asked for the cowboy on the Jacks again, with the donkey archived rather than deleted, and for the cowboy to be the mascot on the title screen, tutorials, achievements and any other screens until further notice. The author also isn't sure "Wild Jacks" will be the final name: another game with a similar name might hold trademark or copyright claims.

## Decision

- Every Jack shows the cowboy (`Art.DrawWildJack`). `Art.DrawDonkeyJack` stays in the code, marked archived and unused.
- `MascotArt.Beside(content, width)` puts the mascot next to a screen's panel. The setup, rules and settings screens use it, and future screens (tutorials, achievements) should too.
- Player-facing names live in `GameInfo` (`Title`, `MascotName`). A rename changes `GameInfo` plus `config/name` in `project.godot` and `application/product_name` in `export_presets.cfg`. Code names (namespaces, projects, repo) stay as they are; they aren't shown to players.

## Consequences

- Renaming the game before release is a small change, but release names and the repo name would still need a separate decision.
- The name should be cleared (a trademark search by the author or a lawyer) before any public release.
