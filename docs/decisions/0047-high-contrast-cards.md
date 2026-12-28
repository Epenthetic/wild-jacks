# 0047. High-contrast cards

- **Status:** Accepted; see [0063](0063-card-color-modes-for-color-vision.md): every card color mode has a high-contrast variant, also at least 7:1 on white
- **Date:** 2026-12-13

## Context

ADR 0033 plans a high-contrast card face for players with low vision. The standard face uses cream paper, softened suit colors and small indices, and a picture fills most of each Jack, Queen and King.

## Decision

- **A separate face, off by default:** Settings > Accessibility > High-contrast cards. `CardArt` draws it wherever a card face appears, so the hand, pile, last plays and animations all follow.
- **One large index on the left edge,** rank over suit. Hand cards overlap from the right, so that edge always shows. There is no upside-down index, which leaves room for the large one.
- **Pure white with a black border.** Suit colors have a contrast of at least 7:1 on white. It combines with the four-color deck, whose blue and green get darker versions.
- **Characters stay,** smaller, in the lower right corner, so the cards keep their identity.
- **Jokers** are spelled down the edge. They aren't labeled Adult or Baby (the author's call): they play the same, and the horse shows which is which.
- **A thicker ring** marks selected cards.
- **Play-order numbers** on selected cards moved to the lower left corner of both faces, and are larger. Stack order matters, and the old spot (top right) was hidden whenever hand cards overlapped.
- **Settings shows four sample cards** that change with both card settings.
- **Checkboxes** have a light outline for everyone: the built-in unchecked box was nearly invisible on the dark panels.

## Consequences

- A new card design has to be drawn for both faces. Check both with `--card-sheet`, adding `--high-contrast`.
- Only cards change. The table, buttons and labels keep their colors.
- It hasn't been tried by someone with low vision yet.
