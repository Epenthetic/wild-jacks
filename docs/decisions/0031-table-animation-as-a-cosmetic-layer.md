# 0031. Table animation as a cosmetic layer

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

The table redrew instantly from each `TableView`, so plays were easy to miss. Roadmap step 7 listed animation as the last piece of the first playable table. The engine and `LocalTable` are time-driven and shared with the smoke test and agents, so animation must not change when actions happen.

## Decision

- `TableFx` (`game/scripts/TableFx.cs`) is a mouse-transparent layer over the table with three effects: `Fly` (a card moving between two rectangles), `Banner` (a word that pops, wobbles and fades) and `Shake`.
- `TableScreen.ScanForEffects` reads new events from `Round.Log` each frame, before the table refreshes, and maps them to effects: deals from the dealer's left, the starting card onto the pile, draws (card backs only), plays (faces only where the view shows them), announcements and the end of a round.
- The game state is already final when an effect starts; effects never delay actions. The pile keeps its previous card until flying cards land, and the human's new hand cards stay edge-on until their flight arrives, then turn over by scaling the card art (containers reset their children's scale, so the button itself can't be scaled).
- Effects queue behind each other (`_busyUntil`), so a deal finishes before the first play flies. Target positions are looked up when each effect starts, so effects queued before a layout pass land correctly.
- Speed comes from `PlayerSettings.Animation` (Off, Normal, Fast) and is divided by the table's time scale, so the 20x smoke test exercises the same code quickly.
- Dev review: `--shot-at=a,b,c` saves frames at those seconds; `--fx-sheet=path` shows each effect mid-way.

## Consequences

- Animation can be turned off or changed without touching the engine or tests.
- With animation on, the pile can lag the log by a fraction of a second while cards fly.
- More effects (callouts, sneak catches, reshuffles) only need a new case in `TableScreen.Animate`.
