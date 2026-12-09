# 0006. Explicit game clock

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

Several rules are timed (callout windows, the between-rounds window, a reaction delay). Reading wall-clock time inside Core would make tests flaky and online play inconsistent.

## Decision

`Round.Tick(elapsed)` is the only way time passes. `Round.Now` is the round clock. The UI (or server) calls Tick each frame; tests call it explicitly.

## Consequences

- Timed rules are deterministic and testable.
- Hosts must remember to tick; `RoundRunner` does it for agents.
