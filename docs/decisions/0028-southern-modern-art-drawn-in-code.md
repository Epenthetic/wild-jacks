# 0028. Clean, modern, Southern art, drawn in code

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

The table used placeholder styling. The author chose the art direction: clean and modern, with a Southern (USA) style. The Wild Jack is a burly, good-looking cowboy with an oversized mustache. There are no art assets yet.

## Decision

- **Palette and materials:** walnut planks around a denim-teal felt table edged in rope; saddle-leather buttons with cream text; brass for highlights (current player, selection, prompts). Headings and card indices use a slab serif (Rockwell where installed, with fallbacks).
- **Cards:** cream faces with flat vector suits, corner indices top-left and (upside down) bottom-right. Every Jack shows the Wild Jack: wide-brim hat, handlebar mustache, denim shirt, and a bandana in the suit's color. Queens and Kings are bold letters for now. Card backs are denim with rope stitching and a horseshoe.
- **Jokers** (author's choice): the Adult Joker is a stallion (dark bay, long black mane, white blaze, red bridle); the Baby Joker is a pony (chestnut, fluffy flaxen mane, white star), drawn smaller and lower in the frame.
- **Drawn in code:** `Art` (palette, fonts, shapes, portraits), `CardArt` (one card at any size), `WoodBackdrop` and `Ui.CreateTheme()`. No image files, so cards stay sharp at every size, and painted assets can later replace any single piece without changing the layout.
- **Review tools:** `--card-sheet=path` renders every card design at hand and pile size; `--setup-shot=path` captures the setup screen.

## Consequences

- Placeholder text styling is gone; screens inherit one theme from `Main`.
- Animation is still to do.
