# Wild Jacks: Rules

> The master copy of the rules, tracked in the private repo (ADR 0045). Only the author changes a rule. The version players read in the game is `game/rules/player-rules.md`.
>
> These are the author's rules, edited only for grammar and clarity, plus clarifications the author has approved. Places where the wording is still unclear or something seems to be missing are listed under [Open questions](#open-questions) and haven't been settled here. The author's original text and later clarifications are kept word for word in the appendices.

## Overview

Wild Jacks is a card game based on a home game played for decades. In each round, players race to be the first to empty their hand. When the round ends, every player except the winner loses life points equal to the total value of the cards left in their hand. The round winner loses 0.

A player whose life points run out is eliminated. The last player standing wins the game.

## Cards

The game uses **54 cards**: a standard 52-card deck plus two Jokers, the **Adult Joker** and the **Baby Joker**.

### Card values

| Card               | Points           |
| ------------------ | ---------------- |
| Ace                | 1                |
| 2–10               | Their face value |
| Jack               | 20               |
| Queen              | 30               |
| King               | 40               |
| Joker (either one) | 50               |

Aces have no power.

## Game length

Every player starts with the same number of life points:

| Mode     | Life points |
| -------- | ----------- |
| Quick    | 250         |
| Standard | 500         |
| Long     | 750         |
| Custom   | Up to 2000  |

When a player chooses a large custom value, show a disclaimer that the game may take a very long time.

## Dealing

**Who deals.** The first dealer is chosen at random. After that, each round is dealt by the player who lost the most points in the previous round. If several players tie for most points lost, the tied player closest clockwise to the previous dealer deals. If the player who lost the most was eliminated that round, the next dealer is chosen from the players still in the game, using the same rule. In a tie, the previous dealer counts as the farthest clockwise from themselves.

**How many cards.** The dealer of each round chooses how many cards each player gets: any even number from 2 up to a maximum set by the number of players **still in the game that round**. The limit is checked every round, so as players are eliminated, bigger deals open up. For example, a game that starts with 4 players allows up to 10 cards, but once only 2 players are left, the dealer can choose 14 or 16.

| Cards | Name                                          | Allowed with   |
| ----- | --------------------------------------------- | -------------- |
| 2     | Safe                                          | 2–6 players    |
| 4     | Standard (highlighted by default in the menu) | 2–6 players    |
| 6     | Risky                                         | 2–6 players    |
| 8     | Dangerous                                     | 2–5 players    |
| 10    | Gamble                                        | 2–4 players    |
| 12    | Deep Waters                                   | 2–3 players    |
| 14    | Luck                                          | 2 players only |
| 16    | Thin Ice                                      | 2 players only |

Big deals are a strategic **comeback mechanic**. With more cards in hand, it's easier to force a Lock, and players can get caught holding big numbers when the round ends.

Custom settings may allow larger deals, depending on the number of players.

**5 or more players (custom games).** The largest deal is **8** cards with 5 players and **6** cards with 6 players. A game has at most **6 players** for now.

**Direction of play.** Cards are dealt clockwise. Play always goes **clockwise**, unless a 9 reverses it.

**Who goes first.** The player clockwise from the dealer plays first, so the dealer plays last.

**Starting card.** After the deal, a card is turned face up to start the discard pile. If it's a power card, **its action takes effect** on the first player, who must accept it and can't answer it. Example: if the starting card is a Joker, the first player must draw 5 and loses their turn.

- **Starting Jack or Joker:** the first player who gets to play picks the suit. For a Jack, that's the first player. For a Joker, the first player has to draw, so the second player picks.
- Picking the suit doesn't use up the turn: that player picks and plays on the same turn. Think of it as a play where every suit is allowed.
- **Starting 9:** play starts counterclockwise, so the dealer plays first.

## Taking a turn

On your turn you do one of the following:

- **Play** a card that matches the face-up card in suit or in number/symbol. A single card of the same suit is **always** a valid play. See [Stacking](#stacking) for playing more than one card at once.
- **Draw** a card and end your turn.

You may draw even if you already hold a card you could play. After drawing, you may play **any legal card** from your hand, not just the card you drew. You never have to play, until the pass limit below is reached.

Bluffing is part of the game: you can hold back playable cards and draw instead. The pass limit exists to stop that from turning into griefing, which is likely in online games.

You can draw **only one card per turn**. The only time a player draws more than one card is when they're hit by a power card (a 7 or a Joker).

### When the draw pile runs out

When the draw pile runs out, the discard pile is shuffled to make a new draw pile. The current face-up card stays on the table, and only the cards beneath it are shuffled, together with any cards returned by players who forfeited (see [Pass limit](#pass-limit)). No other cards are ever added: only the same 54 cards are in play, so counting cards is part of the game. If there are still no cards to draw, players have to play on the face-up card.

**Stalled round (provisional; needs playtesting).** In decades of play with real cards, a round where nobody can play or draw has never happened, so it most likely means someone isn't trying to play. For now: a player with no legal play and nothing to draw is skipped. If **any one player** is skipped this way **3 times in the same round** (the turns don't have to be in a row), the round is cancelled for the players still in it, so they lose no points. Players who already lost points in that round (for example by forfeiting) still lose them.

### Pass limit

Drawing is always allowed. The limit only applies to drawing **when you had a card you could have played** and chose not to. To stop trolling and griefing in online games, a player may do that at most **10 turns in a row**.

Two counts are kept separately for each player:

| Count | What it counts | Limit |
| ----- | -------------- | ----- |
| Chosen passes | Turns where the player's hand had a legal play, but they drew instead | 10 |
| Forced passes | Turns where the player's hand had no card matching the suit or number and no wild card | None: these never cause a forfeit |

A forced pass is very unlikely: by the time it happens, the player has usually collected 10 or more cards and still can't play. Both counts **reset** as soon as the player plays a card.

A player who goes over the limit automatically forfeits the round. **The round continues for everyone else.** The player who forfeited loses the full value of their cards **plus 1 point for each card** in their hand. Example: 13 cards in hand means 13 extra points lost.

**A forfeiting player's cards go back into play.** All cards are always in play, either in a hand or in the pile. The forfeited hand goes to the **bottom of the discard pile**, where it stays until the draw pile runs out; then everything is reshuffled together. *(This applies to every forfeit, not just the pass limit.)*

Holding back is a high-risk, high-reward choice: you might draw the cards you need for a Lock, or you might get caught with a full hand and lose 150 points in one round.

### Card hoarding

The pass limit resets every time a player plays a card, so it can be gamed: draw 10, play 1, draw 10 more, and so on. After a couple of cycles the player holds around 20 cards, almost half the deck. With that many cards, it's very unlikely they truly can't play.

**Only cards a player chose to draw count.** Cards drawn because of a power card never count. If a player was made to draw 10 and then 6 and now holds a huge hand, that's not hoarding.

- **Trigger:** a player's whole hand is at or above the limit for the number of players still in the round, and they choose to draw another card. They get a **warning**.

  | Players in the round | Hoarding limit (cards in hand) |
  | -------------------- | ------------------------------ |
  | 6                    | 18                             |
  | 5                    | 19                             |
  | 4                    | 20                             |
  | 3                    | 21                             |
  | 2                    | 24                             |

  The limits for 5 and 6 players continue the pattern of the others; the author asked for them to be extrapolated.

- **After the warning:** they have **10 turns to play at least 5 cards**. As long as they're making an effort to get rid of cards, the warning goes away. Cards played in a stack each count toward the 5.
  - Turns where they have no legal play aren't held against them.
  - They can't draw their hand above the size it was when the warning was given.
- **If they don't play 5 cards in time:** they **forfeit** the round (with the usual forfeit penalty) and get a warning that continuing not to play will get them **expelled from the game**. A **second** hoarding forfeit in the same game means expulsion.

How suspicious a big hand is depends on how many players are left. Holding that many cards in a 3- or 4-player game is suspicious. In a 2-player game it's called **deep waters**: you hold so many cards that if you lose the round, you drown in the points.

**The game never shows the pass limit counts or warns the player about them.** This way of playing is allowed but should be discouraged, not rewarded with feedback or help.

## Wild cards

**Jacks and Jokers are fully wild.** They can be played on any card. The player who plays one chooses the suit that play continues in.

**A Jack is a wild card, not a power card.** The player picks any suit, and cannot play another card on the same turn. A Jack can only be played on your own normal turn. It cannot interrupt another play, and it cannot be used to answer anything (such as a pending Draw or Skip).

## Power cards

| Card  | Effect |
| ----- | ------ |
| 7     | **Draw 2**: the next player draws 2 cards and loses their turn. |
| 8     | **Skip**: the next player loses their turn. |
| 9     | **Reverse**: the direction of play reverses. That's all it does. In a 2-player game, reversing sends play straight back to the player who played it, so it works like a Skip. At the end of an attack stack, 9s also decide who plays next (see "Stacking power cards"). |
| Joker | **Wild suit + Draw 5**: the player picks any suit, and the next player draws 5 cards and loses their turn. |

The 7, 8 and Joker make the affected player lose their turn. In a game of 3 or more players, a 9 doesn't skip anyone; it only changes the direction of play.

### Passing on a Draw

A player hit by a Draw card can pass it on instead of drawing. Only the player who started the attack can stack; **an answer is always a single card**. So two 7s can't be used to answer a 7.

- **7 on a 7.** Playing another 7 passes the draw to the next player and adds 2. Example: P1 plays a 7, P2 answers with a 7, and P3 now has to draw 4.
- **Joker on a 7.** A Joker is fully wild, so it can be played on a 7. It adds 5. Example: P1 plays a 7, P2 answers with a Joker, and P3 now has to draw 7.
- **Joker on a Joker.** A Joker can be answered with another Joker. It adds 5, so the next player has to draw 10.
- **7 on a Joker.** A 7 can only be played on a Joker if it matches the suit chosen by the player who played the Joker. It adds 2, so the next player has to draw 7.
- **No Jacks.** A Jack can't be used to answer a Draw.

### Skips are final

A Skip **can't be answered**. It's just a lost turn, so only Draw cards (7s and Jokers) can be answered. If a stack ends on an 8, every effect in it happens at once and nobody can answer. The same goes for a stack that ends in 9s (see "Stacking power cards"): the 9s cover the last attack card, so every effect happens at once and nobody can answer. *(Rule changed by the author on 2026-12-09; it used to be possible to pass a Skip on with an 8.)*

### Answering stacked power cards

When a player stacks Draw cards, **only the last player affected can answer**, and only if the last card of the stack is a Draw. Example: P1 plays two 7s. P2 and P3 are both affected, but only P3 can answer. P2 can't. Nobody other than the last player in line can add to the attack. With 4 players: after 8, 7, P2 is skipped and P3 can answer the 7; after 7, 8 or 7, 9, P2 draws 2 and can't answer, because another card covers the 7.

> Example with two 7s: P1 plays two 7s together. They take effect one after another, so P2 draws 2 and P3 draws 2, and both lose their turn. If P3 has a 7, P3 can answer with it instead. Then **only P4 draws, and P4 draws 6**: the ultimate punish. P2, P3 and P4 all lose their turns, and P2 and P3 draw nothing.

## Stacking

Stacking is part of standard Wild Jacks. A player may play any number of cards at once, as long as they are all the **same number or symbol**: for example 3♥ 3♣ 3♦, all the Queens, or all the Jacks. Cards that only share a suit (for example 3♥ 6♥ 9♥) **cannot** be stacked, meaning they can't all be played in one turn. Playing any one of them on a heart is still fine, because a single card of the same suit is always a valid play.

**Order of a stack.** The first card of a stack must match the face-up card, and the **last** card laid becomes the new face-up card. Example: the face-up card is the 9♣, and you stack 5♣ then 5♥. The 5♣ goes down first because it matches the 9♣, and the next player has to play on the 5♥.

**Stacking power cards.** Stacked power cards take effect one after another, in the order they were played:

- Two 8s played together skip the next two players.
- **Jokers stack with 7s and with 8s.** This allows targeted attacks. Example: 7, Joker, 7 makes P2 draw 2, P3 draw 5 and P4 draw 2. An 8 and a Joker skip P2 and make P3 draw 5.
- **7s and 8s stack together in any order and any number**, and Jokers mix in like 7s. Each 7, 8 or Joker hits the next player in turn, who draws (for a 7 or a Joker) and loses their turn. Examples with 4 players: 8, 7 skips P2 and makes P3 draw 2 (P3 can answer); 7, 8 makes P2 draw 2 and skips P3 (nobody can answer). *(Rule changed by the author on 2026-12-23; from 2026-12-09 until then, 7s never stacked directly with 8s, and only a Joker between them was allowed.)*
- **9s can end an attack stack.** After any 7, 8 or Joker, a stack may go on with one or more 9s. Once a 9 is played, only 9s may follow, so 8, 9, 8 isn't allowed. A 9 can't start a mixed stack (a stack of only 9s works as described under "Two 9s"). A stack ending in 9s can't be answered. *(Added by the author on 2026-12-23.)*
  - **An odd number of ending 9s, 3 or more players:** the direction reverses, and the turn goes to the **last player the attack hit**. They have already drawn any cards, and now play in the new direction, back toward the player who played the stack, who may be attacked in turn. Examples with 4 players, clockwise: 7, 9 makes P2 draw 2, then P2 plays counterclockwise, toward P1. 8, 9 skips P2, then P2 plays counterclockwise. 7, 7, 9 makes P2 and P3 draw 2 each, then P3 plays counterclockwise, toward P2.
  - **An even number of ending 9s** cancels out: play goes on as if there were no 9s. 8, 9, 9 skips P2, and P3 plays next, clockwise. 8, 9, 9, 9 works like 8, 9.
  - **2 players:** each 9 works like a Skip. With an odd number of ending 9s, after the opponent takes the attack, the player who played the stack plays again. Example: 7, 9 makes P2 draw 2, then P1 plays.
  - **When the attack comes back to the player who played it:** with an odd number of ending 9s, the last player hit still plays next, in the new direction, even if that's the player who played the stack. Example with 3 players: 7, 7, 7, 9 makes P2, P3 and P1 draw 2 each, and then P1 plays. *(Confirmed by the author on 2026-12-23.)*
  - **Going out and Lock:** the usual rules apply. Going out on a stack that ends in 9s works like going out on any power card: the effects still happen and can't be answered, and if the stack makes its player draw, they don't go out. 9s at the end of an attack stack count toward a Lock like any other card. *(Confirmed by the author on 2026-12-23.)*
- A Joker in a stack is still fully wild, so the card after it can be any suit (in 7, Joker, 7 the second 7 can be any suit). This is different from *answering*, where a 7 on a Joker must match the chosen suit.
- **Effects go around the table in order and can come back to the player who played the stack.** Players have to build their stack so it doesn't attack themselves. Example: in a 2-player game, two 8s skip the opponent and then skip the player who played them, so the opponent plays next.
- If the **last** attack of a stack comes back to the player who played it and it's a Draw, that player is the last one affected, so **they can answer it** like anyone else (if they still hold a card that can answer).
- In standard play, nothing warns a player that their stack will come back to them: they must build it correctly on purpose. **In assisted mode, the game warns them** before they play such a stack.

**Mixing power cards.** Mixing Jokers into 7s and 8s can be turned off in custom games, because some players find it confusing. Separately, stacking 7s directly with 8s and ending attack stacks with 9s is **on** in standard games and can be turned off in custom games; with it off, 7s never stack directly with 8s (a Joker between them is still fine) and 9s can't follow a 7, 8 or Joker. *(The separate setting was chosen by the author on 2026-12-23.)*

**Two 9s.** A stack of only 9s doesn't attack anyone; 9s at the end of an attack stack work as described above. Playing two 9s together is special: it gives the player another turn. The first reverse sends play back toward the previous player, and the second reverse sends it back again to the player who played them. In a 2-player game, each 9 works like a Skip, so two 9s are skip, skip: it's still the same player's turn.

Stacking matters because it makes the Lock win condition possible (see below).

## Winning

### The game

Be the last player standing.

A player who loses all their life points is out and **can't rejoin** the game. In the virtual game, they automatically start watching the rest of the game, and are asked whether to keep watching or end the game.

### A round

**Empty your hand.** When you are down to your last card, you must announce **"Last card."** A player who goes straight from several cards to none with a stack never holds a last card, so they don't announce. Announce it **during your turn, before playing the card** that leaves you with one. You can also announce right after playing it, but that's risky. If you don't announce, and another player calls you out within **10 seconds** of the card being played, you draw 2 cards. You can only be called out **after** you've played: during your turn, before you play, there's nothing to call out. **Calling someone out wrongly** (they did announce, they don't have one card, or the 10 seconds are over) makes the caller draw 2 cards.

**Going out on a power card.** A player can go out on a power card. Its effect still hits the player or players it targets, and it **can't be answered**. Example: if your last card is a 7, the next player draws 2, and those cards count against them when points are tallied.

**Going out on a stack that comes back to you.** If a stack that empties your hand also makes you draw (its effects came back around to you), you draw the cards and **don't go out**: your win is invalidated, and play continues. *(Confirmed by the author: the stack's effects still all happen at once and can't be answered, and play continues with the player after the last one affected. A Skip that comes back to you doesn't add cards, so you still go out. With a Lock called on the same play, you still win the round by Lock, but it isn't a Slam.)*

**Lock.** A Lock happens when all four cards of the same number or symbol (one from each suit) are on the pile, either played together in one stack or played one after another. The first player to announce **"Lock"** wins the round. **Any player** can call Lock. Calling Lock when there isn't one is a **false call**, and the caller forfeits the round. A Lock ends the round: the losing players lose their hand totals as usual, with **no extra penalty**. Only a Slam carries the extra 25, because it's a very special play.

**Slam.** Rarely, a player's last card in hand also completes a Lock. This is a **Slam**. It is still announced as "Lock", and it costs every losing player an extra **25 points** on top of their hand total. Only the round winner avoids the penalty, since a Slam is the hardest win to pull off: it takes luck or very good planning. A Slam only counts if a player announces it. "Slam" is only an internal name for this special Lock: players never announce "Slam", they always announce **"Lock"**.

**Slam reversal.** If a player plays a Slam without announcing it, another player can still call "Lock" before the next round starts. The player who called it and the player who missed it **swap hands**. The caller wins the round with no cards. The player who missed it ends up holding the caller's old cards and, like every other losing player, takes the 25-point penalty.

> Example: P1 is down to their last card, and three 6s are already stacked on the pile. P1 plays the fourth 6, which is a Slam, but forgets to call "Lock." P4 notices and calls "Lock." P1 and P4 swap hands, and the round ends. P4 wins with no cards. P1 loses the points for P4's old cards plus 25. P2 and P3 each lose their hand totals plus 25.

In the game, the window for this callout is the standard **10-second** cooldown between rounds while points are tallied. That gives players time to make the callout as part of normal play, or to miss it.

### Announcements

Announcements ("Last card", "Lock") are made from a menu and can be made at any time. Announce before playing your card, so another player can't call you out.

**Missed Locks.** Once another card is played on top of a Lock, it can no longer be called. To give players a fair chance to react:

- There's a short pause between turns: **3 seconds** by default. Players can set it anywhere from **3 to 10 seconds**, so that it's easier to follow what the computer players do.
- Players can review the **last 4 plays** (not a whole turn cycle, since a 9 reverses direction and makes "a cycle" unclear). Reviewing further back isn't allowed, so card counting still matters over the round. Any player may look back at the last 4 plays at any time; the table sees that they're looking. *(Wording approved by the author on 2026-12-23, ADR 0059.)*

### Hand management

Card management matters in this game. Players can rearrange the cards in their hand freely, at any time.

### Ideas under consideration (not rules yet)

- *(Moved to rules: the challenge became **Sneak cards**, below.)*

### Sneak cards (experienced-player mode only)

Sneak cards are **not** available in standard or casual games. They're an option for a mode for more experienced players that allows more freedom and hardcore plays.

- A player can try to hide **one** invalid card (a **sneak card**) in the middle of a stack to get rid of it. A sneak card loses its power.
- A sneak can't be played from a hand of **3 cards or fewer**, and a sneak play can't be used to go out.
- Other players only see the top card of a stack, unless they **inspect** it (an action in a sub-menu, so they have to remember to do it). Anyone can inspect as often as they want, but everyone sees a visual indicator (for example an eye icon or small text) while a player is inspecting.
- Anyone can **challenge** the play and check it, during the 3-second pause and the next 2 turns (taken by any 2 other players).
- If the player is caught, they draw **3**, take their cards back and lose their turn. The lost turn counts as a pass toward the pass limit (for now). This applies even when the catch comes after other players' turns: those turns stand, and the player loses their next turn.
- A player who challenges a play without a sneak card draws **2**.
- Sneak cards can't be played while your hand is in the Stacked display ("flourish").

### Hand displays (draft)

To support bluffing, players can choose how their hand is displayed. Other players see the display, so they have to keep track of how many cards each player really holds. The display applies to the player too: with a stacked hand you only see the top card until you spread it again.

| Display | What it looks like |
| ------- | ------------------ |
| Standard | All cards shown. |
| Stacked | The cards stacked in one row, so only a single card shows. |
| Split | A stack on one side and spread cards on the other. |
| Overflow | A standardized look used when a player has too many cards to display on a normal screen. |

Limits:

- Each player can use Stacked for **3 turns per round**, and Split for **3 turns per round**, separately. Every turn a display is in use counts as one of its 3, so a Stacked hand kept for 2 turns uses 2 of the Stacked turns. Once a display's turns are used up, the player can't use it again that round, even after drawing more cards.
- Split reverts to Standard after **3 turns** in a row; Stacked reverts after **2 turns** in a row.
- Going back to Standard is free.
- **Overflow** is never chosen. It's forced at **10 cards** or more, and it can't be bluffed (it shows the real hand). So a hand can only be stacked or split with 9 cards or fewer.

In standard play, the game does **not** remind you to announce. You have to remember. Reminders can be turned on as a custom game setting or in assisted/casual mode.

---

## Open questions

These need the author's decision. Nothing above assumes an answer to any of them.

*None right now.*

---

## Appendix A: original rules text

Kept exactly as written by the author, for reference.

> 52 standard cards + 2 Joker cards (Adult and baby joker) in play
>
> Starting player is chosen at random. However, each subsequent hand is dealt by the player who loses the most points at the end of a round. If two players each have the same points lost (most points lost for that round), the next hand is delt by the player who is closest in position to who dealt last. (i.e. The previous dealer -> person closet in clockwise order ).
>
> On a turn, a player must either play one card matching the current suit or number/symbol. Alternatively, a play can also draw a card and skip their turn. However, a player can draw and play regardless of whether they already haave a valid card to play in hand.
>
> A standard game life-points will be 500 points. 250 for a quick-game. 750 for a long game. Custom controls can allow a user to extend up to 2000 max (A disclaimer should be given to let the player know this make take a very long time).
>
> Card points are as follows: Numbered cars equal the displayed value. Jack equals 20, Queen equals 30, King equals 40. Both joker cars equal 50 each.
>
> Cards must be dealt in multiples of 2, up to 16. This is decided by the dealer of each ***round***. Custom controls may allow this to be extended further based on the amount of players for the game, but for a standard 2-4-player game, these are the standard options per round. 2 (safe), 4 (standard (default hover option)), 6 (risky), 8 (dangerous), 12 (deep waters)
>
> Only 52 cards are ever in play. This means that the card pile can be exhausted, in which case, someone will be forced to play based on the upside card on the board. To reduce attempts at trollin/griefing for an online game. A max of 10 times in a row a player can go without playing a card (The only exception is if they literally cannot play a card). If a player breaks this rule, the automatically forfeit the hand and lose popints based on the cards in hand. With that being said, players can draw and play on the same turn, but are not forced to play until the limit is reached.
>
> ### Card Powers
>
> 7 = Draw 2
> 8 = Skip
> 9 = Reverse
> Jack = Wild Suit card: Pick any suit. (They cannot play on the same turn)
> Jokers = Wild Suit + Draw 5
>
> ### Stacking
>
> Stacking is standard in wild jacks. Meaning if a player can play any number of cards at once as long as the cards either match in number or symbol.
>
> Power cards can also be stacked and affect players in order. For example, 2X 8s, will skip the next 2 players. If 2X 8s are played followed by 1X 7, this can be a valid play, but the 7, must match the suit of the previous 8. This play would skip p2, p3, and make p4 draw 2 cards for a targeted attack. Power card number mixing will be a toggleabble feature in custom play as some users may not like stacking between different numbers as this may be considered confusing.
>
> A 2X 9 play is special as it essentially allows the player to repeat their turn - Reverse to the previous player and then a reverse to the previous previous player, which would be the current player (p1 -> p2 -> p3)
>
> Stacking is pivitol because it affects one of the win conditions which will be present below
>
> ## Win Conditions
>
> ### Game
>
> Be the last player standing.
>
> ### Round
>
> Exhaust cards from hand. A player must say/announce 'last card'. If not, and called out by another player, they must draw 2 cards.
>
> Lock: A lock is a special win condition that is granted when 4 of the same card (1 card from each suit) is stacked on the board or directly in a row. The first person to say 'Lock' wins the round. For game implemntation, announcements will be available in a sub-menu to be said on demand. A player should 'announce' before playing their card to avoid being called out by another player. However, in standard play, they will not receive a notification in the gui to do it; they must remember themselves (this can be a custom game toggle as well as an assisted/causal-mode option).
>
> Slam/last-card lock. Although it is rare, it is possible to end a round with the players last played card to also be a lock. This is called a slam and it also deducts 25 additional points from each other player. This is still announced as 'lock'. The slam play is only acknowledged if announced by a player
>
> Slam-reversal: If a player plays a slam and doesn't notice, another playey will have the oppurtunity before the next round to say 'lock'. A reversal will handoff that players hand to the intended winner and they will receive the additional penalty + that players cards. (This can be baked into a standard 10-15 break in between rounds during tallying to allow the callout to occur within normal gameflow or be missed)

## Appendix B: author clarifications (2026-12-09)

Kept exactly as written by the author, numbered by the question they answered.

> 1. 54, good catch
> 2. aces are worth 1 point, no powers
> 3. mistake on my part. All even numbers up to 16 can be dealt
> 4. 3♥ 6♥ 9♥ cannot be stacked. 3 of heart, 3 of club, and 3 of diamond can be stacked. all queens can be stacked, all jacks, can be stacked, etc.
> 5. Yes, but theres qualifiers. A 7 (draw 2) can be passed on to the next player, with another 7 (now it's draw 4 for p3), or a joker can be placed on a 7 as it is a full wild and make p3 draw 7. But a 7 cannot be places on a joker unless, the 7 matches the suit as defined by the player who played the joker. Addtionally 8s can be stacked to skip, but it just skips the next person in line so p1 plays skip, then p2 stacks it and it only skips p3 so p2 doesn't totally lose their turn. All power cards except a jack also skip they affected players turn
> 6. Yes, full wild, no restrictions.
> 7. P1 has last card and their are 3 6s stacked on the board. P1 plays the last 3. P4 notices and calls lock as P1 forgets. P4 and P1 swap hands and the round ends with p4 having no cards and p1 having p4s previous cards and the penalty

## Appendix C: author clarifications, round 2 (2026-12-09)

Kept exactly as written by the author. In answer 1, "12 for 13" is read as "12 for 3 players."

> 1. So it should be limited by how many players are in a game. so like 10 for 4, 12 for 13 and 14 and 16 open for 2. The large one's are about strategy as dealing more cards means you can force a lock easier and players can get caught with big numbers in their hands. It's a strategic comeback mechanic
> 2. The game is always clockwise unless reversed by a 9. I failed to say
> 3. Yes, a joker can be answered by a joker, for draw 10. A jack can only be played on ones turn. It is not a power card per se, it is a wild card. It cannot interrupt another play or be used as an answer to anything.
> 4. 9 only changes direction. In a 2 player game, it changes the direction back to oneself
> 5. 25 points lost for eaching losing player. The winning player is the only one who doesn't receive a penalty as this is potentially tthe hardest condition to meet and is essentially luck, or very good planning.
>
> \*\*\*Important. I planned to say, that although 3 of heart, 6 of heart, and 9 of heart is not a valid stack (meaning all played in one turn). same suit single card is always a valid play

Answers written directly into the open questions list:

> (Passing on a Skip: "If a player answers a skip with two 8s, are two players skipped?") Yes, but in that case, that would be a lock condition and should end the game (assuming the players notice)
>
> (Reverse) A 9 doesn't techincally skip anyone in a 3 or 4 player game, since it reverses the flow. But yes, in a 2 player game, it works as a skip.

## Appendix D: author clarifications, round 3 (2026-12-09)

Kept exactly as written by the author.

> Deal limits, remember, this is round specific, not game. The dealer for a round chooses the deal amount, but those will just be limited on the players left
>
> 1. The player clockwise goes first. The dealer always plays last. And dealing also goes clockwise.
> 2. Yes, the discard pile is reshuffled, but no additional cards are added. Card counting is a part of the game.
> 3. Only one card can be drawn per turn. The only cases where one would draw more cards is on the reciving end of a power card.
> 4. I don't understand the question

## Appendix E: author clarifications, round 4 (2026-12-09)

Kept exactly as written by the author.

> So when stacking occurs with a power card. Only the last person in line can answer. So if 2 7s are played by player 1 or 2 8s, only p3 can answer.

## Appendix F: author clarifications, round 5 (2026-12-09)

Kept exactly as written by the author.

> Starting the pile - the action occurs. so if you are p1 against a starting joker, you must draww 5 and foreit your turn.
> reshuffline. yes, only facedown cards are shuffled
> drawing, any legal card. Bluffing is a part of the game, which is why the draw limit exists to reduce griefing since that will likely happen in an online game
> double 8s, only if they are the last in line

## Appendix G: author clarifications, round 6 (2026-12-09)

Kept exactly as written by the author.

> Option A: P2 draws 2 and P3 draws 2, one after the other. This is how two 8s skip two players. Correct
> Option B: P2 is passed over and P3 alone draws 4, as if the 7 had been answered with a 7. incorrect. p2 and p3 must both draw 2 unless p3 also has a 7, then p3 can pass draw 6 over to p4 for the ultimate punish.
>
> Then, if P3 answers with a 7 of their own, does P4 draw 2, or the running total (4 or 6)? if there is no answer by p3, p2 and p3, both draw 2 as normal, no one else has the power tro augment this other then the last in line
>
> Stack order: ... clubs will be played first and hear will be the new suit to play on

## Appendix H: author clarifications, round 7 (2026-12-09)

Kept exactly as written by the author.

> A 7 on a Joker: does the next player draw 7 (5 + 2)? Yes
> Pass limit: do turns with no legal play count toward the 10? 5/10 will count. this is reset after making a valid play. It's a high risk, high reward system. You may draw the cards for a lock. Or you will lose 150 points in 1 round

## Appendix I: author clarifications, round 8 (2026-12-09)

Kept exactly as written by the author. The three short answers reply to: who picks the suit for a starting Jack or Joker; can the first player answer a starting 7, 8 or Joker; does a starting 9 mean the dealer plays first.

> The first person with a legal play. So a jack would be player 1, a joker would be p2 as p1 has to draw
> No they have to accept it
> Yes, the dealer would play first in this case
>
> A player can take 10 turns to draww but not play, within these 10 plays, if for somehow, their is not legal play for them (which is very unlikely), they are not penalized 5 times, so total max is 15 (10 purposeful, 5 no legal move). So basically these numbers will need to be tracked independently and compared to decide if the player has to be foreited, but will reset once if they play a move before hitting the limit.
>
> Also don't display this to the user. This is a risky way to play and shouldn't be reqarded with feedback and help, it should be discouraged even if allowed

## Appendix J: author clarifications, round 9 (2026-12-09)

Kept exactly as written by the author, each after the question it answers.

> Starting Jack: when the first player picks the suit, do they also play a card on that same turn? Yes. You can also think of it as an all suit allowed play.
>
> 6th forced pass: if a player has no legal play for a 6th turn in a row, does that count as a chosen pass, or do they forfeit? only if they hit their draw limit. Drawing is a valid play. There is just a limit on drawing when their is a valid card in your hand to play, but you chose not to.
>
> What makes a pass forced: is it having no legal play at the start of the turn, or still having none after drawing? A pass is forced when your hand does not contain the matching suit, number, or any wild cards. This would mean you would have gathered at least 10 cards and still can't make a valid play, which is unlikely. With more consideration, there may be a need to have a card hoarding mechanic, that forfeits a persion who may be attempting not to win or progress the round
>
> Answering with a stack: can you answer a 7 with two 7s, so the next player draws 6? No. Only the original player can stack cards. A receiver can only answer with a single card
>
> The ultimate punish: when P3 answers P1's two 7s and P4 draws 6, does P2 still draw 2? Only p4 woudl draw, but p2,3,4 would all get skipped
>
> Forfeits: when a player forfeits, does the round continue for everyone else? Yes, it continues. They lose the full value of their cards, plus a 1 point penalty for each card they have in hand. so if they have 13 cards, 13 additional points lost
>
> No legal play and nothing to draw: does the player just pass? this may need to be tested. in all they years i have played this game with real cards, this has never happened. So it likely would be a result of non-attempt at play, which should result in someone getting forfeited (who is ever the culprit). But for now we will say they can get skipped up 2 3 turns in a row and then the round is nullified for whoever is left, but players who already lost still lose their points.

## Appendix K: author clarifications, round 10 (2026-12-09)

Kept exactly as written by the author.

> Stalled round: if any single player cannot draw or play for 3 turns in a round, non-consecutively. The round is nullified
>
> Card hoarding: a player draws 10 and then plays 1 and resets the counter. Now they draw another 10 and play. They now have around 20 cards. Almost half the deck. The likelihood that they can't make a play is so low, that they can't play anythinfg is low. So if they draw another card, they will get a warning and then they have 10 turns to play at least 5 of those cards
>
> Now this depends on the amount of players left. A player having that many cards in a 4 player or even 3 player game is pretty suspicious. In a 2 player game it is considered deep waters, which is a term that means you have so many cards that if you lose, wou will drown in the points

## Appendix L: author clarifications, round 11 (2026-12-09)

Kept exactly as written by the author, answering: what hand size triggers the hoarding warning; what happens if the player doesn't play 5 cards in time; does a stack count as several cards.

> 1. for now set it as 1/3 of the cards ownable by the players currently in play
> 2. forfeit with a waraning, that continued non-play will result in expulsioin from the game (however, they will not be penalized for turns were a legal card play is not possible, but they will not be able to draw more than what they started with). Additionally, this does not apply at all, if any additional cards or the original reason they obtained som many cards were the result of a power card. If they were made to draw 10 and then 6 and now they have a ridiculous amount of cards, it doesn't matter. The warning only occurs from player intentional drawings
> 3. yes.

## Appendix M: author clarifications, round 12 (2026-12-09)

Kept exactly as written by the author. Answer 1 replaces the provisional 1/3 trigger from round 11.

> can a Skip be answered with two 8s, or is an answer always a single card? No
>
> 1. 1/3 wasn't the right number. 4 people = 20, 3 people = 21, 2 people = 24
> 2. whole hand. as long as they are making an attempt to get rid of cards, the warning will subside
> 3. second time = expulsion.

## Appendix N: author clarifications, round 13 (2026-12-09)

Kept exactly as written by the author. The questions were: 1 deal names; 2 two 9s in a 2-player game; 3 last card timing; 4 Lock (who can call it, false calls); 5 elimination ties; 6 going out on a power card.

> 1. 2 safe, 4 standard, 6 risky, 8, dangerous, 10 gamble, 12, deep waters, 14, luck
> 2. skip, skip. still p1 turn
> 3. 10 seconds. there should be a standard 10 second cooldown in between rounds, like mentioned for the slam
> 4. anyone, a false call of a lock constitutes a forefeit
> 5. this is impossible; explain what you mean? 1 person always wins a round and doesn't lose points.
> 6. yes and the effects still occur to the receiver(s), and it can't be answered.

## Appendix O: author clarifications, round 14 (2026-12-09)

Kept exactly as written by the author. The questions were: 1 name for 16 cards; 2 when "Last card" is announced; 3 points after a Lock.

> 1. 16. thin ice
> 2. during your turn before playing the card. you can also announce after playing the card, but that is risky
> 3. A lock ends the round so losing players add up their hands, but their is no extra penalty. The slam only has the extra penalty because it's a very special play

## Appendix P: author clarifications, round 15 (2026-12-09)

Kept exactly as written by the author.

> "Last card":
> You can announce it as you play, or right after.
> Any player can call you out within 10 seconds, even when it isn't their turn, and you draw 2 (This is assuming you played the card already. If it's your turn you can't be called out since, you haven't played yet).
>
> Slam: remember, a slam is a lock, so it is announced as lock. Slam is an internal name for a special lock, but the player does not announce 'slam'. they announce lock
>
> 1. If a lock is missed and someone plays over it, it is no longer valid to call, so their likely should be some small delay between turns that allows player to reach, but doesn't ouright stall the game too long. Alternatively, we can allow the players to review past cards played for the currennt turn cycle only. This may allow a challenge mechanic that exists in the tabletop verison that I was considering if possible to implement
>
> 2. Draw 2. To allow bluffing, I'm also considering a mechanic to allow players to 'flourish' or do viewable actions with their cards like fully collpasing them or flaring them, or stacking them in a single row to look like one card. This would require players to actually keep track of other's cards. Though, there would need to be some sort of time limits, or usage limits as stacking cards singily woud be the obvious best choice and not have any large downsides. But one clear downside that can be added is the visual cues the player display are also visible to them. So if you stack your cards in a row, youcan only see the top card, until you uncolapse them
>
> Additionally, card management is very important in this game, so players should have the free ability to adjust card positions in their hands (if they wish too).

## Appendix Q: author clarifications, round 16 (2026-12-09)

Kept exactly as written by the author. The questions were: 1 length of the pause between turns; 2 how the tabletop challenge works; 3 which hand displays.

> 1. Not sure yet. 3 seconds?
> 2. Since stacking is so involved in the game, a player could try to hide an invalid card in the middle of their stack to yty to get rid of it. Someone could call them out, and check what they played, and if they are caught, they have to draw 2, take their cards back and lose their turn. In a virtual game, it's not as easy to notice this based on visuals, so that may be a little to strong. Which is why i am open to the idea of allowing players to review cards played from the last cycle, so starting with p1-p4 to ensure they have the option to look back. But not so far back that card counting is no longer needed for the overall round. Now some precautions should ber considered here is a 9 reverses direction and may make mess with this. SO maybe just the last 4 plays, and not cycle
>
> 3. Standard, all cards shown, stacked (single card shown), split (stack on one side, spreat on one side), Overflow (a standardized visual when the player has too many cards to display on a normal screen)

## Appendix R: author clarifications, round 17 (2026-12-09)

Kept exactly as written by the author. The questions were: 1 should the virtual game allow invalid stacks for challenges; 2 hand display limits and Overflow.

> 1. Add the ability to play invalid stacks, but it won't be available in standard games or casual games. I'm considering another mode for more experienced players that allows more freedom and hardcore plays. We can call this a 'sneak' or 'sneak card' and have an option  for it (Sneak cards can't be played from  stacked view/flourish).
> 2 Overflow is a assumed/forced mode and can't be bluffed.  Other hand displays can be 3X per round, slit hand reverts after 3 turns, stack, returns after 2

Reading applied: "slit" is "split".

## Appendix S: author clarifications, round 18 (2026-12-09)

Kept exactly as written by the author. Answers to: 1 what others see of a stack; 2 how long a play can be challenged; 3 challenging an honest play; 4 sneak cards per stack and their power; 5 what counts toward display limits; 6 Overflow size.

> 1. They only see the top card, unless they manually inspect (sub menu action, so they have to remember to do it).
> 2. 3 scond standard + 2 turns invovling any toher 2 playerss
> 3. draw 2, a failed sneak, is draw 3
> 4. 1 card only. sneaked cards lose powers
> 5. choosing standard is free. so yes. each turn you use it in a row also implicitly counts as one of those 1/2 of those 3 turns. So if you single stack at 9 and never switch back to standard, youd have 2or 3 cards left that you can't stack anymore. even if you draw more cards
>  6. 10, single stacking can only occur 9 or less

Readings applied: 2, the play can be challenged during the 3-second pause and through the next 2 turns by other players. 3, a wrong challenge draws 2 and a caught sneak draws 3. 5, the per-round limit is a budget of 3 display turns, not 3 choices (to confirm, open question 12).

## Appendix T: author clarifications, round 19 (2026-12-09)

Kept exactly as written by the author. Answers to: 1 a late catch; 2 an early catch; 3 counting the 2 turns; 4 inspecting; 5 the display budget reading.

> 1. they take back their cards, draw 3 and lose their turn
> 2. sneaks can't be performed on hands 3 cards or less and can't be used to got out
> 3. correct
> 4. everyone can expect as often as they once, but there should be a visual indcator showing people that they are doing it. an eyeball, or small text, etc.
> 5. i dont remember what this refers to

Readings applied: 2, "got out" is "go out". 4, "expect as often as they once" is "inspect as often as they want". 5 is re-asked as open question 9.

## Appendix U: author clarifications, round 20 (2026-12-09)

Kept exactly as written by the author. Answers to: the display budget reading; whether the turn lost to an early catch counts as a pass.

> they have seperate uses. the 3x is not shared between the options. all individual
>
> One smaller question is still open. If a sneak is caught during the 3-second pause, before anyone else has acted, the play is undone and the next player goes.. we'll say yes fot now

Readings applied: the second answer quotes the question and means the lost turn counts toward the pass limit, provisionally. The 3 uses are still counted in turns, as in round 18.

## Appendix V: author rule changes and feedback, round 21 (2026-12-09)

Kept exactly as written by the author (rule changes the author made, plus playtest feedback on the computer players).

> So the game works, but one problem is that you can't stack a joker with 7s which should be allowed. This allows for targetted attacks like:  7Jker7 p2 must draw 2 , p3, 5 and p4, 2
>
> One rule i want to change. Skips can no longer be answered, only draw cards. Skips are final since it's just a lost turn.
>
> Additionally, I'll allow stacking 7s with jokers and 8s with jokers, but no 7s directly with 8s
>
>  In turnsa of the AI, they don't seem to avoid setting up locks. So 1 ai play 2 Qs and a second will play a 3rd without question  resulting in the 4th one locking.
>
> a human would not take that risk unless they had to because they though they had no better play, drawing was too risky, etc. Playing against the ai  mad it feel like, I was soley being targeted by the other AI with attacks
>
> also add the time between plays can go up tp 10 from 3. i found it hard to follow whhat the cpu does because it moves so fast

Readings applied: "7Jker7" is 7, Joker, 7. The pause is a player setting from 3 to 10 seconds, with 3 as the default.

## Appendix W: author clarifications, round 22 (2026-12-09)

Kept exactly as written by the author. Answers to: 1 is 8, Joker, 7 allowed; 2 can the 7 after a Joker in a stack be any suit. Then a request about eliminated players.

> 1. valid
> 2. yes joker is still wild
>
>  You now watch them finish the game: watch begans automatically, but uer receives prompt to watch or end game once they are elminated since there is no ability to rejoin the game after all points are lost

## Appendix X: author clarifications, round 23 (2026-12-09)

Replies to the five open questions (deal limits for 5+, going out with a stack, stacks bigger than the table, next dealer after an elimination, a forfeiting player's cards). Reading applied to answer 1: 5 players up to 8, 6 players up to 6, 7 players up to 6.

> 1. 5: 8, 6, 6
> 2. No
> 3. The player has to play the stack correctly to not attack themselves
> 4.Yes
> 5. No, they are retruned. All cards are always in play. Either in hand or in the pile. But they are at the bottom of the pile  until the previous deck is exhausted and them everything will be reshuffled together

## Appendix Y: author clarifications, round 24 (2026-12-09)

Replies to the open questions on the most players and on hoarding limits for 5+ players. The author asked for the hoarding limits to be extrapolated from the existing ones (24, 21, 20 for 2, 3, 4 players); applied as 19 for 5 players and 18 for 6.

> 6 is the max game for now
>
> extropolate a mimit based on the others

## Appendix Z: author clarifications, round 25 (2026-12-09)

The message was partly cut off. The first line starts the question on answering your own attack and is unfinished, so that question stays open. The rest answers "Going out on a stack that comes back around".

> If the last attack in your stack comes bacIf you go out with a stack whose effects come back to you, are you hit? yes, invalidating your win (draw cards)

## Appendix AA: author clarifications, round 26 (2026-12-09)

Reply to the engine reading for going out on a stack that comes back around (all effects at once, a returning Skip still goes out, a Lock called on that play wins as a Lock rather than a Slam).

> okay that's fine.

## Appendix AB: author clarifications, round 27 (2026-12-09)

Answers the open question on answering your own attack, and gives art and menu direction (the art and menu notes are design direction, not rules).

> if the last attack in your stack comes back to you, can you answer it yourself? Yes, whihch would invalidate your win. The player must stack correctly intentionally in non-asssited mode. IN assisted mode, they should be given a warning
>
> Then you may continue with 1, 2, 3
>
> King and Queen can be a pig (king) and a cow. Just make them look royal but nice/fun
>
> Jack can be a donkey (goofy design)
>
> In the menus, you can add the rules as one of the option. Just ensure the way the rules are written are clear, concise and gives examples. But do not include my personal reasonings at current, if you recorded those
>
> Those may later be added in the tutorial and a seperate play guide, but basic rules, though extensive should jsut be rules

## Appendix AC: author clarifications, round 28 (2026-12-23)

Three messages: a new stacking rule, answers to the cases put to the author, and answers to the follow-up questions. They change "Stacking power cards", "Skips are final", "Answering stacked power cards", "Mixing power cards" and "Two 9s", and replace the 2026-12-09 rule that 7s never stack directly with 8s. The default for the new setting wasn't given; the author confirmed it in round 29 (Appendix AD).

Message 1 (the new rule):

> I would like to update stacking options
>
> 8 can also start a stack for 7s and 9s
>
> So you can skip p2 and make p3 draw 2
>
> In the same case, 7 followed by 8 should allow you to make p2 draw 2 and skip p3 (however, in this case, p1 cannot respond as another card is already covered the 7)
>
> 9s on the other hand cannot start, but they can end
>
> 7 followed by 9 makes p1 draw, but then also reversed the turn back to p1 (this could put  p1 in the attack zone of p2, but this is a strategy thing up to the player).
>
> 9s can follow other 9s, but a stack including a 9 must end with a 9
>
> so you can;t play 8 -> 9 -> 8, to skip back to yourself. But you can play 8 -> 9 > 9  to essentially skip p2 turn twice (sort of a card throwaway) or 8 -> 9 -> -> 9 -> 9, which would be essentially the same as just 8  - > 9

Message 2 answers these cases, with 4 players, clockwise, and P1 playing: A = 8→7, B = 7→8, C = 7→9, D = 8→9, E = 8→9→9 (the two reverses cancel and P3 plays next), F = 8→9→9→9 (same as 8→9), H = a 9 can't start a mixed stack.

> A yes
> B Yes
> C. No, it would actually be p2s turn, but now the direction has changed (except 2p games where then 9 essentially works as a skip). Now there may need to be a tutorial warning for this that pops up the first time a player decides to try this to let them know that the person they just attacked will now be able to do the same to them
> D. Same as C
> E Yes
> F Yes
> H Yes

Message 3 answers these follow-ups: 1. In 7→9, does P2 draw then play? 2. In 7→7→9, does the turn go back to P3, counterclockwise? 3. In a 2-player game, with 7→9, does P2 draw 2 and then P1 plays again? 4. Order of 7s and 8s: (a) any order and any number, or (b) only 8-then-7s and 7-then-8s? 5. Can a 9 end a stack containing a Joker? 6. Mixing switch: (a) one switch, (b) a separate switch, (c) none?

> 1 yes
> 2 Yes
> 3 Yes
> 4  a yes b yes
> 5. Treat jokers like 7s, all scenarios that 7s can be played, so can jokers. Jokers just have additional drawing and is a wild card (changing suit and can be played on any suit). So yes
> 6. b is probably better, so we'll go with that

Readings applied:

- "p1 cannot respond" in message 1 means P2, per answer B.
- "makes p1 draw" and "back to p1" in message 1 are superseded by answer C: P2 draws, then P2 plays.
- Answer 4, "a yes b yes", is read as (a): any order, which includes (b).

## Appendix AD: author clarifications, round 29 (2026-12-23)

Confirms the four engine choices listed after round 28: 1 the 7/8/9 setting is on by default; 2 going out on a stack that ends in 9s follows the existing rules; 3 9s at the end of an attack stack count toward a Lock; 4 with an odd number of ending 9s, the last player hit plays next even when that is the player who played the stack.

> 1 ok 2 ok 3 ok 4 ok
