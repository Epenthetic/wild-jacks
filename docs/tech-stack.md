# Tech stack

_Last updated: 2027-01-01. Update when a tool, version or platform decision changes, and add a decision record for the reason._

| Area          | Choice                                         | Notes |
| ------------- | ---------------------------------------------- | ----- |
| Language      | C# (nullable enabled, file-scoped namespaces)  | Author requirement. |
| Engine        | Godot **4.7.2 .NET (mono)**                    | MIT-licensed, no fees ([ADR 0001](decisions/0001-godot-dotnet-csharp.md)). |
| Rules engine  | `WildJacks.Core`, class library, `net8.0`      | No Godot dependency ([ADR 0002](decisions/0002-pure-csharp-rules-engine.md)). |
| Godot project | `game/WildJacks.Game.csproj`, `Godot.NET.Sdk/4.7.2`, `net8.0` | References Core. No implicit usings: add `using System.Linq;` etc. |
| Tests         | xUnit (`WildJacks.Core.Tests`, `net8.0`)       | Internals visible to tests. |
| .NET          | SDKs 9.0 / 10.0 installed; .NET 8 runtime      | Newer SDKs build `net8.0` fine. |
| CI            | GitHub Actions (`ci.yml`, `release.yml`, `ios.yml`) | [ADR 0026](decisions/0026-ci-on-github-actions.md), [0027](decisions/0027-releases-and-repo-settings-as-code.md), [0055](decisions/0055-app-id-and-unsigned-ios-build.md). |
| Infrastructure| Terraform, GitHub provider (`infra/terraform/github/`) | Repo environments (`v*` tags only, publish reviewer), branch protection and a `v*` tag ruleset; in effect since 2026-12-22 ([ADR 0027](decisions/0027-releases-and-repo-settings-as-code.md), [0057](decisions/0057-release-environments-tag-rules-and-main-protection.md)). |
| Source control| Git, public GitHub repo `Epenthetic/wild-jacks` (proprietary license, ADR 0056), branch `main` | Line endings normalized to LF via `.gitattributes`. Hooks in `.githooks/`. |
| Dev tooling   | Python 3 scripts in `tools/`; local Ollama models via the Continue extension | [ADR 0022](decisions/0022-local-model-for-routine-dev-work.md). |
| Network       | One use: the Settings update check, a GET to GitHub's releases API with Godot's `HttpRequest`, read with the BCL's `System.Text.Json` (no new package) | The Android preset has `permissions/internet=true` for it. Checks, smoke runs and CI never make the request ([ADR 0065](decisions/0065-update-check-in-settings.md)). |

## Local setup (author's machine)

- Godot editor: `G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe` (not on PATH). Use the `_console.exe` beside it for headless runs.
- Ollama at `http://localhost:11434`, shared with other projects. Models: `qwen3.5:9b` (chat, commit drafts), `qwen3.5:4b` (autocomplete), `nomic-embed-text` (Continue codebase search).
- Continue config: `~/.continue/config.yaml` (per machine, not in the repo).

## Local AI tooling ([ADR 0022](decisions/0022-local-model-for-routine-dev-work.md))

| Tool | What it does | Notes |
| ---- | ------------ | ----- |
| Continue (VS Code) | Chat, edit and autocomplete with local models; project rules in `.continue/rules/wild-jacks.md` load into every chat | Pause autocomplete from the status bar when Ollama is busy with other work. If autocomplete quality is poor, a fill-in-the-middle coder model (for example a small `qwen2.5-coder`) usually does better. |
| `.githooks/prepare-commit-msg` | Drafts a commit message from the staged diff (`tools/draft_commit_msg.py`) | Plain `git commit` only. Off: `WILDJACKS_AI_COMMIT=0`. Model: `WILDJACKS_AI_MODEL`. Never blocks. |
| `.githooks/pre-commit` | Fails the commit when docs are stale (`tools/check_docs.py`) | No model. Bypass a false alarm with `--no-verify`. |

Never use the local model for rules logic, rule interpretations or architecture decisions.

## Commands

```powershell
dotnet build WildJacks.sln
dotnet test  WildJacks.sln
python tools/check_docs.py          # docs match the code
git config core.hooksPath .githooks # once per clone: enable the hooks

# Import the project first (CI does this before every headless run and export; a fresh clone needs it)
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path game --import

# Run the Godot project headless (prints to stdout)
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path game --quit-after 10

# Smoke test: a bot plays the human seat through the real UI at 20x speed until the game ends
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path game -- --smoke
# CI runs it twice, the whole game and then with --lesson, each under `timeout 300` (5 minutes),
# and passes only if the output contains "Smoke test passed". The test job has a 20-minute limit,
# the export and android jobs 30 minutes each.
# Add --smoke-seed=N for a repeatable deal, --smoke-players=N (2-6) for a different table size,
# or --lesson to play the practice round instead
# Add --menu-check (headless-safe) to check the in-match menu: it pauses the table, opens Rules, Settings and the leave
# question, rebuilds for a text size change, resumes, and prints "Menu check passed (<layout> layout)" (ADR 0058).
# With --phone it checks the phone layout; headless --portrait doesn't stand the canvas upright, so it still checks landscape.
# Add --pile-check (headless-safe) to check looking back at the pile: tap, Check/Cancel, the public viewing state and the
# eye, at most GameOptions.ReviewablePlays plays while the game goes on, Done, the computer-play notes, and (when the first
# round starts on a Jack, Joker or 9) that computer players wait for the starting-card banner. It prints
# "Pile check passed (<layout> layout): ...". --smoke-seed=15 starts on a Jack with a computer player first; 11 on a 9.
# Smoke runs print "Smoke: <name> played a 7/8/9 mix: ..." for each 7/8 mix or stack ending in 9s (ADR 0060); the default
# seed (7, 3 players) plays several.

# Phone menu layout check (headless-safe): builds each menu on the phone canvas in landscape and portrait at every text
# size, measures the drawn text size, the share of the width used and scrolling, checks the first-launch rule, then
# builds the welcome screen sideways, upright and at 1440x900 at every text size and checks the mascot's share of the
# height (at least 35% upright, 50% sideways), that every part is on screen and that every way on works, then checks
# the Settings Updates section with fake answers (the line and the exact, ordered buttons for checking, up to date,
# newer, couldn't check; one request for two openings; a late answer ignored by a closed screen), then the frame
# rate readout: the saved-value rule, that no
# readout exists during the check, "Show frame rate" in both Settings, on/off adding and freeing it, and its place on the
# desktop, phone landscape and phone portrait tables at every text size (on screen, clear of the pile, the hand and every
# button), then that the pile's centre is on the walnut tabletop on those three tables (and the hand row's, except
# upright, where the hand sits below the table), printing each table's width:height ratio and failing unless it is the fixed 1.25:1 tilt, then the rim tables (desktop and
# phone landscape up to 6 players, portrait up to 4, at every text size): each seat on the far rim, in order, clear of the
# piles, the hand and the other seats, not focusable; buttons clear of them and at least 58 px on phones; the hand cut
# off at the bottom with 58 px tap strips and left/right focus links; the same during suit selection; and the Standard,
# Stacked, Split and Overflow displays, then a four-player phone table at 130% text turned upright and back: one scenery
# bake per turn with the new size and orientation, the same seat plaques and hand cards, the pile and hand on the
# tabletop, and no bake when only plaque text changes (add --rotation-profile to print wall-clock times per turn; a local
# comparison only, never a baseline), and prints "Layout check passed." (ADR 0062, 0064, 0065, 0066, 0067, 0068, 0069).
# It never reaches the network. --headless
# matters here: --phone without it opens a window.
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path game -- --phone --layout-check

# Card colors check (headless-safe): draws the whole deck and a card back at a hand and a pile size in every card color
# mode, with normal and high-contrast cards, checks that Art.SuitColor matches the palette in CardPalettes and fails on
# any exception. Prints "Card colors check passed: 5 modes x 2 contrasts, 1100 cards drawn." (ADR 0063). How the colors
# look still needs a person; the palettes themselves are measured by the unit tests (CardColorsTests).
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path game -- --card-colors-check
# These flags work only in the editor or other debug builds; release exports ignore the command line (ADR 0044).
# A normal launch shows the welcome screen first; the check and capture flags here skip it (ADR 0064).
# Only a normal launch turns on the Settings update check; no flag here makes a network request (ADR 0065).
# Only the saved Settings > "Show frame rate" shows the frame rate readout; no flag here turns it on (ADR 0066).

# Screenshot of the table after a few seconds (opens a window briefly)
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --path game -- --screenshot=C:/temp/table.png
# Add --shot-at=0.5,1.2,6 to save frames at those seconds (table-1.png, table-2.png, ...)
# Add --shot-when-out to play 4 seats, lose the human seat on purpose and capture the elimination prompt

# Art review (windowed): every card design, or the setup screen
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --path game -- --card-sheet=C:/temp/cards.png
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --path game -- --setup-shot=C:/temp/setup.png
# Add --show=custom, --show=rules, --show=settings or --show=welcome to capture those screens instead
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --path game -- --fx-sheet=C:/temp/fx.png

# Add --phone to any windowed run for the phone layout in a phone-shaped window (--portrait stands it upright); with --screenshot, --show=more opens its drawer, --select=3,2 selects hand cards by position (from 0) in that order and --turn turns the window after each shot; --text-scale=130, --card-colors=<mode> (standard, four-color, red-green, blue-yellow or monochrome; --four-color is an alias for four-color; an unknown mode exits 1) and --high-contrast preview those settings (the last two also with --card-sheet)

# Drag-to-reorder check: simulated mouse drag in a real window (headless Godot doesn't route mouse input to the UI)
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --path game -- --drag-check
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --path game -- --pad-check   # controller navigation; --pad previews controller focus
```

## Platforms

Mobile first ([ADR 0035](decisions/0035-target-platforms-mobile-first.md)): Android and iOS, then Windows; macOS and Linux desktop builds come along; consoles later.

- Phones: landscape first; portrait also for 2-4 players. The menus and 2-4 player tables follow Settings > Screen orientation (Auto, Portrait, Landscape); 5-6 player tables are landscape only (ADR 0041, 0062). The app still launches in sensor landscape (`project.godot`), and turns at the welcome screen (ADR 0064).
- Android and iOS: supported for C# but labeled experimental. Android exports target .NET 9 (the game project switches when exporting for Android) and are built in CI ([ADR 0037](decisions/0037-android-test-builds.md)). iOS exports need macOS and Xcode (NativeAOT); CI's macOS runner compiles an unsigned build as a check, and an installable build also needs Apple signing ([ADR 0055](decisions/0055-app-id-and-unsigned-ios-build.md)). iOS is landscape only for now: portrait tables need an iOS orientation override in `project.godot` (ADR 0055).
- App ID: `com.lockandslam.game` on Android and iOS (ADR 0055).
- Windows: a normal desktop export (also accepted by the Microsoft Store). Godot 4 has no UWP export.
- Consoles (Xbox, PlayStation, Switch 1/2): through the Godot Foundation's console program for licensed developers; confirm C# support per console.
- Web: Godot 4 C# projects can't export to the web; re-check before planning a browser build.

## CI ([ADR 0026](decisions/0026-ci-on-github-actions.md))

- GitHub Actions, `.github/workflows/ci.yml`. On every push to `main`, every pull request and on demand.
- **test** job: docs check, build, unit tests, headless Godot smoke tests (a whole game, and the practice round).
- **export** job (not on pull requests): Windows and Linux builds from `game/export_presets.cfg`, uploaded as artifacts for 2 days (about 70 MB each; the free plan stores 500 MB of artifacts).
- **android** job (not on pull requests): a signed arm64 APK from the `Android` preset, built with JDK 17 and the runner's Android SDK (ADR 0037). Only release runs (a `v*` tag push) sign with the real key from the `ANDROID_KEYSTORE_BASE64` and `ANDROID_KEYSTORE_PASSWORD` secrets, which keep one key across releases so a new release installs over the old one; a tag-push release without them fails (ADR 0049). The secrets reach the job's steps only on those runs. Every other build (`main` pushes, manual runs on any ref, `v*` tags included) signs with a throwaway key and warns, so testers uninstall before installing one ([ADR 0052](decisions/0052-real-android-key-only-for-release-tags.md), [0053](decisions/0053-release-key-only-on-tag-pushes-and-safe-tag-names.md)).
- **Ref and tag names** reach `run:` scripts only through `env:` (`REF_NAME`, `REF_TYPE`). A tag name with characters other than letters, digits and `.` `_` `+` `-` fails the run in `Version stamp` and in the release's `Package` step ([ADR 0053](decisions/0053-release-key-only-on-tag-pushes-and-safe-tag-names.md)). `release.yml`, `ios.yml` and `setup-godot` have no `${{ }}` expressions inside `run:` scripts at all; they read `GITHUB_SHA` and `GITHUB_REPOSITORY` from the runner's environment.
- **Push trigger:** `ci.yml` runs on pushes to `main` only, so tag pushes reach it only through `release.yml`. The android job's `RELEASE_SIGNING` depends on this; a comment on `on.push` says so.
- **ios** job (`ios.yml`, release runs and manual runs only): exports the `iOS` preset on a `macos-latest` runner and compiles it with `xcodebuild` without signing. It uses no secrets, can't fail or hold up a release, and its unsigned `.ipa` is an artifact for 2 days (logs 7 days), never attached to a release. Runner minutes are free on the public repo; on a private repo macOS minutes count ten times ([ADR 0055](decisions/0055-app-id-and-unsigned-ios-build.md), [0056](decisions/0056-public-repository-under-a-proprietary-license.md)).
- **Token scope:** `ci.yml` runs with `contents: read`; in `release.yml` only the `release` job gets `contents: write` (ADR 0049).
- **Player rules** (export and android jobs): builds pack the tracked `game/rules/player-rules.md` for the Rules screen, and fail if it is missing (ADR 0045).
- Godot and its .NET export templates come from the official release via `.github/actions/setup-godot` (cached; Linux and macOS runners), checked against SHA-512 values pinned in the workflow (ADR 0044). Bump `GODOT_VERSION` together with `GODOT_SHA512` and `GODOT_TEMPLATES_SHA512` (from the release's `SHA512-SUMS.txt`) and the SDK version in `game/WildJacks.Game.csproj`, and keep `ios.yml`'s copies in step: its `GODOT_VERSION`, `GODOT_TEMPLATES_SHA512` and `GODOT_MACOS_SHA512` (the macOS editor zip, ADR 0055).
- Third-party actions are pinned to full commit SHAs with the version in a comment (ADR 0044); update them by SHA, not by tag. The keystore password goes only to the Android `Export` step.
- Export locally: install the export templates from the Godot editor (Editor > Manage Export Templates), then `godot --headless --path game --export-release "Windows Desktop"` writes to `build/windows/`.

## Environments and releases ([ADR 0027](decisions/0027-releases-and-repo-settings-as-code.md))

| Environment | Where | Trigger |
| ----------- | ----- | ------- |
| dev | Your machine | Local builds, tests, hooks |
| test | CI (`ci.yml`) | Every push and pull request |
| stage | GitHub prerelease | Tag with a hyphen, e.g. `git tag v0.1.0-rc1 && git push origin v0.1.0-rc1` |
| publish | GitHub release | Plain version tag, e.g. `v0.1.0`; waits for the maintainer's approval ([ADR 0057](decisions/0057-release-environments-tag-rules-and-main-protection.md)) |

Release-candidate (stage) tags go on the current `main` commit and are pushed by the architect through a reviewed guard script, after both review gates approve that commit for that tag; publish tags stay with the author ([ADR 0051](decisions/0051-release-candidate-tags-pushed-by-the-architect.md), [development-process.md](development-process.md)).

`release.yml` runs the full CI pipeline, then attaches zipped Windows and Linux builds and the Android APK to the release. It also replaces the files in the fixed `playtest` release, which the game's Settings > Updates links to as "Download newest test build" (ADR 0040, 0065). Settings also compares the installed version with the newest release from GitHub's releases API and offers that release's own file, named `LockAndSlam-<tag>-<platform>` as `release.yml` uploads it (ADR 0065). Once CI passes it also runs the unsigned iOS build check (`ios.yml`), whose result is never attached (ADR 0055). CI stamps the tag (or `dev-<commit>`) into `application/config/version`.

## Infrastructure as code ([ADR 0027](decisions/0027-releases-and-repo-settings-as-code.md))

Terraform (1.6 or later, GitHub provider) in `infra/terraform/github/` manages the repo settings below ([ADR 0057](decisions/0057-release-environments-tag-rules-and-main-protection.md)). They are in effect since 2026-12-22, when the maintainer ran `terraform apply`. State is local and gitignored.

- **Environments:** `stage` and `publish` accept deployments from `v*` tags only. `publish` waits for the maintainer to approve each deployment; `stage` has no reviewers, so release-candidate tags release unattended (ADR 0051).
- **Branch protection for `main`,** on by default (`enable_branch_protection`, can be set `false`): pull requests, CI's build-and-test check on an up-to-date branch, no force pushes or deletions.
- **Tag ruleset "Release tags (v\*)":** only the repository's admin role may create, move or delete `v*` tags.

```powershell
cd infra/terraform/github
$env:GITHUB_TOKEN = gh auth token
terraform init
terraform plan
terraform apply
```

## Planned (not set up yet)

- **Cloud infrastructure** for online play (servers, storage) can extend the Terraform setup once online play is scoped.
