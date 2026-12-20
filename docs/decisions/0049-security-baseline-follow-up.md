# 0049. Security baseline follow-up: token scope, release signing, hidden-information tests

- **Status:** Accepted, amended by [0052](0052-real-android-key-only-for-release-tags.md) (the author's answer on `main` builds: only `v*` tag builds get the real key) and [0053](0053-release-key-only-on-tag-pushes-and-safe-tag-names.md) (only a `v*` tag push, a release run, fails without the key; a manual run on a tag signs with a throwaway key)
- **Date:** 2026-12-18

## Context

A security review of `38b250b` against `THREAT-MODEL.md` found no broken invariant, but left conditions open:

1. `ci.yml` had no `permissions:` block, so its token scope came from a repository setting that isn't in the repo. In a release run, the called `ci.yml` jobs (build, NuGet restore, Godot, third-party actions) inherited the `contents: write` that `release.yml` set for the whole workflow (I3).
2. Without the `ANDROID_KEYSTORE_BASE64` secret, the Android job signs with a throwaway key and only warns (ADR 0037), on tag builds too. A release would then put an APK signed with a different key into the `playtest` release, and testers would have to uninstall to update (I7).
3. The hidden-information invariants (I8-I10) held in the code but weren't fully covered by tests: rejected actions were only checked for the rejection, not for leaving the round unchanged; the local table's seat check was tested with one action type; and nothing tested that a viewer loses an inspected play when they forfeit or when the play leaves the reviewable plays (the ADR 0044 regression).

## Decision

- **Read-only token by default.** `ci.yml` sets `permissions: contents: read` at the top. `release.yml` sets `contents: read` for the workflow and for its `ci` job, and grants `contents: write` only to the `release` job, which runs `gh release`.
- **Releases need the real key.** In the Android `Signing key` step, a tag build (`GITHUB_REF_TYPE` is `tag`) without the keystore secret fails the job. Other builds keep the throwaway-key fallback from ADR 0037.
- Whether builds from `main` keep the real key is not changed here; it waits for the author.
- **The hidden-information gate is test-enforced.** `TestKit.Fails` compares the round's public state (`TestKit.StateOf`: hands, piles, phase, turn, clock, log, displays, inspecting, challenge windows) before and after every expected rejection, so every rejection in the suite checks I10. `RejectedActionTests` runs every action type through it; `LocalTableTests` checks that each action type for another seat is refused without a change (I9) and that the inspected view ends on forfeit and when the play leaves the reviewable plays (I8). The engine is unchanged.

## Consequences

- I3 holds by the workflow files, not by a repository setting. A job that needs more (for example `actions: write`) must ask for it in its own `permissions:` block.
- A release tag pushed before the keystore secrets are set fails in the Android job, so nothing is released. Set the secrets first (ADR 0037).
- A tag build with the key but without `ANDROID_KEYSTORE_PASSWORD` still fails, at the Godot export.
- A new public query on `Round` that a rejected action could change belongs in `TestKit.StateOf`, or the I10 check won't see it.
