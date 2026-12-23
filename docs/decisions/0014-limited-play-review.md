# 0014. Players review only the most recent plays

- **Status:** Accepted (amended by [0059](0059-looking-back-at-the-pile.md): players open the reviewable plays by tapping the pile, and everyone sees who is looking; the limit is unchanged)
- **Date:** 2026-12-09

## Context

Players need a fair chance to spot things they missed (for example a Lock that was covered), but card counting should still matter over a round. "The last turn cycle" is ambiguous once direction reverses.

## Decision

Core keeps the full `PlayHistory` (for replays and agents) and exposes `ReviewablePlays`: the last `GameOptions.ReviewablePlays` plays. The UI must only let players review `ReviewablePlays`, never the full history.

## Consequences

- The review depth is a single option, easy to tune after playtesting.
- Full history stays available for replays, debugging and AI, so the presentation layer must enforce the limit (see 0011).
