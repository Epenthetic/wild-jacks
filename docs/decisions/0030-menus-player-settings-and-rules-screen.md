# 0030. Menus, player settings and an in-game rules screen

- **Status:** Accepted, amended by [0045](0045-rules-tracked-in-the-repo.md) (the player rules file is tracked, and CI builds show it instead of a placeholder), extended by [0058](0058-in-match-menu.md) (the rules and a subset of the settings also open from the in-match menu), extended by [0062](0062-phone-menus-text-size-orientation-first-launch.md) (a first-launch screen and a new `first_run_done` setting)
- **Date:** 2026-12-09

## Context

Roadmap step 8 calls for settings menus: game length, custom options and an assisted mode. The author also asked for the rules to be readable from the menu. The rules must stay private until the author says they can be published.

## Decision

- **Setup screen** (`SetupScreen.cs`) has a Standard game and a Custom game. Custom exposes the table size up to `GameOptions.MaxPlayers`, life points, and the existing `GameOptions` toggles. It builds a `GameOptions` with `with` expressions, so new options only need a new control.
- **Assisted mode** is a per-game choice passed to `TableScreen`. It shows the engine's reminders and uses `Round.PreviewEffects` to warn before a play that would hit the player. Non-assisted play shows nothing extra.
- **Player settings** (`PlayerSettings.cs`) live outside `GameOptions` because they don't change the rules: bot pause, animation speed and the default for assisted mode. They're saved in `user://settings.cfg` (Godot `ConfigFile`) and edited on `SettingsScreen.cs`.
- **Rules screen** (`RulesScreen.cs`) shows `res://rules/player-rules.md`, converted from a small markdown subset (headings, lists, bold, tables) to BBCode. The file is player-facing: rules and examples only, with no design notes. It's **gitignored**, like `RULES.md`, so CI builds show a placeholder until the author allows publishing. The export preset includes `rules/*.md` so local exports carry it.
- The table's seat row wraps (`HFlowContainer`) so six seats fit beside the side panel. `--smoke-players=N` and `--setup-shot ... --show=rules|settings|custom` capture these screens.

## Consequences

- Publishing the rules later is one change: un-ignore `game/rules/`.
- Two copies of the rules exist (the private master and the player version); the player version must be updated when an answer changes a rule.
- Release builds from CI have no rules text yet.
