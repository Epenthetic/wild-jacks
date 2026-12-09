# Wild Jacks

A turn-based card game for 2+ players, adapted from a home game played for decades. Built in C# with Godot.

## Game rules: read first, never change

- The full rules are in **`RULES.md`** at the repo root. Read it before working on any gameplay code.
- `RULES.md` is **private and gitignored**. Do not commit it, quote it in commits, PRs or issues, or copy rule details into any tracked file (including this one) until the author says the rules can be published.
  - A fresh clone (for example a cloud session) won't have `RULES.md`. If it's missing, ask the author for it rather than guessing the rules.
- **Never change a game rule without the author's permission.** Only suggest a change when something seems overlooked or contradictory, and add it to the "Open questions" section of `RULES.md` instead of picking an answer silently.
- When the author answers a question, update the rule text, remove the question, and add their answer word for word to the clarifications appendix in `RULES.md`.
- While a question in `RULES.md` is open, keep the behavior behind a `GameOptions` setting (or fail loudly), so the answer can be switched in later without a rewrite.

## Requirements

- **Cross-platform**, written in C#.
- **Pipeline** with dev, test, stage and publish environments. The author asked for Terraform. Terraform provisions infrastructure (servers, storage, repo settings such as branch protection); builds, tests and Godot exports run in a CI system (for example GitHub Actions) that Terraform can configure. Confirm the split with the author before building it.
- **Protected main branch** once the prototype exists: all changes reach `main` through reviewed pull/merge requests, never by pushing directly.
- More to come from the author.

## Tech stack

| Area        | Choice                                                 |
| ----------- | ------------------------------------------------------ |
| Language    | C# (nullable enabled)                                  |
| Engine      | Godot **4.7.2 .NET (mono)**, MIT-licensed, no fees     |
| Rules logic | `WildJacks.Core`, plain .NET class library, `net8.0`   |
| Tests       | xUnit (`WildJacks.Core.Tests`, `net8.0`)               |
| .NET        | SDKs 9.0 / 10.0 installed; .NET 8 runtime installed    |

Godot editor (author's machine): `G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe` (use the `_console.exe` next to it for headless or CLI runs). Not on PATH.

Platform caveat: Godot 4 C# projects have not supported web export. Check the current Godot release before promising a browser build.

## Architecture

```text
wild-jacks/
├── CLAUDE.md
├── RULES.md                     # private, gitignored
├── WildJacks.sln                # Core + Tests + Game
├── src/WildJacks.Core/          # pure C# rules engine, NO Godot references
│   ├── Cards/                   # Card, Suit, Rank, JokerKind, Deck (built)
│   ├── Rules/                   # GameOptions (modes, toggles), move validation (planned)
│   ├── State/                   # GameState, RoundState, PlayerState (planned)
│   ├── Actions/                 # Play(cards), Draw, Announce, CallOut, ChooseSuit (planned)
│   ├── Engine/                  # applies actions to state, emits GameEvents (planned)
│   └── AI/                      # computer opponents, same action API as humans (planned)
├── tests/WildJacks.Core.Tests/  # xUnit; one test per rule clause where possible
└── game/                        # Godot project (project.godot), presentation only
    ├── WildJacks.Game.csproj    # references WildJacks.Core
    ├── scenes/Main.tscn
    └── scripts/Main.cs
```

Design principles:

- **Core is the single source of truth.** Godot scenes never decide legality or scoring; they send an action to Core and render the resulting state and events. That keeps the rules testable and lets a future online server run the same Core without changes.
- **Deterministic.** All randomness (shuffles, first dealer) comes from an injected seeded `Random`, so tests and bug reports can replay exact games.
- **Actions in, events out.** `Engine.Apply(state, action)` either rejects the action with a reason or returns the new state plus a list of `GameEvent`s. The UI animates from events.
- **Out-of-turn actions are first-class.** Announcements and callouts can happen outside normal turn order or during a timed window between rounds. Model time as an explicit input (a tick or timestamp), never wall-clock reads inside Core.
- **Every option lives in `GameOptions`.** Game modes, custom settings and assisted-mode toggles are data, not branches scattered through the UI.

## Development commands

```powershell
dotnet build WildJacks.sln
dotnet test  WildJacks.sln

# Run the game headless from the CLI (prints to stdout)
& "G:\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path game --quit-after 10
```

To edit scenes, open `game/project.godot` in the Godot .NET editor. Godot projects don't enable implicit usings, so add `using System.Linq;` and similar in `game/` scripts.

## Conventions

- File-scoped namespaces, `PascalCase` public members, `_camelCase` private fields.
- Core state types are immutable records where practical.
- Commits, PRs and tracked files must not contain rule text (see above).

## Status / roadmap

1. ~~Clean up the rules into `RULES.md`~~
2. Settle the open questions in `RULES.md` (in progress)
3. ~~Scaffold solution, Core, tests and Godot project~~ (builds, 12 tests pass, Godot loads Core)
4. Core: dealing, turns, power cards, passing draws and skips, stacking, scoring, elimination
5. Announcements, callouts, Lock / Slam / Slam reversal, the between-rounds window
6. Godot UI for local play against AI opponents
7. Settings menus (game length, custom options, assisted mode)
8. ~~Git repo~~ (private GitHub repo `Epenthetic/wild-jacks`, branch `main`); still to do: CI pipeline, environments, branch protection
9. Online multiplayer (to be scoped)

Undecided: target platforms (Windows/macOS/Linux/mobile), whether online play is in v1, art direction.
