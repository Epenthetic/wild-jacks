# 0042. First accessibility settings

- **Status:** Accepted, amended by [0062](0062-phone-menus-text-size-orientation-first-launch.md) (Text size now really applies to phone menus, which no longer shrink to fit; on an upright phone the setup logo keeps one size; a first-launch screen offers the text size), amended by [0063](0063-card-color-modes-for-color-vision.md) (a Card colors setting with five modes replaces the four-color deck switch, which stays as its Four-color mode; `--four-color` is now an alias for `--card-colors=four-color`)
- **Date:** 2026-12-12

## Context

ADR 0033 plans text size, colorblind options, rumble and haptics, and controller navigation. With the phone layouts done, the settings that don't need a new input model can be built now. Controller navigation comes later.

## Decision

- **Settings layout:** the Settings screen has two columns, Play and Accessibility (with Updates under it), so it still fits a phone.
- **Text size** (100, 115 or 130%): every font size goes through `Ui.FontSize`, including the theme defaults, popups, the log and the rules text. Changing it rebuilds the theme and the Settings screen.
  - Scaling the whole window (content scale) was tried first and dropped: at 130% the phone table and the desktop side panel ran off screen.
  - Layouts make room for larger text: the desktop table's button rows wrap.
- **Four-color deck** (off by default): diamonds blue and clubs green; hearts stay red and spades black. Face-card art keeps its red or dark tint, so only the pips and indices change. `Art.SuitColor` is the one place suit colors come from.
- **Turn marker:** the current player's seat shows "▶" before the name, so the turn isn't shown by the highlight color alone.
- **Vibration** (Off, Light or Strong; default Light), in `Haptics.cs`. Each event has its own rhythm:
  - your turn: one short tap;
  - an attack on you: two taps;
  - a penalty against you (called out, a wrong callout or challenge, a caught sneak card): one long buzz;
  - a Lock, Slam or Slam reversal: a rising pattern.

  Phones use `Input.VibrateHandheld` (the Android preset now asks for the vibrate permission); connected controllers use `Input.StartJoyVibration`. It runs from the same log scan as the animations, and also when animation is off.
- **Dev previews:** `--text-scale=130` and `--four-color` show those settings without saving them.

## Consequences

- New UI code must take font sizes from `Ui.FontSize` and leave room for 130% text.
- Still to do from ADR 0033: screen-reader output. Controller navigation followed in ADR 0043, high-contrast cards in ADR 0047.
- Vibration hasn't been felt on a real phone or controller yet.
