# Game loop and engine state

_Last updated: 2026-12-09. Update in the same commit as any change to phases, actions, events or the game flow._

This describes how the engine moves through a game. It names mechanics but doesn't restate the rules; values (counts, timings, penalties) live in `GameOptions`, and the rules themselves in the private `RULES.md`.

## Game level (`Game`)

```text
new Game(options, players, rng)
   │
   ▼
StartRound(dealSize) ──► Round in play ──► Round.Result set
   ▲                                            │
   │                                            ▼
   └──────── next dealer chosen ◄──── FinishRound(): apply points,
             (unless a winner)               eliminations, expulsions
```

- `PlayersInGame`, `AllowedDealSizes`, `LifePoints`, `NextDealer`, `Winner`.
- The first dealer is random (from the injected `Random`); later dealers come from the previous round's results.

## Round level (`Round`)

### Phases (`TurnPhase`)

```text
            deal + starting card
                    │
                    ▼
        ┌──► AwaitingPlay ──────────────┐
        │      │ draw / play / end turn │ play with 7, 8 or Joker
        │      │                        ▼
        │      │                 AwaitingAnswer
        │      │                  │ accept or answer (one card)
        │      ◄──────────────────┘
        │      │
        │      │ a player empties their hand
        │      ▼
        │   Cooldown ── Tick past the window, or a valid claim ──► Finished
        │
        └── (from any in-play phase) a called Lock, last player standing,
            or a cancelled round ──────────────────────────────────► Finished
```

| Phase | Who may act | Turn actions | Out-of-turn actions |
| ----- | ----------- | ------------ | ------------------- |
| `AwaitingPlay` | `CurrentPlayer` | `DrawCard`, `PlayCards`, `EndTurn` (after drawing) | `Announce`, `CallOut`, `ArrangeHand`, `SetHandDisplay`, `Challenge` |
| `AwaitingAnswer` | `CurrentPlayer` = last player hit by the attack | `PlayCards` (one card, an answer), `AcceptAttack` | `Announce`, `CallOut`, `ArrangeHand`, `SetHandDisplay`, `Challenge` |
| `Cooldown` | anyone | none | `Announce` (Lock only), `ArrangeHand`, `SetHandDisplay`, `Challenge` |
| `Finished` | nobody | none | none |

- Turn actions are also held back until `NextTurnActionAt`: the reaction delay after each play (`GameOptions.TurnReactionDelay`, provisional value). Announcements and callouts are never delayed.
- Forfeited players can't act.
- `Challenge` exists only when `GameOptions.SneakCardsAllowed` is on. A caught sneak restores the round to just before the play, so the phase can go from `AwaitingAnswer` or `Cooldown` back to `AwaitingPlay` ([ADR 0016](decisions/0016-sneak-cards-undo-by-snapshot.md)).

### Time

- `Round.Now` advances only via `Round.Tick(elapsed)` ([ADR 0006](decisions/0006-explicit-game-clock.md)).
- Timed things: callout windows, the cooldown after going out, the reaction delay between turns.
- Counted in turns, not time: how long a Stacked or Split hand display lasts.

### Actions (`PlayerAction`)

| Action | Purpose |
| ------ | ------- |
| `DrawCard(player)` | Draw one card (reshuffles the discard pile beneath the face-up card if needed). |
| `PlayCards(player, cards, chosenSuit?, announce?)` | Play a card or stack in order; during an attack it's an answer. `announce` makes announcements with the play. In sneak games a stack may hide sneak cards. |
| `EndTurn(player)` | End the turn without playing, after drawing. |
| `AcceptAttack(player)` | Take the pending attack's effects. |
| `Announce(player, kind)` | "Last card" or "Lock", any time. |
| `CallOut(player, target)` | Call out a missed "Last card"; a wrong callout penalizes the caller. |
| `ArrangeHand(player, order)` | Reorder your own hand. |
| `SetHandDisplay(player, display, splitStackCount)` | Choose how your hand is shown to everyone ([ADR 0015](decisions/0015-hand-display-state.md), [0017](decisions/0017-display-limits-and-overflow-in-core.md)). |
| `Challenge(player)` | Challenge the latest play for a sneak card (sneak games only). |

### Events (`GameEvent`)

`RoundStarted`, `TurnStarted`, `CardDrawn`, `DiscardReshuffled`, `CardsPlayed`, `DirectionChanged`, `AttackPending`, `PlayerSkipped`, `PlayerForfeited`, `HoardingWarningIssued`, `HoardingWarningCleared`, `Announced`, `CalledOut`, `WrongCallout`, `HandArranged`, `HandDisplayChanged` (`Expired` when a timed display reverts), `SneakCaught`, `WrongChallenge`, `PlayerWentOut`, `HandsSwapped`, `RoundEnded`.

Private data in events (drawn cards, hand order) must be filtered per viewer by the presentation layer ([ADR 0011](decisions/0011-hidden-information-in-presentation.md)).

### Round results

`RoundResult(Outcome, Reason, Winner, PointsLost, HoardingForfeits)` with `RoundEndReason`: `WentOut`, `Lock`, `Slam`, `SlamReversal`, `LastPlayerStanding`, `Cancelled`.

### Queries for UI and agents

`HandOf`, `StatusOf`, `TopCard`, `ChosenSuit`, `Direction`, `DrawPileCount`, `PendingAttack`, `HasDrawnThisTurn`, `IsLegalSingle`, `HasLegalPlay`, `CheckStack`, `CheckAnswer`, `CanCallOut`, `IsLockOnPile`, `Reminders`, `PlayHistory`, `ReviewablePlays`, `DisplayOf` (returns Overflow when forced), `CanChallenge`, `IsSneakOnPile`, `Log`.

`IsLockOnPile`, `IsSneakOnPile` and `CanCallOut` are for agents and assisted mode; standard play must not show them to players. Players may only review `ReviewablePlays`, not the full `PlayHistory` ([ADR 0014](decisions/0014-limited-play-review.md)).

## Driving a round

- **UI:** apply the player's actions, let `IAgent`s act for computer seats, and call `Tick` every frame.
- **Simulations/tests:** `RoundRunner.Step` / `PlayOut` give each agent a chance to react, then let the current player move, ticking through delays and the cooldown.
