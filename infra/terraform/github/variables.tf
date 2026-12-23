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
  description = "Protect main (pull requests and passing CI required). On by default since the repository went public (ADR 0056); set false to turn it off (a private repository on a free plan can't use it)."
  type        = bool
  default     = true
}

variable "required_approvals" {
  description = "Approving reviews a pull request needs. GitHub doesn't let authors approve their own pull requests, so keep 0 while there is one maintainer."
  type        = number
  default     = 0
}
