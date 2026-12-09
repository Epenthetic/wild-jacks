# 0012. Hand order is part of Core state

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

Hand management matters in this game, and possible future mechanics make a hand's visible arrangement shared state in online play.

## Decision

Each hand is an ordered list in Core. `ArrangeHand` lets a player reorder their hand at any time; drawn cards are appended; played cards are removed in place.

## Consequences

- The UI shows hands in Core order, so arrangement survives reconnects and replays.
- Future display mechanics can build on the same state.
