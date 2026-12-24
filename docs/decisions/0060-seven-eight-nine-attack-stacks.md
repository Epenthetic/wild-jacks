# 0060. 7s and 8s stack in any order; 9s can end an attack stack

- **Status:** Accepted (extends [0046](0046-practice-round-and-tips.md): an eleventh tip; followed [0010](0010-open-questions-behind-options.md) until the author confirmed the new setting's default in round 29; amended by [0061](0061-tactical-agent-plays-seven-eight-nine-mixes.md): `TacticalAgent` now plays the new stacks)
- **Date:** 2026-12-23

## Context

On 2026-12-23 the author changed the stacking rules (`RULES.md` Appendix AC, round 28). This replaces two earlier rules decisions, both recorded in `RULES.md` rather than in a decision record:

- the 2026-12-09 rule that 7s never stack directly with 8s (Appendix V, round 21);
- the single custom-game switch for mixing power cards (Appendix A), which until now covered only Jokers with 7s and 8s.

The rules themselves are in `RULES.md` "Stacking power cards", "Skips are final", "Answering stacked power cards", "Mixing power cards" and "Two 9s". This record covers how the engine and the table carry them out.

## Decision

- **A separate switch.** `GameOptions.AllowSevenEightNineStacks` turns on both direct 7/8 mixes and 9s ending an attack stack. It is independent of `AllowMixedPowerStacks` (Jokers with 7s and 8s), as the author chose. It is **on** in standard games (confirmed by the author, RULES.md Appendix AD). With it off, the old stacking rules apply exactly. Custom games show it as the checkbox "Allow 7s with 8s, and 9s to end attacks", right after "Allow mixed power-card stacks" (`SetupScreen`).
- **Stack checks.** `Round.Chains` allows 7/8 to 7/8 and 7/8/Joker to 9 under the new switch; Joker to 9 follows the author's answer that Jokers work like 7s. A 9 leads only into another 9 through the existing same-rank rule, so a 9 can't start a mixed stack and nothing but 9s can follow one. Joker with 7 or 8 stays under `AllowMixedPowerStacks`.
- **Ending 9s and turn order.** `Round.EndingNines(cards)` (public, static) counts the 9s that end an attack stack; it is 0 for a stack of only 9s. `ResolvePlay` hands such a stack to `ResolveEndingNines`:
  - every effect is applied at once, worked out in the old direction (9s add no effect);
  - the direction reverses once per 9;
  - then going out is checked as before, and the next turn starts: with an even count, the player after the last player hit; with an odd count and 3 or more players, the last player hit; with an odd count and 2 players, the player who played the stack. If that player is no longer active, the turn goes to the next active player after the last player hit.
- **No answer.** A stack ending in 9s never opens an `AwaitingAnswer` phase, so `PendingAttack` stays null. Answering still needs a Draw as the last card.
- **Sneak cards and Lock.** No new code paths: `SplitSneakCards` uses the same `Chains`, and the sneak snapshot already holds the direction, so inspecting replays the same order and an early catch restores it. Ending 9s count toward a Lock like any cards on the pile (an engine choice to confirm).
- **A one-time tip.** `Tip.NinesTurnBack`, added at the end of the enum because tip names are saved in player settings (ADR 0046). It shows the first time a player plays a stack ending in an odd number of 9s while 3 or more players are active, as the author asked.
- **An assisted-mode hint.** When the selected stack is valid, ends in an odd number of 9s, 3 or more players are active and the last player hit isn't the player, assisted mode names the player who gets the turn and says play goes the other way. The existing "comes back around to you" warning already follows the new turn order, because `Round.PreviewEffects` matches the engine.
- **Computer players** don't build the new mixes: `SimpleAgent` and `TacticalAgent` are unchanged. *(Since [ADR 0061](0061-tactical-agent-plays-seven-eight-nine-mixes.md), `TacticalAgent`, the table's opponent, plays them when the switch is on; `SimpleAgent` still doesn't.)*

## Consequences

- The author confirmed the four engine choices on 2026-12-23 (RULES.md Appendix AD): the setting is on by default, going out on a stack ending in 9s and Lock with 9s follow the existing rules, and with an odd number of ending 9s the last player hit plays next even when that is the player who played the stack.
- Computer players never use the new stacks, so they are easier opponents against them, and the smoke runs don't play them through the UI. *(No longer true since [ADR 0061](0061-tactical-agent-plays-seven-eight-nine-mixes.md): computer players use them, and smoke runs print each one played.)* Unit tests cover each case with 4 and 2 players (`AttackStackMixTests`).
- The old test of the 7/8 ban now runs with the new switch off.
- The checkbox, the tip and the hint haven't been seen on screen yet: agents run the game headless only.
