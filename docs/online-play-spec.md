# Online play: specification (draft)

_Status: **Draft for the author's review.** No code is written until the author approves it, and the open decisions in [section 9](#9-decisions-for-the-author) are settled. Written 2026-12-19 from the code at `main` `d08ea4a`. Once accepted, the decisions here become decision records, and this file is kept current as the design changes._

This spec covers how Wild Jacks (game name Lock & Slam) could be played online. It says what the existing engine already gives us, what has to be built, which choices the author has to make, and in what order to build it. It covers no rules changes. Where online play raises a rules question, it's listed for the author in [section 9](#9-decisions-for-the-author).

## 1. Goals and non-goals

**Goals for the first online version:**
- 2-6 players in one game across Windows, Linux and Android. iOS joins when its export exists (ADR 0035, 0037).
- The same rules as local play, run by the same rules engine (`WildJacks.Core`), with no second implementation.
- Hidden cards stay hidden. No client ever receives a card it may not see, so a modified client can't cheat by reading memory or traffic.
- The timed calls (Lock, "Last card", Slam, challenges) feel fair at normal mobile latency.
- Low running cost and little operations work for a one-person project.

**Not in the first version** (each can come later): public matchmaking with strangers, rankings, accounts with profiles or friends lists, chat, spectators who aren't in the game, replays, and a web client (C# can't export to the web, [tech-stack.md](tech-stack.md)).

## 2. What the engine already gives us

The engine was built with online play in mind ([ADR 0002](decisions/0002-pure-csharp-rules-engine.md), [0004](decisions/0004-actions-in-events-out.md), [0005](decisions/0005-deterministic-randomness.md), [0006](decisions/0006-explicit-game-clock.md), [0011](decisions/0011-hidden-information-in-presentation.md)), and the code bears that out:

- **No Godot in Core.** `WildJacks.Core` is plain .NET 8, so a server can host it unchanged, as ADR 0002 intended.
- **Actions in, events out.** `Round.Apply(PlayerAction)` and `Round.Tick(TimeSpan)` are the only ways a round changes ([game-loop-state.md](game-loop-state.md)). There are 11 action types and 23 event types, all plain data with no delegates or engine references.
- **An explicit clock.** Rules code never reads the wall clock and uses no floating point, so whoever calls `Tick` owns time.
- **Per-viewer views.** `TableView.For` already builds what one seat may see, and `EventText` already hides other players' private events. The hidden-information gate is tested (ADR 0049).

**What's missing,** to be built after approval:

| Gap | Where | Needed for |
|---|---|---|
| No serialization: `Card` has a private constructor, and `PlayerAction`/`GameEvent` are polymorphic | `Cards/Card.cs`, `Rules/Model.cs` | Any network protocol |
| Events carry private cards: `CardDrawn.Card`, `HandArranged.Order`, `PlayInspected.Cards`, `SneakCaught.Cards`, and in sneak games the whole `CardsPlayed.Cards` stack | `Rules/Model.cs` | A per-viewer **event projection** (filtered events, not strings) |
| `Round.Apply` accepts an action for any seat; only `LocalTable` checks the seat | `Round.cs`, `Play/LocalTable.cs` | The server binding each connection to its seat |
| No action for the dealer's deal-size choice or for "next round" | `Rules/Game.cs`, `Play/LocalTable.cs` | Protocol messages for game flow |
| Errors are English sentences | `Round.cs` | Error codes the client can translate and act on |
| One shared `Random` for dealing, bots and timing jitter, and release games are unseeded; `System.Random` is also not secure enough for online dealing | `Play/LocalTable.cs`, `game/scripts/Main.cs` | A secure dealing source on the server, separate from bots (section 3), and reproducible games only from a server-held secure seed (also corrects ADR 0005's replay claim) |
| The Godot table reads `Round` directly in about 10 places | `game/scripts/TableScreen.cs` | An online client, which has only its own view and events |
| The Android build has no internet permission (since ADR 0065 it has, for the update check, so this gap is closed) | `game/export_presets.cfg` | Any online play on phones |

## 3. Architecture: a server that owns the game

**Recommendation: server-authoritative.** One server process owns each game's `Game`, `Round`, random numbers and clock. Clients send actions and receive only what their seat may see.

```text
 Phone / PC client (Godot)                    Game server (.NET 8, no Godot)
 ┌──────────────────────────┐   actions    ┌───────────────────────────────────┐
 │ TableScreen (rendering)  │ ───────────▶ │ Room: Game + Round + Random       │
 │ ClientTable (new):       │              │  - binds each connection to a seat │
 │  view + filtered events  │ ◀─────────── │  - Tick() on its own clock         │
 └──────────────────────────┘  per-seat    │  - bots fill empty or dropped seats│
                               projection  │  - Projection.For(seat, events)   │
                                           └───────────────────────────────────┘
```

**Why this and not the alternatives:**
- **Lockstep** (every client runs the full game and only actions are sent) would hand every client every hidden card, so cheating is trivial. It's also fragile here: games can't be replayed from a seed (section 2), desktop runs .NET 8 while Android runs .NET 9 with no guarantee their `System.Random` agree, and each client ticks on its own frame time.
- **A player's device as host** keeps the server-authoritative design but runs it on one player's phone or PC. It costs nothing to run, but the host can see every card, it ends the game if the host leaves, and phones on mobile networks often can't accept incoming connections, so a relay server would likely be needed. We expect a relay to cost about as much as the game server (not checked). It stays available as a fallback for LAN or desktop play (section 9, decision D2).

**The server process:**
- A small .NET 8 console app (`src/WildJacks.Server`) that references Core, which already holds the bots (`AI/`). It's a new project, with no Godot.
- One process holds many **rooms**, and each room is one game. A room is single-threaded: actions and ticks are queued and applied in order, so no locks reach Core.
- The room calls `Tick` from the server's own monotonic clock, at about 10-20 Hz. Clients never send time.
- Games live in memory only. A server restart ends the games running on it. That's acceptable for friends' games, and persistence can come later.
- Dealing and reshuffles on the server draw from a cryptographically secure source (`System.Security.Cryptography.RandomNumberGenerator`, not Godot's class of the same name), wrapped as a `Random` so Core is unchanged. If games must be reproducible, each room gets a 256-bit seed from that source that feeds a deterministic CSPRNG. The seed never leaves the server, is never logged while the game runs, and is never a 32-bit `System.Random` seed, which a modified client could brute-force from its own hand to recover every other hand. Bots, timing jitter and room codes use separate sources.

**The client:**
- A new `ClientTable`, alongside `LocalTable`. It holds the latest `TableView` snapshot and applies filtered events. `TableScreen` renders from it exactly as it does from `LocalTable`. This also fixes the direct `Round` reads (section 2), which is worth doing even for local play.
- Local play keeps `LocalTable` and works offline exactly as now.

## 4. Protocol

**Transport:** WebSockets over TLS (`wss://`).
- They work through mobile networks, home routers and most firewalls.
- They're built into .NET (`System.Net.WebSockets.ClientWebSocket` on the client; ASP.NET Core or `HttpListener` on the server).
- They avoid depending on Godot's multiplayer API from C#. That API hasn't been checked for this project, and the server doesn't run Godot anyway.
- Confirming that `ClientWebSocket` works in the Godot Android export is the first spike (section 8, step D2a).

**Messages:** JSON to start with, since it's easy to read and test; a binary format can come later if size matters. Every message has a `type` and a protocol `version`.

| Direction | Message | Contents |
|---|---|---|
| Client → server | `create` | Display name, `GameOptions`; returns a room code and a host token |
| | `host` | Host token plus one of: set options, add or remove a bot, kick a player, start |
| | `join` | Room code, display name, reconnect token (if rejoining) |
| | `action` | One `PlayerAction` for the client's own seat, plus a client sequence number. The wire format has no `Player` field; the server fills in the connection's seat |
| | `chooseDealSize` / `nextRound` | New game-flow messages (section 2) |
| | `leave` | Leave the game |
| Server → client | `joined` | Seat number, reconnect token, the game's `GameOptions`, players and seats |
| | `snapshot` | A full `TableView` for this seat, sent on join, on reconnect, and when the client asks |
| | `events` | Filtered events since the last message, with a server sequence number |
| | `rejected` | The client sequence number and an **error code** |
| | `seatChanged` | Who holds a seat: a human, a bot, or a human reconnecting |

**The projection** (`Projection.For(seat, events)`, a new Core class) is the single place that decides what leaves the server. It is default-deny: every event type has an explicit case, and an event type without one fails the build's tests rather than passing through.
- `CardDrawn`: other seats get the player and `Forced`, not the card.
- `HandArranged`: sent only to its owner.
- `PlayInspected`: other seats get the player and `PlaysBack`, not the cards.
- `CardsPlayed` in sneak games: other seats get the top card and the stack size only.
- `SneakCaught`: other seats get the count of cards taken back, not the cards (they return to a hand).
- Hand contents reach a client only through its own seat's `snapshot`. The server sends a fresh snapshot to the affected seats after a deal, a hand swap and an early sneak catch, rather than adding cards to events.
- It never sends the bot and assisted-mode queries (`IsLockOnPile`, `CanCallOut`, `OpenSneakPlaysBack`, `Log`, `PlayHistory`). The one exception is `Reminders(seat)`, sent only when the table option (`AnnouncementReminders`) is on for everyone (decision D7). Its Lock reminder is then the same for every seat; its "Last card" reminder concerns only that seat's own hand.
- The ADR 0049 gate tests are extended to the projection. For every event type and every seat, they check that nothing reaches a seat that `TableView.For` wouldn't show it.

## 5. Timing and fairness

Four calls are races, where the first valid call wins:

| Race | Window | Online risk |
|---|---|---|
| Lock call on the pile | Open until the next play covers it; at least the reaction delay (3-10 s) | Two players call within a fraction of a second |
| "Last card" callout against the player's own announcement | 10 s | The caller and the target act at nearly the same moment |
| Slam against Slam reversal in the cooldown | 10 s | The same |
| Sneak challenge (when sneak cards are on), with early and late catches | Counted in turns | The first challenger wins, and early versus late depends on order |

**Recommendation: the server decides by arrival order,** with no lag compensation.
- The windows are seconds long, while typical round-trip times are 0.05-0.3 s, so arrival order is close to who pressed first.
- Lag compensation would mean trusting client timestamps, which a modified client could fake.
- The client shows a call as "sent" until the server confirms it, and a losing call gets a clear "too late" message instead of silently failing.
- The client shows the server's countdowns, sent as deadlines in server time, rather than its own timers.
- Before building further, the D2c spike (section 8) measures whether this feels fair on a phone with added lag. If it doesn't, the author decides whether to widen a window, which is a rules change.

**Recommended (decision D8): the reaction delay becomes a table setting.** Today `TurnReactionDelay` comes from each device's "pause" preference. Online, the host would pick it at setup, as with every other `GameOptions` value, and the server sends it to everyone. Local play is unchanged.

## 6. Seats, bots and dropped players

Recommended (decision D3):
- **Empty seats at the start** can be filled with bots (`TacticalAgent`) by the person who created the room. Today's bots read hidden information (the same queries listed below), as they do in local play. Online, every human would face them, so whether opponent bots must also play only from their seat's view is part of decision D3.
- **A dropped player's seat** goes to a bot after a short grace period (suggested: 20 s). The bot plays until the player reconnects with their reconnect token, and the player then takes the seat back with the same hand. Bots keep no state between moves, so handing a seat over mid-round works; what that bot may see is limited below.
- **Leaving** works the same as dropping, but without a reconnect.
- **A bot holding a human's seat** (after a drop, leave or timeout) decides only from what that seat may see: no `IsLockOnPile`, `OpenSneakPlaysBack` or `CanCallOut` queries, and only the top card of others' sneak stacks. Otherwise dropping on purpose would hand a player an all-seeing bot. Until an agent that works from a seat's view exists, a takeover bot makes turn actions only (draw, play, answer, accept, end turn) and no reactions (Lock, callout, challenge). This needs a change to `IAgent`, which today receives the whole `Round`.
- **Turn and away timeouts:** the rules have no turn timer. Without one, a player who stops responding stalls the table. The recommendation is that after a set time with no turn action (suggested: 60 s), the server treats the player as dropped and a bot takes over. That isn't a forfeit, and the rules don't change. This needs the author's ruling (decision D6).
- **Eliminated players** keep watching with the same view they have locally.

## 7. Security and privacy

These extend [THREAT-MODEL.md](../THREAT-MODEL.md). The security gate reviews them before any code is written.

- **The server is the trust boundary.** It checks that every action is for the sender's own seat, then lets Core decide whether it's legal. Clients never send time, random numbers or state.
- **Hidden information leaves the server only through the projection.** The gate tests in section 4 enforce this.
- **Assisted mode:** today it turns on Lock-on-pile reminders for the whole table, and those reminders reveal what standard play hides. Online, the server allows it only if the room's host turns it on for everyone (decision D7).
- **Rooms:**
  - Room codes are random and hard to guess, e.g. 6 characters from an unambiguous alphabet. They're made with a cryptographically secure source, aren't reused while a room is live, and expire when the room ends.
  - Only the holder of the host token can change options, add bots, kick or start. A room code alone admits a player to the lobby only. Once the game starts the lobby locks: a `join` without a valid reconnect token is refused, and a bot-held seat can be reclaimed only with that seat's token, never taken by a newcomer. The action's seat comes from the connection, not from the message.
  - Reconnect tokens are 128-bit or longer secrets from a cryptographically secure source, bound to one seat in one room. The server stores only a hash and compares in constant time. The token is issued anew on every successful reconnect, so the old one stops working. A reconnect replaces any live connection on that seat, and the replaced client is told why. Tokens expire when the room ends, travel only inside `wss` messages (never in URLs, invite links or logs), and the client keeps them only in memory or `user://` until the game ends. Client sequence numbers are checked per connection, and duplicates or old numbers are rejected without effect.
  - There are no passwords or personal data in the first version: players pick a display name per game (decision D5).
- **Abuse limits:** per-connection message rate and size limits (small fixed maximum, bounded JSON depth and list lengths); per-action-type rate limits for the actions allowed at any time (arrange, inspect, hand display) so one message can't flood the table; a limit on room creation and failed joins per address; a cap on rooms per server and players per room (6). A room ends when no human has been connected for a set time (suggested: 5 minutes), and every room has a maximum lifetime. Every client value (deal size, seats, plays back) is validated before it reaches Core, and an exception inside a room rejects that message or closes that room, never the process. Display names are limited in length and characters, and not logged.
- **Data:** no accounts and no stored personal data. Logs keep room codes, connection times and error counts, not names or IP addresses beyond what the host's standard logs keep. If the app ever adds accounts or analytics, store privacy rules apply, and that needs its own review.
- **Android:** the internet permission gets turned on only in the build that ships online play. (Overtaken: since ADR 0065 every Android build has it, for the Settings update check; online play needs no new permission.)
- **Secrets:** the server's TLS certificate and any hosting credentials live in the hosting provider and CI secrets, never in the repo. Deployment would extend the existing stage and publish environments (ADR 0026, 0027), which today only publish builds to GitHub Releases.

## 8. Build plan

Each step is its own branch and PR, and needs the author's approval to start. The first three are spikes: throwaway or test-only code that answers a question before real building begins. The security gate reviews D2b before D3 starts, D3 before D4, and D5 (hosting, secrets, CI and the Android permission) before any build reaches testers.

| Step | What | Done when |
|---|---|---|
| D2a | **Spike: transport.** `ClientWebSocket` from a Godot C# Android build to a local test server. Spike builds use a local network only, carry no game state, and never change the release export presets | A phone exchanges messages with a desktop server; latency is measured |
| D2b | **Core protocol pieces** (tests only, no networking): serializer for every action and event, `Card` format, error codes, `Projection.For`, a secure random source for dealing (section 3) and a separate one for bots | Round-trip tests for every action and event; projection gate tests for every event type and seat; all existing tests pass; the deserializer accepts only a fixed list of message and action types (no type names from the wire); the dealing source is secure (section 3) |
| D2c | **Spike: fairness.** Two local clients against a local server, with 0, 150 and 300 ms of added lag, run through the four races | Measured results, and the author's call on whether arrival order feels fair |
| D3 | **Server:** rooms, host authority, seat binding, bots in seats, timeouts, reconnects | Bot-only rooms play full games headless; tests cover seat binding, reconnects and timeouts; tests also cover a join without a token after the start, token rotation, rate and size limits, room expiry, and a throwing action that leaves other rooms running |
| D4 | **Client:** `ClientTable`, join and lobby screens, connection status, "too late" and reconnect messages | Two devices finish a game against each other plus bots |
| D5 | **Hosting and release:** server deployment through Terraform and CI, the Android internet permission (already on since ADR 0065), monitoring | A private test with the author's testers |

Rough size: D2a-D2c are small. D3 and D4 are each about the size of the first playable table. D5 depends on decision D2.

## 9. Decisions for the author

Each has a recommendation. Rules questions go through the `record-rule-answer` skill.

| # | Decision | Recommendation |
|---|---|---|
| D1 | Who online play is for at first | Private games with friends, joined by room code or invite link |
| D2 | Where games run | A small cloud server (about a few dollars a month at this scale, run by the author). A player's device as host only as a later LAN/desktop fallback |
| D3 | Bots in online games | Yes: they fill empty seats and take over dropped seats until the player reconnects |
| D4 | When | After v1: specify now, build after the local game ships. CLAUDE.md lists this as undecided |
| D5 | Accounts | None at first; a display name per game |
| D6 | **Rules:** what happens when a player stops responding or leaves (no timeout exists today) | A bot takes over after 60 s without a turn action; no forfeit |
| D7 | **Rules:** assisted mode online | Allowed only for the whole table, chosen by the host |
| D8 | **Rules:** the reaction delay online | Chosen by the host for the table (3-10 s), not per device |
| D9 | Fairness in races | Server arrival order, checked in the D2c spike before anything else is built on it |

## 10. Doc corrections found while writing this

These are true today, regardless of online play, and are queued as docs fixes:
- ADR 0023 and [game-loop-state.md](game-loop-state.md) say the UI never reads `Round` directly; `TableScreen` does in about 10 places.
- ADR 0005 says a game can be replayed from its seed. At the table level it can't, because bots and timing share the random source and release games are unseeded.
- [architecture.md](architecture.md) says online play needs a per-player event filter. Snapshots (`TableView`) and text filtering (`EventText`) exist; a filtered structured-event projection doesn't yet.
- One option, `CalloutWindow`, sets both the "Last card" window and the between-rounds cooldown. That matches the rules, but changing one changes both.
