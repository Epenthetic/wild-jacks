# 0069. A fixed-tilt table in a baked saloon scene

- **Status:** Accepted (supersedes the tabletop shape and the "drawn once, redrawn on resize" cache of [0067](0067-walnut-playing-table.md), including its 2026-12-31 amendment, and the chair-drawing note of [0068](0068-seats-around-the-rim.md); the rest of both stands)
- **Date:** 2027-01-01

## Context

On v0.1.0-rc19 (Pixel 7 Pro, Android 17) the author didn't like the table changing shape between orientations: round upright (1.000:1), an oval up to 1.35:1 elsewhere (ADR 0067 and its amendment). The author's direction: a slight, fixed camera tilt, so the table looks like the same oval everywhere. The author also found the background "lackluster" and asked for light scene decoration, with shadows and ambient occlusion only as far as they run on the phone.

The rc19 frame rate on the same phone, mid-game: landscape 60 fps, slowest frame 21 ms; portrait 60 fps, slowest 24 ms; right after rotating, about 185 ms in both. Against the rc17 baseline (18 and 22 ms, plan D6) landscape is 17% slower, over D6's 10% margin.

## Decision

- **One fixed tilt in every layout.** `TableSurface.TopEllipse` makes the tabletop exactly 1.25 times wider than tall on the desktop, phone landscape and phone portrait tables, sized by whichever side of the panel is tighter. The old 1.35 cap and the round upright table are gone. On an upright phone the pile pair sits 34 px lower (`TableSurface.PileOffset`) to clear the outer seat plaques; the upright hand stays below the table, as before.
- **A simple saloon drawn in code.** `TableScenery` (`game/scripts/TableScenery.cs`) draws the scene behind the table: plank floorboards in perspective, a warm lantern wash centred near the table that falls off into a dark vignette and, on the desktop and a sideways phone, a dim panelled wall, a low-contrast bar and bottle shelf and one hanging lantern. Upright it draws only the floor and the wash. The scene is original, built from shapes in code.
- **The table as furniture.** The same scenery draws the walnut top (a thinner far bevel, a more visible near apron, a short pedestal; grain capped at 60 strands of 19 points), the chairs behind the seat plaques, and soft contact shadows (three low-alpha ellipses each) under the pedestal, each chair and the two resting pile positions. All of it is lit by the shared `Art.TableLight`. `RimSeats` no longer draws the chairs; it only places the live plaques (the chair positions use its `Angle` and `Spot`).
- **Baked into one texture.** `TableScreen.Layout.cs` renders `TableScenery` into a 2D-only `SubViewport` (longest edge at most 1440 px) shown through one `TextureRect` behind the table's controls. A bake is requested at most once per frame and runs only when the layout snapshot (size, ellipse, pile size and gap, chair count, phone, upright) changes; it then sets the viewport's update mode to `Once`. In between, the scene is one textured quad: no per-frame drawing, no readback, and no bake when only plaque text changes.
- **What stays live:** cards, card backs and faces, plaque text, selections, badges, the pile-review eye, focus, the review and every effect are controls above the texture. The dark plaque backgrounds are kept, and the scene never covers text or cards.
- **Fewer rebuilds on rotation:** turning the phone keeps the seat plaques and hand cards in the tree and only resizes and places them, instead of rebuilding the whole view.
- **`Main`** hides the `WoodBackdrop` planks while a table is showing; the menus keep them.
- **No shader, no 3D, no image files, no new scene.** The wash is a `GradientTexture2D` built in code. Shaders still wait for the step 0c spike and the D2 decision ([graphics overhaul plan](../graphics-overhaul-plan.md)).

## Consequences

- The table has the same 1.25:1 oval in every orientation and sits in a scene instead of plain planks.
- The bake is meant to bring the steady frame back within D6 and cut the rotation spike. Headless runs can't show either: the dummy renderer doesn't draw pixels, so `--phone --layout-check --rotation-profile` timings are a local comparison only, never a baseline. The author measures on the phone (steady against 18/22 ms with D6's 10%, and the rotation peak against rc19's ~185 ms).
- `--phone --layout-check` now fails if any table's ratio is more than 0.005 from 1.25:1, and it rotates a four-player phone table at 130% text and checks one bake per turn with the new size and orientation, that the seat plaques and hand cards are the same nodes afterwards, the pile and hand still on the tabletop, and no bake when only plaque text changes.
- Tested headless: `dotnet test` (364 tests), the smoke runs, `--phone --layout-check` and `--card-colors-check`. Left for the author on the phone: the oval and the scene in real pixels, readability of the plaques over the scene, touch, drag, safe areas and controller focus after rotating, and the frame rate.
