# 0046. A guided practice round and first-time tips

- **Status:** Accepted, extended by [0060](0060-seven-eight-nine-attack-stacks.md) (an eleventh tip, `NinesTurnBack`)
- **Date:** 2026-12-12

## Context

New players had only the Rules screen to learn from. The author asked for both a guided practice round and tips in real games.

## Decision

- **Practice round** (`Lesson` in Core): one fixed deal for three players. The opponents follow a script (`IAgent`), and each step accepts only the action it describes, so the round always unfolds the way the text says. Anything else gets a nudge and changes nothing. Rearranging the hand is always allowed.
- **It runs on the real engine and table.** `LocalTable.ForLesson` uses `Round.FromLayout` and the same `TableScreen` as a game, so the practice round can't drift from how the game plays. The clock waits while the player reads.
- **Tips** (`Tips` in Core): ten short notes, each shown once, the first time its situation comes up, at most one per turn. They never stop the game.
- **Tips don't play for you.** Standard games don't remind players to announce, so a tip explains a rule once and never points at a chance on the table, such as a Lock on the pile.
- **Where they show:** a note beside the pile, in the layout rather than over it, so it can't cover cards or buttons. On a phone held sideways it replaces the turn and last-play lines while there is something to read, so large text doesn't push the hand off the screen.
- **Remembered** in the player settings: tips on or off, tips already seen, and whether the practice round was finished. The menu suggests the practice round until then. Turning tips off and on starts them over.

## Consequences

- The texts restate rules, like the Rules screen does. A rule change must check `Lesson`, `Tips` and `player-rules.md` along with `RULES.md`.
- Tests follow the whole lesson, so a rule change that breaks the script fails them. CI also plays it through the real UI (`--smoke --lesson`).
- `Tip` names are saved in player settings; renaming one shows that tip again.
