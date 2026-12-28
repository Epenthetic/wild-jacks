# 0058. An in-match menu that pauses the table

- **Status:** Accepted (amends [0043](0043-controller-navigation.md): Start opens the menu instead of the phone drawer; amends [0036](0036-phone-landscape-layout.md): Leave game moved from the drawer into the menu; extends [0030](0030-menus-player-settings-and-rules-screen.md): settings also open mid-game). Since [0063](0063-card-color-modes-for-color-vision.md) the mid-game settings show Card colors in place of the four-color deck; it also applies at once.
- **Date:** 2026-12-23

## Context

During a match there was no menu: the rules and settings could only be reached from the setup screen, and the only way out was a "Leave game" button on the table (in the side column, or in the phone drawer, ADR 0036) that ended the game at once with no question. On 2026-12-22 the author approved an in-match menu with Resume, Rules, Settings and Leave with confirmation.

## Decision

- **The menu** (`TableMenu.cs`) is a modal overlay on the table: a shade over the table and a panel with Resume, Rules, Settings and Leave game. Rules reuses `RulesScreen`; Settings reuses `SettingsScreen` with a mid-game subset (below). Leave game asks "Leave this game? It can't be resumed." with Leave and Cancel. "Leave game" is no longer on the table itself, in either layout.
- **Where the button is:**
  - Desktop: "☰ Menu" at the top of the side column.
  - Phones (landscape and portrait): in the More drawer's header, next to Close. The top row already holds the seats, which wrap in portrait, so another button there would take height from the hand; the drawer header has free width in both orientations. On touch it takes two taps; Esc and Start open the menu directly.
- **Keys:**
  - Esc or controller B: closes the drawer if it's open, otherwise cancels a pending suit choice, otherwise opens the menu. Inside the menu it steps back: from Rules or Settings to the menu, from the leave question back to the menu (like Cancel), from the menu to the game.
  - Controller Start: closes the drawer if it's open, otherwise opens the menu; inside the menu it closes the menu from any page. This replaces Start's old job of opening and closing the phone drawer (ADR 0043). The controller hint ends "Start menu" on every layout.
- **The table pauses** through Godot's pause (`SceneTree.Paused`) while the menu is open; only the menu runs (`ProcessMode = Always`). One switch stops everything that moves the game: `LocalTable.Update` (computer turns, the reaction delay, the cooldown, the countdown), the table clock, the table effects and the smoke driver. Closing the menu carries on from the same state. The menu always unpauses when it leaves the tree, so leaving or rebuilding can't leave a later screen paused. While paused it passes input to `Controller`, so controller mode still switches.
  - Known gap: a vibration pattern already playing uses `SceneTree.CreateTimer`, which ignores the pause, so its last buzzes (under a second) can still play after the menu opens.
- **Mid-game settings** (`SettingsScreen { InGame = true }`): pause between plays, card animation, first-time tips, text size, four-color deck, high-contrast cards and vibration. Assisted mode, the Updates section and the phone's table orientation are left out: they only apply when a game is set up, or open a browser.
  - Animation, vibration, four-color, high-contrast and tips apply at once.
  - Text size rebuilds the table (`TableScreen.Rebuild`, `Main.RebuildTable`) for the same game, keeping the log, the drawer, the selection, a pending suit choice, the toggles and tip state; the menu stays open on Settings. Cards in flight at that moment appear in place.
  - **Pause between plays applies from the next game.** It becomes the game's reaction delay when a game is set up, and Core has no way to change that during a game; its hint says so. Applying it live needs a new Core API and the author's call on whether that timing value may change mid-game (follow-up, not built).
- **Accessibility:** every control is a focusable `Ui.Button` sized by `Ui.FontSize`, at least 58 px tall on phones. Focus starts on Resume, and on Cancel in the leave question; going back returns focus to the button that opened the page, and closing the menu returns it to the Menu button (or the table's default focus when that button is hidden in the closed drawer). Screen readers get the names "Game menu", "Leave this game?" and "Menu", and the table's announcer says "Game menu. The game is paused.", "Leave this game? It can't be resumed." and "Game resumed."
- **Check:** `--smoke --menu-check` (`MenuCheck.cs`, debug builds only, ADR 0044) runs headless. Once a game is in progress it opens the menu and checks the tree is paused and that the game clock, the log and the countdown don't move for 1.5 s; opens Rules and Settings (the mid-game subset) and goes back; runs the text-size rebuild; opens and cancels the leave question; resumes and checks the game moves on. It prints "Menu check passed (<layout> layout)". It calls methods rather than simulating keys, because headless Godot doesn't route input to the UI, so the Esc, B and Start handling isn't covered. It saves no settings.

## Consequences

- Leaving a game now takes a confirmation, and the table can be paused at any time.
- New things that move the game must respect the tree pause (node processing, node-bound tweens); `SceneTree.CreateTimer` timers don't.
- The phone portrait arrangement of the menu hasn't been run: headless `--portrait` doesn't stand the canvas upright, so it needs the author's windowed look. No layout has been tried on a real device or with a physical controller yet.
- Changing the pause between plays mid-game waits for a Core change (see above).
