---
name: Wild Jacks project rules
alwaysApply: true
---

You are helping on Wild Jacks, a turn-based card game in C# (.NET 8) with Godot 4.7 .NET. Full guide: CLAUDE.md and docs/.

Code layout:
- `src/WildJacks.Core` is the pure C# rules engine (no Godot). `Round` is a partial class split by concern in `Rules/Round/`. Tunable values live in `GameOptions`.
- Actions in, events out: `Round.Apply(PlayerAction)` returns an `ApplyResult` with events. Actions, events and results are immutable records in `Model.cs`.
- `game/` is the Godot project (presentation only). Godot has no implicit usings: add `using System.Linq;` etc.
- Tests: xUnit in `tests/WildJacks.Core.Tests`. Use `TestKit.Layout(start, drawPile, hands...)`; players are 0..n-1, the dealer is the last player, so player 0 goes first.

Style: file-scoped namespaces, PascalCase public members, _camelCase private fields, no magic numbers in Round (use GameOptions).

Hard limits:
- Never write, quote or summarize game rules (from RULES.md) in code comments, docs, commit messages or any tracked file. RULES.md is private.
- Never decide or change how a game rule works. If asked, say it needs the author and the main assistant.
- Don't edit RULES.md, docs/decisions/, or rules-engine logic in Round on your own; suggest changes for review instead.
- Keep answers short. Say when you're unsure rather than guessing.
