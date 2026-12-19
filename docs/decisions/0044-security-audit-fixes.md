# 0044. Security audit fixes: CI supply chain, dev flags, inspect index

- **Status:** Accepted, extended by [0049](0049-security-baseline-follow-up.md) (tests for the inspect fix)
- **Date:** 2026-12-12

## Context

A security audit against `THREAT-MODEL.md` found four issues:

1. CI downloaded the Godot editor and export templates and ran them with no integrity check, in the job that holds the Android signing key (threat W2, surface S2).
2. GitHub actions were pinned to movable major tags (`@v4`), and the keystore password was written to `GITHUB_ENV`, where every later step of the job could read it.
3. After a player inspected a recent play in a sneak-card game, the table view kept the inspected play as "plays back". New plays shifted it onto a different stack, so the viewer saw later stacks in full, sneak cards included, without inspecting them. A player who forfeited kept that view.
4. Shipped builds still read the dev and test flags. Some write a screenshot to any path given on the command line.

## Decision

- **Godot downloads are verified:** the workflow pins `GODOT_SHA512` and `GODOT_TEMPLATES_SHA512` next to `GODOT_VERSION`, taken from the release's `SHA512-SUMS.txt`. `setup-godot` caches the archives rather than the unpacked files, and checks every archive against its hash before unpacking, whether it was just downloaded or restored from cache. A mismatch fails the job.
- **Actions are pinned by commit SHA,** with the release version in a comment.
- **The keystore password goes only to the Android `Export` step.** The `Signing key` step only decodes the keystore (or makes a throwaway one), and `Export` deletes the keystore when it's done.
- **Inspecting stores the absolute play index** (`Seat.InspectingPlay`). `Round.InspectingOf` turns it into the current plays-back position. It returns null once the play leaves the reviewable plays or the player is no longer active. `TableView` and the table screen are unchanged; they read `InspectingOf`.
- **Dev flags need a debug build:** `Main.DevArgs` returns the command-line user args only when `OS.IsDebugBuild()`. The editor (smoke test, screenshots, checks) is a debug build; release exports ignore their command line.

## Consequences

- Bumping Godot now also means updating the two hashes; CI fails loudly if they're missing or wrong.
- The first CI run after this change downloads the archives again, because the cache keys changed. Every run unpacks the archives (about 1.2 GB of templates in the export jobs), which costs some time.
- Updating an action means looking up its commit SHA.
- Dev flags such as `--phone` or `--text-scale` no longer work on an exported build; use the editor.
- No game rule changed: inspecting shows the same play the player chose, as intended.
