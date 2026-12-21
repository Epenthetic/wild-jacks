# 0056. Public repository under a proprietary license

- **Status:** Accepted (amends [0054](0054-game-name-and-the-v1-bar.md); follows up [0050](0050-agent-team-branch-and-review-model.md) and [0045](0045-rules-tracked-in-the-repo.md))
- **Date:** 2026-12-21

## Context

ADR 0054 planned to make the repo public closer to v1. On 2026-12-21 the private repo ran out of GitHub Actions credits: CI on `main` (5fa2011) failed with "Artifact storage quota has been hit" while building the exports, and the credits wouldn't renew for about 11 days. Actions on public repos don't count against that quota, so the author decided to go public now, before v1:

- "I'll make it public, Just want to make sure my selected licensing terms ensure that this is labeled as propietary and not for others use"
- On the copyright holder: "Epenthetic Inc. my company name. It is a S Corp registered in the state of NY"

## Decision

- **The repo becomes public** (`Epenthetic/wild-jacks`, this repo with its full history). The author switched the visibility on GitHub on 2026-12-21, before this change merged.
- **It is proprietary, all rights reserved.** `LICENSE` at the repo root says the repository and everything in it (source code, rules text, artwork, audio, documentation, and the name and branding of Lock & Slam) may be viewed for reference only; no license is granted to use, copy, modify, distribute, sublicense, sell or create derivative works without prior written permission. Viewing and forking on GitHub are allowed only as GitHub's Terms of Service require. Third-party components, such as the Godot Engine, keep their own licenses.
- **The copyright holder is Epenthetic Inc.,** a New York S corporation owned by the author. `Epenthetic` is also the GitHub account that owns the repo; the license names the company, not the account.
- `README.md` says so near the top and in a License section that links `LICENSE`.

## Consequences

- Anyone can read the code and the full git history, including `RULES.md` (ADR 0045), and download the release builds.
- Forking on GitHub can't be prevented: GitHub's Terms of Service let users fork public repos. A fork grants no right to use the code.
- Copyright covers the code, text and art, not the game's mechanics. The name Lock & Slam is a trademark matter; ADR 0032's note about clearing the name before a public release still applies.
- GitHub Actions minutes on standard GitHub-hosted runners are free for public repos, so CI and releases can run again, and the iOS job's macOS minutes are no longer counted ten times (ADR 0055).
- Branch protection is available without GitHub Pro. ADR 0050 says to turn it on (the Terraform is ready, ADR 0027) and to record whether the guard scripts stay; that is a separate change.
- No third-party material is tracked in the repo (Godot isn't vendored; the art is drawn in code), so there is no third-party notices file.
