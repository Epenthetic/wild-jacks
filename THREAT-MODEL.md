# Threat model: Wild Jacks (Lock & Slam)
<!-- threat-model-format: 1 -->

Draft written by an agent from the source on 2026-12-12. Statements marked `(assumed)` are not in the repository; an
owner must confirm or correct them.

## System
A single-player card game (C# rules engine `src/WildJacks.Core`, Godot .NET front end `game/`) for Android, Windows and
Linux, played offline against computer opponents. Its only network access is the Settings update check (ADR 0065): when
the home-screen Settings opens, one HTTPS GET to GitHub's public releases API, with no token and nothing sent beyond a
normal request (IP address, User-Agent `LockAndSlam/<version>`); for it the Android build asks for the internet
permission (`game/export_presets.cfg` `permissions/internet=true`). GitHub Actions builds, tests, signs and publishes
releases from a public repository (`Epenthetic/wild-jacks`, public since 2026-12-21, ADR 0056) with one maintainer, and compiles an unsigned iOS build in release runs as a check
that is never published (ADR 0055); testers install release assets from GitHub, reached through the
in-game Updates links. Tests (`tests/`), `tools/` and `infra/` do not ship; the dev flags in `game/scripts/Main.cs`
compile into the game but only debug builds read them (`Main.DevArgs`).
Online multiplayer is planned but not built.

## Principals
- P1 The public and pull request authors: anyone on the internet. They can read the code and the full git history
  (including `RULES.md`, every past workflow and the pull request refs), the release assets and the Actions logs; fork the
  repository; and open pull requests from a fork. Controls: the code, workflows and scripts in their fork's branch, which
  CI runs on `pull_request` with a read-only token and no secrets, once the maintainer approves the run. Trusted for:
  nothing.
- P2 Upstream supplier: GitHub Actions (`actions/*`, pinned to commit SHAs), Godot release downloads, NuGet packages.
  Controls: the build tools CI runs. Trusted for: providing the tools at the pinned version, nothing more.
- P3 Future online opponent (assumed, not built): another player at the same table. Controls: their own actions.
  Trusted for: acting only for their own seat, seeing only what the table shows them.
- P4 Device user: the person running the game. Controls: `user://settings.cfg`, command-line arguments, the device.
  Trusted for: their own device and game.
- P5 Maintainer: merges pull requests into `main`, pushes publish version tags (`vX.Y.Z`), holds the repository secrets and the Terraform state.
  Trusted for: everything.
- P6 Agent team (ADR 0050, 0051): AI agents working on the maintainer's machine under the maintainer's credentials. The architect agent pushes `troupe/...` review branches and release-candidate tags (`vX.Y.Z-rcN`), each only through a reviewed guard script after the security and docs gates approve the exact commit. Trusted for: proposing changes through pull requests the maintainer merges; the guards prevent mistakes, not a determined actor.

## Assets
- A1 Rules text (`RULES.md`, `game/rules/player-rules.md`): tracked since ADR 0045 and public, with its whole history,
  since the repository went public (ADR 0056). It is no longer a confidentiality asset; copyright covers the text, not the
  game's mechanics. Builds and release assets contain the player rules.
- A2 Android signing key (secrets `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`; a copy kept outside the
  repository): whoever holds it can ship an update that installs over testers' builds.
- A3 Release integrity: the APK and zips on GitHub releases, including the fixed `playtest` release that the game links to.
- A4 The `GITHUB_TOKEN` with `contents: write` in the release workflow's `release` job.
- A5 Hidden game information: other players' hands and cards hidden in stacks. A fairness asset today; a security asset
  once online play exists.

## Wanted
- W1 A repository secret (A2) or the write token (A4) reachable by code from a pull request, or printed to a log.
  Where: S1. Who: P1 through a fork pull request, or P2. Why: the repository is public, so workflow triggers and job
  conditions are the gate. `main` protection and the `v*` tag ruleset are configured in Terraform and in effect since 2026-12-22
  (ADR 0057). They don't change what a fork pull request's run can reach. (assumed)
- W2 Third-party code downloaded or run by CI without a check that could end up in a signed release. Where: S1, S2.
  Why: a signed APK installs over testers' builds. (assumed)
- W3 An in-game update link or a release step that could lead testers to a file other than the owner's build.
  Where: S3. (assumed)
- W4 A view or action path that shows a player a hidden card or lets them act for another seat. Where: S4.
  Why: it must hold before online play. (assumed)
- W5 Keys or Terraform state in tracked files. Where: S6. (assumed)
- W6 A secret, credential, private key or personal data in the public git history (any ref, including pull request refs
  and tags), a release asset or an Actions log. Where: S1, S6. Why: public history can't be recalled; the only fix is
  rotation, plus a history rewrite if the owner chooses. (assumed)

## Not wanted
(None stated yet. Owners: add the report classes you close as not actionable.)

## Validation
- V1 A CI finding names the trigger event, who can cause it (P1, P2), the job and step, and the secret or permission it
  reaches. (assumed)
- V2 An engine finding shows the `TableView` field or `Round.Apply` path that exposes a card or accepts another seat's
  action, as a test with `TestKit.Layout` (`tests/WildJacks.Core.Tests/Rules/TestKit.cs`); run `dotnet test WildJacks.sln`.
- V3 Game-side checks run with Godot: `--smoke` (headless), `--drag-check` and `--pad-check` (need a window); see
  `docs/tech-stack.md`.
- V4 A crash or wrong value caused only by the device user editing their own settings file is self-impact (P4), not a
  finding, unless another principal can write that file. (assumed)

## Surfaces
### S1 CI and release pipeline
- paths: `.github/workflows/*.yml`
- reached by: P1, P2, P5, P6
- input: fork pull request code and workflows (P1, anyone); action and tool releases (P2); version tags and secrets (P5); review branches and release-candidate tags (P6)
- invariants:
  - I1 Jobs that read secrets do not run for pull requests, and GitHub gives runs for pull requests from forks no secrets. Enforced: `.github/workflows/ci.yml` jobs `export` and
    `android` (`if: github.event_name != 'pull_request'`). The iOS job reads no secrets and never runs for pull requests:
    `release.yml` job `ios` passes none, and `.github/workflows/ios.yml` triggers only on `workflow_call` and
    `workflow_dispatch` (ADR 0055).
  - I2 Secrets reach steps only through `env:`, are decoded into files (the keystore under `$RUNNER_TEMP`), and the
    keystore password goes only to the Android `Export` step, never to `GITHUB_ENV`. The keystore secrets reach the
    android job's steps only on `v*` tag push (release) runs; a manual run on any ref, tags included, never receives
    them (ADR 0053). Enforced: `.github/workflows/ci.yml` android job `env.RELEASE_SIGNING`, steps `Signing key`,
    `Export`; `.github/workflows/ci.yml` `on.push.branches` (`main` only, so the one push run with a tag ref is
    `release.yml` calling `ci.yml`) and `.github/workflows/release.yml` `on.push.tags`.
  - I2a Every third-party action is pinned to a full commit SHA. Enforced: `uses:` lines in `.github/workflows/*.yml`
    and `.github/actions/setup-godot/action.yml`.
  - I2b Ref and tag names reach `run:` scripts only through `env:`, never as `${{ }}` expression text in a script, and a
    tag name with characters other than `[A-Za-z0-9._+-]` fails the run before it is used (ADR 0053). Enforced:
    `.github/workflows/ci.yml` steps `Version stamp` (export and android jobs, with the character check);
    `.github/workflows/release.yml` steps `Package` (with the character check), `Create GitHub release`,
    `Update the latest-build download`. `release.yml`, `.github/workflows/ios.yml` and
    `.github/actions/setup-godot/action.yml` have no `${{ }}` expression inside any `run:` script (commit and repository
    come from the runner's `GITHUB_SHA` and `GITHUB_REPOSITORY`); `ci.yml`'s `Export` step still uses the static matrix
    values `${{ matrix.dir }}` and `${{ matrix.preset }}`.
  - I3 Only the release workflow's `release` job has `contents: write`, and it runs only on `v*` tag pushes; every other
    job, including the CI and iOS jobs a release run calls, gets `contents: read`. Enforced: `.github/workflows/ci.yml`
    `permissions`; `.github/workflows/release.yml` `on.push.tags`, `permissions` (workflow, jobs `ci`, `ios` and
    `release`); `.github/workflows/ios.yml` `permissions`.
  - I4 No workflow uses `pull_request_target` or `workflow_run`. Enforced: `.github/workflows/*.yml` triggers.
  - I4a Workflow runs for pull requests from outside contributors start only after the maintainer approves them, and the
    default `GITHUB_TOKEN` can only read the repository. Enforced: GitHub repository settings (Actions: approval for all
    outside contributors; workflow permissions: read), not files in the repository; checked by review. (assumed)
  - I4b A pull request run can't change what `main` or release runs restore from the Actions cache: caches a pull request
    run writes are scoped to its merge ref, and every cached Godot archive must match its pinned SHA-512 before it is
    unpacked (I5). Enforced: GitHub cache scoping; `.github/actions/setup-godot/action.yml`.
- sinks: `gh release create` and `gh release upload --clobber`; APK signing; the release environments `stage`/`publish`.

### S2 Toolchain downloads
- paths: `.github/actions/setup-godot/action.yml`, `.github/workflows/ios.yml`, `game/WildJacks.Game.csproj`,
  `src/**/*.csproj`, `tests/**/*.csproj`
- reached by: P2
- input: the Godot editor (Linux and macOS) and export templates, NuGet packages (including the NativeAOT packs the iOS
  export restores from nuget.org, as the Android export restores Android packs), cached copies of these, and the macOS
  runner's preinstalled Xcode
- invariants:
  - I5 Godot and its templates come over HTTPS from `github.com/godotengine/godot` releases at the version in
    `GODOT_VERSION`, and each archive, downloaded or restored from cache, must match the SHA-512 pinned in
    `GODOT_SHA512` / `GODOT_TEMPLATES_SHA512` (`GODOT_MACOS_SHA512` for the macOS editor in `ios.yml`) before it is
    unpacked. Enforced: `.github/actions/setup-godot/action.yml` steps `Download and verify Godot`, `Download, verify
    and install export templates` (Linux and macOS runners only; any other OS fails).
- sinks: the Godot binary and templates that build and sign every release; package restore

### S3 Update links and release distribution
- paths: `game/scripts/Updates.cs`, `game/scripts/SettingsScreen.cs`, `game/scripts/Main.cs` (where a normal launch
  turns the check on), `src/WildJacks.Core/Updates/`, `.github/workflows/release.yml`
- reached by: P5, P6 (release-candidate tags) (and P1/P2 through S1); P2 (GitHub) and the network path through the
  releases API answer
- input: release assets; the URLs the game opens; the releases API's JSON answer (untrusted)
- invariants:
  - I6 Every URL the game opens is built from compile-time constants and, for the update check, a tag that matched the
    bounded version pattern (`ReleaseVersion`); no other text from data or input reaches it. A release file's address
    from the API answer is used only when it equals exactly
    `https://github.com/Epenthetic/wild-jacks/releases/download/<tag>/LockAndSlam-<tag>-<platform file>`, and the game
    opens the address Core built; anything else gets the release page built from the parsed version (ADR 0065).
    Enforced: `game/scripts/Updates.cs` `Repo`, `LatestDownloadUrl`, `AllReleasesUrl`;
    `src/WildJacks.Core/Updates/UpdateCheck.cs` `DownloadUrl`, `ReleasePageUrl`; tests in
    `tests/WildJacks.Core.Tests/Updates/UpdateCheckTests.cs`.
  - I6a The game's only outbound request is the update check's GET to `UpdateCheck.ReleasesApiUrl`, whose only game-set headers are
    `Accept` and `User-Agent` (Godot adds just `Host` and `Accept-Encoding`), no token, no cookies and no body, default TLS certificate checks, an 8 s timeout, a 1 MB body
    cap and at most 3 redirects; it runs only after a normal launch turns it on, so checks, smoke runs and CI never send
    it, and never during a game (the in-game Settings has no Updates section). The answer is read with a size cap, a
    bounded parse and no exception escaping. Enforced: `game/scripts/Updates.cs` `GitHub`, `UseFetcher`;
    `game/scripts/Main.cs` (`Updates.UseFetcher(Updates.GitHub)` after every flag returns);
    `src/WildJacks.Core/Updates/UpdateCheck.cs` `Evaluate`, `MaxBodyBytes`, `MaxReleases`, `MaxAssets`.
  - I7 Release APKs are signed with the repository keystore, so Android accepts an update only from the same key; a
    `v*` tag push (release) without the keystore secret fails rather than signing with a throwaway key, and every other
    build, including a manual run on a `v*` tag, signs with a throwaway key. Enforced: `.github/workflows/ci.yml`
    android job `env.RELEASE_SIGNING`, step `Signing key`; `game/export_presets.cfg` preset `Android`.
- sinks: `OS.ShellOpen`; the `playtest` release files that testers install; the `HttpRequest` to `api.github.com`

### S4 Rules engine and table view
- paths: `src/WildJacks.Core/**`
- reached by: P3 (future), P4
- input: player actions (`PlayerAction` records) and the order and timing of them
- invariants:
  - I8 A table view gives the viewer their own hand only; other seats show counts and display only, and in sneak-card
    games only a stack's top card unless the viewer is inspecting that play (tracked by absolute play index, and only
    while the viewer is active). Enforced: `src/WildJacks.Core/Play/TableView.cs` `For`,
    `src/WildJacks.Core/Rules/Round/Round.Sneak.cs` `InspectingOf`. Tested: `tests/WildJacks.Core.Tests/Play/LocalTableTests.cs`.
  - I9 The local table accepts actions only for the human's own seat. Enforced: `src/WildJacks.Core/Play/LocalTable.cs` `Apply`.
    Tested: `LocalTableTests` `Every_action_for_another_seat_is_rejected_and_changes_nothing`.
  - I10 An action that isn't allowed changes nothing. Enforced: `src/WildJacks.Core/Rules/Round/Round.cs` `Apply`
    (validate, then mutate). Tested: every `TestKit.Fails` call compares `TestKit.StateOf` before and after;
    `tests/WildJacks.Core.Tests/Rules/RejectedActionTests.cs`.
- sinks: `Round` state (hands, pile, life points)

### S5 Local game inputs
- paths: `game/scripts/PlayerSettings.cs`, `game/scripts/Main.cs`, `game/scripts/RulesScreen.cs`
- reached by: P4
- input: `user://settings.cfg`, command-line arguments (debug builds only), the bundled rules markdown
- invariants:
  - I11 Saved settings are clamped or checked against their allowed values on load. Enforced:
    `game/scripts/PlayerSettings.cs` `Load`.
  - I12 Rules markdown is escaped before it becomes BBCode (`[` becomes `[lb]`). Enforced: `game/scripts/RulesScreen.cs` `Inline`.
  - I12a Release exports ignore command-line arguments: dev and test flags (smoke test, screenshot paths, previews)
    are read only when `OS.IsDebugBuild()`. Enforced: `game/scripts/Main.cs` `DevArgs`.
- sinks: `RichTextLabel` BBCode; screenshot paths from dev flags (`SavePng`)

### S6 Repository content and dev tooling
- paths: `.gitignore`, `.githooks/*`, `tools/*.py`, `infra/terraform/**`
- reached by: P5 (and P1 and P6 through pull requests that edit these files)
- input: staged diffs, Terraform variables and state
- invariants:
  - I13 Terraform state and variable files are ignored by git. Enforced: `.gitignore` (`*.tfstate`, `*.tfvars`).
  - I14 The commit-message helper sends the staged diff only to `OLLAMA_HOST` (default `http://localhost:11434`) and
    never blocks a commit. Enforced: `tools/draft_commit_msg.py`, `.githooks/prepare-commit-msg`.
  - I15 Terraform reads the repository and manages only the `stage` and `publish` environments (deployments from `v*`
    tags only; `publish` waits for the maintainer's approval, which gates the release job, not the build jobs), branch
    protection for `main` (on by default) and the "Release tags (v*)" ruleset (only the admin role may create, move or
    delete `v*` tags). Configured in Terraform; in effect since 2026-12-22 (ADR 0057). Enforced: `infra/terraform/github/`.
- sinks: the local Ollama endpoint; GitHub repository settings

## Global invariants
- G1 No secret value (keystore, passwords, tokens) is in a tracked file. Enforced: `.gitignore`; secrets live in GitHub
  repository secrets and outside the repository.
- G2 Release builds are produced only by CI from a version tag: publish tags from the maintainer (P5), release-candidate tags from the maintainer or the architect agent after both gates approve (P6, ADR 0051). Enforced: `.github/workflows/release.yml`.
- G3 The repository and its whole history are public (ADR 0056): no tracked file, commit message, pull request,
  workflow log or release asset may contain a secret or personal data, and commits use GitHub noreply addresses. Enforced:
  review; GitHub secret scanning and push protection (repository settings). A full-history scan on 2026-12-21 found none.
