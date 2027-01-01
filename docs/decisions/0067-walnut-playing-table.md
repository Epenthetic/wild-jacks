# 0067. A walnut playing table replaces the felt and rope

- **Status:** Accepted (amends [0028](0028-southern-modern-art-drawn-in-code.md): the playing surface is now a walnut tabletop, not denim-teal felt edged in rope; amends [0065](0065-update-check-in-settings.md): Settings > Updates shows one download path per check result; the tabletop's shape and its drawn-once cache, including the amendment below, are superseded by [0069](0069-fixed-tilt-table-and-baked-saloon.md): one fixed 1.25:1 tilt in every layout, baked into a texture with the scene)
- **Date:** 2026-12-31

## Context

ADR 0028 drew the playing area as a denim-teal felt panel edged in rope (`Ui.FeltOf`), inside the walnut planks of `WoodBackdrop`. Step 1 of the [graphics overhaul plan](../graphics-overhaul-plan.md) planned to finish that felt and rope. On 2026-12-31, after seeing scene sketches with a round wooden table, the author decided: "wood table definitely": a round wooden table replaces the green felt and rope.

The same day the author also chose how Settings > Updates offers downloads. ADR 0065 always showed the fixed "Download newest test build" button beside "All versions", and added "Download vX" when a newer release was out, so a player could see two download buttons at once.

## Decision

- **The playing surface is walnut.** `TableSurface` (`game/scripts/TableSurface.cs`) draws a walnut tabletop in code under the table's controls, in the desktop table and both phone layouts. It is round on an upright phone and an oval where the space is wider. It has a lit bevel on the rim, a soft directional wash across the face, a darker apron below and a soft cast shadow away from the light, plus up to 84 curved grain strands from a fixed seed, so every draw looks the same. It replaces `Ui.FeltOf`, which is removed; the content margins stay the same (18 px on the desktop, 10 px on phones), so the controls keep their places.
- **One light direction:** `Art.TableLight` (from the upper left) is the shared light the plan asked for; the tabletop is its first user.
- **Drawn once, not every frame:** `TableSurface._Draw` runs when the control is first drawn and again only when it is resized or rebuilt. Godot keeps the drawn commands between redraws, so there is no per-frame drawing, no texture and no shader.
- **What stays:** the card backs (denim, rope stitching, horseshoe), the walnut planks of `WoodBackdrop` behind every screen, the leather buttons, the brass highlights, the slab serif and the rest of ADR 0028. The `Art.Felt` and `Art.Rope` colors remain, since cards, the mascot frame and panels still use them.
- **Still to come in step 1:** the scene behind the table and the chairs (chairs and seats belong to step 2a's seating design). The plan's other step 1 items (the felt weave, the twisted rope, "Lock & Slam" and a horseshoe pressed into the felt) are dropped with the felt.
- **Settings > Updates, one download path per result (amends ADR 0065):**
  - newer release available: **Download vX** and **All versions**;
  - up to date, and while checking: **All versions** only;
  - couldn't check: **Download newest test build** (when this platform has a test build) and **All versions**.
  - When the update check is off (a build that never turns it on), the fixed test build button and All versions show, as before.
  - The download button always goes before All versions, also when the answer comes after Settings opened. Nothing about the request, its limits or the address rules changes.

## Consequences

- The table looks like the wooden table the author chose, and the felt look of ADR 0028 is gone from the table.
- Its frame cost on the phone isn't measured yet. The author compares it with the rc17 baseline (plan D6: at least 60 frames per second, no more than 10% below the baseline) on the next release candidate.
- A player sees at most one download button, matched to what the check found.
- Tested headless: `dotnet test` (364 tests), the smoke runs, the card colors check and `--phone --layout-check`, which now checks the exact, ordered Updates buttons for the checking, up to date, newer and couldn't-check states and for an answer that comes late. Not checked headless, left for the author: the look of the tabletop in real pixels, against the cards and the frame rate readout, and the frame rate on the phone.

## Amendment: the landscape tabletop has a width cap (2026-12-31)

On rc18 the author found the table "horribly stretched in an oblong shape in landscape", while it looked decent upright. The oval followed the full width of the table panel, which on a sideways phone made it 2.363 times wider than tall. This corrects the shape decided above; the rest of this record stands.

- **The tabletop is at most 1.35 times wider than tall.** `TableSurface.TopEllipse` caps the width radius at 1.35 times the height radius in every layout except phone portrait; the centre and the height stay where they were, and the cards don't move. Measured at 100%, 115% and 130% text: phone landscape (1280x600, 6 players) 2.363:1 before, 1.350:1 now; desktop (1440x900, 6 players) 1.323:1, under the cap, unchanged.
- **Portrait is unchanged:** the tabletop on an upright phone stays round (1.000:1). Its hand row sits below the table by design, in front of the player.
- **The layout check covers it:** `--phone --layout-check` now checks, on the desktop, phone landscape and phone portrait tables at every text size, that the centre of the pile lies on the tabletop, and on the desktop and phone landscape tables also the centre of the hand row (not upright, where the hand is below the table). It prints each table's ratio and fails if a centre is off the wood.
- Drawing and the check use the same ellipse (`TopEllipse`), and the table is still drawn once and redrawn only on resize. Not checked headless, left for the author: the new shape in real pixels and the frame rate on the phone.
