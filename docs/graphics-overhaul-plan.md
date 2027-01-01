# Graphics overhaul: plan

> **Status: approved by the author (2026-12-31).** The decisions in section 7 are settled, except anti-aliasing (D8, step 7) and the character roster, picked from sketches in step 3 (D12). The facts come from `main` at `993994d`. The direction (what stays, what improves) is in [graphics-overhaul.md](graphics-overhaul.md); this document is the order of work. Accepted decisions become decision records. **Progress:** step 0a is built (Settings > "Show frame rate", [ADR 0066](decisions/0066-frame-rate-readout.md)) and the author's baseline is recorded (D6). Step 1's walnut tabletop is built in code ([ADR 0067](decisions/0067-walnut-playing-table.md)). Step 2 is built: the author picked seating around the rim (option A) on 2026-12-31, with chairs drawn in code ([ADR 0068](decisions/0068-seats-around-the-rim.md)). After rc19 (2027-01-01) the table has one fixed 1.25:1 tilt in every layout and stands in a simple saloon scene drawn in code, baked with the tabletop and chairs into one texture ([ADR 0069](decisions/0069-fixed-tilt-table-and-baked-saloon.md)); the author's phone check is pending.

## 1. Goals and non-goals

**Goals:**
- Make the table, the cards, the buttons and the motion look finished and inviting, keeping the Southern style of [ADR 0028](decisions/0028-southern-modern-art-drawn-in-code.md). This is roadmap item 12, needed for v1 ([ADR 0054](decisions/0054-game-name-and-the-v1-bar.md)).
- Ship it one pass at a time, each tested by the author on their phone.

**Non-goals:**
- No rules, Core or play-layer changes.
- No image files and no `.tscn` scenes unless a decision record allows them. The author is fine with images or sprites where they give higher fidelity, as long as the art is original and looks good (D11).
- Sound and music are roadmap item 13, a separate plan.

**The author's answers (2026-12-23),** after comparing the game with screenshots of other mobile card games (kept out of the repository):
- **Seats around the table** instead of a row along the top (R1).
- **Character portraits** for every seat: characters that fit the game's theme, with an option to pick your own in the settings (R2).
- **A scene behind the table** instead of a flat fill (R3).
- **A framed center** with the logo pressed into the table (R4); **big pressable call buttons** and round icon buttons (R5); **a prompt pill** saying what you may play (R6).
- **Bigger, bolder cards and hand** than first planned (R7).
- Card sizes and spacing may change.

## 2. What exists today

This section describes the code at `993994d`, when the plan was written. Since then (ADR 0069) the table's static layers, the scene, the tabletop and the chairs (`TableScenery`), are baked into one 2D `SubViewport` texture that is redrawn only when the table's layout changes; everything else below still holds. At `993994d`, everything on screen is vector shapes drawn in code every time it redraws. Nothing is cached:
- **Drawing:** `_Draw` with polygons, circles and lines, plus `StyleBoxFlat` panels.
- **Not used yet:** shaders, materials, textures, lights and off-screen viewports. The one texture is the checkbox icon. (Since ADR 0069 the table uses one off-screen 2D viewport and a gradient texture built in code; still no shaders, materials, lights or image files.)
- **Drawers:**

  | Drawer | What it draws |
  |---|---|
  | `Art` | palette, shapes, suits, portraits |
  | `CardArt` | one card: face, high-contrast face or back |
  | `MascotArt` | the mascot |
  | `WoodBackdrop` | the vertical walnut planks behind every screen |
  | `Ui` | the theme and panels (until step 1 also the felt; now `TableSurface`) |
  | `TableFx` | card flights, banners, the pile shake |

**Motion:** card flights (cubic ease-out, no arc or rotation), banners, the pile shake and a flip-in for new hand cards. The animation setting (Off, Fast 0.18 s, Normal 0.35 s) controls all of them. The hover and selection lift is drawn instantly inside `CardArt`, so it isn't animated and ignores the setting.

**Testing:** CI's only Godot runs are headless (smoke tests and exports), so it never checks pixels. Every render tool (`--card-sheet`, `--setup-shot`, `--fx-sheet`, `--screenshot`) opens a window. No test covers `game/` code.

**Known unknowns:**
- no frame-rate data existed and the author's phone model wasn't recorded (both settled since: D6 baseline, D9);
- which slab font a phone actually shows is unknown, since no font is bundled and Rockwell is a desktop font that phones likely lack (not checked);
- whether polygon edges look jagged on the phone is unchecked; the project sets no 2D anti-aliasing, and Godot's default is off (not checked).

| Gap | Where | Needed for |
|---|---|---|
| Shaders (wood sheen, shared light) | `WoodBackdrop`, `TableSurface` | Step 1 |
| One light direction shared by all drawers | `Art.TableLight` (built in step 1) | Steps 1 and 5 |
| ~~Felt with falloff, rope with twist and shadow~~ | replaced by the walnut tabletop `TableSurface` (built, ADR 0067) | Step 1 |
| Pill buttons, bottom bevel, text shadow | `Ui.CreateTheme`, `Ui.Box` | Step 4 |
| Warm, lift-dependent card shadow; inner rim; shaded portraits | `CardArt`, `Art` | Step 5 |
| Animated hover/drag lift; pile toss rotation; snap; glow | `TableFx`, `CardArt` | Step 6 |
| Frame-time measurement | `FrameRateReadout`, `FrameStats` (built in step 0a, ADR 0066) | every pass |
| Captures without a window on the author's main screen | new, see step 0b | every pass |

## 3. Approach

- **Keep drawing in code;** it stays sharp at every size. Add a shader only where shapes can't reach (soft light, fine texture), only after the spike in step 0c, and only with a decision record.
- **Don't cache cards as images** unless the measurements in step 0a show the card drawing is the cost. A cache would have to cover every size, both faces, every card color mode and every selection state, and would blur under the phone menu scaling of up to 2.2×.
- **Light:** one direction, from the top-left, defined in `Art`. The wood, button bevels and card shadows all read it, so the table looks lit by one source.
- **Accessibility:** the high-contrast face stays flat and white, with no shading or texture on it. Every new effect is off when animation is Off. Nothing new becomes the only cue for anything; the "▶" turn marker and the existing text stay.

## 4. Build plan

Each step gets its own branch, review and PR, and a pass ships as its own release candidate once the author approves it on their phone.

| Step | What | Done when |
|---|---|---|
| 0a | **Frame-time readout:** an opt-in "Show frame rate" toggle in Settings (decision D4). It shows frames per second and the slowest frame of the last few seconds, and is off by default and never saved on by mistake ([ADR 0066](decisions/0066-frame-rate-readout.md)). **Built** (2026-12-31): the pill in the top left reads, for example, `60 fps · slowest 21 ms`, the frames per second over the last half second and the slowest frame of the last 5 seconds; a 90 Hz screen should read about 90 fps, and dropped frames show as a slowest frame of a multiple of the frame time. Headless or desktop numbers are never the baseline. | The author reads the numbers on the current build on their phone: desktop, phone landscape and phone portrait tables, mid-game. They become the baseline. |
| 0b | **Capture spike:** can the render tools save images without a window on the author's main screen (a second monitor, an off-screen window position, or a headless display driver)? Throwaway, tools only. | Either a capture method the author accepts (decision D5) works, or the answer is "no", and every capture then waits for the author. |
| 0c | **Shader spike:** one canvas shader on the wood backdrop (a soft light wash), behind a debug-only flag. | Its frame cost on the phone is measured against 0a. A decision record allows or rejects shaders (D2). |
| 0d | **"Before" renders** of every screen and both card faces, with the author's OK at that moment. | Images stored for side-by-side review; not committed. |
| 1 | **Table, light and scene (R3, R4):** a round walnut table replaces the felt and rope (the author, 2026-12-31, [ADR 0067](decisions/0067-walnut-playing-table.md)); a simple scene behind the table (a sky gradient at golden hour, a horizon, porch or barn framing), drawn in code or as original art (D11); lighter, warmer walnut with grain, bevels and a matte sheen; a rope or brass frame around the pile; the shared light. **Built** (2026-12-31): the tabletop (lit rim, grain, cast shadow) and the shared light (`Art.TableLight`). The chairs came with the seats (2b, [ADR 0068](decisions/0068-seats-around-the-rim.md)). **Rebuilt** (2027-01-01, [ADR 0069](decisions/0069-fixed-tilt-table-and-baked-saloon.md)), on the author's direction after rc19: one fixed 1.25:1 tilt in every layout instead of round upright and up to 1.35:1 elsewhere; a pedestal; a saloon scene drawn in code in place of the sky, horizon and porch or barn idea (plank floor, lantern wash and vignette; on wider screens a panelled wall, a bar shelf and a hanging lantern); contact shadows under the table, the chairs and the piles; the scene, tabletop and chairs (`TableScenery`) baked into one texture, redrawn only when the layout changes. No shader, no 3D, no image files; shaders still wait for 0c. Still to do: the author's phone check (look and frame rate, D6). | The before and after renders are approved by the author. The frame rate stays within the agreed margin of the 0a baseline (D6). rc shipped and tested on the phone. |
| 2a | **Seating design (R1, R7), on paper first:** sketches of seats (with chairs) on an oval around the table for 2–6 players on desktop and phone landscape, and 2–4 in phone portrait (ADR 0041); each seat's card backs as a small tilted fan; the hand much bigger and partly off the bottom edge; the pile bigger. **Done** (2026-12-31): the author picked option A, around the rim. The fan is only a styling of the rules' card displays (Standard, Stacked, Split, Overflow; ADR 0038), not a fixed number of backs ([ADR 0068](decisions/0068-seats-around-the-rim.md)). | The author picks a layout from the sketches before any code. |
| 2b | **Seats around the table:** build the chosen layout in all three table layouts. Seat order and turn order stay as they are; only placement changes. **Built** (2026-12-31, [ADR 0068](decisions/0068-seats-around-the-rim.md)): opponents on the far arc of the tabletop (`RimSeats`) with walnut chairs drawn in code (baked with the scene since ADR 0069; turning the phone keeps the plaques and hand cards), the rules' displays as slightly tilted, overlapping fans, the pile pair centred and bigger, the hand bigger and cut off at the bottom (below the table upright), and `--phone --layout-check` extended. Still to do: the author's phone check (look, touch, controller, frame rate). | Every seat, the hand and the pile visible at 130% text size; the hand keeps a tappable strip per card and touch targets stay at least 58 px on phones (ADR 0036); controller focus order follows the new placement (ADR 0043); no card counts on seats (ADR 0038). rc tested. |
| 3 | **Characters and portraits (R2):** a roster of original Southern characters (code-drawn or sprites, D11) in round brass-ringed portraits on every seat. The current player's ring glows and fills, and the "▶" marker stays. A "Your character" choice in Settings (saved), with computer opponents taking others from the roster. How the characters are made is decision D11. | Every character readable at seat size on the phone; each has a spoken name for screen readers; the choice is saved and survives restarts; no two seats share a character. rc tested. |
| 4 | **Buttons, calls and prompt (R5, R6):** pill-shaped buttons with a darker bottom edge and cream text with a soft shadow; big pressable call buttons for the game's calls (Last card, Lock and calling someone out; a Slam is announced as Lock, see RULES.md); round icon buttons for Menu and Settings; a prompt pill above the hand saying what the player may do now. | Touch targets stay at least 58 px on phones; focus rings and disabled states still clear; the text-size settings (100–130%) still fit; the prompt pill is also announced to screen readers. rc tested. |
| 5 | **Cards (R7):** bigger, bolder indices; warm offset shadows that grow with lift; a thin inner rim; crisper suits; two-tone shading on the court cards and Jokers; the denim, rope and horseshoe back redrawn more cleanly and boldly. | Both faces approved on the card sheet, including every card color mode and high contrast. Frame rate within margin. rc tested. |
| 6 | **Motion:** the hover, focus and drag lift becomes a short tween (about 1.08×) with the shadow growing; flights get a slight back-out snap; pile tosses get a small random tilt (about ±4°); the portrait ring glow on the current seat (D7). | Off disables all of it; Fast and Normal scale it. No action waits for an effect (ADR 0031). Works without hover on touch. rc tested. |
| 7 | **Fonts and edges, if the earlier steps show the need:** bundle an openly licensed slab font so phones match desktop (D3), and decide on 2D anti-aliasing (D8). | The phone shows the same face as desktop; edges are clean; frame rate within margin. |

Code steps go to the features or fixes role ([development-process.md](development-process.md)). Each step's documentation, decision record and changelog line go to the docs gate; anything new that reaches the build (a font file, a shader) goes to the security gate as well. Before-and-after captures, and every run that opens a window, wait for the author's OK at that moment.

## 5. Risks

| Risk | Mitigation |
|---|---|
| Shaders or extra polygons may cost frame rate on the phone; how Godot's shaders behave on phone GPUs is not checked | Baseline first (0a), the spike before adoption (0c), a margin check in every pass |
| Card shadows that grow get clipped by the hand's scroll area | Step 5 measures the clip and keeps the shadow inside the card's control, or turns clipping off there |
| The animated lift changes the hand's overlap or the focus outline | The lift moves the drawing, never the button, so layout and touch areas stay put |
| A glow on "playable cards" would hint at moves in games without assisted mode | Glow only on the current seat; a playable-card glow only in assisted mode (D7) |
| Every review needs the author at the screen | Step 0b, batching captures into one sitting per pass |
| Fonts differ between desktop and phone | Step 7, decision D3 |
| Seats around the table crowd small phone screens, especially portrait with 4 players | Sketches approved before code (2a); portrait keeps its 4-player limit |
| Art that copies or closely resembles other games | Original art only (D11); the source and license of each asset recorded with it; reference screenshots stay out of the repository |
| A generated image may carry little copyright protection | Accepted by the author (D11) |

## 6. Accessibility checklist for every pass

- The high-contrast face is unchanged and white, and is checked with `--card-sheet --high-contrast`.
- The card color modes still color only the suits, through `Art.SuitColor`, and Monochrome keeps its hollow pips ([ADR 0063](decisions/0063-card-color-modes-for-color-vision.md)).
- Font sizes still go through `Ui.FontSize`, and the 130% text size still fits.
- Focus visuals show only in controller mode. Everything stays focusable, and symbol-only controls stay named.
- Animation Off means no new motion at all.
- No information is shown only on hover or only by color.

## 7. Decisions for the author

| ID | Decision | Recommendation |
|---|---|---|
| D1 | Pass order | Author (2026-12-31): as recommended. Table, light and scene first; then seats around the table; characters; buttons, calls and prompt; cards; motion. |
| D2 | Allow shaders | Author (2026-12-31): as recommended. Yes, each one measured on the phone against the baseline, recorded in a decision record after step 0c. |
| D3 | Bundle a slab font | Author (2026-12-31): as recommended. Yes, an openly licensed slab font (Rockwell is a commercial font, not checked, so it isn't bundled); reviewed by the security gate as a new asset. |
| D4 | A "Show frame rate" toggle in Settings | Author (2026-12-31): as recommended. Yes, off by default, so the author can measure on the phone without a special build. |
| D5 | How "before and after" captures are taken | Author (2026-12-31): as recommended. Whatever step 0b proves works without covering the author's main screen; until then, only with the author's OK in the moment. |
| D6 | The frame-rate margin each pass must keep | Author (2026-12-31): as recommended. At least 60 frames per second on the table screen on the author's phone, and no more than 10% below the step 0a baseline. **Baseline** (the author, 2026-12-31, v0.1.0-rc17 on the Pixel 7 Pro, today's look, mid-game): landscape 60 fps, slowest frame 18 ms; portrait 60 fps, slowest frame 22 ms. **rc19** (the author, 2027-01-01, same phone, mid-game): landscape 60 fps, slowest 21 ms (+17%, over the 10% margin); portrait 60 fps, slowest 24 ms; right after rotating, about 185 ms in both. The fix is the bake of [ADR 0069](decisions/0069-fixed-tilt-table-and-baked-saloon.md) (static layers in one texture, fewer rebuilds on rotation); the phone check is pending. |
| D7 | Glow pulse | Author (2026-12-31): as recommended. On the current seat only; a playable-card glow only in assisted mode. |
| D8 | 2D anti-aliasing | Author (2026-12-31): as recommended. Decide in step 7, after seeing the phone renders. |
| D9 | The author's phone model | Author (2026-12-31): Pixel 7 Pro, Android 17 (checked in About phone; an earlier note said Pixel 5). The author also has an iPhone 17; iOS testing waits until the author is happy with the game and chooses to pay for an Apple developer account. |
| D10 | Releases | Author (2026-12-31): as recommended. One release candidate per pass. |
| D11 | How the characters and scene are made | Author (2026-12-31): the source doesn't matter, only the quality. The table, buttons and cards stay drawn in code (sharp at every size). The character portraits and the scene behind the table may be drawn in code or be images from an image generator, whichever looks better on the phone. The author accepts that generated images may get little copyright protection. Still required: the art is original, never copied from or made to look like another game; the generator's terms allow commercial use; any new tool is the author's choice and reviewed before use; a decision record allows image files first; and new asset files get a security review. |
| D12 | Who is in the character roster | Author (2026-12-31): the author picks from sketches. A starting set: the cowboy (Wild Jack), the cow and the pig from the court cards, the two horses from the Jokers, plus new Southern characters. |
| D13 | Character choice for computer opponents | Author (2026-12-31): as recommended. A different character from the roster for each opponent, chosen at random. |

## 8. Doc corrections found

- [graphics-overhaul.md](graphics-overhaul.md) puts the hover lift in `TableFx`. Today it's drawn inside `CardArt`; step 6 decides where the animated lift lives and updates the guide.
- Planks and their grain lines run vertically today (`WoodBackdrop`); the guide's "subtle horizontal grain" needs either horizontal planks or grain across them, which step 1 decides.
