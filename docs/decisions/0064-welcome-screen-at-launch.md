# 0064. Welcome screen at launch

- **Status:** Accepted (amends [0062](0062-phone-menus-text-size-orientation-first-launch.md): the first-launch screen now follows the welcome screen, and the welcome screen is the one place the mascot stays large on an upright phone; realizes the title screen of [0032](0032-cowboy-jacks-mascot-and-working-title.md))
- **Date:** 2026-12-28

## Context

On 2026-12-28 the author tested v0.1.0-rc15 on a phone. Since ADR 0062 the phone menus hide the mascot when the page doesn't fit the width beside him, so on an upright phone Wild Jack is never seen. The author asked for "the welcome screen with Wild Jack shown large, while the menus keep hiding him when the phone is upright".

## Decision

- **Launch order:** welcome screen, then the first-launch screen (fresh installs only; the `FirstLaunch.IsDone` rule of ADR 0062 is unchanged), then the home screen (the setup screen). The order is `LaunchOrder` in `src/WildJacks.Core/Play/LaunchOrder.cs` (enum `LaunchScreen`: `Welcome`, `FirstLaunch`, `Home`; `First`, `Next(current, firstLaunchDone)`), unit tested. Like `FirstLaunch.cs` and `Tips.cs`, it is UI support in Core, not a game rule.
- **Launch only:** leaving a game, Rules, Settings and Back all go to the home screen, never to the welcome screen.
- **What it shows** (`WelcomeScreen`, drawn in code, no image files): the logo, Wild Jack drawn large, his greeting in a speech bubble when it fits, a Start button and the installed version (`Updates.InstalledVersion`) in the bottom-right corner.
  - Upright: logo, greeting, mascot and Start stacked and centered. Sideways and on desktops: the mascot on the left, the logo, greeting and Start in a column beside him.
  - The logo shrinks to fit the width (it's the name, as on the upright setup screen). The greeting hides when it would push the mascot below the minimum share. Phone safe-area insets are respected.
  - Turning the phone rebuilds the screen for the new orientation, as the menus do (ADR 0062); it calls `Device.AllowPortrait(true)` like them.
- **The exception to hiding the mascot:** the welcome screen is laid out by hand (a `Container`, not `FitContainer`), so ADR 0062's rule that hides the mascot on menus that don't fit beside him doesn't apply to it. The menus are unchanged and still hide him upright, as the author asked.
- **Minimum mascot share** of the screen height: 35% upright, 50% sideways and on desktops (`WelcomeScreen.MinPortraitMascotShare`, `MinLandscapeMascotShare`), enforced by `--layout-check`.
- **Ways on:** Start, a tap or click anywhere, Enter or Space, the controller's A, or the controller's Start button. Start is the only focusable control and has focus for controllers.
- **No timer.** Nothing waits on the entrance (the mascot fades in over 0.5 s, the bubble over 0.4 s after 0.3 s); input works during it, and the fade is skipped when the animation setting is Off.
- **Accessibility:** text sizes come from `Ui.FontSize` (Start 26, bubble 20, version 14); Start is fingertip-sized on phones (64 px high, ADR 0036); the version is full-opacity cream with high-contrast cards, 75% otherwise; the greeting is a polite live region and the screen is named "Welcome to Lock & Slam" for screen readers (ADR 0048); Start's description says "Or tap anywhere to continue".
- **Check and capture flags skip it:** `--smoke` (with `--lesson`, `--menu-check`, `--pile-check`), `--layout-check`, `--card-colors-check`, `--pad-check`, `--drag-check`, `--setup-shot`, `--screenshot`, `--fx-sheet` and `--card-sheet` all return before it, so no check waits on it. `--setup-shot=<path> --show=welcome` captures it (windowed).
- **Check:** `--headless --path game -- --phone --layout-check` (`LayoutCheck.CheckWelcome`, debug builds only, ADR 0044) builds the welcome screen off screen on the phone canvas sideways and upright and at 1440x900, at every text size. It fails when the mascot is below the minimum share, a part is off screen or overlaps the mascot, Start isn't focusable, or any way on fails (each pushed as input into a fresh screen). It prints one measurement line and one ways-on line per layout and size.
- **Measured** (headless, mascot height as a share of the canvas height; logs kept with the branch's review):

  | Layout | 100% | 115% | 130% | Greeting | Logo scale (100 / 115 / 130) |
  | ------ | ---- | ---- | ---- | -------- | ---------------------------- |
  | Phone sideways 1280x600 | 392x523 px, 87.2% | 86.7% | 86.2% | shown | 1.00 / 1.00 / 0.89 |
  | Phone upright 600x1280 | 552x736 px, 57.5% | 57.5% | 57.5% | shown | 1.00 / 0.88 / 0.77 |
  | Desktop 1440x900 | 595x794 px, 88.2% | 87.9% | 87.6% | shown | 1.00 / 1.00 / 0.89 |

  Start is 280x64 px and focusable in every layout; every way on works in every layout and size.

## Engine choices the author may change

- **Android back** keeps Godot's platform default; no handler was added, and the home screen doesn't go back to the welcome screen.
- **The welcome screen shows at every launch,** not only the first.

## Consequences

- Every launch takes one extra tap (or key or button) before the home screen.
- Players on a fresh install see the welcome screen, then "Before you play", then the home screen.
- New launch-time screens go into `LaunchOrder` and its tests.
- Not verifiable headless, left for the author: how it looks (no screenshot was taken; `--setup-shot` opens a window), real touch, a real controller's Start and A, Android back, rotation on a device, notch insets, the fade, TalkBack and Narrator reading the greeting and Start, and whether the greeting wraps well with the phone's real font metrics.
