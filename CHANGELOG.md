# Changelog

Notable changes to Wild Jacks (game name Lock & Slam), one line each, linked to their decision record. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/); release sections match the `v0.1.0-rcN` tags. Entries for `v0.1.0-rc1` to `v0.1.0-rc11` were written afterwards from the tags and the commits between them.

## [Unreleased]

## [v0.1.0-rc20] - 2027-01-01

For Android testers: rc20 installs over rc19 and keeps your settings. New: the table keeps the same slight tilt in every orientation, and a simple saloon scene (plank floor, lantern light, soft shadows, a back wall when sideways) sits behind it. With Settings > "Show frame rate" on, read it mid-game in landscape and upright, and once right after rotating; rc17 read slowest 18 ms (landscape) and 22 ms (upright), rc19 21 ms and 24 ms, and about 185 ms right after rotating.

### Changed

- The table keeps one slight, fixed tilt: the walnut tabletop is the same 1.25:1 oval on the desktop, on a sideways phone and upright, instead of round upright and wider elsewhere, and it now stands on a pedestal in a simple saloon drawn in code (plank floor, a warm lantern wash with a dark vignette, and on wider screens a panelled wall, a bar shelf and a hanging lantern), with soft contact shadows under the table, the chairs and the piles. No shader, no 3D and no image files. `--phone --layout-check` checks the common 1.25:1 ratio on every table (graphics plan steps 1 and 2, [ADR 0069](docs/decisions/0069-fixed-tilt-table-and-baked-saloon.md)).

### Fixed

- Frame cost: the scene, the tabletop and the chairs are baked once into one texture and redrawn only when the table's layout changes, and turning the phone keeps the seats and hand cards instead of rebuilding them. This targets rc19's slower frames (landscape slowest 21 ms against rc17's 18 ms; about 185 ms right after rotating); the phone measurement is pending. `--phone --layout-check` checks one bake per rotation, that the seats and hand survive it and that plaque text doesn't re-bake ([ADR 0069](docs/decisions/0069-fixed-tilt-table-and-baked-saloon.md)).

## [v0.1.0-rc19] - 2027-01-01

For Android testers: rc19 installs over rc18 and keeps your settings. New: the opponents sit around the far rim of the table on wooden chairs, the pile and your hand are bigger, and the table keeps a gentle oval on a sideways phone instead of stretching. With Settings > "Show frame rate" on, read it mid-game in landscape and upright, and once right after rotating; rc17 read 60 fps, slowest 18 ms (landscape) and 22 ms (upright).

### Changed

- The opponents now sit around the far rim of the walnut table, each with a wooden chair drawn in code; their cards keep the displays the rules require (Standard, Stacked, Split, Overflow), now styled as a slightly tilted, overlapping fan; the draw and discard piles are bigger and centred on the table, and the hand shows bigger cards cut off at the bottom edge (below the table on an upright phone). The rules don't change. `--phone --layout-check` checks the seats, piles, hand, touch sizes, focus order and the four displays on all three tables (graphics plan step 2, [ADR 0068](docs/decisions/0068-seats-around-the-rim.md)).

### Fixed

- The table no longer stretches into a long oval on a sideways phone or a wide window: the walnut tabletop is at most 1.35 times wider than tall, upright stays round, and `--phone --layout-check` checks that the pile (and, except upright, the hand row) is centred on the wood ([ADR 0067](docs/decisions/0067-walnut-playing-table.md)).

## [v0.1.0-rc18] - 2026-12-31

For Android testers: rc18 installs over rc17 and keeps your settings. New: the table is a round walnut tabletop instead of the green felt and rope. Turn on Settings > "Show frame rate" and read it mid-game in landscape and upright; rc17 on the same phone read 60 fps, slowest 18 ms (landscape) and 22 ms (upright). On rc17, Settings from the home screen should offer "Download v0.1.0-rc18".

### Changed

- The table is now a round walnut tabletop with a lit rim, grain and a soft shadow, drawn in code, in place of the green felt edged in rope (round on an upright phone, oval where it's wider); the card backs don't change (graphics plan step 1, [ADR 0067](docs/decisions/0067-walnut-playing-table.md)).
- Settings > Updates shows one download button at most: "Download vX" when a newer version is out, none when you're up to date, and "Download newest test build" when the check couldn't reach GitHub, always beside "All versions"; `--layout-check` checks the exact buttons for each result ([ADR 0067](docs/decisions/0067-walnut-playing-table.md), [0065](docs/decisions/0065-update-check-in-settings.md)).

## [v0.1.0-rc17] - 2026-12-31

For Android testers: rc17 installs over rc16 and keeps your settings. New: Settings > "Show frame rate" (off by default). Turn it on, play a few rounds and read the top-left label mid-game, on the table in landscape and upright: the first number is frames per second, "slowest" is the longest single frame of the last 5 seconds. These numbers on today's look are the baseline for the graphics overhaul (ADR 0066).

### Added

- Settings: "Show frame rate" (off by default, also in the in-game Settings) shows frames per second and the slowest frame of the last 5 seconds in the top-left corner, for measuring the look on a phone before the graphics overhaul (graphics plan step 0a, [ADR 0066](docs/decisions/0066-frame-rate-readout.md)).
- For developers: `WildJacks.Core.Diagnostics.FrameStats` (the rolling frame-time window) with unit tests, and `--phone --layout-check` checks the setting, that no check shows the readout, and the readout's place on the desktop, phone landscape and phone portrait tables at every text size ([ADR 0066](docs/decisions/0066-frame-rate-readout.md)).

## [v0.1.0-rc16] - 2026-12-31

For Android testers: rc16 installs over rc15 and keeps your settings. The app now has the Internet permission, used only by the update check (Android grants it at install without asking). Things to try: the new welcome screen at every launch; and Settings from the home screen, which checks GitHub for the newest release and offers "Download vX" when one is newer (on rc16 itself it should say you're up to date). The in-game Settings never checks.

### Added

- A welcome screen at every launch: the logo, Wild Jack shown large (also on an upright phone, where the menus still hide him), his greeting, a Start button (or tap anywhere, Enter, or A or Start on a controller) and the installed version in the corner. On a fresh install "Before you play" follows it; leaving a game, Rules and Settings go back to the home screen, not the welcome screen ([ADR 0064](docs/decisions/0064-welcome-screen-at-launch.md)).
- For developers: `--layout-check` also checks the welcome screen (the mascot's share of the height, every part on screen, every way on) sideways, upright and on a desktop at every text size; `--setup-shot=<path> --show=welcome` captures it; the check and capture flags skip it ([ADR 0064](docs/decisions/0064-welcome-screen-at-launch.md)).
- An update check in Settings: opening Settings from the home screen asks GitHub which release is newest and shows "You're up to date", "vX is available" with a Download vX button for this platform's file, or "Couldn't check for updates". It sends only a normal web request (see Privacy in the README) and never runs during a game ([ADR 0065](docs/decisions/0065-update-check-in-settings.md)).
- For developers: `WildJacks.Core.Updates` (version order, newest release, download addresses) with unit tests, and `--layout-check` checks the Updates lines and buttons with fake answers; headless checks, smoke runs and CI never make the request ([ADR 0065](docs/decisions/0065-update-check-in-settings.md)).

### Changed

- The Android app now asks for the Internet permission, for the update check; it's the game's first network access, and updating from an earlier build adds the permission ([ADR 0065](docs/decisions/0065-update-check-in-settings.md)).
- Settings > Updates: "Download latest" is now "Download newest test build" (still the fixed test build), and the buttons wrap on narrow screens ([ADR 0065](docs/decisions/0065-update-check-in-settings.md)).
- The graphics overhaul plan ([docs/graphics-overhaul-plan.md](docs/graphics-overhaul-plan.md)) is approved by the author: decisions D1-D13 recorded; the character portraits and the scene may be drawn in code or be generated images, whichever looks better; anti-aliasing (D8) and the character roster (D12) are decided during the work.

### Security

- The update check treats GitHub's answer as untrusted: the size is capped at 1 MB, the parse is bounded and can't throw, and a download address is used only when it is exactly this repository's file for that release and platform; anything else opens the release page built from the parsed version ([ADR 0065](docs/decisions/0065-update-check-in-settings.md)).

## [v0.1.0-rc15] - 2026-12-28

For Android testers: rc15 installs over rc14 and keeps your settings. Things to try: the phone menus now fill the screen's width and grow with Text size; the menus follow the Screen orientation setting, with a short landscape notice before a 5-6 player table; and the new Card colors dropdown in Settings (a saved four-color deck becomes the Four-color mode). The first-launch screen, "Before you play", shows only on a fresh install: updating over rc14 skips it, so uninstall first (your settings start fresh) to see it.

### Added

- A first-launch screen, "Before you play", on a fresh install: pick the text size (the screen shows it at once) and, on phones, the screen orientation, then Start. Players updating from an earlier version with saved settings don't see it ([ADR 0062](docs/decisions/0062-phone-menus-text-size-orientation-first-launch.md)).
- Phones: a short notice, "This table plays in landscape", before a 5-6 player table turns the screen, and a hint on the setup screen when such a table is picked ([ADR 0062](docs/decisions/0062-phone-menus-text-size-orientation-first-launch.md)).
- For developers: `--headless --path game -- --phone --layout-check` measures the phone menus in both orientations at every text size and checks the first-launch rule ([ADR 0062](docs/decisions/0062-phone-menus-text-size-orientation-first-launch.md)).
- For developers: `--card-colors=<mode>` (`standard`, `four-color`, `red-green`, `blue-yellow`, `monochrome`) previews a card color mode without saving it, with `--four-color` kept as an alias; `--headless --path game -- --card-colors-check` draws the deck in every mode and both contrasts and prints "Card colors check passed" ([ADR 0063](docs/decisions/0063-card-color-modes-for-color-vision.md)).

### Changed

- Card colors setting: Standard, Four-color, Red-green friendly, Blue-yellow friendly and Monochrome, measured under simulated color vision deficiencies. It replaces the Four-color deck switch, and a saved four-color deck becomes the Four-color mode ([ADR 0063](docs/decisions/0063-card-color-modes-for-color-vision.md)).
- Phone menus honour Text size: they draw at one fixed size, use the screen's width and scroll when they're long, instead of shrinking to fit the screen (which cancelled a bigger text size). The mascot steps aside when there's no room ([ADR 0062](docs/decisions/0062-phone-menus-text-size-orientation-first-launch.md)).
- Phone menus follow the orientation setting, now called "Screen orientation" (Auto, Portrait, Landscape), and a change applies at once; tables of 5-6 players still play in landscape ([ADR 0062](docs/decisions/0062-phone-menus-text-size-orientation-first-launch.md)).

## [v0.1.0-rc14] - 2026-12-25

For Android testers: rc14 installs over rc13 and keeps your settings, because the app ID hasn't changed since rc13. Things to try: the new 7/8/9 stacking rules (7s and 8s together, 9s ending an attack), and computer players using them; the in-match menu (☰ Menu); tapping the pile, then Check, to look back at the last plays; and the notes for computer plays and the starting-card banner. The graphics overhaul is only planned so far: the game looks the same.

### Added

- `docs/graphics-overhaul.md`: the direction for the graphics overhaul (roadmap item 12, needed for v1): the Southern style stays, with better drawing, shading, lighting and motion, and the accessibility settings always win. A design document only: nothing in the game changes yet ([ADR 0054](docs/decisions/0054-game-name-and-the-v1-bar.md)).
- `docs/graphics-overhaul-plan.md`: a draft plan for the graphics overhaul, for the author's review: measuring spikes first, then seven steps (table, light and scene; seats around the table; characters and portraits; buttons, calls and prompt; cards; motion; fonts and edges if needed), with the author's answers so far and decisions D1-D13 (D11, where the art comes from, still open). Nothing in the game changes ([ADR 0054](docs/decisions/0054-game-name-and-the-v1-bar.md)).
- An in-match menu (☰ Menu; Esc or controller Start) with Resume, Rules, Settings and Leave game, which now asks before ending the game. The table pauses while the menu is open. On phones the Menu button is in the More drawer's header, and Start opens the menu instead of the drawer. Settings opened mid-game show only the settings that are safe during a game; a change to the pause between plays applies from the next game ([ADR 0058](docs/decisions/0058-in-match-menu.md)).
- Tap the pile (or press Enter or controller A on it), then Check, to look back at the last plays; the number shown is the review limit in the rules, which hasn't changed. Everyone sees who is looking: an eye appears above their seat and the log says so. The game doesn't pause while you look ([ADR 0059](docs/decisions/0059-looking-back-at-the-pile.md)).
- Computer plays are shown briefly over the pile ("Bot 2 played 5♦"), so a fast play isn't missed ([ADR 0059](docs/decisions/0059-looking-back-at-the-pile.md)).
- A starting-card banner: when the round starts on a Jack, Joker or 9, a banner names the card, what it does and who goes first, and computer players wait for it before playing ([ADR 0059](docs/decisions/0059-looking-back-at-the-pile.md)).
- For developers: smoke runs print each 7/8/9 mix played, and the default seed plays several ([ADR 0061](docs/decisions/0061-tactical-agent-plays-seven-eight-nine-mixes.md)).

### Changed

- New stacking rules from the author (round 28): 7s and 8s stack together in any order, and 9s can end an attack stack (with an odd number of them and 3 or more players, the last player hit plays next, and play goes the other way); a stack ending in 9s can't be answered. Custom games can turn this off with its own switch, "Allow 7s with 8s, and 9s to end attacks" (on by default; the author confirmed this and three other engine choices in round 29, RULES.md Appendix AD). A one-time tip explains the turn going back the first time a player does it, and assisted mode warns who will play next ([ADR 0060](docs/decisions/0060-seven-eight-nine-attack-stacks.md)).
- Computer players now play 7s with 8s and end attacks with 9s when that switch is on; with it off they play exactly as before ([ADR 0061](docs/decisions/0061-tactical-agent-plays-seven-eight-nine-mixes.md)).
- The rules (and the in-game rules screen) now say that any player may look back at the last plays at any time and that everyone sees them looking; wording approved by the author ([ADR 0059](docs/decisions/0059-looking-back-at-the-pile.md)).
- `THREAT-MODEL.md` describes a public repository: anyone can read the code and its full history and open pull requests from a fork, whose CI runs get a read-only token and no secrets and start only after the maintainer approves them ([ADR 0056](docs/decisions/0056-public-repository-under-a-proprietary-license.md)).

### Fixed

- Settings > Updates no longer tells players to sign in to GitHub first: the repository is public, so the download links work without an account ([ADR 0040](docs/decisions/0040-update-links.md), [0056](docs/decisions/0056-public-repository-under-a-proprietary-license.md)).
- The assisted-mode hint and the one-time tip say "your 9s" when more than one 9 ends the stack, instead of "your 9" ([ADR 0060](docs/decisions/0060-seven-eight-nine-attack-stacks.md)).

### Security

- Release environments and tags are locked down, configured in Terraform and in effect since 2026-12-22: `stage` and `publish` take `v*` tags only, `publish` releases wait for the maintainer's approval, `main` is protected by default, and only the admin role may create, move or delete `v*` tags. The guard scripts stay ([ADR 0057](docs/decisions/0057-release-environments-tag-rules-and-main-protection.md)).

## [v0.1.0-rc13] - 2026-12-21

For Android testers: **uninstall the old app before installing rc13**, because the app ID changed; saved settings on the phone start fresh. Windows and Linux builds keep their settings. The game's name, Lock & Slam, is now final. The new iOS build check produces nothing you can install.

### Added

- A definition of v1: every core component stable and tested by the author, plus a graphics overhaul and sound and music, both now on the roadmap. The repo was to go public closer to v1; it went public earlier, see Changed ([ADR 0054](docs/decisions/0054-game-name-and-the-v1-bar.md), [0056](docs/decisions/0056-public-repository-under-a-proprietary-license.md)).
- An iOS build check: release runs (and manual runs) try to compile an unsigned iOS build on a macOS runner. It has never run before; this release run is its first try. It can't be installed on an iPhone (that needs Apple signing), is never attached to a release, and can't hold one up ([ADR 0055](docs/decisions/0055-app-id-and-unsigned-ios-build.md)).

### Changed

- The repository is public under a proprietary, all-rights-reserved license (`LICENSE`, copyright Epenthetic Inc.): anyone can read it; no license is granted to copy or reuse its code, text or art without permission (copyright doesn't cover the game's mechanics) ([ADR 0056](docs/decisions/0056-public-repository-under-a-proprietary-license.md)).
- The app ID is now `com.lockandslam.game`, to match the game's name. **Android testers must uninstall the old app before installing rc13; saved settings on the phone start fresh** ([ADR 0055](docs/decisions/0055-app-id-and-unsigned-ios-build.md)).
- "Lock & Slam" (or "Lock and Slam") is the game's final name, no longer a working title; "Wild Jacks" stays the code name. Nothing players see changes ([ADR 0054](docs/decisions/0054-game-name-and-the-v1-bar.md)).
- A manual CI rebuild of a release tag now gives an APK signed with a throwaway key: uninstall the game before installing it. Only the release itself (the tag push) is signed with the real key ([ADR 0053](docs/decisions/0053-release-key-only-on-tag-pushes-and-safe-tag-names.md)).

### Security

- The real Android signing key and its password are no longer given to manual runs on `v*` tags; only tag-push releases receive them ([ADR 0053](docs/decisions/0053-release-key-only-on-tag-pushes-and-safe-tag-names.md)).
- Tag names reach CI scripts only through environment variables, and a run whose tag name has unusual characters fails instead of building ([ADR 0053](docs/decisions/0053-release-key-only-on-tag-pushes-and-safe-tag-names.md)).
- `ci.yml`'s push trigger is commented as `main` only, because release signing relies on tag pushes reaching CI only through `release.yml`; `release.yml` scripts read the commit and repository from the runner's environment, with no expressions inside any script ([ADR 0053](docs/decisions/0053-release-key-only-on-tag-pushes-and-safe-tag-names.md), [0055](docs/decisions/0055-app-id-and-unsigned-ios-build.md)).

## [v0.1.0-rc12] - 2026-12-19

### Added

- Screen reader support on desktop (Windows, Linux): spoken names for cards and symbol-only controls, and announcements of new log lines, turn changes and refused moves. Phones wait for Godot 4.8 ([ADR 0048](docs/decisions/0048-screen-reader-support.md)).
- Tests for the hidden-information gate: every rejected action leaves the round unchanged, actions for another seat are refused, and an inspected play stops showing on forfeit or once it leaves the reviewable plays ([ADR 0049](docs/decisions/0049-security-baseline-follow-up.md)).
- A README with what the game is, how to build, test and run it, and a map of the docs.
- `docs/development-process.md`: agent roles, branches, the review flow and the release flow ([ADR 0050](docs/decisions/0050-agent-team-branch-and-review-model.md), [0051](docs/decisions/0051-release-candidate-tags-pushed-by-the-architect.md)).
- `docs/online-play-spec.md`: a draft spec for online play (server-authoritative rooms, per-seat projection, fairness in timed calls, bots for dropped players, build plan and open decisions). It is a design document only: online play is not in this build.

### Changed

- Android APKs built by CI from `main` pushes or manual runs (other than on a `v*` tag) are signed with a throwaway key: uninstall the game before installing one. Release-candidate builds (`v*` tags) are still signed with the real key and install over the previous release ([ADR 0052](docs/decisions/0052-real-android-key-only-for-release-tags.md)).
- Pinned GitHub actions updated to their Node 24 releases, still pinned by commit SHA ([ADR 0044](docs/decisions/0044-security-audit-fixes.md)).
- Review branches are pushed only after a security and a docs approval of the exact commit; the author merges every pull request ([ADR 0050](docs/decisions/0050-agent-team-branch-and-review-model.md)).
- Release-candidate tags (`vX.Y.Z-rcN`) can be pushed by the architect once CI passed and both gates approved that `main` commit for that tag; publish tags stay with the author. `THREAT-MODEL.md` lists the agent team and these tags ([ADR 0051](docs/decisions/0051-release-candidate-tags-pushed-by-the-architect.md)).
- The changelog lists releases `v0.1.0-rc1` to `v0.1.0-rc11`, and Security comes last in each section list, as Keep a Changelog orders it.
- Docs brought up to date: the Godot import step and CI's time limits in `docs/tech-stack.md`, the "Not built yet" list in `docs/architecture.md`, and the status of ADR 0026, 0030, 0037 and 0044 ([ADR 0045](docs/decisions/0045-rules-tracked-in-the-repo.md), [0049](docs/decisions/0049-security-baseline-follow-up.md)).

### Fixed

- Five game scripts (`Controller`, `FitContainer`, `Haptics`, `PadCheck`, `Updates`) now have their Godot `.uid` files committed, so clean clones and CI get the same script UIDs instead of fresh random ones.

### Security

- CI's token is read-only; in a release run only the `release` job can write ([ADR 0049](docs/decisions/0049-security-baseline-follow-up.md)).
- A tag build without the Android signing key fails instead of signing with a throwaway key ([ADR 0049](docs/decisions/0049-security-baseline-follow-up.md)).
- The real Android signing key and its password reach only `v*` tag (release) builds; `main` pushes and manual runs on other refs never receive them ([ADR 0052](docs/decisions/0052-real-android-key-only-for-release-tags.md)).

## [v0.1.0-rc11] - 2026-12-13

### Added

- High-contrast cards setting: white cards with large indices on the left edge and darker suits, with sample cards in Settings ([ADR 0047](docs/decisions/0047-high-contrast-cards.md)).

### Fixed

- Unchecked checkboxes have a light outline, so they show on the dark panels.
- Selected cards show their play-order number larger, in the lower left corner, where overlapping hand cards don't cover it; lifted cards keep their tops ([ADR 0047](docs/decisions/0047-high-contrast-cards.md)).

## [v0.1.0-rc10] - 2026-12-12

### Added

- Controller and keyboard navigation, with a focus ring shown only after controller or keyboard input; `--pad-check` tests it ([ADR 0043](docs/decisions/0043-controller-navigation.md)).
- A guided practice round on the real engine and table, and first-time tips ([ADR 0046](docs/decisions/0046-practice-round-and-tips.md)).
- `THREAT-MODEL.md` for security reviews ([ADR 0044](docs/decisions/0044-security-audit-fixes.md)).

### Changed

- `RULES.md` and the player rules are tracked in the private repo; CI builds the Rules screen from the tracked file instead of a secret ([ADR 0045](docs/decisions/0045-rules-tracked-in-the-repo.md)).
- The log says in plain words how a round was won, and shows "You are skipped".

### Fixed

- A "Last card" announcement made together with a play is now shown to the table, so computer players no longer seem silent.

### Security

- CI checks the Godot editor and export templates against pinned SHA-512 values on every run, including cache hits ([ADR 0044](docs/decisions/0044-security-audit-fixes.md)).
- Third-party actions are pinned to commit SHAs, and the keystore password reaches only the Android export step ([ADR 0044](docs/decisions/0044-security-audit-fixes.md)).
- The inspected play is tracked by its absolute index, so later plays can't shift the view onto a stack the player never inspected, and forfeited players stop seeing inspected stacks ([ADR 0044](docs/decisions/0044-security-audit-fixes.md)).
- Dev and test flags are read only in debug builds ([ADR 0044](docs/decisions/0044-security-audit-fixes.md)).

## [v0.1.0-rc9] - 2026-12-12

### Added

- Phone portrait layout for tables of 2-4 players, with a phone-only orientation setting (auto, landscape, portrait) ([ADR 0041](docs/decisions/0041-phone-portrait-layout.md)).
- Accessibility settings: text size (100-130%), a four-color deck, a turn marker that doesn't rely on color, and vibration on phones and controllers ([ADR 0042](docs/decisions/0042-accessibility-settings.md)).

## [v0.1.0-rc8] - 2026-12-11

### Added

- Settings > Updates shows the installed version and links to the newest build, kept in a fixed `playtest` release; CI stamps the version into each build ([ADR 0040](docs/decisions/0040-update-links.md)).

### Changed

- Android builds are numbered by commit count, so each update installs over the previous one ([ADR 0040](docs/decisions/0040-update-links.md)).

## [v0.1.0-rc7] - 2026-12-10

### Fixed

- The release workflow passes secrets to CI, so release builds get the player rules and the signing key ([ADR 0039](docs/decisions/0039-private-rules-in-ci-builds.md), [0037](docs/decisions/0037-android-test-builds.md)).

## [v0.1.0-rc6] - 2026-12-10

### Added

- CI builds include the player rules for the Rules screen, from a repository secret ([ADR 0039](docs/decisions/0039-private-rules-in-ci-builds.md), since replaced by [0045](docs/decisions/0045-rules-tracked-in-the-repo.md)).

### Changed

- The draw pile no longer shows how many cards it holds ([ADR 0038](docs/decisions/0038-playtest-1-table-information.md)).
- The Rules screen uses a larger font on phones.
- Android version code set to 3.

## [v0.1.0-rc5] - 2026-12-10

### Changed

- First phone playtest: seats show hands only as their displayed card backs, without card counts ([ADR 0038](docs/decisions/0038-playtest-1-table-information.md)).
- The plays list draws cards; Inspect spreads a stack face up and becomes Hide ([ADR 0038](docs/decisions/0038-playtest-1-table-information.md)).
- Setup and settings scale to fill phone screens, with larger popup menus on phones ([ADR 0038](docs/decisions/0038-playtest-1-table-information.md)).
- Table margins follow the screen's safe area on mobile; the phone drawer has Close at the top and scrolls ([ADR 0036](docs/decisions/0036-phone-landscape-layout.md)).

## [v0.1.0-rc4] - 2026-12-10

### Added

- Phone landscape layout for the table, previewed on desktop with `--phone` ([ADR 0036](docs/decisions/0036-phone-landscape-layout.md)).
- CI builds a signed arm64 Android APK and releases attach it next to the desktop zips ([ADR 0037](docs/decisions/0037-android-test-builds.md)).

### Changed

- Target platforms decided: mobile first, then Windows, consoles later; phones play in landscape for now ([ADR 0035](docs/decisions/0035-target-platforms-mobile-first.md)).
- The logo adds a small "Card Game" at its bottom right ([ADR 0034](docs/decisions/0034-working-title-lock-and-slam.md)).

## [v0.1.0-rc3] - 2026-12-09

### Added

- On the title screen, the mascot Wild Jack greets players; the logo shows a small "Jack's" beside the title ([ADR 0034](docs/decisions/0034-working-title-lock-and-slam.md)).
- An accessibility plan: text size, colorblind support, controllers, haptics ([ADR 0033](docs/decisions/0033-accessibility-plan.md)).

### Changed

- Players see the working title "Lock & Slam"; "Wild Jacks" stays the code name, and saved settings keep their folder ([ADR 0034](docs/decisions/0034-working-title-lock-and-slam.md)).
- Jacks show the cowboy again, and the mascot stands beside the setup, rules and settings screens ([ADR 0032](docs/decisions/0032-cowboy-jacks-mascot-and-working-title.md)).

## [v0.1.0-rc2] - 2026-12-09

### Added

- Clean, modern Southern art drawn in code: walnut backdrop, felt table, vector cards, horse Jokers, and court cards as a donkey, a cow and a pig, with the cowboy as title-screen mascot; `--card-sheet` and `--setup-shot` for art review ([ADR 0028](docs/decisions/0028-southern-modern-art-drawn-in-code.md)).
- Setup screen (standard or custom game), saved player settings, an in-game rules screen and assisted mode ([ADR 0030](docs/decisions/0030-menus-player-settings-and-rules-screen.md)).
- Table animation: dealing, plays, draws and banners, as a cosmetic layer that never delays the game; `--shot-at` and `--fx-sheet` ([ADR 0031](docs/decisions/0031-table-animation-as-a-cosmetic-layer.md)).

### Changed

- The engine follows the author's rule answers from rounds 23, 25 and 27, games are capped at six players, and `Round.PreviewEffects` feeds assisted-mode warnings ([ADR 0029](docs/decisions/0029-engine-updates-for-round-23-answers.md)).

## [v0.1.0-rc1] - 2026-12-09

### Added

- Rules engine as a pure C# library: dealing, turns, power cards, answers, stacking, limits, scoring, elimination and the next dealer ([ADR 0002](docs/decisions/0002-pure-csharp-rules-engine.md), [0004](docs/decisions/0004-actions-in-events-out.md), [0008](docs/decisions/0008-round-partial-classes-by-concern.md)).
- Announcements, callouts and Lock claims; computer players behind `IAgent` ([ADR 0009](docs/decisions/0009-agents-behind-iagent.md)).
- Hand order and displays with their limits and Overflow, and a review window for recent plays ([ADR 0012](docs/decisions/0012-hand-order-in-core.md), [0014](docs/decisions/0014-limited-play-review.md), [0015](docs/decisions/0015-hand-display-state.md), [0017](docs/decisions/0017-display-limits-and-overflow-in-core.md), [0019](docs/decisions/0019-hand-display-turn-budget.md), [0021](docs/decisions/0021-separate-display-budgets.md)).
- Sneak cards, inspecting and challenge windows ([ADR 0018](docs/decisions/0018-challenge-windows-early-and-late-catches.md), [0020](docs/decisions/0020-public-inspecting-and-sneak-hand-limits.md)).
- The first playable Godot table against computer opponents, with an elimination prompt, watching after elimination and drag-to-reorder ([ADR 0023](docs/decisions/0023-play-layer-and-code-built-ui.md)).
- A tactical agent as the default opponent, tuned by measurement ([ADR 0024](docs/decisions/0024-tactical-agent-default-opponent.md), [0025](docs/decisions/0025-tactical-agent-tuned-by-measurement.md)).
- Docs structure, decision records and project skills ([ADR 0013](docs/decisions/0013-docs-and-decision-records.md)); a docs-check pre-commit hook and local-model commit drafts ([ADR 0022](docs/decisions/0022-local-model-for-routine-dev-work.md)).
- CI on GitHub Actions: docs check, tests, smoke test, Windows and Linux exports ([ADR 0026](docs/decisions/0026-ci-on-github-actions.md)).
- Tag-based stage and publish releases, and Terraform for repo settings ([ADR 0027](docs/decisions/0027-releases-and-repo-settings-as-code.md)).
