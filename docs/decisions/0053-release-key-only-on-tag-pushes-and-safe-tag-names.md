# 0053. The real Android key only on tag pushes; tag names reach CI scripts safely

- **Status:** Accepted (amends [0052](0052-real-android-key-only-for-release-tags.md) and [0049](0049-security-baseline-follow-up.md))
- **Date:** 2026-12-20

## Context

A security review after `v0.1.0-rc12` left two follow-ups in the CI workflows:

1. ADR 0052 gave the real Android key to runs whose ref is a `v*` tag. A manual run of `ci.yml` on an existing tag has that same ref, so it received both keystore secrets even though it releases nothing.
2. The tag name (`github.ref_name`) was written straight into `run:` scripts in `ci.yml` (both `Version stamp` steps) and `release.yml` (`Package`, `Create GitHub release`, `Update the latest-build download`). GitHub pastes such expressions into the script text before the shell reads it, so shell characters in a tag name would run as commands. In `Version stamp` the name also becomes part of a `sed` command, where a valid tag name containing `|` and `;` could add a `sed` command of its own even when the name arrives through the environment.

The author had asked for this fix to come first (2026-12-19).

## Decision

- **The real key signs only release runs, meaning a `v*` tag push.** The `android` job's `RELEASE_SIGNING` flag now also requires the `push` event. `ci.yml`'s own push trigger covers `main` only, so the one push run with a tag ref is `release.yml` calling `ci.yml`. A called workflow sees the caller's event and ref.
- **A manual run on any ref, tags included, signs with a throwaway key and warns.** It does not fail: a manual run publishes nothing, and it can still rebuild a tag's commit for testing.
- **A tag-push release without the keystore secret still fails** (ADR 0049).
- **Ref and tag names reach scripts only through `env:`** (`REF_NAME`, `REF_TYPE`), never as expression text inside a `run:` script.
- **Tag names must use plain characters.** The version is checked against letters, digits and `.`, `_`, `+`, `-` in `ci.yml`'s `Version stamp` steps and again in `release.yml`'s `Package` step; any other character fails the run before the name is used.

## Consequences

- APKs from a manual run on a `v*` tag carry that tag's version but are signed with a throwaway key: testers uninstall before installing one. They are artifacts only (kept 2 days) and never reach the `playtest` release.
- ADR 0052's Consequences line "a manual run of `ci.yml` on an existing `v*` tag still gets the real key" no longer holds.
- A tag with other characters in its name (allowed by git, such as `/`) can't be released; use names like `v0.1.0-rc13`.
- The first real-runner check of the new flag is the next release-candidate tag run: its Android job should show `RELEASE_SIGNING: true` and no throwaway-key warning. If the flag were wrong there, the job would fail for want of the key rather than ship a throwaway-signed release.
- New workflow steps that use a ref or tag name follow the same pattern: pass it through `env:`, and check it before it goes into another command's script (THREAT-MODEL I2b).
