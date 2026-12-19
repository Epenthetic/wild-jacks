# 0050. Agent team branch and review model

- **Status:** Accepted, amended by [0051](0051-release-candidate-tags-pushed-by-the-architect.md) (the architect may push release-candidate tags)
- **Date:** 2026-12-18

## Context

On 2026-12-18 the author handed day-to-day development to a team of AI coding agents with fixed roles ([development-process.md](../development-process.md)). The agents work on the author's machine. Pull requests need branches on GitHub, so someone has to push them, while the author still reviews and merges every change. `main` and version tags have no branch protection: it needs GitHub Pro or a public repo (ADR 0027), and the repo stays private because it holds the rules (ADR 0045).

## Decision

- **Option A, review branches pushed by the architect.** Agents work on local `troupe/HO-wild-jacks-NN-NNN` branches from `main`. When a branch's latest commit has an APPROVE from the security gate and from the docs gate, each naming that exact commit, the architect pushes the branch through a reviewed guard script. Changes under `.github/` also need the security gate's explicit approval.
- **The guard script** pushes only `troupe/...` branches with both approvals on their latest commit; never `main`, never tags, never a force push. It is used only in the exact version the security gate reviewed; any change needs a new review.
- **The author opens and merges every pull request.** Agents other than the architect never push. The architect pushes only through the guard script. No agent opens or merges pull requests, starts workflow runs, or changes remotes.
- **Accepted limit:** without branch protection, the guard prevents mistakes, not a determined actor. The author accepted this on 2026-12-18.

Alternatives considered (the author chose against each):

- **A separate machine account with a fork,** so agents could push only to the fork and never to this repo.
- **GitHub Pro rules:** branch protection and tag rules on the private repo, enforced by GitHub. Needs the paid plan; the Terraform for branch protection is ready (ADR 0027).
- **No pushes by agents:** the author pushes every branch. This was the first arrangement at the handover, replaced by option A the same day.

## Consequences

- Every change reaches `main` through a pull request the author merges, after two reviews of the exact commit.
- A new commit on a branch, including a docs fix, needs new verdicts from both gates before it can be pushed.
- If the plan changes to GitHub Pro or the repo goes public, turn on branch protection (ADR 0027) and record whether option A stays.
