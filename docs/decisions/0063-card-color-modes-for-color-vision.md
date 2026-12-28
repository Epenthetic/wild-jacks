# 0063. Card color modes for color vision deficiencies

- **Status:** Accepted (amends [0042](0042-accessibility-settings.md): a Card colors setting replaces the four-color switch; each mode has a high-contrast variant, as in [0047](0047-high-contrast-cards.md))
- **Date:** 2026-12-28

## Context

ADR 0042 added one colorblind option, a four-color deck (diamonds blue, clubs green). Measured under simulated color vision, it doesn't help the players it was meant for: for deutan vision its hearts and clubs differ by only 7.0 (CIEDE2000), and they look almost alike. The author asked for card colors chosen by color vision need and, on 2026-12-27, picked: five modes (1a); start once the phone-menus work had merged (2a); no card skin system for now (3b). `Art.SuitColor` stays the one place suit colors come from.

## Decision

- **A "Card colors" dropdown** in Settings > Accessibility (also in the mid-game Settings, ADR 0058) replaces the Four-color deck checkbox. Each mode has a hint under the setting. A change repaints the sample cards and the cards on the table at once.
- **Five modes** (`CardColors` in `src/WildJacks.Core/Play/CardColors.cs`):

  | Mode | Normal, on `fbf6ea` (hearts, diamonds, clubs, spades) | High contrast, on `ffffff` | Hollow pips | Source |
  | ---- | ------------------------------ | ------------------------------ | ----------- | ------ |
  | Standard | b5322b, b5322b, 2a2420, 2a2420 | a80000, a80000, 000000, 000000 | none | Unchanged (ADR 0028, 0047) |
  | Four-color | b5322b, 1f5fa8, 2b7a3d, 2a2420 | a80000, 0b3fa0, 0a5c1f, 000000 | none | Unchanged (ADR 0042, 0047); a test pins the old values |
  | Red-green friendly | cc2200, 2266ee, 440066, 2a2420 | aa2222, 2244dd, 330055, 000000 | none | Okabe-Ito roles (vermilion, blue, black) plus a deep violet |
  | Blue-yellow friendly | c0281e, 9a2ccc, 1e7a3a, 2a2420 | aa2211, 7722cc, 116633, 000000 | none | Red, violet, green, black: tritan vision keeps the red-green axis, so diamonds move off blue |
  | Monochrome | 6e6862, 6e6862, 2a2420, 2a2420 | 595959, 595959, 000000, 000000 | diamonds, clubs | Two lightness levels, told apart within a level by hollow pips |

  The raw Okabe-Ito colors are too light for the contrast floor (vermilion D55E00 is 3.6:1 on the cream face), so the Red-green and Blue-yellow values were picked by a measured search near those hues: the best minimum difference under the targeted vision types, subject to the contrast floor.
- **Palettes are data in Core** (`CardPalettes`: one table keyed by mode and contrast, the card faces, names, hints, keys), like `Tips.cs` and `FirstLaunch.cs`. The tests measure exactly the values the game draws. `Art.SuitColor`, `Art.HollowPips` and `Art.CardFace` read the table; `Art.Paper` comes from `CardPalettes.Face`.
- **Contrast floor:** every normal palette is at least 4.5:1 on the card face (WCAG 2.x, AA text), every high-contrast palette at least 7:1 on white (ADR 0047). A test asserts this for all ten palettes.
- **Acceptance gate: CIEDE2000 of at least 20** between every two suits and between each suit and the card, under every vision type a mode targets.
  - Vision is simulated with the Machado, Oliveira and Fernandes (2009) matrices at full severity on linear sRGB (protan, deutan, tritan), and Rec. 709 relative luminance for achromatopsia; Lab uses D65. The CIEDE2000 code is checked against published pairs from Sharma, Wu and Dalal (2005) to 3 decimals.
  - Why 20: a difference of about 1 is just noticeable for large patches side by side in ideal viewing. Suits are small pips and indices, seen at a glance on phones in mixed light, and small marks need much larger differences (Szafir 2017, "Modeling Color Difference for Visualization Design"). A full-severity simulation is a model, not a person. So the bar is an order of magnitude above that, high enough that targeted pairs read as different colors rather than different shades. It separates the new modes (21.9 or more) from the four-color deck's 7.0, and it can still be met under the contrast floors, which cap lightness and are what limits these palettes.
- **Measured** (smallest suit-to-suit difference, with its pair, / smallest suit-to-card difference; `*` marks targeted vision types; H, D, C, S are the suits):

  | Mode | Contrast | Normal | Protan | Deutan | Tritan | Achromat |
  | ---- | -------- | ------ | ------ | ------ | ------ | -------- |
  | Four-color | normal | 31.8 (HS) / 45.3 | 12.0 (HC) / 40.1 | 7.0 (HC) / 42.0 | 10.0 (DC) / 48.8 | 1.4 (HD) / 39.4 |
  | Four-color | high | 32.5 (DS) / 58.6 | 7.7 (HC) / 55.2 | 10.1 (HC) / 52.3 | 13.3 (DC) / 55.7 | 0.9 (HC) / 52.2 |
  | Red-green friendly | normal | 28.4 (CS) / 50.1* | 24.1 (HS) / 47.9* | 24.5 (DC) / 41.1* | 13.8 (CS) / 45.3 | 1.1 (CS) / 37.8 |
  | Red-green friendly | high | 24.5 (DC) / 55.8* | 23.2 (CS) / 50.6* | 21.9 (DC) / 49.4* | 16.4 (CS) / 47.1 | 0.2 (HD) / 49.1 |
  | Blue-yellow friendly | normal | 33.4 (HS) / 45.9* | 11.6 (HC) / 40.5 | 9.8 (HC) / 42.1 | 25.4 (HD) / 45.2* | 0.3 (HD) / 39.8 |
  | Blue-yellow friendly | high | 35.0 (CS) / 54.4* | 8.6 (HC) / 50.2 | 12.2 (HC) / 50.3 | 31.6 (DS) / 50.9* | 0.2 (HC) / 49.0 |
  | Monochrome | normal | same fill 22.8 / 40.5 | same fill 22.8 / 40.6 | same fill 22.9 / 40.3 | same fill 22.8 / 40.4 | same fill 22.8 / 40.4* |
  | Monochrome | high | same fill 25.9 / 48.7 | same fill 25.9 / 48.7 | same fill 25.9 / 48.7 | same fill 25.9 / 48.7 | same fill 25.9 / 48.7* |

  Standard keeps two pairs at 0.0 by design (it's two colors). The tightest targeted cell is Red-green friendly, high contrast, deutan: 21.9 (diamonds and clubs). The Four-color and Standard modes target only normal vision and are kept for players who know them.
- **Monochrome's hollow pips:** clubs and spades, and hearts and diamonds, share a lightness level (0.0 apart), so diamonds and clubs are drawn hollow: the full shape, then the same shape at 50% in the card face color, on pips and index suits alike. Under achromatopsia, pairs closer than 20 must differ in hollow versus filled; only those two pairs are that close, and same-fill pairs are 22.8 apart (25.9 in high contrast). The other modes have no hollow pips, and a test asserts both.
- **Face-card tints unchanged** in every mode (ADR 0042): only pips and indices change. The pictures already differ in lightness, and the indices name the suit.
- **Saved settings:** a new `card_colors` key holds the mode's key (`standard`, `four-color`, `red-green`, `blue-yellow`, `monochrome`). When it's missing or unknown, the old `four_color_deck` switch is read (true means Four-color), then Standard. `four_color_deck` is still written (true only for Four-color), so an older build reads something sensible.
- **Dev flags** (debug builds only, ADR 0044): `--card-colors=<mode>` previews a mode without saving it, and an unknown mode prints the valid keys and exits 1; `--four-color` stays as an alias for `--card-colors=four-color`. `--card-colors-check` (headless) draws the full deck and a card back in every mode and both contrasts, checks that `Art.SuitColor` matches the palette and fails on any managed exception.
- **No card skins (3b):** no skin or theme system. Modes are one fixed table in Core.

## Consequences

- New card art has to keep suit colors coming from `Art.SuitColor` and honour `Art.HollowPips`. A new mode or palette change has to pass the measured test and the contrast floor.
- The graphics overhaul (roadmap 12) styles the Standard look; the card color modes and high-contrast cards override it.
- Not verified yet: how the modes look on a real phone screen (hues, and whether the hollow pips read at small index sizes; clubs give the least even outline), the dropdown on a phone, live repaint mid-game, migration of a saved `four_color_deck=true` on a real device, and feedback from players with color vision deficiencies. The simulation is a model; their feedback is the real test.
