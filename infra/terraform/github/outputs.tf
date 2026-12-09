output "environments" {
  value = [github_repository_environment.stage.environment, github_repository_environment.publish.environment]
}

output "main_protected" {
  value = var.enable_branch_protection
}
