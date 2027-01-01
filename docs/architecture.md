# Architecture

_Last updated: 2027-01-01. Update this file in the same commit as any structural change (see [ADR 0013](decisions/0013-docs-and-decision-records.md))._

Wild Jacks is split into a pure C# rules engine and a Godot presentation layer. The game rules are in [RULES.md](../RULES.md).

## Layers

```text
┌──────────────────────────────┐
│ game/  (Godot 4 .NET, C#)    │  setup screen, table screen, input
│  sends the human's actions,  │
│  draws TableView + log text  │
└──────────────┬───────────────┘
               │ project reference
┌──────────────▼───────────────┐
│ src/WildJacks.Core           │  no Godot references
│  Cards/   card model, deck   │
│  Rules/   Game, Round,       │
│           GameOptions, model │
│  AI/      IAgent, agents,    │
│           RoundRunner        │
│  Play/    LocalTable,        │  live table: bots, timing, round flow
│           TableView,         │  per-viewer hidden information
│           EventText          │  per-viewer log lines
│  Updates/ UpdateCheck        │  reads the releases answer (untrusted)
│  Diagnostics/ FrameStats     │  frame times for the readout
└──────────────────────────────┘
tests/WildJacks.Core.Tests     xUnit, exact layouts + agent simulations
```

## Repository layout

```text
wild-jacks/
├── CLAUDE.md                    # entry point for agents; points here
├── README.md                    # what the game is, build/test/run, doc map
├── CHANGELOG.md                 # notable changes per release (Keep a Changelog)
├── RULES.md                     # the game rules (master copy, ADR 0045)
├── THREAT-MODEL.md              # assets, threats and invariants for security reviews (ADR 0044)
├── WildJacks.sln                # Core + Tests + Game
├── docs/
│   ├── architecture.md          # this file
│   ├── tech-stack.md
│   ├── game-loop-state.md       # engine phases, actions, events
│   ├── development-process.md   # agent roles, branches, review flow
│   └── decisions/               # numbered decision records
├── .claude/skills/              # project skills for Claude Code
├── .github/                     # CI and release workflows, setup-godot action (ADR 0026, 0027)
├── infra/terraform/github/      # repo settings as code: environments, branch protection, v* tag ruleset (ADR 0027, 0057)
├── .githooks/                   # pre-commit docs check, local-model commit drafts (ADR 0022)
├── tools/                       # dev scripts: check_docs.py, draft_commit_msg.py
├── src/WildJacks.Core/
│   ├── Cards/                   # Card (+ Parse "7H" / "JokerA"), Suit, Rank, JokerKind, Deck
│   ├── Rules/
│   │   ├── GameOptions.cs       # every tunable rule value; presets Quick/Standard/Long/Custom
│   │   ├── DealSizes.cs         # allowed deal sizes per player count, deal names
│   │   ├── Model.cs             # enums, actions, events, results
│   │   ├── Game.cs              # life points, rounds, eliminations, expulsions, next dealer
│   │   └── Round/               # one round, partial class by concern (ADR 0008)
│   │       ├── Round.cs                 # state, Apply, Tick, shared helpers
│   │       ├── Round.Turns.cs           # starting card, draw, play/stack, next player
│   │       ├── Round.Attacks.cs         # power-card effects, answers, accepting
│   │       ├── Round.Limits.cs          # anti-griefing limits, forfeits
│   │       ├── Round.Announcements.cs   # announcements, callouts, lock claims, reminders
│   │       ├── Round.Ending.cs          # going out, cooldown, results
│   │       ├── Round.Hand.cs            # hand order, display and its limits, play history and review window
│   │       ├── Round.Review.cs          # looking back at the pile: the public viewing state (ADR 0014, 0059)
│   │       └── Round.Sneak.cs           # sneak cards, inspecting, challenge windows, snapshot and undo
│   └── AI/
│       ├── IAgent.cs            # ChooseAction + React
│       ├── SimpleAgent.cs       # baseline opponent (tests, simulations)
│       ├── TacticalAgent.cs     # default table opponent (ADR 0024, 0061)
│       └── RoundRunner.cs       # drives a round with agents
│   └── Play/
│       ├── LocalTable.cs        # one human vs agents, real time; stages: deal size, playing, round over, game over
│       ├── TableView.cs         # what one viewer may see (ADR 0023)
│       ├── EventText.cs         # log lines for one viewer
│       ├── Lesson.cs            # the guided practice round: fixed deal, scripted opponents, steps (ADR 0046)
│       ├── Tips.cs              # first-time tips: when each applies, and its text (ADR 0046)
│       ├── FirstLaunch.cs       # UI support, not a game rule: whether the first-launch screen is done (saved flag, or whether a settings file exists) (ADR 0062)
│       ├── LaunchOrder.cs       # UI support, not a game rule: the screens at launch in order (welcome, first launch while not done, home) (ADR 0064)
│       ├── CardColors.cs        # UI support, not a game rule: the card color modes and their suit palettes as data (normal and high contrast), names, hints, keys and saved-setting migration; measured by the tests (ADR 0063)
│       └── CardText.cs          # short card labels ("7♥") and spoken names for screen readers ("Seven of Hearts")
│   └── Updates/                 # UI support, not a game rule; no Godot (ADR 0065)
│       ├── ReleaseVersion.cs    # parses and orders vX.Y.Z and vX.Y.Z-rcN (bounded ASCII pattern)
│       └── UpdateCheck.cs       # reads the GitHub releases answer as untrusted input: newest release, up to date or newer, exact download address or release page; cache times
│   └── Diagnostics/             # developer tools, not a game rule; no Godot (ADR 0066)
│       └── FrameStats.cs        # the frame rate readout's numbers: a rolling 5 s window of frame times in a buffer allocated once; fps per sample, slowest frame (FrameSample)
├── tests/WildJacks.Core.Tests/
│   ├── Cards/                   # deck and card tests
│   ├── Rules/                   # one test class per concern; TestKit builds exact layouts
│   ├── AI/                      # agent behaviour and legality
│   ├── Play/                    # table, view and log text tests, whole bot-driven games
│   ├── Updates/                 # version order, hostile answers and addresses, cache times
│   └── Diagnostics/             # FrameStats: window, slowest frame, stalls, rollover, bad times, readout text
└── game/                        # Godot project
    ├── project.godot
    ├── scenes/Main.tscn         # entry scene (script only; UI is built in code)
    └── scripts/
        ├── Main.cs              # switches screens; theme and backdrop (hidden on the table, ADR 0069); --smoke (--lesson, --menu-check, --pile-check), --tips, --screenshot, --shot-at, --setup-shot (--show=), --card-sheet, --fx-sheet, --drag-check, --pad-check, --pad, --phone (--portrait, --turn), --layout-check, --card-colors=<mode> (--four-color), --card-colors-check; debug builds only
        ├── Art.cs               # palette, fonts, vector suits (SuitColor, HollowPips and CardFace read CardPalettes, ADR 0063), the cowboy on Jacks, cow Queens, pig Kings, Joker horses, archived donkey (ADR 0028, 0032)
        ├── CardArt.cs           # draws one card (face or back) at any size
        ├── Controller.cs        # controller/keyboard mode, focus helpers, A/B mapping (ADR 0043)
        ├── Device.cs            # phone detection, the phone canvas (turns with the phone), orientation (menus and small tables follow the setting), PhoneMenuScale, safe-area insets (ADR 0036, 0038, 0041, 0062)
        ├── FitContainer.cs      # holds a menu page (SetContent): centered on desktops; on phones a scroll area and PhoneScaler draw it at Device.PhoneMenuScale across the width, hide the mascot when there's no room, and scroll instead of shrinking (ADR 0062)
        ├── FirstRunScreen.cs    # "Before you play", once on a fresh install: text size with a live preview, screen orientation on phones (ADR 0062)
        ├── LandscapeNotice.cs   # phones: "This table plays in landscape" before a 5-6 player table turns the screen (ADR 0062)
        ├── LayoutCheck.cs       # --phone --layout-check: headless measurements of the phone menus in both orientations at every text size, the first-launch rule, and the welcome screen (mascot share, parts on screen, every way on; ADR 0062, 0064); the Settings Updates lines and the exact, ordered buttons per result with fake answers, never the network (ADR 0065, 0067); the frame rate readout: the saved-value rule, absent during checks, its place on the desktop, phone landscape and phone portrait tables (ADR 0066); the pile and, except upright, the hand row centred on the walnut tabletop (ADR 0067); the rim tables: seats, piles, hand, touch sizes, hand focus links and the four card displays (ADR 0068); the common 1.25:1 tilt, one scenery bake per rotation with the live plaques and hand cards kept, no bake on plaque text, optional `--rotation-profile` timings (ADR 0069)
        ├── FrameRateReadout.cs  # Settings > "Show frame rate": a code-drawn pill (top left, CanvasLayer 100, above every screen) with fps and the slowest frame of the last 5 s, updated every 0.5 s; Main adds it only on a normal launch while the setting is on and frees it when off; ignores input, quiet for screen readers (ADR 0066)
        ├── CardColorsCheck.cs   # --card-colors-check: headless check that draws the deck in every card color mode and both contrasts and matches Art.SuitColor to the palette (ADR 0063)
        ├── GameInfo.cs          # player-facing names (game name, mascot) in one place (ADR 0032, 0054)
        ├── Haptics.cs           # vibration patterns for table events, phones and controllers (ADR 0042)
        ├── MascotArt.cs         # the cowboy mascot; Beside() puts it next to any menu screen, with an optional speech bubble
        ├── WoodBackdrop.cs      # walnut planks behind the menus; `Main` hides them while a table shows (ADR 0069)
        ├── DragCheck.cs         # --drag-check: simulated mouse drag to test hand reordering (needs a window)
        ├── PadCheck.cs          # --pad-check: simulated controller input to test focus, select and move (needs a window)
        ├── MenuCheck.cs         # --smoke --menu-check: headless check that the in-match menu pauses and resumes the game (ADR 0058)
        ├── PileCheck.cs         # --smoke --pile-check: headless check of looking back at the pile, the eye and the play cues (ADR 0059)
        ├── PileReview.cs        # the view of the last plays opened from the pile; doesn't pause the game (ADR 0014, 0059)
        ├── ViewerEye.cs         # the translucent eye above a seat while that player looks back at the pile, drawn in code (ADR 0059)
        ├── HandCard.cs          # a hand card: click to select, drag onto another card to reorder
        ├── PlayerSettings.cs    # player preferences (pause, animation, assisted, tips, screen orientation, first launch done, card colors, show frame rate) saved to user://settings.cfg (ADR 0030, 0062, 0063, 0066)
        ├── RulesScreen.cs       # shows the player rules from game/rules/ (ADR 0045)
        ├── SettingsScreen.cs    # edits PlayerSettings (on phones also Screen orientation, ADR 0041, 0062); Updates section (installed version, the update check's result and one download path per result: Download vX when newer, "Download newest test build" when the check failed, always "All versions"; ADR 0040, 0065, 0067); a mid-game subset (InGame, no Updates section) inside the in-match menu (ADR 0058)
        ├── Updates.cs           # installed version, download links and the update check: the game's only network call, one GET to GitHub's releases API, off unless a normal launch turns it on (ADR 0040, 0065)
        ├── SetupScreen.cs       # standard or custom game, assisted mode, links to the practice round, rules and settings
        ├── TableFx.cs           # card flights, banners, shakes and short notes over the table (ADR 0031)
        ├── TableScenery.cs      # the saloon scene, walnut tabletop, pedestal, chairs and contact shadows, drawn in code only into the table's baked texture (ADR 0069)
        ├── TableSurface.cs      # the tabletop bounds shared by the live controls and the bake: one fixed 1.25:1 ellipse in every layout, the upright pile offset (ADR 0067, 0069)
        ├── TableScreen.cs       # the table: seats, pile (tap to look back), hand, actions, last plays, log; maps log events to effects and cues; compact phone layout with a drawer (ADR 0036); opponents' card displays as tilted fans (ADR 0068)
        ├── TableScreen.Layout.cs # the tabletop layer for all three table layouts: piles centred on the tabletop, seats on the rim, the suit row, the hand window (ADR 0068); bakes `TableScenery` into a 2D `SubViewport` (update mode Once, longest edge at most 1440 px) shown by one `TextureRect`, at most once per frame and only when the layout changes; rotation keeps the plaques and hand cards (ADR 0069)
        ├── RimSeats.cs          # opponents' plaques on the far arc of the tabletop, not focusable (ADR 0068); the chairs behind them are baked by `TableScenery` (ADR 0069)
        ├── TableMenu.cs         # in-match menu over the table (Resume, Rules, Settings, Leave with confirmation); pauses the scene tree while open (ADR 0058)
        ├── WelcomeScreen.cs     # shown at every launch: logo, the mascot drawn large (also upright on phones), greeting, Start or tap anywhere, installed version; laid out by hand, not in FitContainer (ADR 0064)
        └── Ui.cs                # theme, panels, card buttons, spoken text for screen readers (ADR 0048)
```

## Key flows

- **Starting the app:** `Main` shows `WelcomeScreen` at every launch; its Start leads on as `LaunchOrder.Next` says: to `FirstRunScreen` when `PlayerSettings.FirstRunDone` is false (a fresh install), then the setup screen (home); otherwise to the setup screen at once. Leaving a game, Rules, Settings and Back return to the setup screen, never the welcome screen. The check and capture flags (`--smoke`, `--layout-check`, `--card-colors-check`, `--pad-check`, `--drag-check`, `--setup-shot`, `--screenshot`, `--fx-sheet`, `--card-sheet`) return before the welcome screen ([ADR 0064](decisions/0064-welcome-screen-at-launch.md)). The welcome screen and the menus call `Device.AllowPortrait(true)`, so on phones they follow the orientation setting; when the phone turns, `Main` rebuilds the screen on show and `TableMenu.Relayout` rebuilds its Rules and Settings pages. Starting a 5-6 player table on a phone whose setting isn't Landscape shows `LandscapeNotice` first ([ADR 0062](decisions/0062-phone-menus-text-size-orientation-first-launch.md)).
- **Local play:** `new LocalTable(options, players, humanSeat, rng)`; the UI calls `Update(elapsed)` every frame, sends the human's actions with `Apply`, and draws `View()` and `ReadNewLines()`.
- **Practice round:** `LocalTable.ForLesson(options, rng)`; the UI shows `Lesson.Current`, and calls `ContinueLesson()` when the player has read a note ([ADR 0046](decisions/0046-practice-round-and-tips.md)).
- **Starting a game (engine level):** `new Game(options, players, rng)`; `game.UpcomingDealer` chooses the deal size; `game.StartRound(dealSize)` returns a `Round`.
- **Playing:** the UI or an agent sends `round.Apply(action)`; on success it renders the returned events. The host calls `round.Tick(elapsed)` every frame.
- **Looking back at the pile:** the UI sends `ReviewPlays` / `StopReviewing` (`Round.Review.cs`); Core emits the public `ReviewingPlays` / `ReviewingStopped` events and exposes `Round.IsReviewing` and `SeatView.IsReviewing`, which `TableScreen` shows as the eye above the seat (`ViewerEye`). `PileReview` shows `TableView.RecentPlays` (at most `ReviewablePlays`). Agents never send these actions ([ADR 0059](decisions/0059-looking-back-at-the-pile.md)).
- **Ending a round:** when `round.Result` is set, call `game.FinishRound()` to apply points, eliminations and choose the next dealer.
- **Update check:** `Main`'s normal-launch path calls `Updates.UseFetcher(Updates.GitHub)`; every check and capture flag returns before it, so their fetcher stays null and they never reach the network. When the home-screen Settings opens, `Updates.Check` returns a cached result (10 minutes, 1 minute after a failure) or joins the one request in flight; `Updates.GitHub` sends the game's only network request, one `HttpRequest` GET to GitHub's releases API, and hands the body to Core's `UpdateCheck.Evaluate`, which reads it as untrusted input and returns `UpToDate`, `NewerAvailable` (with an address Core built and trusts) or `Failed`. Settings shows the line and one download path: Download vX when newer, "Download newest test build" after a failure, none extra when up to date, always beside All versions (`OS.ShellOpen`; ADR 0067); a result after Settings closed is ignored ([ADR 0065](decisions/0065-update-check-in-settings.md)).

Details of phases, actions and events: [game-loop-state.md](game-loop-state.md).

## Principles

| Principle | Decision record |
| --------- | --------------- |
| Core is the single source of truth; Godot is presentation only | [0002](decisions/0002-pure-csharp-rules-engine.md) |
| Actions in, events out | [0004](decisions/0004-actions-in-events-out.md) |
| Deterministic randomness | [0005](decisions/0005-deterministic-randomness.md) |
| Time only passes through `Tick` | [0006](decisions/0006-explicit-game-clock.md) |
| Modular by concern; swap pieces on demand | [0008](decisions/0008-round-partial-classes-by-concern.md), [0009](decisions/0009-agents-behind-iagent.md), [0024](decisions/0024-tactical-agent-default-opponent.md) |
| Unsettled rules stay switchable via `GameOptions` | [0010](decisions/0010-open-questions-behind-options.md) |
| Hiding information happens per viewer, through `TableView` and `EventText` | [0011](decisions/0011-hidden-information-in-presentation.md), [0014](decisions/0014-limited-play-review.md), [0023](decisions/0023-play-layer-and-code-built-ui.md) |
| Hand order and display are Core state | [0012](decisions/0012-hand-order-in-core.md), [0015](decisions/0015-hand-display-state.md), [0017](decisions/0017-display-limits-and-overflow-in-core.md), [0019](decisions/0019-hand-display-turn-budget.md), [0021](decisions/0021-separate-display-budgets.md) |
| Sneak challenges: early catches undo, late catches penalize | [0018](decisions/0018-challenge-windows-early-and-late-catches.md), [0020](decisions/0020-public-inspecting-and-sneak-hand-limits.md) |

## Not built yet

- Painted art to replace the code-drawn art where wanted (ADR 0028).
- An installable iOS build: CI compiles an unsigned one in release runs (ADR 0055), but installing on an iPhone needs Apple signing, and iOS is landscape only until `project.godot` gets an iOS orientation override.
- Screen readers on phones: they wait for Godot 4.8 (ADR 0048).
- Online multiplayer: draft spec in [online-play-spec.md](online-play-spec.md), awaiting the author's decisions; no code yet.
- The graphics overhaul (roadmap item 12): direction in [graphics-overhaul.md](graphics-overhaul.md), order of work in [graphics-overhaul-plan.md](graphics-overhaul-plan.md), approved by the author (2026-12-31); no code yet.

Built since this list was first written: table animation (`TableFx`, ADR 0031) and the setup, settings and rules screens with assisted mode (ADR 0030); branch protection for `main`, the `v*` tag ruleset and the tag-only release environments, configured in Terraform and in effect since 2026-12-22 (ADR 0057, [tech-stack.md](tech-stack.md)).
