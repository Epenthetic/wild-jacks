# 0005. Deterministic randomness

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

Bugs in card games are hard to reproduce without the exact deck order.

## Decision

All randomness (shuffles, first dealer) comes from an injected `System.Random`. `Round.FromLayout` builds exact layouts for tests, tutorials and replays.

## Consequences

- A seed reproduces a whole game.
- Tests can script exact hands and draw piles.
