# 0038. First phone playtest: hand visibility, inspecting, menus

- **Status:** Accepted, amended by [0062](0062-phone-menus-text-size-orientation-first-launch.md) ("Menus fill the phone screen" is replaced: phone menus draw at a fixed menu scale, use the width and scroll instead of scaling to fit, so Text size applies)
- **Date:** 2026-12-10

## Context

The author played the v0.1.0-rc4 APK on an Android phone and reported:

1. The menus didn't use the screen. They stayed one size in the middle.
2. The hand display dropdown was too small for large fingers.
3. It wasn't clear from the visuals how to inspect a play.
4. Showing a card count on each seat removes the reason to watch how hands are displayed.
5. The Call out button sat under the camera notch (still usable).

Cards were otherwise easy to play.

## Decision

- **No card counts on seats** (both layouts). Each seat shows its hand only as everyone sees it:
  - spread cards as a fan of backs;
  - a stack as one card with a thicker edge;
  - an oversized hand as the same standard fan, whatever its size.
  
  The life total stays as text.
- **No draw pile count** (both layouts). The draw pile is labeled "Draw", or "Draw (empty)" when it runs out, and the table info no longer lists its size.
- **Plays drawn as cards:** the plays list shows each play's cards. An uninspected stack is its top card with backs tucked under it. Inspecting spreads every card face up, and the button turns into "Hide". Inspect is only offered for plays of more than one card. In sneak-card games, a one-line hint explains that a stack shows only its top card and that others see you inspecting. Inspecting stays in the plays list (the drawer on phones), so the player still has to go and do it.
- **Menus fill the phone screen:** `FitContainer` centers the setup and settings screens and, on phones, scales them to about 94% of the screen. Desktop menus are unchanged.
- **Larger dropdowns on phones:** popup menus (hand display, call out, and the menu dropdowns) use a 26 px font and 30 px row spacing. Popups are separate windows that don't scale with the screen.
- **Safe area:** on mobile, the table's margins add the display's safe-area insets (notch, rounded corners). They're rechecked twice a second, because the phone can turn to the other landscape side without resizing the screen.
- **Drawer:** "Close" moved to the top. The plays and log scroll, so a long plays list can't push controls off screen. The drawer sits above the card-flight layer.

## Consequences

- Players count opponents' cards and the draw pile by eye, as at a real table.
- Menus can change size when content changes (for example switching to a custom game), because the scale fits the content.
- The safe-area handling can only be checked on a device; desktop previews show no insets.
