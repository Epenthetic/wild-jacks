# Graphics overhaul: plan

> **Status: draft for the author's review.** No game code changes until the author approves this plan and settles the decisions in section 7. The facts come from `main` at `993994d`. The direction (what stays, what improves) is in [graphics-overhaul.md](graphics-overhaul.md); this document is the order of work. Accepted decisions become decision records.

## 1. Goals and non-goals

**Goals:**
- Make the table, the cards, the buttons and the motion look finished and inviting, keeping the Southern style of [ADR 0028](decisions/0028-southern-modern-art-drawn-in-code.md). This is roadmap item 12, needed for v1 ([ADR 0054](decisions/0054-game-name-and-the-v1-bar.md)).
- Ship it one pass at a time, each tested by the author on their phone.

**Non-goals:**
- No rules, Core or play-layer changes. Seats, hand and pile keep their places (ADR 0036, 0038, 0041). Card sizes and spacing may change, for example bigger hand cards and less empty felt (author, 2026-12-23).
- No new characters, and no image files. Moving screens to `.tscn` scenes isn't part of this plan.
- Sound and music are roadmap item 13, a separate plan.

## 2. What exists today

Everything on screen is vector shapes drawn in code every time it redraws. Nothing is cached:
- **Drawing:** `_Draw` with polygons, circles and lines, plus `StyleBoxFlat` panels.
- **Not used yet:** shaders, materials, textures, lights and off-screen viewports. The one texture is the checkbox icon.
- **Drawers:**

  | Drawer | What it draws |
  |---|---|
  | `Art` | palette, shapes, suits, portraits |
  | `CardArt` | one card: face, high-contrast face or back |
  | `MascotArt` | the mascot |
  | `WoodBackdrop` | the vertical walnut planks behind every screen |
  | `Ui` | the theme, panels and felt |
  | `TableFx` | card flights, banners, the pile shake |

**Motion:** card flights (cubic ease-out, no arc or rotation), banners, the pile shake and a flip-in for new hand cards. The animation setting (Off, Fast 0.18 s, Normal 0.35 s) controls all of them. The hover and selection lift is drawn instantly inside `CardArt`, so it isn't animated and ignores the setting.

**Testing:** CI's only Godot runs are headless (smoke tests and exports), so it never checks pixels. Every render tool (`--card-sheet`, `--setup-shot`, `--fx-sheet`, `--screenshot`) opens a window. No test covers `game/` code.

**Known unknowns:**
- no frame-rate data exists, and the author's phone model isn't recorded;
- which slab font a phone actually shows is unknown, since no font is bundled and Rockwell is a desktop font that phones likely lack (not checked);
- whether polygon edges look jagged on the phone is unchecked; the project sets no 2D anti-aliasing, and Godot's default is off (not checked).

| Gap | Where | Needed for |
|---|---|---|
| Shaders (wood sheen, felt weave, shared light) | `WoodBackdrop`, the felt panel | Pass 1 |
| One light direction shared by all drawers | a constant in `Art` | Passes 1 and 3 |
| Felt with falloff, rope with twist and shadow | a drawn control replacing `Ui.FeltOf`'s flat panel | Pass 1 |
| Pill buttons, bottom bevel, text shadow | `Ui.CreateTheme`, `Ui.Box` | Pass 2 |
| Warm, lift-dependent card shadow; inner rim; shaded portraits | `CardArt`, `Art` | Pass 3 |
| Animated hover/drag lift; pile toss rotation; snap; glow | `TableFx`, `CardArt` | Pass 4 |
| Frame-time measurement | new, see step 0a | every pass |
| Captures without a window on the author's main screen | new, see step 0b | every pass |

## 3. Approach

- **Keep drawing in code;** it stays sharp at every size. Add a shader only where shapes can't reach (soft light, fine texture), only after the spike in step 0c, and only with a decision record.
- **Don't cache cards as images** unless the measurements in step 0a show the card drawing is the cost. A cache would have to cover every size, both faces, the four-color deck and every selection state, and would blur under the phone menu scaling of up to 2.2×.
- **Light:** one direction, from the top-left, defined in `Art`. The wood, felt, button bevels and card shadows all read it, so the table looks lit by one source.
- **Accessibility:** the high-contrast face stays flat and white, with no shading or texture on it. Every new effect is off when animation is Off. Nothing new becomes the only cue for anything; the "▶" turn marker and the existing text stay.

## 4. Build plan

Each step gets its own branch, review and PR, and a pass ships as its own release candidate once the author approves it on their phone.

| Step | What | Done when |
|---|---|---|
| 0a | **Frame-time readout:** an opt-in "Show frame rate" toggle in Settings (decision D4). It shows frames per second and the slowest frame of the last few seconds, and is off by default and never saved on by mistake. | The author reads the numbers on the current build on their phone: desktop, phone landscape and phone portrait tables, mid-game. They become the baseline. |
| 0b | **Capture spike:** can the render tools save images without a window on the author's main screen (a second monitor, an off-screen window position, or a headless display driver)? Throwaway, tools only. | Either a capture method the author accepts (decision D5) works, or the answer is "no", and every capture then waits for the author. |
| 0c | **Shader spike:** one canvas shader on the wood backdrop (a soft light wash), behind a debug-only flag. | Its frame cost on the phone is measured against 0a. A decision record allows or rejects shaders (D2). |
| 0d | **"Before" renders** of every screen and both card faces, with the author's OK at that moment. | Images stored for side-by-side review; not committed. |
| 1 | **Table and light:** lighter, warmer walnut with horizontal grain, plank bevels and a matte sheen; felt with a soft weave and falloff; twisted rope with a shadow; the shared light; optional faint trim. | The before and after renders are approved by the author. The frame rate stays within the agreed margin of the 0a baseline (D6). rc shipped and tested on the phone. |
| 1b | **Scale and spacing:** bigger hand cards and pile where the felt has room, less empty felt between the seats and the pile, and a setup panel sized for the screen. Positions stay as they are. | The hand keeps a tappable strip per card (ADR 0036); touch targets stay at least 58 px on phones; portrait and landscape both fit at 130% text size; the author approves the renders. Ships with Pass 1 or as its own rc (D10). |
| 2 | **Buttons and menus:** pill shapes, a darker bottom edge, cream text with a soft shadow, brass for the active state; the same for the seat panels, badges and turn indicator. | Touch targets stay at least 58 px on phones; focus rings and disabled states still clear; the text-size settings (100–130%) still fit. rc tested. |
| 3 | **Cards:** warm offset shadows that grow with lift; a thin inner rim; crisper suits and indices; two-tone shading on the portraits and Jokers; the denim, rope and horseshoe back redrawn more cleanly. | Both faces approved on the card sheet, including the four-color deck and high contrast. Hand overlap strips unchanged. Frame rate within margin. rc tested. |
| 4 | **Motion:** the hover, focus and drag lift becomes a short tween (about 1.08×) with the shadow growing; flights get a slight back-out snap; pile tosses get a small random tilt (about ±4°); an optional soft glow on the current seat (D7). | Off disables all of it; Fast and Normal scale it. No action waits for an effect (ADR 0031). Works without hover on touch. rc tested. |
| 5 | **Fonts and edges, if the earlier steps show the need:** bundle an openly licensed slab font so phones match desktop (D3), and decide on 2D anti-aliasing (D8). | The phone shows the same face as desktop; edges are clean; frame rate within margin. |

Code steps go to the features or fixes role ([development-process.md](development-process.md)). Each step's documentation, decision record and changelog line go to the docs gate; anything new that reaches the build (a font file, a shader) goes to the security gate as well. Before-and-after captures, and every run that opens a window, wait for the author's OK at that moment.

## 5. Risks

| Risk | Mitigation |
|---|---|
| Shaders or extra polygons may cost frame rate on the phone; how Godot's shaders behave on phone GPUs is not checked | Baseline first (0a), the spike before adoption (0c), a margin check in every pass |
| Card shadows that grow get clipped by the hand's scroll area | Pass 3 measures the clip and keeps the shadow inside the card's control, or turns clipping off there |
| The animated lift changes the hand's overlap or the focus outline | The lift moves the drawing, never the button, so layout and touch areas stay put |
| A glow on "playable cards" would hint at moves in games without assisted mode | Glow only on the current seat; a playable-card glow only in assisted mode (D7) |
| Every review needs the author at the screen | Step 0b, batching captures into one sitting per pass |
| Fonts differ between desktop and phone | Step 5, decision D3 |

## 6. Accessibility checklist for every pass

- The high-contrast face is unchanged and white, and is checked with `--card-sheet --high-contrast`.
- The four-color deck still colors only the suits, through `Art.SuitColor`.
- Font sizes still go through `Ui.FontSize`, and the 130% text size still fits.
- Focus visuals show only in controller mode. Everything stays focusable, and symbol-only controls stay named.
- Animation Off means no new motion at all.
- No information is shown only on hover or only by color.

## 7. Decisions for the author

| ID | Decision | Recommendation |
|---|---|---|
| D1 | Pass order | Recommended (D1): table and light first (largest area on screen), then buttons, cards, motion. |
| D2 | Allow shaders | Recommended (D2): yes, each one measured on the phone against the baseline, recorded in a decision record after step 0c. |
| D3 | Bundle a slab font | Recommended (D3): yes, an openly licensed slab font (Rockwell is a commercial font, not checked, so it isn't bundled); reviewed by the security gate as a new asset. |
| D4 | A "Show frame rate" toggle in Settings | Recommended (D4): yes, off by default, so the author can measure on the phone without a special build. |
| D5 | How "before and after" captures are taken | Recommended (D5): whatever step 0b proves works without covering the author's main screen; until then, only with the author's OK in the moment. |
| D6 | The frame-rate margin each pass must keep | Recommended (D6): at least 60 frames per second on the table screen on the author's phone, and no more than 10% below the step 0a baseline. |
| D7 | Glow pulse | Recommended (D7): on the current seat only; a playable-card glow only in assisted mode. |
| D8 | 2D anti-aliasing | Recommended (D8): decide in step 5, after seeing the phone renders. |
| D9 | The author's phone model | Author (2026-12-23): a 2021 Pixel "Pro", most likely the Pixel 6 Pro, whose screen runs at up to 120 Hz (not checked; to confirm under About phone). |
| D10 | Releases | Recommended (D10): one release candidate per pass. |

## 8. Doc corrections found

- [graphics-overhaul.md](graphics-overhaul.md) puts the hover lift in `TableFx`. Today it's drawn inside `CardArt`; step 4 decides where the animated lift lives and updates the guide.
- Planks and their grain lines run vertically today (`WoodBackdrop`); the guide's "subtle horizontal grain" needs either horizontal planks or grain across them, which Pass 1 decides.
