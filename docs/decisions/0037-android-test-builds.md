# 0037. Android test builds in CI

- **Status:** Accepted, amended by [0049](0049-security-baseline-follow-up.md) (tag builds need the real key), [0052](0052-real-android-key-only-for-release-tags.md) (only `v*` tag builds use the real key; every other build signs with a throwaway key), [0053](0053-release-key-only-on-tag-pushes-and-safe-tag-names.md) (a release means a `v*` tag push; manual runs on tags sign with a throwaway key) and [0055](0055-app-id-and-unsigned-ios-build.md) (the package ID is now `com.lockandslam.game`; an unsigned iOS build check exists, and iOS signing is still to do); amended by [0065](0065-update-check-in-settings.md) (the Android preset now has the internet permission, for the update check)
- **Date:** 2026-12-10

## Context

The author wants to playtest on an Android phone. The author's machine has no JDK or Android SDK, but GitHub's Ubuntu runners come with the Android SDK, and CI already installs the Godot .NET export templates. Since Godot 4.5, C# Android exports must target .NET 9; desktop builds stay on .NET 8.

## Decision

- **CI builds the APK:** an `android` job in `ci.yml` (not on pull requests) exports the `Android` preset with JDK 17 and the runner's Android SDK, then uploads `LockAndSlam.apk`. `release.yml` attaches it to releases as `LockAndSlam-<tag>-android.apk`, next to the desktop zips.
- **Preset:** template build (no Gradle), arm64 only, immersive, no internet permission, package id `com.wildjacks.game` (the code name, so a later title change doesn't affect it). Store releases may need a final id before the first upload, because an app's id can't change after that.
- **.NET:** `WildJacks.Game.csproj` targets `net9.0` only when `GodotTargetPlatform` is `android`.
- **Textures:** `import_etc2_astc` is on, as mobile exports require.
- **Signing:** release export signed through Godot's `GODOT_ANDROID_KEYSTORE_RELEASE_*` variables.
  - With the repository secrets `ANDROID_KEYSTORE_BASE64` (a PKCS12 keystore, alias `playtest`) and `ANDROID_KEYSTORE_PASSWORD`, every build uses the same key, so a new APK installs over the old one.
  - Without them, CI makes a throwaway key and warns. Testers then uninstall the previous build first.
  - This is a playtest key, not the store upload key.

## Consequences

- Testers install by sideloading the APK from the GitHub release (allow installs from the browser or file manager).
- CI runs one more export job (a few minutes).
- Still to do: an iOS job (needs a macOS runner and Apple signing), and a Play Store keystore and app bundle (AAB) when publishing.
