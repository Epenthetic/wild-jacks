# 0048. Screen reader support

- **Status:** Accepted
- **Date:** 2026-12-15

## Context

Screen readers were the last open item in the accessibility plan (ADR 0033). Godot 4.7 exposes the UI to screen readers through AccessKit: each `Control` has an accessibility name, a description and a live-region mode. Buttons and labels read their own text. The cards are drawn in code, though (`CardArt`), so a card button had no text and no name. Many labels also use symbols ("J♠", "↻", "Ⓐ") that screen readers read badly or not at all.

## Decision

- **Cards have names.** `Ui.StyleCard` names every card button with `CardText.Spoken` ("Jack of Spades", or "Joker", because both Jokers play the same). A face-down card is named "Face-down card", and the draw pile is named "Draw pile". A selected card's description gives its play-order number.
- **Symbols are reworded.** `CardText.Speakable` (in Core, with tests) turns short card labels and suit symbols into words. `Ui.Spoken` also turns controller glyphs into letters and drops decorative arrows and icons. `Ui.Label`, `Ui.Button` and `Ui.SetText` set the spoken name only when the text needs rewording; otherwise Godot reads the text itself.
- **Table events are announced.** An invisible live region (`_announcer`, polite) says each new table log line, and says when the turn situation changes. The turn line itself isn't live, because its countdowns change every frame. Refused moves (`_status`) are assertive, and the coach text in the practice round is polite.
- **Nothing to switch on.** Godot turns on its accessibility support when a screen reader is running, so this adds no player setting.

## Consequences

- New UI code names any control whose text is mostly symbols. Use `Named` in `TableScreen`, or set `AccessibilityName`. Labels with changing card text go through `Ui.SetText`.
- In Godot 4.7, screen readers work on Windows, macOS and Linux only. Android (TalkBack) and iOS (VoiceOver) support is in the Godot 4.8 development snapshots, so phones, the first platforms (ADR 0035), get it when the project moves to 4.8. The names and announcements need no changes for that, but check them on a phone then.
- It hasn't been tried with a real screen reader (NVDA, Narrator) yet. The smoke test only shows that nothing breaks.
