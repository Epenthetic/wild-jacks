# 0011. Hiding information is the presentation layer's job

- **Status:** Accepted; amended by [0023](0023-play-layer-and-code-built-ui.md)
- **Date:** 2026-12-09

## Context

Core events include private data (drawn cards, hand order), and Core exposes some state that players must notice themselves (a Lock on the pile, who can be called out).

## Decision

Core reports everything; the UI (or a server) filters per viewer. Standard play must not reveal pass-limit counts or hints the rules say players must notice. Assisted-mode reminders come only from `Round.Reminders`, which is empty unless the option is on.

## Consequences

- Agents and tests get full information easily.
- Online play needs a per-player view filter before sending events to clients.
