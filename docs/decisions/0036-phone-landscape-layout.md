# 0036. Phone landscape layout

- **Status:** Accepted, amended by [0058](0058-in-match-menu.md) (Leave game is no longer in the drawer: it is in the in-match menu, opened from the drawer header, and asks first), amended by [0062](0062-phone-menus-text-size-orientation-first-launch.md) ("the menu screens already fit the phone canvas" no longer holds: phone menus draw at a fixed menu scale, use the width and scroll)
- **Date:** 2026-12-10

## Context

ADR 0035 makes phones the primary platform, landscape first. The table was designed for a 1440x900 desktop canvas. On a phone, the `canvas_items` stretch with `expand` scales that canvas to the screen's height, so text and buttons become a few millimetres tall and the side panel squeezes the felt. Touch also has no hover, so nothing important can live only in tooltips or hover effects.

## Decision

- **Phone detection** (`Device.cs`): a phone is a mobile device whose screen's short side is under 4.2 inches (tablets keep the desktop layout). The `--phone` dev flag previews the phone layout on a desktop in a 19.5:9 window.
- **Smaller logical canvas on phones:** 1280x600 instead of 1440x900, so everything draws about 1.5 times larger. At that scale about 60 logical pixels is a fingertip (roughly 7 mm), so phone buttons have a minimum height of 58.
- **Compact table** (`TableScreen` with `Device.Phone`), arranged for two thumbs:
  - Seats as two-line chips across the top (name, then life and cards), with a "More" button at the right.
  - Announcement buttons and call-outs on the left, turn actions and the "with play" toggles on the right, and the draw pile, pile and table info in the middle. The info shows the latest play in one line.
  - The hand along the bottom with larger cards.
  - The plays list (with Inspect and Challenge), the table log, the hand tools (display, move, sort) and Leave game move into a drawer opened from "More". Tapping outside closes it. "More" shows a dot when a challenge can be made.
- **Overlapping hand** (both layouts): when cards don't fit side by side they overlap, always leaving a tappable strip that shows the card's corner. Past that, the hand scrolls.
- The menu screens already fit the phone canvas, so they are unchanged.
- The desktop layout is unchanged.

## Consequences

- One `TableScreen` holds both layouts. The controls are created once and only arranged differently, so refresh, animation and game logic stay shared.
- Desktop testing covers the phone layout via `--phone` (screenshots, smoke test). It hasn't been checked on a real phone yet; that needs an Android export (ADR 0035).
- Portrait for 2-4 players followed in ADR 0041. The first playtest added menu scaling, larger dropdowns, safe-area insets and card-only seats (ADR 0038).
