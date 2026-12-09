# 0018. Challenge windows span turns; early catches undo, late catches penalize

- **Status:** Accepted; late catch confirmed by the author; amended by [0020](0020-public-inspecting-and-sneak-hand-limits.md)
- **Date:** 2026-12-09
- **Supersedes:** [0016](0016-sneak-cards-undo-by-snapshot.md)

## Context

The author decided that a play can be challenged during the pause between turns and through the next turns of other players, not just until someone acts. Other players also see only a stack's top card unless they inspect it. By the time a challenge lands, other players may have drawn, played or been attacked. Rewinding all of that would undo their legitimate turns.

## Decision

- Every play opens a `ChallengeWindow`. Each turn an other player starts uses one up, and the window closes after `GameOptions.ChallengeTurns`. `Challenge(player, playsBack)` names which recent play is challenged.
- Sneak plays also keep a `Snapshot` (as in 0016).
- **Early catch:** nothing has happened since the play, or the round is in its between-rounds window. The snapshot is restored exactly, the penalty is drawn and the turn moves on.
- **Late catch:** something has happened since. Later turns stand. The player takes back the stack's cards still in the piles, draws the penalty and skips their next turn (`SkipReason.CaughtSneaking`). If the stack was still on top, the card beneath is face up again.
- What counts as "something has happened" (`Fresh`): any successful action except arranging or displaying a hand, inspecting, or the sneaking player's own announcement.
- `InspectPlay(player, playsBack)` reveals a recent play to one player through `PlayInspected`. Presentation shows it only to that player and otherwise shows each stack's top card in sneak games (ADR 0011).

## Consequences

- New mutable state in `Round` must still be added to `Snapshot`.
- Penalties, window length and stack limits are all `GameOptions`.
- Late catches are approximate by design. If the author wants different handling, it's confined to `TakeBack` and `TryChallenge`.
