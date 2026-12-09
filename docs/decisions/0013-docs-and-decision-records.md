# 0013. Documentation structure and freshness

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

Agentic development depends on accurate guides; stale docs mislead future sessions.

## Decision

`docs/` holds `architecture.md`, `tech-stack.md`, `game-loop-state.md` and `decisions/` (one numbered record per decision, never rewritten; superseded records are marked and linked). Project skills live in `.claude/skills/`. Any change that makes a decision or alters architecture, stack or the game loop updates the affected docs in the same commit.

## Consequences

- Small, regular doc updates are part of every change.
- CLAUDE.md stays short and points here.
