# 0017. Display limits and Overflow live in Core

- **Status:** Accepted (amends 0015); limits amended by [0019](0019-hand-display-turn-budget.md)
- **Date:** 2026-12-09

## Context

The author set limits on hand displays (uses per round, turns before reverting) and ruled that Overflow is forced and can't be bluffed. ADR 0015 had treated Overflow as presentation only. But every client must agree on when a hand overflows, because it overrides a bluffing display.

## Decision

- `HandDisplay.Overflow` is a Core value. `DisplayOf` returns it whenever the hand reaches `GameOptions.OverflowHandSize`, whatever was chosen. It can't be chosen, and Stacked or Split can't be chosen while it applies.
- Choosing Stacked or Split uses one of `HandDisplayChangesPerRound`; going back to Standard is free.
- Timed displays count the player's own turns (`StackedDisplayTurns`, `SplitDisplayTurns`) and revert with `HandDisplayChanged(..., Expired: true)`.

## Consequences

- The UI still decides how Overflow looks, but not when it applies.
- The overflow size is provisional until the author picks it.
