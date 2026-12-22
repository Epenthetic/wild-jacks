# 0027. Releases go to GitHub Releases; Terraform manages repo settings

- **Status:** Accepted, amended by [0057](0057-release-environments-tag-rules-and-main-protection.md) (environments take `v*` tags only, `publish` needs the maintainer's approval, `main` protection on by default, a `v*` tag ruleset)
- **Date:** 2026-12-09
- **Builds on:** [0026](0026-ci-on-github-actions.md)

## Context

The author chose GitHub Releases as the stage and publish target for now, and Terraform for the repository's settings. The repository is private on a free GitHub plan: deployment environments work, but branch protection and rulesets need GitHub Pro or a public repository.

## Decision

- **Environments:** dev is a local machine; test is CI on every push and pull request (ADR 0026); **stage** and **publish** are GitHub environments used by `.github/workflows/release.yml`.
- **Releasing:** push a version tag. `v0.1.0-rc1` (has a hyphen) goes to stage as a prerelease; `v0.1.0` goes to publish as a release. The release workflow runs the whole CI pipeline first, then attaches zipped Windows and Linux builds.
- **Terraform** (`infra/terraform/github/`, GitHub provider) manages the stage and publish environments and, behind `enable_branch_protection` (off by default), protection for `main`: pull requests required, CI's test job must pass, no force pushes. Approvals default to 0 because GitHub doesn't let authors approve their own pull requests.
- Terraform reads the repository but never creates or destroys it. State is local and gitignored until a remote backend is chosen.

## Consequences

- To protect `main`, upgrade to GitHub Pro (or make the repo public), then `terraform apply -var enable_branch_protection=true`. From then on, changes reach `main` only through pull requests, as CLAUDE.md requires.
- Releases of a private repo are only visible to people with access to it.
- Losing the local state file isn't harmful: the environments can be imported or recreated.
