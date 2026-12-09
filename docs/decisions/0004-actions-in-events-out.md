# 0004. Actions in, events out

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

The UI needs to animate what happened, tests need to assert exact outcomes, and a future network layer needs a small, serializable protocol.

## Decision

Players change a round only by sending `PlayerAction` records to `Round.Apply`. It either rejects the action with a reason or applies it and returns the `GameEvent` records produced. `Round.Log` keeps every event since the deal. `Round` and `Game` hold mutable state privately; actions, events and results are immutable records.

## Consequences

- One entry point for validation; illegal actions never change state.
- The UI renders from events; replays and network sync can use the same records.
- Mutable internals keep the engine simple; snapshots/cloning can be added later if AI search needs them.
