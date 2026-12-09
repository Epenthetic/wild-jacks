# 0019. Hand display limits are a budget of turns

- **Status:** Accepted; amended by [0021](0021-separate-display-budgets.md) (separate budgets)
- **Date:** 2026-12-09
- **Amends:** [0017](0017-display-limits-and-overflow-in-core.md)

## Context

The author clarified that the per-round limit counts turns with Stacked or Split in use, not how many times a display is chosen. The author also set the Overflow size.

## Decision

- `HandDisplayTurnsPerRound` replaces the old count of choices. Each own turn with Stacked or Split in use takes one from the budget: at the start of the turn, or when it's chosen during the turn. A turn is never charged twice. Standard is free.
- A timed display reverts with `HandDisplayChanged(..., Expired: true)` at the start of a turn if it has run its turns in a row, the budget is spent, or the hand overflows.
- `OverflowHandSize` is 10, so only hands of 9 or fewer can be stacked or split.

## Consequences

- Once a player spends the budget, they can't stack or split again that round, even after drawing.
