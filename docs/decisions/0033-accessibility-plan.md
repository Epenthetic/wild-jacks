# 0033. Accessibility plan

- **Status:** Accepted, in progress: portrait (ADR 0041); text size, four-color deck, turn marker and vibration (ADR 0042); controller navigation (ADR 0043); high-contrast cards (ADR 0047); screen reader (ADR 0048); card color modes for color vision deficiencies, replacing the four-color switch (ADR 0063). Still to do: screen readers on phones (Godot 4.8).
- **Date:** 2026-12-09

## Context

The author wants accessibility features planned now and built later: text size, colorblind options, rumble, and tactile (haptic) support for controllers (XInput) and mobile devices. The current UI is mouse-first, hard-codes font sizes per call and uses red/black suits, so some choices made now would make these features harder later.

## Decision

Plan these as roadmap step 11. Each becomes a `PlayerSettings` value (ADR 0030), not a `GameOptions` value, because none of them change the rules.

- **Text size:** a UI scale setting (for example 100-200%). Route every font size through one helper in `Ui` (today sizes are literals in each call), and use Godot's content scale for the overall layout. Check that the table still fits at the largest size; the seat row already wraps.
- **Colorblind options:** suits must never be told apart by color alone. Suit shapes already differ; add an optional four-color deck, a high-contrast card face, and patterns or icons wherever color carries meaning (current player, warnings, selected cards, assisted hints).
- **Controller support:** full navigation without a mouse: focus order through the hand, pile, draw pile and action buttons; reorder with shoulder buttons; on-screen button prompts. `Ui.StyleCard` sets `FocusMode = None` today, which must change, and focus must get a clear visible style.
- **Rumble and haptics:** short, distinct patterns for events (being attacked, your turn, a Lock, being called out) through `Input.StartJoyVibration` on controllers (XInput on Windows) and `Input.VibrateHandheld` on mobile. Use a strength setting with off as an option. Drive it from the same log-event mapping as the animations (`TableScreen.Animate`, ADR 0031), so the feedback matches what is drawn.
- **Portrait play** on phones for 2-4 players (ADR 0035).
- **Related, to consider:** reduced motion (animation Off exists), screen-reader announcements of the table log, longer or no time limits for players who need them (within what the rules allow), and larger touch targets on mobile.

## Consequences

- New UI code should take font sizes from the shared helper, give meaning by more than color, and leave controls focusable.
- Mobile and controller work depends on the target-platform decision, which is still open.
