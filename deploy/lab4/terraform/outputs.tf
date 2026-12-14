output "url" {
  value = "http://${aws_eip.app.public_ip}"
}

output "instance_id" {
  value = aws_instance.app.id
}

output "connect" {
  value = "aws ssm start-session --target ${aws_instance.app.id} --region ${var.region}"
}
