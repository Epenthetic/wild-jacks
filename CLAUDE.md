# Wild Jacks (game name: Lock & Slam)

A turn-based card game for 2+ players, adapted from a home game played for decades. Built in C# with Godot.

## Start here

| Need | Read |
| ---- | ---- |
| How the code is organized | [docs/architecture.md](docs/architecture.md) |
| Tools, versions, commands, platforms | [docs/tech-stack.md](docs/tech-stack.md) |
| Engine phases, actions, events | [docs/game-loop-state.md](docs/game-loop-state.md) |
| Why things are the way they are | [docs/decisions/](docs/decisions/README.md) |
| Overview, build/test/run | [README.md](README.md) |
| What changed, release by release | [CHANGELOG.md](CHANGELOG.md) |
| How agents work here: roles, branches, reviews | [docs/development-process.md](docs/development-process.md) |
| The game rules | [RULES.md](RULES.md) |

Project skills in `.claude/skills/`: `update-docs`, `record-rule-answer`, `implement-rule`. Use them.

## Keep the docs current (mandatory)

Stale guides derail development. Any change that makes a decision or alters the architecture, tech stack, game loop, `GameOptions` or roadmap updates the affected docs **in the same commit**, and every decision gets a record in `docs/decisions/` (follow the `update-docs` skill). If a doc disagrees with the code, fix the doc.

## Game rules: read first, never change

- The full rules are in **`RULES.md`** at the repo root. Read it before working on any gameplay code. `game/rules/player-rules.md` is the version players read in the game; keep the two in step ([ADR 0045](docs/decisions/0045-rules-tracked-in-the-repo.md)).
- **Never change a game rule without the author's permission.** Only suggest a change when something seems overlooked or contradictory, and add it to the "Open questions" section of `RULES.md` instead of picking an answer silently.
- When the author answers a question, follow the `record-rule-answer` skill.
- While a question in `RULES.md` is open, keep the behavior behind a `GameOptions` setting (or fail loudly), so the answer can be switched in later without a rewrite.

## Requirements

- **Cross-platform**, written in C#. Mobile first (Android, iOS), then Windows; long term also macOS, Xbox, PlayStation, Switch ([ADR 0035](docs/decisions/0035-target-platforms-mobile-first.md)).
- **Modular:** build components so they can be expanded or changed on demand based on needs, tests and feedback. Milestone order is flexible.
- **Pipeline** with dev, test, stage and publish environments, using Terraform for infrastructure (split with CI to be confirmed; see tech-stack.md).
- **Protected main branch** once the prototype exists: all changes reach `main` through reviewed pull requests, never by pushing directly. Until GitHub can enforce it, agents work on `troupe/...` review branches that need a security and a docs approval, and the author merges every pull request. Agents other than the architect never push. The architect pushes only `troupe/...` review branches and release-candidate tags (`vX.Y.Z-rcN`), each through a reviewed guard script after both gates approve the exact commit; publish tags (`vX.Y.Z`) stay with the author. No agent opens or merges pull requests or starts workflow runs ([ADR 0050](docs/decisions/0050-agent-team-branch-and-review-model.md), [0051](docs/decisions/0051-release-candidate-tags-pushed-by-the-architect.md), [docs/development-process.md](docs/development-process.md)).
- More to come from the author.

## Commands

```powershell
dotnet build WildJacks.sln
dotnet test  WildJacks.sln
python tools/check_docs.py           # also runs as the pre-commit hook
git config core.hooksPath .githooks  # once per clone
```

Routine work (completion, commit drafts) can go to the author's local Ollama models; rules logic and design never do ([ADR 0022](docs/decisions/0022-local-model-for-routine-dev-work.md)).

Godot paths, the `--import` step and headless runs: see [docs/tech-stack.md](docs/tech-stack.md). Agents run Godot headless only ([docs/development-process.md](docs/development-process.md)). Godot projects don't enable implicit usings: add `using System.Linq;` and similar in `game/` scripts.

## Conventions

- File-scoped namespaces, `PascalCase` public members, `_camelCase` private fields.
- Events, actions and results are immutable records. `Round` and `Game` hold mutable state privately and change only through their public methods.
- New rules go in the `Round` partial file for their concern; values go in `GameOptions` (follow the `implement-rule` skill).
- Test round layouts: players are 0..n-1, the dealer is the last player, so player 0 goes first.
- Docs, comments and commits point to `RULES.md` instead of restating rules. The repo is public under a proprietary, all-rights-reserved license (`LICENSE`, ADR 0056), so the rules text in its history is published too (ADR 0045).
- The game's only network call is the Settings update check (`game/scripts/Updates.cs`, ADR 0065); smoke runs and headless checks never make it. Any new network use needs an ADR.

## Status / roadmap

1. ~~Clean up the rules into `RULES.md`~~
2. ~~Settle the open questions in `RULES.md`~~ (none open; new ones go to its Open questions list)
3. ~~Scaffold solution, Core, tests and Godot project~~
4. ~~Core: dealing, turns, power cards, answers, stacking, limits, scoring, elimination, next dealer~~
5. ~~Announcements, callouts, Lock claims, cooldown, hand order and displays (with limits and Overflow), play review, reaction delay, sneak cards, inspecting and challenges (option); 7/8/9 attack-stack mixes (round 28, ADR 0060); `IAgent` + `SimpleAgent`~~
6. ~~Docs structure: architecture, tech stack, game loop, decision records, skills~~
7. Godot UI for local play: first playable table done (`LocalTable`, `TableView`, code-built UI in a clean modern Southern style: cowboy Jacks, cow Queens, pig Kings, horse Jokers, the cowboy mascot on menu screens (ADR 0028, 0032), smoke test, `TacticalAgent` opponents, 3-10 s pause setting, watching after elimination, measured agent tuning, drag-to-reorder, animation as a cosmetic layer (ADR 0031), phone landscape layout, first phone playtest fixes and portrait for 2-4 players (ADR 0036, 0038, 0041); tap the pile to look back with a public eye, computer-play notes and a starting-card banner (ADR 0059); a welcome screen at launch (ADR 0064); update check in Settings (newest GitHub release, Download vX; ADR 0065); 364 tests)
8. ~~Settings menus (game length, custom options, assisted mode)~~: standard/custom setup, assisted hints, saved player settings, rules screen (ADR 0030); guided practice round and first-time tips (ADR 0046); in-match menu (Resume, Rules, Settings, Leave with confirmation; the table pauses) (ADR 0058)
9. ~~Git repo~~ (public GitHub repo `Epenthetic/wild-jacks` since December 2026, branch `main`); CI on GitHub Actions (build, tests, smoke test, Windows/Linux exports, Android APK), tag-based stage/publish releases, Terraform for repo settings; agent team branch and review model (ADR 0050); release-candidate tags pushed by the architect after both gates approve (ADR 0051); branch protection, a v* tag ruleset and tag-only release environments with a publish reviewer are configured in Terraform and in effect since 2026-12-22 (ADR 0057)
10. Online multiplayer: draft spec in [docs/online-play-spec.md](docs/online-play-spec.md), waiting on the author's decisions (its section 9); nothing built yet
11. Accessibility (ADR 0033, in progress): done: text size, card color modes for color vision deficiencies (Standard, Four-color, Red-green friendly, Blue-yellow friendly, Monochrome; ADR 0063), turn marker, vibration for phones and controllers, phone portrait, controller navigation (ADR 0041-0043), high-contrast cards (ADR 0047), screen reader names and announcements (ADR 0048); to do: screen readers on phones (needs Godot 4.8). New UI code takes font sizes from `Ui.FontSize`, stays focusable and names symbol-only controls for screen readers
12. Graphics overhaul: make the look more interesting and inviting (needed for v1). The Southern style stays (ADR 0028); drawing, shading, lighting and motion get a much better finish, and accessibility settings always win. Direction: [docs/graphics-overhaul.md](docs/graphics-overhaul.md); plan (approved 2026-12-31): [docs/graphics-overhaul-plan.md](docs/graphics-overhaul-plan.md); step 0a built: Settings > Show frame rate (ADR 0066), baseline recorded on the author's Pixel 7 Pro; step 1 walnut table built in code (ADR 0067); step 2 seats around the rim built (ADR 0068); after rc19, one fixed 1.25:1 table tilt and a baked saloon scene drawn in code (ADR 0069)
13. Sound and music (needed for v1)

v1 (author, 2026-12-20): done when every core component is stable and the author has tested it, with the graphics overhaul (12) and sound and music (13). The repository went public before v1 (December 2026), under a proprietary license (ADR 0054, 0056).

The game's name is **Lock & Slam** (also written "Lock and Slam"), presented by the mascot Wild Jack; "Wild Jacks" stays the code name in the repository and code (ADR 0032, 0034, 0054). Undecided: whether online play is in v1, ideas under consideration in `RULES.md`.
