# 0016. Sneak cards are undone from a snapshot

- **Status:** Accepted (window and penalties are engine choices awaiting the author)
- **Date:** 2026-12-09

## Context

The author added sneak cards for an experienced-player mode: an invalid card hidden mid-stack, which anyone can challenge. A caught sneak must be taken back completely, including power effects, skipped turns, going out and the cooldown. Undoing each effect by hand would spread sneak logic through every concern file.

## Decision

- Sneak cards are off unless `GameOptions.SneakCardsAllowed` is set; standard and casual games never allow them.
- `Round.Sneak.cs` splits a stack into real cards and sneak cards. Only real cards have effects.
- Before a sneak play, the round captures a `Snapshot` of its mutable state. A caught sneak restores it, then applies the penalty and moves the turn on. The event log is never rewound: `SneakCaught` follows the undone play.
- The latest play stays challengeable until another action closes the window (`ClosesChallengeWindow`). Arranging a hand or changing its display doesn't close it. Restoring keeps a player's hand order and any display choice made during the window.
- `Challenge` is an out-of-turn action, allowed during the cooldown.

## Consequences

- New mutable state in `Round` must be added to `Snapshot`, or a caught sneak won't undo it. Keep the snapshot next to the challenge code so this is easy to check.
- Window length, penalties and sneak cards per stack are options or isolated checks, so the author's answers slot in.
- What other players can see of a stack (needed for sneaks to work in the UI) is still open, and is a presentation concern (ADR 0011).
