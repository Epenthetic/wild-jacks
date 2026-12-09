# 0015. Hand displays are public Core state

- **Status:** Accepted (mechanic is a draft; limits undecided)
- **Date:** 2026-12-09

## Context

The author wants a bluffing mechanic where players choose how their hand is displayed, visible to everyone (including the player). In online play every client must agree on each player's display.

## Decision

Each seat has a `HandDisplay` (`Standard`, `Stacked`, `Split` with a stack count) changed by the `SetHandDisplay` action and announced publicly with `HandDisplayChanged`. Gated by `GameOptions.HandDisplaysEnabled`, with an optional per-round limit (`HandDisplayChangesPerRound`, unlimited for now). The automatic "overflow" look for very large hands is a presentation concern, not Core state.

## Consequences

- The UI renders every hand, including the player's own, from Core's display state, which makes the built-in downside (you only see what you show) automatic.
- Limits can be added through options once the author decides them.
