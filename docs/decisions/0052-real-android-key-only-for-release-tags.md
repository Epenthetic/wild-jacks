# 0052. Only release tag builds get the real Android key

- **Status:** Accepted (amends [0037](0037-android-test-builds.md) and [0049](0049-security-baseline-follow-up.md)), amended by [0053](0053-release-key-only-on-tag-pushes-and-safe-tag-names.md) (the real key needs a `v*` tag push, a release run; a manual run on a `v*` tag signs with a throwaway key, so the second Consequences line no longer holds)
- **Date:** 2026-12-19

## Context

ADR 0049 made a tag build without the Android keystore fail, but left open whether builds from `main` keep the real key; that waited for the author. The `android` job in `ci.yml` also runs on every push to `main` and on manual runs from any ref, and it decoded the real keystore and passed its password to the export whenever the secrets were set. So the real key reached every non-pull-request build, not only releases. On 2026-12-19 the author chose to fix this before the next release candidate.

## Decision

- **The real key signs only `v*` tag builds.** The `android` job sets a non-secret flag, `RELEASE_SIGNING`, true only when the run's ref is a `v*` tag. Both keystore secrets are passed to their steps only when that flag is true; on any other run they never enter a step's environment.
- **The `Signing key` step chooses its path from the flag,** not from whether the secret is set:
  - A `v*` tag build without the keystore secret fails (ADR 0049).
  - Every other build signs with a throwaway key and warns, even when the secrets are set.
- A release run calls `ci.yml` from `release.yml`, and the called workflow sees the caller's tag ref, so releases still get the real key. No GitHub settings or Terraform change is needed.
- Moving the secrets into the `stage`/`publish` environments was considered and left for later: the `android` job runs inside the called `ci` workflow, so it would create a deployment record on every `main` push, and it needs the secrets moved and a Terraform change.

## Consequences

- APKs from `main` pushes and manual runs are always signed with a throwaway key. They can't install over a release build or over each other; testers uninstall first. Releases and the `playtest` release still install over the previous release.
- A manual run of `ci.yml` on an existing `v*` tag still gets the real key; it rebuilds that tag's own commit.
- The first real-runner check of the tag path is the next release-candidate tag run.
