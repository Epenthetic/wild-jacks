# Repository settings as code (ADR 0027). Only the settings below are managed;
# the repository itself is read, never created or destroyed, by this configuration.

data "github_repository" "repo" {
  full_name = "${var.owner}/${var.repository}"
}

# The maintainer: the personal account that owns the repository. Its numeric ID is looked up, never hard-coded.
data "github_user" "maintainer" {
  username = var.owner
}

# Release environments used by .github/workflows/release.yml. Only its release job uses them, and that workflow runs
# on v* tag pushes only, so both environments accept deployments from v* tags and nothing else: no branch (main
# included) and no other tag can deploy to them.
resource "github_repository_environment" "stage" {
  repository  = data.github_repository.repo.name
  environment = "stage"

  # No reviewers: release-candidate tags (vX.Y.Z-rcN) release unattended (ADR 0051).
  deployment_branch_policy {
    protected_branches     = false
    custom_branch_policies = true
  }
}

resource "github_repository_environment" "publish" {
  repository  = data.github_repository.repo.name
  environment = "publish"

  # Publish tags (vX.Y.Z) wait for the maintainer to approve the deployment. The maintainer also pushes those tags,
  # so self-review must stay allowed or nobody could approve.
  prevent_self_review = false

  reviewers {
    users = [tonumber(data.github_user.maintainer.id)]
  }

  deployment_branch_policy {
    protected_branches     = false
    custom_branch_policies = true
  }
}

resource "github_repository_environment_deployment_policy" "stage_tags" {
  repository  = data.github_repository.repo.name
  environment = github_repository_environment.stage.environment
  tag_pattern = "v*"
}

resource "github_repository_environment_deployment_policy" "publish_tags" {
  repository  = data.github_repository.repo.name
  environment = github_repository_environment.publish.environment
  tag_pattern = "v*"
}

# Protected main: every change arrives through a pull request that passed CI.
resource "github_branch_protection" "main" {
  count = var.enable_branch_protection ? 1 : 0

  repository_id       = data.github_repository.repo.node_id
  pattern             = "main"
  enforce_admins      = false # the maintainer merges as admin and must never be locked out
  allows_deletions    = false
  allows_force_pushes = false

  required_status_checks {
    strict = true
    # The check-run name ci.yml's build job reports on pull_request runs (job name, not "CI / ...").
    contexts = ["Build, test, docs check, smoke test"]
  }

  required_pull_request_reviews {
    required_approving_review_count = var.required_approvals
  }
}

# Release tags: only the repository admin role may create, move or delete v* tags. The repository belongs to a
# personal account, so the admin is the maintainer's account. The maintainer pushes publish tags and the
# architect's tag script (ADR 0051) pushes release-candidate tags, both as that account, so releases keep working;
# any other account with write access is refused. The release workflow's own "playtest" tag isn't v*, so it isn't
# affected. The disabled "Default" ruleset made in the browser is separate and not managed here.
resource "github_repository_ruleset" "release_tags" {
  name        = "Release tags (v*)"
  repository  = data.github_repository.repo.name
  target      = "tag"
  enforcement = "active"

  conditions {
    ref_name {
      include = ["refs/tags/v*"]
      exclude = []
    }
  }

  bypass_actors {
    actor_type  = "RepositoryRole"
    actor_id    = 5 # the built-in admin role
    bypass_mode = "always"
  }

  rules {
    creation = true
    update   = true
    deletion = true
  }
}
