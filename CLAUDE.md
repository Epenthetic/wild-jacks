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
│   ├── Cards/                   # Card (+ Parse "7H"/"JokerA"), Suit, Rank, JokerKind, Deck
│   ├── Rules/
│   │   ├── GameOptions.cs       # every tunable rule value (presets: Quick/Standard/Long/Custom)
│   │   ├── DealSizes.cs         # allowed deal sizes per player count, deal names
│   │   ├── Model.cs             # enums, actions (PlayerAction), events (GameEvent), results
│   │   ├── Round/               # one round, a partial class split by concern:
│   │   │   ├── Round.cs         #   state, Apply (actions), Tick (clock), shared helpers
│   │   │   ├── Round.Turns.cs   #   starting card, draw, play/stack, next player
│   │   │   ├── Round.Attacks.cs #   power-card effects, answers, accepting
│   │   │   ├── Round.Limits.cs  #   pass limit, hoarding, stalled rounds, forfeits
│   │   │   ├── Round.Announcements.cs # Last card, callouts, Lock, Slam, reminders
│   │   │   └── Round.Ending.cs  #   going out + cooldown window, Slam reversal, tally
│   │   └── Game.cs              # life points, rounds, eliminations, expulsions, next dealer
│   └── AI/
│       ├── IAgent.cs            # ChooseAction (own move) + React (out-of-turn calls)
│       ├── SimpleAgent.cs       # baseline opponent; attentiveness 0-1 for noticing Locks/callouts
│       └── RoundRunner.cs       # drives a round with agents (simulations, tests, AI-vs-AI)
├── tests/WildJacks.Core.Tests/  # xUnit; one test per rule clause where possible
│   └── Rules/TestKit.cs         # Layout("5H", drawPile, hands...) builds exact rounds; Settle() ends the cooldown
└── game/                        # Godot project (project.godot), presentation only
    ├── WildJacks.Game.csproj    # references WildJacks.Core
    ├── scenes/Main.tscn
    └── scripts/Main.cs
```

Design principles:

- **Core is the single source of truth.** Godot scenes never decide legality or scoring; they send an action to Core and render the resulting state and events. That keeps the rules testable and lets a future online server run the same Core without changes.
- **Deterministic.** All randomness (shuffles, first dealer) comes from an injected seeded `Random`, so tests and bug reports can replay exact games.
- **Actions in, events out.** `Round.Apply(action)` either rejects the action with a reason (`ApplyResult.Error`) or changes the round and returns the `GameEvent`s that happened. The UI animates from events. `Round.Log` holds every event since the deal.
- **Hidden information is the UI's job.** Events such as `CardDrawn` include the card; the UI must only show it to its owner. Pass-limit counts are never exposed or shown (author's rule); the hoarding warning is shown.
- **Out-of-turn actions are first-class.** Announcements and callouts can happen outside normal turn order or during a timed window between rounds. Model time as an explicit input (a tick or timestamp), never wall-clock reads inside Core.
- **Modular by concern.** New rules go in the partial file for their concern (or a new one); new opponents implement `IAgent`. Keep pieces swappable so rules and components can change on demand after tests and feedback.
- **Going out opens a cooldown.** When a player empties their hand the round enters `TurnPhase.Cooldown` (10 s, via `Tick`) so a missed Slam can be called; every went-out ending uses it, so the phase never hints that a Slam happened. `Result` is set when the window closes.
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
- Events, actions and results are immutable records. `Round` and `Game` hold mutable state privately and change only through their public methods.
- Test round layouts: players are 0..n-1, the dealer is the last player, so player 0 goes first.
- Commits, PRs and tracked files must not contain rule text (see above).

## Status / roadmap

1. ~~Clean up the rules into `RULES.md`~~
2. Settle the open questions in `RULES.md` (in progress)
3. ~~Scaffold solution, Core, tests and Godot project~~ (builds, 12 tests pass, Godot loads Core)
4. ~~Core: dealing, turns, power cards, answers, stacking, pass limit, hoarding, stalled rounds, scoring, elimination, next dealer~~ (77 tests, incl. bot-played full games)
5. ~~Announcements, callouts, Lock / Slam / Slam reversal, the between-rounds window; `IAgent` + `SimpleAgent`~~ (101 tests)
6. Godot UI for local play against `SimpleAgent` opponents; smarter agents later
7. Settings menus (game length, custom options, assisted mode)
8. ~~Git repo~~ (private GitHub repo `Epenthetic/wild-jacks`, branch `main`); still to do: CI pipeline, environments, branch protection
9. Online multiplayer (to be scoped)

Undecided: target platforms (Windows/macOS/Linux/mobile), whether online play is in v1, art direction.
