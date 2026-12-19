# 0026. CI runs on GitHub Actions; environments and Terraform wait for the author

- **Status:** Accepted, extended by [0027](0027-releases-and-repo-settings-as-code.md); amended by [0045](0045-rules-tracked-in-the-repo.md) (the rules are tracked, and CI builds pack the player rules) and [0049](0049-security-baseline-follow-up.md) (`ci.yml` runs with a read-only token)
- **Date:** 2026-12-09

## Context

The author asked for a pipeline with dev, test, stage and publish environments, using Terraform for infrastructure. What "stage" and "publish" deploy to depends on decisions not made yet (target platforms, store or host, online play), and the split between Terraform and CI still needs the author's answer. Build, test and packaging are needed whatever those answers are.

## Decision

- `.github/workflows/ci.yml` runs on every push to `main`, every pull request and on demand:
  - **test** job (Ubuntu): `tools/check_docs.py`, `dotnet build`, `dotnet test`, then the headless Godot smoke test (a bot plays the human seat through the real UI).
  - **export** job (not on pull requests): exports the `Windows Desktop` and `Linux` presets with Godot's .NET export templates and uploads them as build artifacts, kept 2 days (about 70 MB each against the free plan's 500 MB).
- `.github/actions/setup-godot` downloads the Godot .NET editor and export templates from the official GitHub release and caches them (the templates are about 1.2 GB).
- `game/export_presets.cfg` is tracked; Godot 4 keeps export secrets in `.godot/export_credentials.cfg`, which stays ignored.
- Nothing in CI may need `RULES.md`: it's private and absent from every clone but the author's (ADR 0003).
- Environments (stage, publish), Terraform and branch protection are not built until the author answers the open questions in tech-stack.md.

## Consequences

- Every push gets a pass or fail on docs, unit tests and a full game played through the UI, and `main` gets downloadable Windows and Linux builds.
- The first run downloads Godot and the templates; later runs use the cache.
- Drag-to-reorder's `--drag-check` needs a window, so CI doesn't run it.
