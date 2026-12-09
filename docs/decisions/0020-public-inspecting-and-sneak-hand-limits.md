# 0020. Inspecting is public state; sneaks never end a round

- **Status:** Accepted
- **Date:** 2026-12-09
- **Amends:** [0018](0018-challenge-windows-early-and-late-catches.md)

## Context

The author ruled that everyone sees an indicator while a player inspects a play, and that sneaks need a minimum hand size and can't be used to go out. In ADR 0018, inspecting was private, and an early catch could undo going out.

## Decision

- Inspecting is seat state. `InspectPlay` starts it and `StopInspecting` ends it. `InspectingOf(player)` and the `PlayInspected`/`InspectingStopped` events are public. Only the inspected cards in `PlayInspected` are private to the inspector.
- A sneak play needs `GameOptions.SneakMinHandSize` cards in hand and can't empty the hand. So a sneak never leads to the between-rounds window, and early catches happen only when nothing has happened since the play (`Fresh`). The special case for catches during the between-rounds window is removed.

## Consequences

- The UI shows an indicator (an eye icon or text) beside any player whose `InspectingOf` is set, and closes the view with `StopInspecting`.
- A late catch during the between-rounds window (another player went out) only takes the cards back and adds the penalty draw, which raises the sneaking player's points lost.
