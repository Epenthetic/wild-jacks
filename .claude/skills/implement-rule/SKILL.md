---
name: implement-rule
description: Add or change a Wild Jacks game rule in the C# rules engine (WildJacks.Core) with tests and docs. Use when a rule in RULES.md is new, clarified, or needs a GameOptions setting.
---

# Implement a rule

1. **Read the rule in `RULES.md`**. If it's ambiguous, add an Open question instead of guessing; if work must continue, implement the most natural reading behind a `GameOptions` value or one isolated spot (ADR 0010).
2. **Pick the concern file** in `src/WildJacks.Core/Rules/Round/`:
   - `Round.Turns.cs` - starting card, drawing, playing, stacking, turn order
   - `Round.Attacks.cs` - power-card effects and answers
   - `Round.Limits.cs` - pass limit, hoarding, stalls, forfeits
   - `Round.Announcements.cs` - announcements, callouts, lock claims, reminders
   - `Round.Ending.cs` - going out, cooldown, results
   - `Round.Hand.cs` - hand order and displays, history
   - `Round.Sneak.cs` - sneak cards and challenges (new mutable state must also go in its `Snapshot`)
   - Game-level rules (life points, dealer, eliminations): `Game.cs`
   - New concern: add a new `Round.<Concern>.cs` partial file.
3. **Values go in `GameOptions`** with a short XML doc comment. No magic numbers in Round.
4. **New action or event?** Add the record to `Model.cs`, route actions in `Round.Apply`, and keep invalid actions side-effect free (validate first, then mutate).
5. **Tests first-class:** in `tests/WildJacks.Core.Tests/Rules/`, use `TestKit.Layout(start, drawPile, hands...)` for exact situations (player 0 goes first; the dealer is the last player). One test per rule clause. Use small option values to keep scripts short, and assert the standard value separately.
6. **Agents:** if the rule adds a choice, teach `SimpleAgent` to handle it so `RoundRunner` simulations keep passing.
7. Run `dotnet test WildJacks.sln` and build `game/WildJacks.Game.csproj`.
8. **Docs:** follow the `update-docs` skill (game-loop-state.md for new actions/events/phases; a decision record for design choices).
9. Code comments name mechanics briefly; point to `RULES.md` instead of restating rules. If players would notice the change, update `game/rules/player-rules.md` too, and check the practice round and tips (`Play/Lesson.cs`, `Play/Tips.cs`).
