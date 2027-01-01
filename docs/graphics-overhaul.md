# Graphics overhaul: direction

> **Roadmap item 12, needed for v1** ([ADR 0054](decisions/0054-game-name-and-the-v1-bar.md)). In progress: see the [plan](graphics-overhaul-plan.md) for what is built.
>
> **Scope:** how things are drawn, shaded, lit and animated. Gameplay, rules, Core state, the play layer and the accessibility settings don't change.

The author's verdict (2026-12-22): the current look is lackluster. **The style stays** and gets a much better finish. That style is the clean, modern Southern style of [ADR 0028](decisions/0028-southern-modern-art-drawn-in-code.md):
- a walnut plank backdrop around the playing table, now a walnut tabletop instead of denim-teal felt edged in rope ([ADR 0067](decisions/0067-walnut-playing-table.md));
- saddle-leather buttons with cream text and brass highlights;
- the slab-serif type;
- cream card faces;
- the animal court cards and the two horse Jokers;
- the cowboy mascot Wild Jack.

This guide describes the finish. It began as a general brief the author supplied and was adapted to the game's existing decisions.

## Public wording

The repository is public. In every tracked file, commit message, code comment and decision record, describe the look in plain terms such as "warm sunlit tabletop" or "laminated cardstock". Never name or compare with third-party games, brands or trademarked assets.

## What stays fixed

- **Style and materials (ADR 0028, 0067):** walnut, rope (on the card backs), leather, brass, cream, slab serif, the court-card characters and the mascot; the table is walnut, no longer felt. Colors may be lightened, warmed and given more depth; the materials and palette families stay the same.
- **Drawn in code:** cards and table art stay vector shapes drawn in code (`Art`, `CardArt`, `MascotArt`, `WoodBackdrop`, `TableSurface`, `Ui.CreateTheme()`). They're sharp at every size. Shaders for lighting and texture are a new tool for this overhaul, and adopting them needs a decision record when the work starts. Image files stay out unless a later decision allows them.
- **UI built in code ([ADR 0023](decisions/0023-play-layer-and-code-built-ui.md)):** restyle through the shared `Theme` (`Ui.CreateTheme()`) and the `Ui` helpers. ADR 0023 left room to move screens into `.tscn` scenes later; doing that needs its own decision record.
- **Animation is a cosmetic layer ([ADR 0031](decisions/0031-table-animation-as-a-cosmetic-layer.md)).** New motion, including the hover lift and glow, lives in `TableFx` and Godot tweens (`CreateTween`), never delays an action, and follows the player's animation setting (Off, Normal, Fast).
- **Accessibility always wins ([ADR 0033](decisions/0033-accessibility-plan.md), [0042](decisions/0042-accessibility-settings.md), [0047](decisions/0047-high-contrast-cards.md), [0048](decisions/0048-screen-reader-support.md), [0063](decisions/0063-card-color-modes-for-color-vision.md)).** The guide styles the standard look only:
  - the card color modes and high-contrast cards (pure white, 7:1 suit contrast) override it;
  - text sizes still go through `Ui.FontSize`;
  - controls stay focusable and named;
  - the turn marker stays at least as clear as it is now.
- **The deck:** 52 cards plus the Adult and Baby Jokers.

## Pass 1: table, theme and lighting

- **Wood:** the walnut planks read warmer and lighter, as if sunlit, not dark. Add:
  - subtle horizontal grain;
  - faint bevel lines between planks;
  - a gentle matte sheen.

  Avoid harsh contrast and heavy vignettes.
- **The table:** the author chose a round walnut table in place of the felt and rope (2026-12-31, [ADR 0067](decisions/0067-walnut-playing-table.md)): a lit rim, grain, a matte wash and a soft shadow, so the table sits on the backdrop rather than flat on it.
- **Light:** a soft, warm wash from the top-left across the whole table, so the wood and cards share one light.
- **Trim:** an optional low-contrast Southern pattern along the table edges (stitched leather, branding-iron or tooled-leather motifs) at about 15–20% opacity. It must never compete with the cards.
- **UI:** buttons, score badges and turn indicators get:
  - rounded pill shapes;
  - a slightly darker bottom edge for a pressed-leather bevel;
  - crisp cream text with a soft drop shadow;
  - bright brass highlights for the active state.

## Pass 2: cards and motion

- **Card faces:**
  - generous rounded corners;
  - a thin inner rim so the cream face looks like thick laminated cardstock;
  - suits that stay bright and clean;
  - crisper court-card portraits with simple two-tone shading.
- **Card backs:** keep the denim back with rope stitching and a horseshoe ([ADR 0028](decisions/0028-southern-modern-art-drawn-in-code.md)), redrawn in code as a clean, symmetrical design with brass and leather accents.
- **Shadows and lift:** every card resting on the table casts a soft, slightly offset, warm dark-brown shadow (about `#28140A` at 25–30% opacity), never pure black. On hover or drag, the card scales up slightly (about 1.08×) and its shadow moves further out and softens, so it lifts off the table.
- **Motion,** for dealing, snapping into the hand fan and tossing onto the pile:
  - snappy and slightly bouncy, using back-out easing;
  - a small random rotation on the pile, about ±4°;
  - an optional soft glow pulse around the active player or playable cards.

  All of it follows the animation setting.

## Checks

- **Contrast:** the table and trim stay lower in saturation and contrast than the card faces, so the board reads at a glance on a phone.
- **Review renders:** compare renders before and after each pass (`--card-sheet`, `--setup-shot`, `--fx-sheet`, table screenshots), each with and without `--high-contrast` and with and without `--phone`. These runs open a window, so they need the author's OK at that moment; agents run headless only ([development-process.md](development-process.md)).
- **Performance:** keep frame rate on the author's Android phone; any shader is measured there before it's kept.
