# 0041. Phone portrait layout for small tables

- **Status:** Accepted, amended by [0062](0062-phone-menus-text-size-orientation-first-launch.md) (the menus now follow the setting too, only tables of 5 or more players stay landscape, and the setting is labelled "Screen orientation": Auto, Portrait, Landscape)
- **Date:** 2026-12-12

## Context

ADR 0035 asks for portrait on phones for games of 2-4 players, as a one-handed option, with bigger games and landscape first. The landscape phone layout (ADR 0036) put the controls in two thumb columns either side of the pile, which doesn't fit a 600 px wide upright screen.

## Decision

- **Which screens turn:** menus and tables of 5 or more players stay landscape (sensor landscape, either way round). Tables of up to `Device.MaxPortraitPlayers` (4) follow a new phone-only setting, **Table orientation**: turn with the phone (default), always landscape, or always portrait. `Main` calls `Device.AllowPortrait` when it shows the menu or starts a game, which sets the screen orientation with `DisplayServer.ScreenSetOrientation`.
- **The canvas turns too:** when the window is taller than wide, the phone canvas becomes 600x1280 instead of 1280x600, so the scale (and fingertip-sized controls) stay the same either way up. `Device.OrientationChanged` fires when that happens.
- **Portrait table** (`TableScreen.BuildPortrait`), top to bottom:
  - seats and "More";
  - the draw pile and pile, larger than in landscape, with the table info centered under them;
  - the suit row when calling a suit;
  - the two "with play" toggles, then two rows of three buttons (announcements and call out, then play, accept and end turn), within thumb reach;
  - the hand, with larger cards than in landscape.
- **Rebuilt on turning:** both phone layouts arrange the same controls. When the phone turns, `Arrange` takes the shared controls out of the old layout and builds the other one, so game state, the log and the drawer are kept. The drawer covers nearly the whole screen in portrait.
- **Dev preview:** `--phone --portrait` opens an upright phone-shaped window; with `--screenshot`, `--turn` turns the window after each shot to check the rebuild.

## Consequences

- Android ignores the system rotation lock while a table follows the phone. Players who want one way only can pick it in Settings.
- Tablets and desktops are unchanged: they keep the wide layout.
- Not yet checked on a real phone.
