# 0025. The tactical agent weighs Lock risk and is tuned by measurement

- **Status:** Accepted, amended by [0061](0061-tactical-agent-plays-seven-eight-nine-mixes.md)
- **Date:** 2026-12-09
- **Amends:** [0024](0024-tactical-agent-default-opponent.md)

## Context

Simulations of one `TacticalAgent` against `SimpleAgent`s (dealer rotated separately, 2,000 rounds per table size) showed it winning 39% of 2-player rounds (fair: 50%) and 28% of 3-player rounds (fair: 33%). The cost came almost entirely from its Lock caution, which refused to set up any run regardless of the odds, and from a suit-following bonus that rewarded keeping cards in hand.

## Decision

- Lock caution is scaled by risk: the penalty is `LockRiskPenalty` times the chance that the next player holds the cards to finish the Lock. The chance is hypergeometric over the cards the agent hasn't seen (not in its hand, not on the pile since the last reshuffle).
- A per-card bonus (`ShedWeight`) rewards playing more cards.
- The weights live in a `TacticalTuning` record passed to the agent, so they can be swept in a simulation without code changes.
- In sneak games the agent is built with `seesWholeStacks: false` and counts only the top card of others' plays, matching what a human sees.
- A seeded test (`It_holds_its_own_against_simple_agents`) fails if tuning drops the default opponent below a set win rate at 2, 3 or 4 players.

## Consequences

- Measured result: about 50% at 2 players, 37% at 3 and 33% at 4. It concedes about half as many Locks as `SimpleAgent`.
- The trade-off is explicit: stronger caution (`LockRiskPenalty` 1000 to 2000) concedes even fewer Locks but drops the 2-player rate back to 43–45%. The agent now takes a long shot when the missing card is unlikely to be with the next player.
