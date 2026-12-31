# Wild Jacks (Lock & Slam)

Copyright (c) 2026 Epenthetic Inc. All rights reserved. Proprietary: publicly viewable for reference only, not licensed for any use; see [LICENSE](LICENSE).

Lock & Slam is a turn-based card game for two to six players, adapted from a home game played for decades, presented by the cowboy mascot Wild Jack. "Lock & Slam" (or "Lock and Slam") is the game's name; "Wild Jacks" is the code name used in the code, the repo and the docs ([ADR 0034](docs/decisions/0034-working-title-lock-and-slam.md), [0054](docs/decisions/0054-game-name-and-the-v1-bar.md)). It's written in C# with Godot 4 .NET, mobile first ([ADR 0035](docs/decisions/0035-target-platforms-mobile-first.md)), and today you play one local table against computer opponents.

## Status

Test builds only: release candidates `v0.1.0-rc1` to `v0.1.0-rc16`, published as GitHub prereleases with Windows and Linux zips and an Android APK ([ADR 0027](docs/decisions/0027-releases-and-repo-settings-as-code.md), [0037](docs/decisions/0037-android-test-builds.md)). Online play has a [draft spec](docs/online-play-spec.md) waiting on the author's decisions; nothing is built yet. v1 needs every core component stable and tested by the author, a graphics overhaul, and sound and music ([ADR 0054](docs/decisions/0054-game-name-and-the-v1-bar.md)). The repo is public under a proprietary license: anyone can read it, including the game rules in it and in its history, but no license is granted to copy or reuse its code, text or art; copyright covers those, not the game's mechanics ([ADR 0045](docs/decisions/0045-rules-tracked-in-the-repo.md), [0056](docs/decisions/0056-public-repository-under-a-proprietary-license.md)).

## Privacy

The game's only network access is the update check. When you open Settings from the home screen, the game asks GitHub (`api.github.com`) which version is newest. That is a normal web request, so GitHub sees your IP address and the User-Agent `LockAndSlam/<version>`; the game sends nothing else, no account and nothing about you or your games. Nothing is sent during a game (Settings inside a game has no update check). The Android app asks for the Internet permission for this, and an update from an earlier build adds it ([ADR 0065](docs/decisions/0065-update-check-in-settings.md)).

## Prerequisites

- .NET 8 runtime and a .NET SDK that builds `net8.0` (CI installs 8.0 and 9.0; Android exports need 9.0).
- Godot 4.7.2 .NET (mono) to run the game; on Windows use the `_console.exe` binary for headless runs.
- Python 3 for the docs check (CI uses 3.12).

Versions and the author's local paths are in [docs/tech-stack.md](docs/tech-stack.md).

## Build, test and run

`godot` below is the Godot 4.7.2 .NET console binary.

```powershell
git config core.hooksPath .githooks   # once per clone: docs check before each commit
python tools/check_docs.py            # docs match the code
dotnet build WildJacks.sln
dotnet test  WildJacks.sln

# Headless only, as CI does: import first, then a bot plays a whole game through the real UI
godot --headless --path game --import
godot --headless --path game -- --smoke
godot --headless --path game -- --smoke --lesson   # the practice round
```

To play, open `game/project.godot` in the Godot editor and run it. The other dev flags (screenshots, phone layout, controller checks) and CI details are in [docs/tech-stack.md](docs/tech-stack.md).

## Docs

| Need | Read |
| ---- | ---- |
| Entry point for coding agents: rules for working here, roadmap | [CLAUDE.md](CLAUDE.md) |
| How the code is organized | [docs/architecture.md](docs/architecture.md) |
| Tools, versions, commands, CI, releases | [docs/tech-stack.md](docs/tech-stack.md) |
| Engine phases, actions, events | [docs/game-loop-state.md](docs/game-loop-state.md) |
| Online play: draft spec, awaiting the author's decisions | [docs/online-play-spec.md](docs/online-play-spec.md) |
| Graphics overhaul direction (roadmap item 12) | [docs/graphics-overhaul.md](docs/graphics-overhaul.md) |
| Graphics overhaul plan: approved by the author (2026-12-29) | [docs/graphics-overhaul-plan.md](docs/graphics-overhaul-plan.md) |
| Why things are the way they are | [docs/decisions/](docs/decisions/README.md) |
| What changed in each release | [CHANGELOG.md](CHANGELOG.md) |
| How work is done: roles, branches, reviews | [docs/development-process.md](docs/development-process.md) |

## License

Proprietary, all rights reserved by Epenthetic Inc. No license is granted to use, copy, modify or distribute any part of this repository without prior written permission, beyond viewing and forking it on GitHub as GitHub's Terms of Service allow; see [LICENSE](LICENSE) and [ADR 0056](docs/decisions/0056-public-repository-under-a-proprietary-license.md).
