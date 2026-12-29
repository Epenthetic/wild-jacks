# 0065. Update check in Settings

- **Status:** Accepted (amends [0040](0040-update-links.md): Settings now asks GitHub which release is newest, and the fixed download is renamed; changes [0037](0037-android-test-builds.md)'s Android preset: the internet permission is now on)
- **Date:** 2026-12-29

## Context

ADR 0040 gave Settings > Updates a fixed download button for the `playtest` release and a link to all releases, with no automatic check, because the repository was private and a token in the game could be extracted. The repository is public since ADR 0056, so GitHub's releases API answers without a token. On 2026-12-28, after testing v0.1.0-rc15 on a phone, the author reported that "Download latest" always offers the same fixed file without saying whether it is newer, and chose an update check that runs automatically when Settings opens (option 2b).

## Decision

- **When:** each time the home-screen Settings opens, on a normal launch. The in-game Settings (`InGame`, inside the in-match menu, ADR 0058) has no Updates section, as before, so nothing is asked during a game.
- **What is sent:** one HTTPS `GET` to `https://api.github.com/repos/Epenthetic/wild-jacks/releases?per_page=20` (`UpdateCheck.ReleasesApiUrl`) with Godot's `HttpRequest`, sent by `Updates.GitHub` in `game/scripts/Updates.cs`. Headers: only `Accept: application/vnd.github+json` and `User-Agent: LockAndSlam/<version>` (the installed version, reduced to `[A-Za-z0-9._-]`, at most 40 characters). No token, no request body, no cookies or identifiers. GitHub sees what any web request shows: the device's IP address and that User-Agent. The game sends nothing else, and nothing about the player or their games.
- **Transport limits:** default TLS with certificate checks; timeout 8 s; `BodySizeLimit` 1 MB; at most 3 redirects (so a repository rename's redirect still works).
- **One request at a time, cached:** the request node sits on the scene root, so it outlives Settings; Settings screens opened while it runs wait for the same answer. A result is reused for 10 minutes, a failure for 1 minute, so a player who comes back online can retry soon (`UpdateCheck.IsFresh`, `CacheSeconds` 600, `FailedCacheSeconds` 60). A result that arrives after Settings closed is ignored.
- **Reading the answer (Core, `WildJacks.Core.Updates`, no Godot):** the answer is untrusted input. `UpdateCheck.Evaluate` refuses a body over 1 MB unread, parses with `System.Text.Json` (`JsonDocument`, depth at most 16, no comments, trailing content fails), reads at most 100 releases and 50 files per release, and never lets an exception escape (any failure is `Failed`). It skips drafts (and any `draft` value other than literal `false`), `playtest` and every tag that isn't `vX.Y.Z` or `vX.Y.Z-rcN` (`ReleaseVersion`, a bounded ASCII pattern). Prereleases count, since every build so far is one. The newest release is picked by version order, not by its place in the list.
- **Download address rule:** a release file's address is used only when it equals exactly `https://github.com/Epenthetic/wild-jacks/releases/download/<tag>/LockAndSlam-<tag>-<platform file>` (ordinal comparison, the file names `release.yml` uploads), and the game then opens the address it built itself, not the string from the answer. Anything else, a missing file, or a platform with no build falls back to the release page `.../releases/tag/<tag>`, built from the parsed version, never from raw input.
- **Installed version:** `dev`, `dev-<commit>` and anything that doesn't parse count as older than every release, so development builds always see a newer version.
- **What Settings shows:** "Checking for updates…" (a polite live region for screen readers, ADR 0048), then "You're up to date (vX)", "vX is available" with a **Download vX** button, or "Couldn't check for updates". The fixed `playtest` button stays as a fallback, renamed **"Download newest test build"**, beside "All versions"; the buttons wrap on narrow screens. A hint says that the game asks GitHub which version is newest and that nothing else is sent.
- **Android:** the Android preset's `permissions/internet` is now `true` (`game/export_presets.cfg`). This is the game's first network access. The app now requests the Internet permission, and an update from an earlier build adds it; Android treats it as a normal permission granted at install, without a prompt. How the installer shows the change on a real install or update is for the author to check.
- **Checks and CI never fetch:** the fetcher is null by default. Only `Main`'s normal-launch path, after every dev and check flag has returned, calls `Updates.UseFetcher(Updates.GitHub)`. `--smoke` (with its variants), `--layout-check`, `--card-colors-check` and the capture flags never set it, and the unit tests read fixed answers. `--phone --layout-check` (`LayoutCheck.CheckUpdateLines`) uses fake fetchers to check each state's line and buttons and that two openings during one check send one request.
- **No new package:** Godot's `HttpRequest` and the BCL's `System.Text.Json`.
- **Swappable:** store builds replace this with the store's own update path, as ADR 0040 said.

## Consequences

- Players see whether a newer build exists and get its own file, instead of the fixed test build.
- The Android app asks for the Internet permission; any new network use needs its own decision record.
- GitHub allows 60 anonymous requests an hour per address; with the cache the game stays far below that, and a rate-limit answer shows "Couldn't check for updates".
- Tested: `dotnet test` (347 tests, including version order, hostile addresses and bad answers) and the headless layout check with fake answers. Not verifiable headless, left for the author: the real call to GitHub (TLS, the timeout, GitHub's real answer, redirects, the rate limit), the permission prompt on a real install or update, `OS.ShellOpen` opening the download on a phone, and how the result reads in a screen reader.
