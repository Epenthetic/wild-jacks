# 0021. Stacked and Split have separate turn budgets

- **Status:** Accepted
- **Date:** 2026-12-09
- **Amends:** [0019](0019-hand-display-turn-budget.md)

## Context

The author clarified that the per-round limit isn't shared: Stacked and Split each have their own.

## Decision

`HandDisplayTurnsPerRound` applies to each display separately. Each seat tracks the turns spent and the last turn charged for Stacked and for Split; switching between them in one turn charges each at most once. Both counters are part of the sneak `Snapshot`.

Also recorded here: the turn lost to an early sneak catch counts as a pass toward the pass limit (provisional, per the author).

## Consequences

- A player can use Stacked for up to 3 turns and Split for up to 3 turns in a round.
