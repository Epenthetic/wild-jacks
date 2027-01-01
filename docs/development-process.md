# Development process

_Last updated: 2027-01-01. Update when roles, the branch model or the review flow change, and add a decision record for the reason._

Since 2026-12-18 the author (the project's owner) hands the work to a team of AI coding agents with fixed roles. The author keeps every decision about the game rules, reviews every pull request and merges it. This file describes how that works; the project's own guides ([CLAUDE.md](../CLAUDE.md), the skills in `.claude/skills/`, the docs in this folder) still apply to every agent and to any single tool that takes over later.

## Roles

| Role | What it does |
| ---- | ------------ |
| Architect | Plans the work with the author, splits it into written work orders, assigns them, collects the verdicts and pushes review branches. |
| Security gate | Reviews every branch against [THREAT-MODEL.md](../THREAT-MODEL.md) and gives a verdict on one exact commit. Also vets any new tool, plugin or skill before an agent may use it. |
| Docs gate | Reviews every branch's docs and gives a verdict on one exact commit. May add docs-only commits to the branch under review. Keeps the changelog, release-note drafts and this file. |
| Fixes | Patches the findings a gate raises and reported bugs, then sends the fix back for review. |
| Features | Builds new features and integrates them, with tests and docs in the same commits. |
| Bulk changes | Mechanical, multi-file changes copied from one reference pattern pinned to a commit. |

Work orders and verdicts are kept outside the repository. Decisions that outlive them go into [decision records](decisions/README.md), like any other decision.

## Branches

- All work happens on branches named `troupe/HO-wild-jacks-NN-NNN`, made from `main`. `NN` is the number of the role that opened the work order, `NNN` its own counter.
- One branch per work order. Two agents never work in the same checkout at the same time.
- Agents commit with `git commit -m "..."`, which skips the local-model commit-message hook (ADR 0022); the docs check still runs before every commit.
- Only the architect pushes: `troupe/...` review branches through the reviewed review-branch guard script (step 4 below), and release-candidate tags through the reviewed release-tag guard script ([Releases](#releases)). No other agent or tool runs `git push`, opens or merges pull requests, or starts workflow runs. Agents never push `main` or publish tags, never merge, never rebase shared work and never change remotes.

## Review flow

The decisions behind this flow are in [ADR 0050](decisions/0050-agent-team-branch-and-review-model.md).

1. The assigned agent finishes the branch, with the docs updated in the same commits ([ADR 0013](decisions/0013-docs-and-decision-records.md)): decision records, the architecture and tech-stack docs, `CHANGELOG.md` under `Unreleased`, and the status in `CLAUDE.md`.
2. The **security gate** and the **docs gate** each review the branch and give APPROVE, CONDITIONAL (with exact items) or BLOCK. A verdict names the full commit SHA it covers; any new commit needs new verdicts from both.
3. Changes under `.github/` need the security gate's explicit approval as well, because workflows can reach repository secrets.
4. With both APPROVEs on the branch's latest commit, the **architect** pushes that branch to GitHub through a reviewed guard script. The script pushes only `troupe/...` review branches whose latest commit has both approvals; never `main`, never tags, never a force push. The script itself was security-reviewed, and any change to it needs a new review.
5. The **author** opens the pull request, reviews it with CI's results, and merges it.

Branch protection for `main` and a ruleset that lets only the repository's admin role create, move or delete `v*` tags are configured in Terraform and in effect since 2026-12-22, when the author ran `terraform apply` ([ADR 0057](decisions/0057-release-environments-tag-rules-and-main-protection.md), [tech-stack.md](tech-stack.md)); before that, `main` and version tags were unprotected. The guard scripts stay after protection is on: GitHub checks pull requests and CI, but not that both gates approved the exact commit being pushed, and the guards enforce that. They prevent mistakes; they aren't a barrier against a determined actor, and the author accepted that.

## Releases

A release is made by pushing a version tag ([ADR 0027](decisions/0027-releases-and-repo-settings-as-code.md)). Since [ADR 0051](decisions/0051-release-candidate-tags-pushed-by-the-architect.md) the architect pushes release-candidate (stage) tags, `vX.Y.Z-rcN`; publish tags, `vX.Y.Z`, stay with the author.

1. The **docs gate** prepares a docs branch that moves the `Unreleased` entries of `CHANGELOG.md` into a section for the new tag. It goes through the review flow above, and the author merges it.
2. CI passes on the resulting `main` commit.
3. The **security gate** and the **docs gate** each approve that exact `main` commit for that tag.
4. The **architect** pushes the tag through a second reviewed guard script. It pushes only a new release-candidate tag, with a higher rc number than any earlier one, on the current `main` commit, and only when CI passed for that commit, the changelog has the tag's section and both approvals name that commit and tag. It is used only in the exact version the security gate reviewed, and any change to it needs a new review.
5. `release.yml` builds, signs and publishes the prerelease and updates the `playtest` release ([tech-stack.md](tech-stack.md)).

## Ground rules for agents

- **Game rules:** only the author changes them. Open points go in the "Open questions" section of `RULES.md` (see [CLAUDE.md](../CLAUDE.md)).
- **Agent guides:** changes to `CLAUDE.md` and other agent-instruction files are made with the author present, who approves them at the time.
- **Headless only:** agents run builds, tests and Godot headless. Nothing may open a window on the author's screen; windowed dev flags (screenshots, `--drag-check`, `--pad-check`, `--phone`) need the author's OK at that moment. Headless checks (`--smoke`, also with `--lesson`, `--menu-check` or `--pile-check`, and `--phone --layout-check` (the phone menus, the welcome screen, the frame rate readout on the desktop, phone landscape and phone portrait tables, the pile and hand row on the tabletop and its fixed 1.25:1 tilt, the seats, piles, hand and card displays of the rim tables, and the scenery bake on rotation), and `--card-colors-check`, always with Godot's `--headless`) open no window, none waits on the welcome screen, none makes the Settings update check's network request (only a normal launch turns it on, ADR 0065), and none shows the frame rate readout (only the saved setting does, ADR 0066). Frame rates and `--rotation-profile` timings from headless runs are never reported as a baseline; the baseline is what the author reads on the phone.
- **Local models:** routine work only, as [ADR 0022](decisions/0022-local-model-for-routine-dev-work.md) allows, and never rules logic, rule interpretations or design. A new local model is used only after the author has tried it.
- **Scratch files** stay inside the project, in a folder git ignores locally, and are cleaned up afterwards.
- **Secrets** are never printed, copied into docs or committed.
