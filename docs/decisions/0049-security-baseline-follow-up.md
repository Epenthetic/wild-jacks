# 0049. Security baseline follow-up: token scope, release signing, hidden-information tests

- **Status:** Accepted
- **Date:** 2026-12-18

## Context

A security review of `38b250b` against `THREAT-MODEL.md` found no broken invariant, but left conditions open:

1. `ci.yml` had no `permissions:` block, so its token scope came from a repository setting that isn't in the repo. In a release run, the called `ci.yml` jobs (build, NuGet restore, Godot, third-party actions) inherited the `contents: write` that `release.yml` set for the whole workflow (I3).
2. Without the `ANDROID_KEYSTORE_BASE64` secret, the Android job signs with a throwaway key and only warns (ADR 0037), on tag builds too. A release would then put an APK signed with a different key into the `playtest` release, and testers would have to uninstall to update (I7).

## Decision

- **Read-only token by default.** `ci.yml` sets `permissions: contents: read` at the top. `release.yml` sets `contents: read` for the workflow and for its `ci` job, and grants `contents: write` only to the `release` job, which runs `gh release`.
- **Releases need the real key.** In the Android `Signing key` step, a tag build (`GITHUB_REF_TYPE` is `tag`) without the keystore secret fails the job. Other builds keep the throwaway-key fallback from ADR 0037.
- Whether builds from `main` keep the real key is not changed here; it waits for the author.

## Consequences

- I3 holds by the workflow files, not by a repository setting. A job that needs more (for example `actions: write`) must ask for it in its own `permissions:` block.
- A release tag pushed before the keystore secrets are set fails in the Android job, so nothing is released. Set the secrets first (ADR 0037).
- A tag build with the key but without `ANDROID_KEYSTORE_PASSWORD` still fails, at the Godot export.
