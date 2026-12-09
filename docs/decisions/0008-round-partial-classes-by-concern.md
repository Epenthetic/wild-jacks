# 0008. Split Round into partial classes by concern

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

The author wants modular components that can change on demand. One large Round class was becoming hard to navigate.

## Decision

`Round` is a partial class under `Rules/Round/`: `Round.cs` (state, Apply, Tick, helpers), `Turns`, `Attacks`, `Limits`, `Announcements`, `Ending`, `Hand`. New rules go in the file for their concern, or a new partial file.

## Consequences

- Changes stay local to a concern while sharing state safely.
- If concerns need to be swapped wholesale later (rule variants), extract them behind interfaces then.
