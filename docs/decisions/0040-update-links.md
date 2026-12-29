# 0040. In-game update links

- **Status:** Accepted; since [0052](0052-real-android-key-only-for-release-tags.md) only release builds share the real key, so APKs from `main` can't update in place; since [0053](0053-release-key-only-on-tag-pushes-and-safe-tag-names.md) the version stamp also fails on tag names with unusual characters; amended by [0065](0065-update-check-in-settings.md): Settings checks GitHub's releases for the newest version, and "Download latest" is now "Download newest test build"
- **Date:** 2026-12-11

## Context

Playtesters install builds from GitHub releases. Finding the newest release on a phone each time is a chore. The repository is private, so the game can't check releases on its own without a GitHub token. Anyone who unpacks a build could extract a token stored in it. The author chose a manual download button over an automatic check.

## Decision

- **Fixed download:** `release.yml` keeps one prerelease, tagged `playtest`. Every release replaces its files with the new build under fixed names: `LockAndSlam-android.apk`, `LockAndSlam-windows.zip` and `LockAndSlam-linux.zip`. The release notes say which version it holds.
- **Settings > Updates:** shows the installed version, plus "Download latest" (this platform's file in `playtest`) and "All versions" (the releases page). Both open the browser, where the player is signed in to GitHub. No token is in the game.
- **Version stamp:** CI writes `application/config/version` in `project.godot` before exporting: the tag for releases, otherwise `dev-<commit>`. Local builds show `dev`. It also sets the Android `version/code` to the commit count (always higher for a later commit on `main`) and `version/name` to the version, so each update installs over the last.
- **Swappable:** the links live in `game/scripts/Updates.cs`. Store builds must replace them with the store's own update path.

## Consequences

- An update installs over the old build only when every build is signed with the same key, so the `ANDROID_KEYSTORE_*` secrets need to be set (ADR 0037).
- Downloads work only for people with access to the private repository.
