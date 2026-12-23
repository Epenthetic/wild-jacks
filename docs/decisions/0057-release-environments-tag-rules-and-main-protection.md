# 0057. Release environments take `v*` tags only; main protection and a `v*` tag ruleset

- **Status:** Accepted; in effect since 2026-12-22 (amends [0027](0027-releases-and-repo-settings-as-code.md); answers the question in [0050](0050-agent-team-branch-and-review-model.md) and [0056](0056-public-repository-under-a-proprietary-license.md))
- **Date:** 2026-12-22

## Context

The repo went public on 2026-12-21 (ADR 0056), so GitHub's branch protection and rulesets no longer need GitHub Pro. ADR 0050 and ADR 0056 ask to turn on branch protection through Terraform (ADR 0027) and to record whether the guard scripts stay. Until now the `stage` and `publish` environments accepted deployments from any branch or tag, `publish` needed no approval, and anyone with write access could create, move or delete a `v*` tag. On 2026-12-22 the author approved locking these down in Terraform.

## Decision

All of this is in `infra/terraform/github/` (`main.tf`, `variables.tf`):

- **The release environments take `v*` tags only.** `stage` and `publish` each accept deployments from tags matching `v*` and from no branch, `main` included. Only `release.yml`'s `release` job uses them, and it runs on `v*` tag pushes only.
- **`publish` needs the maintainer's approval.** Its reviewer is the account that owns the repo, looked up by Terraform, never hard-coded. Self-review stays allowed, because the maintainer both pushes publish tags and approves them.
- **`stage` has no reviewers,** so release-candidate tags still release unattended once the architect pushes them (ADR 0051).
- **`main` protection is on by default.** `enable_branch_protection` now defaults to `true` (it can still be set `false`). The protection is unchanged from ADR 0027: pull requests, CI's build-and-test check passing on an up-to-date branch, no force pushes or deletions, 0 required approvals, and admins not enforced so the maintainer can't be locked out.
- **A `v*` tag ruleset:** only the repository's admin role may create, move or delete `v*` tags. The maintainer and the architect's release-tag guard script both push as that account, so releases keep working; other accounts with write access are refused. The release workflow's own `playtest` tag isn't `v*` and isn't affected.
- **The guard scripts stay.** GitHub protection checks pull requests and CI, but not that both review gates approved the exact commit being pushed. The review-branch and release-tag guard scripts still enforce that (ADR 0050, 0051), so they are kept after protection is on. This answers the question in ADR 0050 and 0056.

## Consequences

- **Configured; on after apply.** None of this is in effect until the maintainer runs `terraform apply`. Until then `main` and `v*` tags stay unprotected, and the accepted limit of ADR 0050 and 0051 applies as before.
- After apply, a publish release (`vX.Y.Z`) waits until the maintainer approves its deployment in GitHub Actions; release-candidate releases don't wait.
- After apply, a pull request must be up to date with `main` and pass CI before it can merge; accounts other than the admin can't push to `main` directly.
- The protections are enforced by GitHub, but they don't separate the agents from the maintainer: the agents work under the maintainer's credentials (THREAT-MODEL P6). The guard scripts and the two review gates remain what keeps agent pushes to approved commits.
- The disabled `Default` ruleset made in the browser is separate and not managed by Terraform.
