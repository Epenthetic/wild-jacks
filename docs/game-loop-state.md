# Game loop and engine state

_Last updated: 2026-12-23. Update in the same commit as any change to phases, actions, events or the game flow._

This describes how the engine moves through a game. It names mechanics but doesn't restate the rules; values (counts, timings, penalties) live in `GameOptions`, and the rules themselves in [RULES.md](../RULES.md).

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
        │      │ draw / play / end turn │ answerable attack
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
| `AwaitingPlay` | `CurrentPlayer` | `DrawCard`, `PlayCards`, `EndTurn` (after drawing) | `Announce`, `CallOut`, `ArrangeHand`, `SetHandDisplay`, `InspectPlay`, `StopInspecting`, `ReviewPlays`, `StopReviewing`, `Challenge` |
| `AwaitingAnswer` | `CurrentPlayer` = last player hit by the attack | `PlayCards` (one card, an answer), `AcceptAttack` | `Announce`, `CallOut`, `ArrangeHand`, `SetHandDisplay`, `InspectPlay`, `StopInspecting`, `ReviewPlays`, `StopReviewing`, `Challenge` |
| `Cooldown` | anyone | none | `Announce` (Lock only), `ArrangeHand`, `SetHandDisplay`, `InspectPlay`, `StopInspecting`, `ReviewPlays`, `StopReviewing`, `Challenge` |
| `Finished` | nobody | none | none |

- Turn actions are also held back until `NextTurnActionAt`: the reaction delay after each play (`GameOptions.TurnReactionDelay`, provisional value). Announcements and callouts are never delayed.
- Attacks that can't be answered resolve at once, without an `AwaitingAnswer` phase. That includes an attack stack ending in 9s (`GameOptions.AllowSevenEightNineStacks`): its effects resolve in the old direction, then each 9 reverses play, and an odd number of 9s starts the turn of the last player hit (in a 2-player game, the attacker) instead of the player after them (RULES.md "Stacking power cards", [ADR 0060](decisions/0060-seven-eight-nine-attack-stacks.md)).
- Forfeited players can't act. Their cards stay in play ([ADR 0029](decisions/0029-engine-updates-for-round-23-answers.md)).
- `Round.PreviewEffects(player, cards)` lists a play's effects without playing it, for assisted-mode warnings (ADR 0029).
- `Challenge` works only when `GameOptions.SneakCardsAllowed` is on. Each play can be challenged until `ChallengeTurns` turns by other players have started. An early catch restores the round to just before the play, so the phase can go from `AwaitingAnswer` back to `AwaitingPlay` (a sneak play can't go out). A late catch leaves later turns standing and skips the player's next turn ([ADR 0018](decisions/0018-challenge-windows-early-and-late-catches.md), [0020](decisions/0020-public-inspecting-and-sneak-hand-limits.md)).

### Time

- `Round.Now` advances only via `Round.Tick(elapsed)` ([ADR 0006](decisions/0006-explicit-game-clock.md)).
- Timed things: callout windows, the cooldown after going out, the reaction delay between turns.
- Counted in turns, not time: how long a Stacked or Split hand display lasts, each display's per-round budget, and how long a play can be challenged.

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
| `InspectPlay(player, playsBack)` | See every card of one of the reviewable plays. The cards are private; that you're inspecting is public. |
| `StopInspecting(player)` | Close the inspect view. |
| `ReviewPlays(player)` | Look back at the pile: open the view of the reviewable plays. Public: everyone sees who is looking (`Round.IsReviewing`, `SeatView.IsReviewing`). Changes nothing else; the round doesn't pause ([ADR 0059](decisions/0059-looking-back-at-the-pile.md)). |
| `StopReviewing(player)` | Close the view of the reviewable plays. |
| `Challenge(player, playsBack)` | Challenge a recent play for a sneak card (sneak games only); `playsBack` 0 is the latest. |

### Events (`GameEvent`)

`RoundStarted`, `TurnStarted`, `CardDrawn`, `DiscardReshuffled`, `CardsPlayed`, `DirectionChanged`, `AttackPending`, `PlayerSkipped`, `PlayerForfeited`, `HoardingWarningIssued`, `HoardingWarningCleared`, `Announced`, `CalledOut`, `WrongCallout`, `HandArranged`, `HandDisplayChanged` (`Expired` when a timed display reverts), `PlayInspected`, `InspectingStopped`, `ReviewingPlays`, `ReviewingStopped`, `SneakCaught` (`Late` for a late catch), `WrongChallenge`, `PlayerWentOut`, `HandsSwapped`, `RoundEnded`.

Private data in events (drawn cards, hand order, the cards in `PlayInspected`) must be filtered per viewer, and in sneak games other players see only a stack's top card unless they inspect it. The filtering is done by the presentation layer ([ADR 0011](decisions/0011-hidden-information-in-presentation.md)).

### Round results

`RoundResult(Outcome, Reason, Winner, PointsLost, HoardingForfeits)` with `RoundEndReason`: `WentOut`, `Lock`, `Slam`, `SlamReversal`, `LastPlayerStanding`, `Cancelled`.

### Queries for UI and agents

`HandOf`, `StatusOf`, `TopCard`, `ChosenSuit`, `Direction`, `DrawPileCount`, `PendingAttack`, `HasDrawnThisTurn`, `IsLegalSingle`, `HasLegalPlay`, `CheckStack`, `EndingNines` (static: how many 9s end an attack stack), `IsSevenEightNineMix` (static: the stack uses a 7/8 mix or ending 9s; for agents and smoke reports), `CheckAnswer`, `CanCallOut`, `IsLockOnPile`, `Reminders`, `PlayHistory`, `ReviewablePlays`, `DisplayOf` (returns Overflow when forced), `CanChallenge`, `InspectingOf` (public indicator), `IsReviewing` (public indicator), `OpenSneakPlaysBack`, `CooldownEndsAt`, `TopRunLength`, `Log`. On `Game`: `UpcomingDealer` (fixes the random first dealer so they can choose the deal size).

`IsLockOnPile`, `OpenSneakPlaysBack` and `CanCallOut` are for agents and assisted mode; standard play must not show them to players. Players may only review `ReviewablePlays`, not the full `PlayHistory` ([ADR 0014](decisions/0014-limited-play-review.md)).

## Driving a round

- **UI:** use `LocalTable` (ADR 0023). It ticks the round, lets bots think and react on a timer, settles finished rounds with `Game.FinishRound`, and moves through its stages: `ChoosingDealSize` (human dealer), `Playing`, `RoundOver`, `GameOver`. Draw from `TableView`, never from `Round` directly.
- **Eliminated human:** `HumanEliminated` turns true and the human watches; while watching, `RoundOver` advances by itself after `TableTiming.WatchRoundBreak` (`NextRoundIn` gives the countdown). The UI offers "Keep watching" or "End game".
- **Simulations/tests:** `RoundRunner.Step` / `PlayOut` give each agent a chance to react, then let the current player move, ticking through delays and the cooldown.
