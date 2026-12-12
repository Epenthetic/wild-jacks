# 0003. Keep the game rules private in a gitignored RULES.md

- **Status:** Superseded by 0045
- **Date:** 2026-12-09

## Context

The author doesn't want the rules published until the game is finished or they say otherwise.

## Decision

The full rules live in `RULES.md` at the repo root, listed in `.gitignore`. Tracked files (code comments, docs, commits, PRs) refer to rules by name or section only, never by content. Author clarifications are appended word for word to RULES.md appendices; unclear points go in its Open questions section.

## Consequences

- Fresh clones (cloud sessions, CI) don't have the rules; agents must ask the author rather than guess.
- The author must back up RULES.md separately.
- Code inevitably encodes rules; keep comments short and factual.
