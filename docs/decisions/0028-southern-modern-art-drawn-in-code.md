# 0028. Clean, modern, Southern art, drawn in code

- **Status:** Accepted (amended by [0067](0067-walnut-playing-table.md): the playing surface is a walnut tabletop; the felt and rope are gone from the table, the card backs are unchanged)
- **Date:** 2026-12-09

## Context

The table used placeholder styling. The author chose the art direction: clean and modern, with a Southern (USA) style. The Wild Jack is a burly, good-looking cowboy with an oversized mustache. There are no art assets yet.

## Decision

- **Palette and materials:** walnut planks around a denim-teal felt table edged in rope; saddle-leather buttons with cream text; brass for highlights (current player, selection, prompts). Headings and card indices use a slab serif (Rockwell where installed, with fallbacks).
- **Cards:** cream faces with flat vector suits, corner indices top-left and (upside down) bottom-right. Court cards are friendly animals in royal or Western dress, colored by suit (author's direction): the Jack is the cowboy (a donkey at first, archived by [ADR 0032](0032-cowboy-jacks-mascot-and-working-title.md)), the Queen a cow with a tiara and pearls, the King a pig with a jewelled crown and ermine collar. Card backs are denim with rope stitching and a horseshoe.
- **The Wild Jack** (wide-brim hat, handlebar mustache, denim shirt) is the game's mascot (`MascotArt`), on the title and other menu screens (ADR 0032).
- **Jokers** (author's choice): the Adult Joker is a stallion (dark bay, long black mane, white blaze, red bridle); the Baby Joker is a pony (chestnut, fluffy flaxen mane, white star), drawn smaller and lower in the frame.
- **Drawn in code:** `Art` (palette, fonts, shapes, portraits), `CardArt` (one card at any size), `WoodBackdrop` and `Ui.CreateTheme()`. No image files, so cards stay sharp at every size, and painted assets can later replace any single piece without changing the layout.
- **Review tools:** `--card-sheet=path` renders every card design at hand and pile size; `--setup-shot=path` captures the setup screen.

## Consequences

- Placeholder text styling is gone; screens inherit one theme from `Main`.
- Animation is still to do.
