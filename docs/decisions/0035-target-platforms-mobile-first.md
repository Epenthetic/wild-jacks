# 0035. Target platforms: mobile first

- **Status:** Accepted, amended by [0055](0055-app-id-and-unsigned-ios-build.md) (an unsigned iOS build check runs in CI on a macOS runner without Apple signing; installable iOS builds still need signing)
- **Date:** 2026-12-10

## Context

The author named mobile (Android and iOS) as the primary platform, with Windows next. The long-term list is Windows, Xbox, Android, macOS, iOS, PlayStation and Switch 1/2. The author asked whether a UWP build could cover Windows and Xbox, and whether Macs can run the mobile app.

Findings (December 2026, Godot 4.7.2 .NET):

- Android and iOS exports work for C# projects but are still labeled experimental. iOS builds use NativeAOT and must be exported on a Mac. Android needs a newer .NET SDK than desktop.
- Godot 4 has no UWP export. Windows ships as a normal desktop build, which the Microsoft Store also accepts. Xbox isn't reached through UWP.
- Console exports (PS5, Xbox Series, Switch, Switch 2) come through the porting technology W4 Games donated to the Godot Foundation in December 2026. It's free but only for developers licensed by each console maker, and the timeline per platform isn't final. C# support on each console must be confirmed when access is granted.
- Apple Silicon Macs can run iPhone and iPad apps from the App Store if the developer allows it. A native macOS export costs little more, because the code is the same.

## Decision

- **Order:** Android and iOS first, then Windows. macOS and Linux desktop builds come along because CI already builds desktop. Consoles come later, through the Godot Foundation's console program once the author is licensed.
- **Design for touch first:** layouts must work on phone screens and with touch (tap to select, drag to reorder, no hover-only information). Mouse, keyboard and controller are added on top (ADR 0033).
- **Phone orientation (author, 2026-12-10):** landscape is the priority. Portrait is also wanted for 2-4 players, as an accessibility choice (one-handed play). Games of 5-6 players are landscape only. Until a portrait layout exists, `project.godot` sets handheld orientation to sensor landscape (`window/handheld/orientation=4`); a portrait-capable table will switch at runtime with `DisplayServer.ScreenSetOrientation`.
- **Keep the rules engine portable:** `WildJacks.Core` stays free of Godot and platform code, so any front end can use it.
- CI gains Android (done in ADR 0037), then iOS export jobs when mobile work starts. The iOS job needs a macOS runner and Apple signing.

## Consequences

- The current table layout (desktop size, 1440x900) must be reworked for phones before a mobile release: landscape first (done in ADR 0036), then a portrait layout for 2-4 players (done in ADR 0041).
- The experimental label on C# mobile is a risk: test on real devices early and keep Godot up to date.
- Console work needs developer program applications (Microsoft, Sony, Nintendo) well before it starts.
