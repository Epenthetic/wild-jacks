# 0007. Every went-out ending uses the cooldown phase

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

A special kind of win can be claimed by other players for a short time after a player goes out. If only that case paused the round, the pause itself would reveal it.

## Decision

Whenever a player empties their hand, the round enters `TurnPhase.Cooldown` for the configured window; `Result` is set when it closes or when a valid claim ends it early. Other endings (a called Lock, last player standing, cancellation) finish immediately.

## Consequences

- No hidden-information leak through the phase.
- Callers must `Tick` past the cooldown before `Game.FinishRound`.
