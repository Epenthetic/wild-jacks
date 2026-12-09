variable "owner" {
  description = "GitHub account that owns the repository."
  type        = string
  default     = "Epenthetic"
}

variable "repository" {
  description = "Repository name."
  type        = string
  default     = "wild-jacks"
}

variable "enable_branch_protection" {
  description = "Protect main (pull requests and passing CI required). Needs GitHub Pro, or a public repository, while the repo is private on a free plan."
  type        = bool
  default     = false
}

variable "required_approvals" {
  description = "Approving reviews a pull request needs. GitHub doesn't let authors approve their own pull requests, so keep 0 while there is one maintainer."
  type        = number
  default     = 0
}
