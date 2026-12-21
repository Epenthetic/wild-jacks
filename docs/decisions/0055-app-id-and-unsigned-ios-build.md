# 0055. The app ID matches the game name; an unsigned iOS build check

- **Status:** Accepted (amends [0037](0037-android-test-builds.md) and [0035](0035-target-platforms-mobile-first.md); settles the package ID left open in [0054](0054-game-name-and-the-v1-bar.md); follows up [0053](0053-release-key-only-on-tag-pushes-and-safe-tag-names.md))
- **Date:** 2026-12-20

## Context

ADR 0054 made "Lock & Slam" the game's name but left the Android package ID `com.wildjacks.game` (ADR 0037) open: changing it makes a new build a different app, and an ID can't change after the first store upload. ADR 0035 and 0037 put iOS after Android and said an iOS job needs a macOS runner and Apple signing. On 2026-12-20 the author answered:

- "cahange the package name. to match official name, ill uninstall the app on my phone before the next update"
- On iOS: "If you can make it just do it. Nothing is being release now."
- "I have an iphone no mac"

Godot 4.7.2 exports C# projects for iOS only on macOS, as experimental, through NativeAOT, and its export needs Xcode. It also refuses to write the Xcode project without an App Store team ID, though it checks only that the value isn't empty.

## Decision

- **The app ID is `com.lockandslam.game`** on Android (`package/unique_name`) and iOS (`application/bundle_identifier`) in `game/export_presets.cfg`. Nothing else hard-codes the old ID; the code name, the `user://` folder and the release key are unchanged.
- **CI compiles an unsigned iOS build to check that the project builds for iOS.** It is a check, not a release:
  - `game/export_presets.cfg` has an `iOS` preset: arm64, project-only export (Godot writes the Xcode project without running its own signed archive), no team ID, no capabilities, entitlements, provisioning or signing identity.
  - `.github/workflows/ios.yml` runs on a `macos-latest` runner. It triggers only from `release.yml` (after the `ci` job passes on a `v*` tag push) and by hand, never on pull requests or `main` pushes, because macOS minutes count ten times in a private repo. It exports the Xcode project with Godot, compiles it with `xcodebuild` with signing turned off, and uploads `LockAndSlam-unsigned.ipa` as an artifact (2 days) plus its logs (7 days).
  - It uses no secrets: `release.yml` passes none, and the token is read-only.
  - It can't block a release: the `release` job doesn't depend on it, and the job has `continue-on-error`. Its artifact isn't named `wild-jacks-*`, so it never reaches a GitHub release or the `playtest` download.
  - Godot's required team ID gets the placeholder `UNSIGNED00`, written only into the runner's copy of the preset and cleared again on the `xcodebuild` command line. The committed preset has none. It isn't an Apple credential.
  - `.github/actions/setup-godot` now also runs on macOS runners, with the macOS editor checked against its own pinned SHA-512 (`GODOT_MACOS_SHA512` in `ios.yml`).
- **Two CI follow-ups from the security review of ADR 0053 ship with this change** (the author: do as the reviewer recommends):
  - `ci.yml`'s `on.push` has a comment that it covers `main` only and that tag pushes must reach CI only through `release.yml`, because the android job's `RELEASE_SIGNING` relies on it. THREAT-MODEL I2 lists both triggers as enforcing.
  - `release.yml`'s scripts read the commit and repository from the runner's `GITHUB_SHA` and `GITHUB_REPOSITORY` instead of `${{ github.sha }}` and `${{ github.repository }}`, so no `run:` script in `release.yml`, `ios.yml` or `setup-godot` contains an expression (THREAT-MODEL I2b).
- **Installing on an iPhone needs signing later.** An iPhone runs only signed apps. The author has no Mac, so the path is a paid Apple Developer Program account, with CI signing the build and TestFlight delivering it. Whether and when to do that is the author's decision; nothing here signs or ships an iOS build.

## Consequences

- **Testers uninstall once.** A build with the new ID can't install over an older Wild Jacks build, because Android sees a different app. Uninstall the old build first; otherwise both stay installed under the same name. App data resets: settings, saved player settings and the practice round and tips state stay with the old app. The release key is unchanged, so later releases install over each other again.
- The new ID is the one a store upload would fix for good; choose it again only before the first upload.
- Every release run also spends macOS runner minutes on the iOS job (counted ten times on a private repo). The 1.2 GB export templates archive is cached a second time for macOS.
- The iOS job restores NativeAOT packs for iOS from nuget.org, as the Android export already restores Android packs.
- **Not checked yet: the job has never run on a real runner.** The first `v*` tag run, or a manual run, is the real test. Unverified:
  - Which Xcode version is needed. The job uses the runner's default and prints its tool versions; pin one with `xcode-select` if it fails.
  - Whether `dotnet workload install ios` is needed. It isn't installed; if the export log shows a missing workload or ILCompiler error, adding it is a new toolchain download and needs a security review.
  - The Xcode scheme name `LockAndSlam` (the job lists the schemes before building).
  - Whether NativeAOT for iOS links our assemblies cleanly (trimming warnings or errors). Godot calls C# on iOS experimental.
  - Whether `continue-on-error` in a called workflow keeps the release run's result green. The release is created either way, because the `release` job doesn't wait for the iOS job.
- **Open: iOS would be landscape only.** iOS takes its allowed orientations from `display/window/handheld/orientation=4` in `project.godot` (sensor landscape). Android lets `Device.cs` turn the screen to portrait at runtime (ADR 0041), but iOS enforces the list in Info.plist, so portrait tables on an iPhone may be refused or crash. Not fixed: it needs an iOS override in `project.godot` (or extra Info.plist content) and a test on a real iPhone, which waits for signing.
