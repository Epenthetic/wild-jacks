# Architecture decision records

One file per decision, numbered in order. Records are never rewritten: to change a decision, add a new record and mark the old one `Superseded by NNNN`.

Use the template below. Keep records short and free of restated rules (see 0045).

| # | Decision | Status |
| - | -------- | ------ |
| 0001 | [Use Godot 4 (.NET) with C#](0001-godot-dotnet-csharp.md) | Accepted |
| 0002 | [Keep the rules engine as a pure C# library](0002-pure-csharp-rules-engine.md) | Accepted |
| 0003 | [Keep the game rules private in a gitignored RULES.md](0003-private-rules-file.md) | Superseded by 0045 |
| 0004 | [Actions in, events out](0004-actions-in-events-out.md) | Accepted |
| 0005 | [Deterministic randomness](0005-deterministic-randomness.md) | Accepted |
| 0006 | [Explicit game clock](0006-explicit-game-clock.md) | Accepted |
| 0007 | [Every went-out ending uses the cooldown phase](0007-uniform-cooldown-after-going-out.md) | Accepted |
| 0008 | [Split Round into partial classes by concern](0008-round-partial-classes-by-concern.md) | Accepted |
| 0009 | [Computer players behind IAgent](0009-agents-behind-iagent.md) | Accepted |
| 0010 | [Open rule questions stay switchable](0010-open-questions-behind-options.md) | Accepted |
| 0011 | [Hiding information is the presentation layer's job](0011-hidden-information-in-presentation.md) | Accepted |
| 0012 | [Hand order is part of Core state](0012-hand-order-in-core.md) | Accepted |
| 0013 | [Documentation structure and freshness](0013-docs-and-decision-records.md) | Accepted |
| 0014 | [Players review only the most recent plays](0014-limited-play-review.md) | Accepted, amended by 0059 |
| 0015 | [Hand displays are public Core state](0015-hand-display-state.md) | Accepted, amended by 0017 |
| 0016 | [Sneak cards are undone from a snapshot](0016-sneak-cards-undo-by-snapshot.md) | Superseded by 0018 |
| 0017 | [Display limits and Overflow live in Core](0017-display-limits-and-overflow-in-core.md) | Accepted, amended by 0019 |
| 0018 | [Challenge windows span turns; early catches undo, late catches penalize](0018-challenge-windows-early-and-late-catches.md) | Accepted |
| 0019 | [Hand display limits are a budget of turns](0019-hand-display-turn-budget.md) | Accepted |
| 0020 | [Inspecting is public state; sneaks never end a round](0020-public-inspecting-and-sneak-hand-limits.md) | Accepted |
| 0021 | [Stacked and Split have separate turn budgets](0021-separate-display-budgets.md) | Accepted |
| 0022 | [A local model handles routine dev work; docs checks are deterministic](0022-local-model-for-routine-dev-work.md) | Accepted |
| 0023 | [A Core play layer drives tables; the first UI is built in code](0023-play-layer-and-code-built-ui.md) | Accepted |
| 0024 | [A tactical agent is the default opponent](0024-tactical-agent-default-opponent.md) | Accepted, amended by 0025 and 0061 |
| 0025 | [The tactical agent weighs Lock risk and is tuned by measurement](0025-tactical-agent-tuned-by-measurement.md) | Accepted, amended by 0061 |
| 0026 | [CI runs on GitHub Actions; environments and Terraform wait for the author](0026-ci-on-github-actions.md) | Accepted, extended by 0027, amended by 0045 and 0049 |
| 0027 | [Releases go to GitHub Releases; Terraform manages repo settings](0027-releases-and-repo-settings-as-code.md) | Accepted, amended by 0057 |
| 0028 | [Clean, modern, Southern art, drawn in code](0028-southern-modern-art-drawn-in-code.md) | Accepted, amended by 0067 |
| 0029 | [Engine updates for the author's round-23 answers](0029-engine-updates-for-round-23-answers.md) | Accepted |
| 0030 | [Menus, player settings and an in-game rules screen](0030-menus-player-settings-and-rules-screen.md) | Accepted, amended by 0045, extended by 0058 and 0062 |
| 0031 | [Table animation as a cosmetic layer](0031-table-animation-as-a-cosmetic-layer.md) | Accepted |
| 0032 | [Cowboy Jacks, the mascot everywhere, and a working title](0032-cowboy-jacks-mascot-and-working-title.md) | Accepted, amended by 0034 and 0054, see 0064 |
| 0033 | [Accessibility plan](0033-accessibility-plan.md) | Accepted (in progress), see 0063 |
| 0034 | [Working title "Lock & Slam"](0034-working-title-lock-and-slam.md) | Accepted, amended by 0054 |
| 0035 | [Target platforms: mobile first](0035-target-platforms-mobile-first.md) | Accepted, amended by 0055 |
| 0036 | [Phone landscape layout](0036-phone-landscape-layout.md) | Accepted, amended by 0058 and 0062 |
| 0037 | [Android test builds in CI](0037-android-test-builds.md) | Accepted, amended by 0049, 0052, 0053, 0055 and 0065 |
| 0038 | [First phone playtest: hand visibility, inspecting, menus](0038-playtest-1-table-information.md) | Accepted, amended by 0062 |
| 0039 | [Private player rules in CI builds](0039-private-rules-in-ci-builds.md) | Superseded by 0045 |
| 0040 | [In-game update links](0040-update-links.md) | Accepted, affected by 0052 and 0053, amended by 0065 |
| 0041 | [Phone portrait layout for small tables](0041-phone-portrait-layout.md) | Accepted, amended by 0062 |
| 0042 | [First accessibility settings](0042-accessibility-settings.md) | Accepted, amended by 0062 and 0063 |
| 0043 | [Controller and keyboard navigation](0043-controller-navigation.md) | Accepted, amended by 0058 |
| 0044 | [Security audit fixes: CI supply chain, dev flags, inspect index](0044-security-audit-fixes.md) | Accepted, extended by 0049 |
| 0045 | [Track the rules in the private repo](0045-rules-tracked-in-the-repo.md) | Accepted, amended by 0056 |
| 0046 | [A guided practice round and first-time tips](0046-practice-round-and-tips.md) | Accepted, extended by 0060 |
| 0047 | [High-contrast cards](0047-high-contrast-cards.md) | Accepted, see 0063 |
| 0048 | [Screen reader support](0048-screen-reader-support.md) | Accepted |
| 0049 | [Security baseline follow-up: token scope, release signing, hidden-information tests](0049-security-baseline-follow-up.md) | Accepted, amended by 0052 and 0053 |
| 0050 | [Agent team branch and review model](0050-agent-team-branch-and-review-model.md) | Accepted, amended by 0051 |
| 0051 | [Release-candidate tags pushed by the architect](0051-release-candidate-tags-pushed-by-the-architect.md) | Accepted |
| 0052 | [Only release tag builds get the real Android key](0052-real-android-key-only-for-release-tags.md) | Accepted, amended by 0053 |
| 0053 | [The real Android key only on tag pushes; tag names reach CI scripts safely](0053-release-key-only-on-tag-pushes-and-safe-tag-names.md) | Accepted |
| 0054 | [Game name and the v1 bar](0054-game-name-and-the-v1-bar.md) | Accepted, amended by 0055 and 0056 |
| 0055 | [The app ID matches the game name; an unsigned iOS build check](0055-app-id-and-unsigned-ios-build.md) | Accepted |
| 0056 | [Public repository under a proprietary license](0056-public-repository-under-a-proprietary-license.md) | Accepted |
| 0057 | [Release environments take `v*` tags only; main protection and a `v*` tag ruleset](0057-release-environments-tag-rules-and-main-protection.md) | Accepted |
| 0058 | [An in-match menu that pauses the table](0058-in-match-menu.md) | Accepted, see 0063 |
| 0059 | [Looking back at the pile, in public, and cues for computer plays](0059-looking-back-at-the-pile.md) | Accepted |
| 0060 | [7s and 8s stack in any order; 9s can end an attack stack](0060-seven-eight-nine-attack-stacks.md) | Accepted, amended by 0061 |
| 0061 | [The tactical agent plays the 7/8/9 mixes](0061-tactical-agent-plays-seven-eight-nine-mixes.md) | Accepted |
| 0062 | [Phone menus follow Text size and the orientation setting; first-launch screen](0062-phone-menus-text-size-orientation-first-launch.md) | Accepted, amended by 0064 |
| 0063 | [Card color modes for color vision deficiencies](0063-card-color-modes-for-color-vision.md) | Accepted |
| 0064 | [Welcome screen at launch](0064-welcome-screen-at-launch.md) | Accepted |
| 0065 | [Update check in Settings](0065-update-check-in-settings.md) | Accepted, amended by 0067 |
| 0066 | [Frame rate readout](0066-frame-rate-readout.md) | Accepted |
| 0067 | [A walnut playing table replaces the felt and rope](0067-walnut-playing-table.md) | Accepted, partly superseded by 0069 |
| 0068 | [Opponents sit around the rim of the table](0068-seats-around-the-rim.md) | Accepted, partly superseded by 0069 |
| 0069 | [A fixed-tilt table in a baked saloon scene](0069-fixed-tilt-table-and-baked-saloon.md) | Accepted |

## Template

```markdown
# NNNN. Title

- **Status:** Proposed | Accepted | Superseded by NNNN
- **Date:** YYYY-MM-DD

## Context

Why a decision is needed.

## Decision

What we decided.

## Consequences

What follows, good and bad.
```
