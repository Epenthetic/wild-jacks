# 0024. A tactical agent is the default opponent

- **Status:** Accepted, amended by [0025](0025-tactical-agent-tuned-by-measurement.md) and [0061](0061-tactical-agent-plays-seven-eight-nine-mixes.md)
- **Date:** 2026-12-09

## Context

In the first playtest, `SimpleAgent` opponents played the first legal card they found. They set up Locks for the next player, and they fired every attack at whoever sat next, which felt like targeting the human. The author also found the bots too fast to follow.

## Decision

- New `TacticalAgent` (behind `IAgent`, ADR 0009). It scores every legal single and stack it could play:
  - takes a Lock when it can, and avoids setting one up for the next player unless it holds the missing cards;
  - saves attack cards unless the target is close to going out;
  - keeps wilds, sheds high cards, and leaves a suit it can follow;
  - draws (then passes) rather than hand someone a Lock.
  It reacts (Lock calls, callouts, challenges) through `SimpleAgent` with a set attentiveness.
- `LocalTable` uses `TacticalAgent` by default. `SimpleAgent` stays as the baseline for tests and simulations.
- `Round.TopRunLength` exposes the run of same-number cards on top of the pile. Agents use it instead of rebuilding the pile from history, which a reshuffle or a caught sneak would make wrong (a false Lock call is costly).
- The pause between plays is a player setting from `GameOptions.MinTurnReactionDelay` to `MaxTurnReactionDelay`, chosen on the setup screen.

## Consequences

- Agents only use public information: their own hand, the pile, plays and opponents' card counts.
- Scoring weights are easy to tune after more playtests (now a `TacticalTuning` record, ADR 0025).
