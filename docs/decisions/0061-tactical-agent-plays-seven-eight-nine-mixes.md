# 0061. The tactical agent plays the 7/8/9 mixes

- **Status:** Accepted (amends [0024](0024-tactical-agent-default-opponent.md) and [0025](0025-tactical-agent-tuned-by-measurement.md); follows [0060](0060-seven-eight-nine-attack-stacks.md))
- **Date:** 2026-12-23

## Context

ADR 0060 added the author's round-28 stacking rules (7s and 8s in any order, 9s ending an attack stack, `GameOptions.AllowSevenEightNineStacks`), but left both computer players unchanged: `TacticalAgent` only built same-rank and Joker stacks, so it never played the new mixes and the smoke runs never showed one. Before the next test release the author asked for the computer players to learn them.

## Decision

- **Candidates.** `TacticalAgent` adds, from a legal first 7, 8 or Joker, every order of attack cards up to 4 long, each followed by none to all of its 9s. A stack is offered only when the new static `Round.IsSevenEightNineMix` says it uses a 7/8 mix or ending 9s **and** `Round.CheckStack` accepts it. The agent holds no stacking rules of its own. With the switch off, `CheckStack` rejects every such stack, so the agent's candidates, scores and random draws are exactly as before.
- **Scoring.** The existing attack scoring already follows the targets the way the engine does (an 8 then a 7 skips one player and makes the next draw; hitting itself keeps its penalty). A new ending-9s term uses `Round.PreviewEffects` and `Round.EndingNines`:
  - a bonus when the ending 9s stop the last Draw being answered;
  - with 2 players and an odd number of 9s, a bonus for getting the turn back;
  - with 3 or more players and an odd number of 9s, a cost for handing the turn to the last player hit, larger when that player will be close to going out; a final 8's skip value is dropped then, because the skipped player plays next.
- **Weights in `TacticalTuning`** (ADR 0025's structure): `SealedDrawBonus`, `ExtraTurnBonus`, `TurnBackBase` and `TurnBackThreatWeight`. Their defaults state the intent; they aren't tuned to an optimum (see Consequences).
- **No difficulty levels.** There is one `TacticalAgent`, and `LocalTable` builds every computer player the same way, so there is nothing to set per level.
- **`SimpleAgent` is unchanged.** It builds same-rank stacks only and stays the simple baseline for tests and simulations.
- **Smoke runs** print each 7/8/9 mix played; the default seed plays several ([tech-stack.md](../tech-stack.md)).

## Consequences

- Measured on fixed seeds with standard options, 1,000 rounds per table size of computer players only: from no mixes at all, they now play about 93 mixes per 100 rounds with 2 players, rising to about 239 with 6.
- Head to head (2,000 rounds per size, seats and dealer rotated), one new agent among old ones wins 53.6%, 35.7%, 26.8% and 22.5% of rounds with 2 to 5 players (fair share 50%, 33.3%, 25%, 20%). Against `SimpleAgent`s it gains up to about 2 points at 3 and 4 players and stays level at 2, so `It_holds_its_own_against_simple_agents` still passes.
- With the switch off, 2,500 rounds over 2 to 6 players gave round logs identical to the old agent's, with no new mixes. No run stalled or made an illegal move.
- The new weights hardly matter: defaults, all zero, cautious and eager settings all came within about half a point of each other. The gain comes from having the mixes as candidates at all.
- Players who leave the switch on now face opponents who use the new stacks, which ADR 0060 had noted they didn't.
- New agent tests cover 8 then 7 against a player close to going out, the same hand with the switch off, never attacking itself, sealing a 7 with a 9 with 2 players, not handing the turn back to a player with 1 card, and seeded 4-player games with the switch on and off.
