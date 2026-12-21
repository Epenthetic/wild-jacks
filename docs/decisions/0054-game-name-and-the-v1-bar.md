# 0054. Game name and the v1 bar

- **Status:** Accepted (amends [0032](0032-cowboy-jacks-mascot-and-working-title.md) and [0034](0034-working-title-lock-and-slam.md)), amended by [0055](0055-app-id-and-unsigned-ios-build.md) (the package ID, left open below, is now `com.lockandslam.game`) and [0056](0056-public-repository-under-a-proprietary-license.md) (the repo went public on 2026-12-21, before v1, under a proprietary license)
- **Date:** 2026-12-20

## Context

ADR 0032 and 0034 made "Lock & Slam" a working title and left the final name open. The roadmap had no definition of v1, and the repo was expected to stay private because it holds the rules (ADR 0045). On 2026-12-20 the author answered all three:

- "The game is called Lock & Slam/Lock and Slam"
- "v1. won't be done until all core companents are stable and tested by me. graphics design will need an overhaul to be more interesting and inviting, and sound, music will be needed"
- "when the game is closer to v1, I will make the repo public"
- On real-device tests: "when real test our needed. I'll do it."

## Decision

- **The game's name is Lock & Slam,** written "Lock and Slam" where `&` can't be used. It is no longer a working title. `GameInfo.Title`, `config/name` in `project.godot`, `application/product_name` and `package/name` in `export_presets.cfg` and the release names already show it, so no code changes.
- **"Wild Jacks" stays the code name:** the repo, the solution, projects and namespaces, the docs, and the saved settings folder (`user://` pinned to `wild-jacks`, ADR 0034). The mascot stays "Wild Jack".
- **The v1 bar:** v1 is done when every core component is stable and the author has tested it, with a graphics overhaul that makes the look more interesting and inviting, and with sound and music. The graphics overhaul and sound and music are roadmap items 12 and 13 in `CLAUDE.md`.
- **Real-device testing is the author's.** Agents run headless only ([development-process.md](../development-process.md)); when a change needs a test on a real phone or other device, the author does it.
- **The repo goes public closer to v1,** when the author decides.

## Consequences

- Docs call "Lock & Slam" the game name, not a working title. Older records and changelog entries that say "working title" stay as written.
- ADR 0032's note that the name should be cleared (a trademark search) before a public release still applies; this record doesn't say whether that has been done.
- Making the repo public lets GitHub enforce branch protection without GitHub Pro. ADR 0050 says to turn it on then (the Terraform is ready, ADR 0027) and to record whether the guard scripts stay.
- Making this repo public also publishes the rules in its git history (ADR 0045). How it goes public (this repo, or a new one without that history) is the author's call when the time comes.

Not decided:

- **Whether online play is in v1.** The draft [online play spec](../online-play-spec.md) leaves this to the author (its section 9).
- **The Android package ID** `com.wildjacks.game` (`package/unique_name` in `game/export_presets.cfg`, ADR 0037). It uses the code name. Changing it makes the new build a different app on the phone, so testers can't update in place and must reinstall once. An app's ID can't change after its first store upload, so this is the author's call before any store release. Decided on 2026-12-20: `com.lockandslam.game` ([0055](0055-app-id-and-unsigned-ios-build.md)).
