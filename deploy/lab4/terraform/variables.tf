variable "region" {
  type    = string
  default = "eu-north-1"
}

variable "name" {
  type    = string
  default = "slotbook-tf"
}

variable "instance_type" {
  type    = string
  default = "t3.micro"
}

variable "stack" {
  type    = string
  default = "microservices"

  validation {
    condition     = contains(["monolith", "microservices"], var.stack)
    error_message = "stack must be monolith or microservices."
  }
}

variable "repo_url" {
  type    = string
  default = "https://github.com/kvistler/cloud.git"
}

variable "repo_ref" {
  type    = string
  default = "main"
}

variable "admin_email" {
  type = string
}

variable "admin_password" {
  type      = string
  sensitive = true
}

variable "github_repo" {
  type    = string
  default = "Kvistler@56128413/Cloud@1490432710"
}
