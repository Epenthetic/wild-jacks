terraform {
  required_version = ">= 1.6"

  required_providers {
    github = {
      source  = "integrations/github"
      version = "~> 6.0"
    }
  }
}

# Authenticates with the GITHUB_TOKEN environment variable (for example: export GITHUB_TOKEN=$(gh auth token)).
provider "github" {
  owner = var.owner
}
