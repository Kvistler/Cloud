output "url" {
  value = "http://${aws_eip.app.public_ip}"
}

output "instance_id" {
  value = aws_instance.app.id
}

output "connect" {
  value = "aws ssm start-session --target ${aws_instance.app.id} --region ${var.region}"
}

output "github_role_arn" {
  value = aws_iam_role.github.arn
}

output "registry" {
  value = "${data.aws_caller_identity.current.account_id}.dkr.ecr.${var.region}.amazonaws.com"
}
