# Repository settings as code (ADR 0027). Only the settings below are managed;
# the repository itself is read, never created or destroyed, by this configuration.

data "github_repository" "repo" {
  full_name = "${var.owner}/${var.repository}"
}

# Release environments used by .github/workflows/release.yml.
resource "github_repository_environment" "stage" {
  repository  = data.github_repository.repo.name
  environment = "stage"
}

resource "github_repository_environment" "publish" {
  repository  = data.github_repository.repo.name
  environment = "publish"
}

# Protected main: every change arrives through a pull request that passed CI.
resource "github_branch_protection" "main" {
  count = var.enable_branch_protection ? 1 : 0

  repository_id       = data.github_repository.repo.node_id
  pattern             = "main"
  enforce_admins      = false
  allows_deletions    = false
  allows_force_pushes = false

  required_status_checks {
    strict   = true
    contexts = ["Build, test, docs check, smoke test"]
  }

  required_pull_request_reviews {
    required_approving_review_count = var.required_approvals
  }
}
