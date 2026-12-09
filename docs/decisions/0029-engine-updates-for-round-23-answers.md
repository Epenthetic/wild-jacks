# 0029. Engine updates for the author's round-23 answers

- **Status:** Accepted
- **Date:** 2026-12-09

## Context

The author answered the open questions listed in the private `RULES.md` (appendix X). Some answers change engine behavior; others confirm it. Details of the rules stay in `RULES.md`.

## Decision

- Power-card targeting lives in `Round.BuildEffects`; it was updated to match the answer.
- Forfeited cards are held in a new `_returnedCards` list in `Round`, which the reshuffle in `DrawOne` and the sneak `Snapshot` include.
- `GameOptions.MaxDealByPlayerCount` and `HoardingLimitByPlayerCount` cover every player count up to `GameOptions.MaxPlayers`; `Game` rejects more players. (The hoarding limits for the new counts were added in round 24, extrapolated at the author's request.)
- Two follow-up questions are open in `RULES.md`. One is behind `GameOptions.AttackerCanAnswerOwnAttack` (off by default); the other is a single isolated method, `Round.EffectsOnGoingOut`.
- `TacticalAgent` walks stack targets the same way the engine does.

## Consequences

- Answering the follow-up questions means flipping one option default or editing one method.
- Larger custom games work in Core; the setup screen still offers only the standard counts until the settings menus (roadmap step 8).
