# 0009. Computer players behind IAgent

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

The game needs computer opponents of varying skill, plus AI-vs-AI simulation for testing and balancing.

## Decision

Agents implement `IAgent` with `ChooseAction` (their own move) and `React` (out-of-turn announcements and callouts). They use the same actions as humans and only public `Round` queries. `SimpleAgent` is the baseline, with an attentiveness setting. `RoundRunner` drives a round with agents, ticking the clock when needed.

## Consequences

- New opponents are drop-in classes.
- Simulations double as fuzz tests: any illegal agent action throws.
