# 0062. Phone menus follow Text size and the orientation setting; first-launch screen

- **Status:** Accepted (amends [0038](0038-playtest-1-table-information.md): menus no longer scale to fit the phone screen; amends [0036](0036-phone-landscape-layout.md), [0041](0041-phone-portrait-layout.md) and [0042](0042-accessibility-settings.md); extends [0030](0030-menus-player-settings-and-rules-screen.md) with the `first_run_done` setting); amended by [0064](0064-welcome-screen-at-launch.md) (a welcome screen now shows at every launch before the first-launch screen, whose rule is unchanged; the welcome screen keeps the mascot large on upright phones, while the menus still hide him)
- **Date:** 2026-12-28

## Context

On 2026-12-28 the author tested v0.1.0-rc14 on a phone and reported that the Settings menu was a small square that ignored Text size. The cause: `FitContainer` (ADR 0038) scaled each phone menu uniformly to fit about 94% of the screen, so a bigger text size made the page bigger and the fit then shrank it back. The author also asked for the menus to match the orientation setting (ADR 0041 kept them landscape) and for a first-launch screen for text size and orientation, and chose these answers: phone menus honour Text size, menus follow the orientation setting, and a one-time screen on a fresh install.

Measured headless before the change (phone canvas 1280x600, or 600x1280 upright, in logical px; "text" is the 18 px settings-row label times all scaling):

| Screen | Before, 100% → 130% | After, 100% → 130% |
| ------ | ------------------- | ------------------ |
| Settings, landscape | 13.6 → 14.6 px; width 70 → 63%; scale 0.76 → 0.63 | 22.5 → 28.8 px; width 93%; scale 1.25; scrolls |
| Settings in game, landscape | 18.1 → 19.3 px; width 87 → 76% | 22.5 → 28.8 px; width 93% |
| Setup, landscape | 22.0 → 24.3 px; width 83 → 86% | 22.5 → 28.8 px; width 91 → 93% |
| Rules, landscape | 24.0 → 31.0 px; width 94% | unchanged |
| Settings, portrait | 9.0 → 11.5 px; scale 0.50; 16 px off the right edge at 130% | 22.5 → 28.8 px; width 93%; scrolls |
| Settings in game, portrait | 16.1 → 19.0 px | 22.5 → 28.8 px; width 93-94% |
| Setup, portrait | 11.4 → 12.3 px; scale 0.53-0.63 | 22.5 → 28.8 px; width 94% |
| Rules, portrait | 24.0 → 31.0 px; width 87% | 24.0 → 31.0 px; width 95% |
| First launch (heading) | none | 32.5 → 42.5 px; width 93-94% |

## Decision

- **A fixed menu scale on phones.** Menu pages are added with `FitContainer.SetContent`. On phones the page goes into a `ScrollContainer` (with `FollowFocus`, so controllers scroll by moving focus, ADR 0043) and a `PhoneScaler`, which draws it at `Device.PhoneMenuScale` (1.25, chosen so 100% text matches the old setup screen), lays it out across 94% of the width and lets it grow downwards. Text size multiplies on top, so it now changes what the player sees.
  - **Scroll instead of fit:** a page taller than the screen scrolls; it is never shrunk to fit the height. Panels pass drags through so a drag on them scrolls the page.
  - **The mascot hides** (with its speech bubble) when the page doesn't fit the width beside it.
  - **Shrinking is a last resort,** only when the page still doesn't fit the width without the mascot. The layout check fails if any page is drawn below the menu scale.
  - Desktop menus are unchanged: centered at scale 1.
- **Upright phone layouts:** `Ui.Row` puts the label above its control; Settings uses one column (before, only mid-game) and its columns drop the 440 px minimum on phones; Setup's column has no fixed width, its long checkbox labels wrap, and its logo stays one size whatever the text size (it's the name, not text to read); Rules drops the mascot and uses 16 px side margins.
- **Menus follow the orientation setting.** The setup, rules, settings and first-launch screens call `Device.AllowPortrait(true)`, so on phones they turn like tables of up to `Device.MaxPortraitPlayers` (4). The setting is now labelled **Screen orientation**, with Auto, Portrait and Landscape, and a hint saying it covers the menus and small tables. A change applies at once. The saved key `table_orientation` and the `TableOrientation` enum keep their names.
  - Menus are built for one orientation, so `Main` rebuilds the menu on show when the phone turns, and `TableMenu.Relayout` rebuilds its Rules and Settings pages when the phone turns mid-game.
- **The landscape notice.** Tables of more than 4 players still play in landscape. When one starts on a phone and the setting isn't Landscape, `LandscapeNotice` first shows "This table plays in landscape" for 2.0 s, or until a tap, Enter or B. Smoke runs skip it. Setup shows a hint when a 5-6 player game is picked under the same conditions.
- **The first-launch screen** (`FirstRunScreen`, "Before you play") shows before the setup screen:
  - Text size, 100/115/130% as toggle buttons; the screen rebuilds at the picked size at once, as its own preview.
  - On phones, the screen orientation (Auto/Portrait/Landscape), applied at once.
  - "You can change these any time in Settings." and a Start button. Focus starts on the chosen size; the buttons have screen reader names.
- **When it shows:** a new setting, `first_run_done` in `user://settings.cfg`, set to true by Start. The rule is `FirstLaunch.IsDone` in `WildJacks.Core/Play/FirstLaunch.cs`: when the key is saved, it decides; when it is missing, the screen is done if a settings file exists (a player from an earlier version) and not done if there is none (a fresh install). So a file saved mid-screen (a size picked, then the app closed before Start) shows the screen again, and an unreadable settings file counts as a fresh install. The rule lives in Core, beside `Tips.cs`, so it is unit tested; it is not a game rule.
- **Check:** `--headless --path game -- --phone --layout-check` (`LayoutCheck.cs`, debug builds only, ADR 0044) builds each menu off screen on the phone canvas, in landscape and portrait (`Device.PreviewPortrait`) at every text size, and measures the drawn text size, the share of the width used and whether a tall page can scroll. It fails when text doesn't grow 100 < 115 < 130, a landscape page uses under 85% of the width, a page runs off the edge or can't scroll, or a page is drawn below the menu scale. It then checks the first-launch rule on in-memory settings files and prints "Layout check passed." It reads and saves no settings.

## Open, not decided

- **Launch orientation:** `project.godot` still starts the app in sensor landscape (`window/handheld/orientation=4`). With Portrait chosen, the app turns to portrait at the first menu rather than at launch. Changing that needs a `project.godot` change and a decision.
- **iOS stays landscape only** (ADR 0055): the menus calling `AllowPortrait(true)` change nothing there until `project.godot` gets an iOS orientation override.

## Consequences

- Text size now works on phone menus; longer pages scroll, so some settings start below the fold.
- Desktop players on a fresh install also see the first-launch screen once, with text size only.
- Every new phone menu page must go through `SetContent` and should be added to the layout check.
- Not verifiable headless, left for the author's phone test: how the 1.25 scale, the toggle buttons and the hidden mascot look; touch scrolling (in Godot 4.7 a drag that starts on a button may not scroll; drags on panels, labels and the scrollbar do) and controller focus in the scroll area; real rotation, the rebuilds and the landscape notice; screen readers on the new screens; and the first launch on a real fresh install and on an upgrade over rc14.
