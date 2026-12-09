# 0023. A Core play layer drives tables; the first UI is built in code

- **Status:** Accepted
- **Date:** 2026-12-09
- **Amends:** [0011](0011-hidden-information-in-presentation.md)

## Context

The first playable table needs real-time bots (thinking and reaction delays), round and game flow (deal size, next round), per-player hiding of information, and readable log lines. If this logic lived in Godot scripts, it couldn't be tested without Godot, and an online client would have to rewrite it. The art direction is undecided.

## Decision

- `WildJacks.Core.Play` holds engine-agnostic table logic:
  - `LocalTable`: one human seat against `IAgent`s, driven by `Update(elapsed)`. Bots think before moving and react at random intervals (`TableTiming`). The human dealer picks the deal size; bot dealers use the default.
  - `TableView.For(...)`: everything one viewer may see. Others' hands are reduced to counts and displays, the viewer's own stacked cards are hidden, and in sneak games others' stacks show only the top card unless inspected.
  - `EventText`: log lines for one viewer, hiding others' draws, hand order and inspected cards.
- This refines 0011: hiding is still a presentation concern, but every presentation must go through `TableView` and `EventText` rather than reading `Round` directly.
- `Game.UpcomingDealer` picks the random first dealer before the deal, so that dealer can choose the deal size. `Round.CooldownEndsAt` exposes the between-rounds countdown.
- The Godot UI (`SetupScreen`, `TableScreen`, `Ui` helpers) is built in code with placeholder styling, so it can be restyled or replaced with scenes once the art direction is chosen.
- `Main` has a headless `--smoke` mode (a bot plays the human seat through the UI until the game ends) and a windowed `--screenshot=path` mode.

## Consequences

- Table behavior, including whole bot-driven games, is covered by xUnit tests. The Godot layer is checked by the smoke run.
- An online client can reuse `TableView` and `EventText` for each remote player.
