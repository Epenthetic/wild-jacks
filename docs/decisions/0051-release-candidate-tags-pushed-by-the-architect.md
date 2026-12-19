# 0051. Release-candidate tags pushed by the architect

- **Status:** Accepted (amends [0050](0050-agent-team-branch-and-review-model.md))
- **Date:** 2026-12-19

## Context

Releases are made by pushing a `v*` tag (ADR 0027). Under ADR 0050 no agent may push tags, so releases stalled after the handover: the last one is `v0.1.0-rc11`, from 2026-12-13. On 2026-12-19 the author chose to let the architect push release tags once both gates approve the commit.

## Decision

- **The architect may push stage tags** (`vX.Y.Z-rcN`, GitHub prereleases), only through a second reviewed guard script, and only when all of these hold:
  - the tag goes on the current `main` commit;
  - CI passed for that commit;
  - `CHANGELOG.md` has a section for the tag;
  - the security gate and the docs gate each approve that exact commit for that tag;
  - the tag is new, and its rc number is higher than any earlier one.
- **The guard script** is used only in the exact version the security gate reviewed; any change needs a new review. It pushes that one tag and nothing else.
- **Publish tags (`vX.Y.Z`) stay with the author.**
- Everything else in ADR 0050 is unchanged: the architect still pushes branches only through the review-branch guard, and no agent opens or merges pull requests, starts workflow runs or changes remotes.

## Consequences

- Every release is preceded by a docs branch that moves the `Unreleased` changelog entries into the new release's section. It goes through the normal review flow, and the author still merges it.
- A tag push runs `release.yml`, which signs the APK with the real key and replaces the files in the `playtest` release that installed games link to (ADR 0040). That is why both gates review the release commit itself, not only the branches that led to it.
- The accepted limit of ADR 0050 still applies: without tag protection on GitHub, the guard prevents mistakes, not a determined actor.
