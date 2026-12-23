# 0043. Controller and keyboard navigation

- **Status:** Accepted, amended by [0058](0058-in-match-menu.md) (Start opens or closes the in-match menu, closing the phone drawer first if it's open; B or Esc opens the menu when nothing else is open)
- **Date:** 2026-12-12

## Context

ADR 0033 asks for full play without a mouse: focus through the hand, pile and buttons, shoulder buttons to reorder, and on-screen prompts. Buttons and cards were created with `FocusMode = None`, and focus had no visible style.

## Decision

- **Everything focusable:** `Ui.Button` and `Ui.StyleCard` controls take focus, so Godot's built-in UI navigation (D-pad, left stick, arrow keys) moves between them.
- **Controller mode** (`Controller.cs`): the last input decides it. A controller or key press turns it on; a mouse click or touch turns it off. Only in controller mode does focus show: a light outline on buttons, and on cards a lift plus an outline outside the brass selection ring. Pointer and touch play look as before.
- **Accept and cancel:** Godot's default `ui_accept` and `ui_cancel` have no controller buttons, so A and B are added at startup (`Controller.MapButtons`).
- **Table buttons:**
  - A: select a card or press a button
  - X: play the selected cards
  - Y: draw, end turn or accept an attack (whichever is available)
  - LB / RB: move the selected card
  - Back: sort the hand
  - Start: open or close the phone drawer
  - B: close the drawer or cancel a suit call

  On menus, B goes back. A hint line on the table lists the buttons, shown only in controller mode.
- **Focus survives refreshes:** when the hand is rebuilt, focus stays on the same card (or the same position if it was played). If the focused control disappears, focus returns to the hand, then the first usable button. Opening the drawer moves focus to its Close button; closing it returns focus to the hand.
- **Checks:** `--pad-check` drives simulated controller input: it switches mode, moves focus, selects with A and moves with RB, checking each step. `--pad` previews controller focus without a controller.

## Consequences

- New buttons must stay focusable (`Ui.Button` does this) and work without hover.
- Focus can still move behind the open phone drawer with the D-pad; Start or B closes it.
- Not yet tried with a physical controller. Button prompts use generic Xbox-style names.
