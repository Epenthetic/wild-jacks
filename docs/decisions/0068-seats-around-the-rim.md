# 0068. Opponents sit around the rim of the table

- **Status:** Accepted (builds on [0067](0067-walnut-playing-table.md); keeps the displays of [0038](0038-playtest-1-table-information.md) and the layouts of [0036](0036-phone-landscape-layout.md) and [0041](0041-phone-portrait-layout.md); keeps controller navigation as in [0043](0043-controller-navigation.md); the chair-drawing note is superseded by [0069](0069-fixed-tilt-table-and-baked-saloon.md): the chairs are now baked with the scene, and `RimSeats` only places the plaques)
- **Date:** 2026-12-31

## Context

Step 2 of the [graphics overhaul plan](../graphics-overhaul-plan.md) seats the players around the walnut table (step 2a on paper, step 2b in code). From sketches of three seating options, on 2026-12-31 the author picked option A: "around the rim definitely", with the opponents placed along the far edge of the tabletop.

The plan's step 2a also asked for each seat's card backs as "a small tilted fan". The game rules say how an opponent's cards are shown: the Standard, Stacked, Split and Overflow displays (`RULES.md`, "Hand displays"; [ADR 0038](0038-playtest-1-table-information.md)). A fixed fan of a few backs would have hidden what those displays show, so it was not built.

## Decision

- **The game rules are unchanged.** Every opponent's cards keep the display the rules require: Standard still shows every card, Stacked is one thick back, Split keeps its separate stack and spread, and Overflow stays the standard fan. Only the styling changed: the backs now overlap slightly and tilt a little, like a fan. Seats still show no card counts (ADR 0038). Seat order and turn order are unchanged; only placement changed.
- **Placement on the far arc:** `RimSeats` (`game/scripts/RimSeats.cs`) places the opponents' plaques along the far half of the tabletop's ellipse (`TableSurface.TopEllipse`, ADR 0067), in seat order from the viewer's left. The arc is wider for more players. Each plaque keeps its name, life and status line, dealer and turn marks, the public inspection line and the pile-review eye. The local player's plaque is not on the arc. The plaques can't be tapped or focused, so controller focus doesn't stop on them (ADR 0043).
- **Chairs drawn in code, cached:** a walnut chair back is drawn behind each plaque, lit by the shared `Art.TableLight` and tilted with its place on the arc. `RimSeats._Draw` runs again only when a chair's place changes. Godot keeps the drawn commands in between, so there is no per-frame drawing, no image, no shader and no new scene.
- **Bigger pile and hand:** `TableScreen.Layout.cs` builds the tabletop layer for all three table layouts and centres the draw pile and the discard pile as one pair on the tabletop. Each pile card is 154x214 px on the desktop, 136x189 on a sideways phone and 180x250 on an upright phone. The hand shows bigger card faces, cut off at the bottom edge and overlapping. Each card keeps a visible strip you can tap or drag, at least 58 px wide on phones (ADR 0036). A long hand still scrolls. Left and right move the controller focus through the hand in order.
- **Portrait:** on an upright phone the hand stays below the round table, in front of the player (ADR 0041, ADR 0067 amendment). Portrait still allows at most 4 players.
- **The checks:** `--phone --layout-check` now also builds the rim tables headless on the desktop (1440x900, up to 6 players), phone landscape (1280x600 and 1333x600, up to 6) and phone portrait (600x1280, up to 4) at 100%, 115% and 130% text. The test tables use a nine-back Standard fan with an inspection line on every opponent and a 24-card hand. For each table it checks:
  - the seat count;
  - every plaque on screen, near the rim on its far half, in seat order from left to right, not overlapping another plaque, the piles or the hand, with the right number of backs and nothing focusable;
  - the piles and the hand on screen and apart, and the pile and hand centred on the tabletop (ADR 0067);
  - no button overlapping the seats, the piles or the hand, and on phones every button at least 58 px and on screen;
  - the hand cut off at the bottom, the tap strips at least 58 px on phones, and the left and right focus links in order;
  - the same during suit selection;
  - that the Standard, Stacked, Split and Overflow displays each draw the right backs.

## Consequences

- The opponents sit around the table the author chose, with chairs, and the pile and hand are easier to see and to tap.
- All four card displays and their meaning are kept, so no rules question was opened.
- Tested headless: `dotnet test` (364 tests), the smoke runs (also a six-player phone landscape game), `--phone --layout-check` and `--card-colors-check`. Not checked headless, left for the author on the phone: the look in real pixels, real touch, drag and scrolling, real controller input, the phone's safe areas, and the frame rate against the rc17 baseline (plan D6), both steady and right after rotating.
- Step 3 (character portraits on the seats) is separate; no portrait art was added.
