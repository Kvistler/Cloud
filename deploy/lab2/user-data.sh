#!/bin/bash
set -euxo pipefail

REPO_URL="https://github.com/kvistler/cloud.git"
ADMIN_EMAIL="admin@example.com"
ADMIN_PASSWORD="ChangeMe12345"

dnf install -y docker git
systemctl enable --now docker
usermod -aG docker ec2-user

case "$(uname -m)" in
  x86_64) ARCH=amd64; CARCH=x86_64 ;;
  aarch64) ARCH=arm64; CARCH=aarch64 ;;
esac
PLUGINS=/usr/local/lib/docker/cli-plugins
mkdir -p "$PLUGINS"
curl -fsSL "https://github.com/docker/compose/releases/latest/download/docker-compose-linux-${CARCH}" -o "$PLUGINS/docker-compose"
BUILDX=$(curl -fsSL https://api.github.com/repos/docker/buildx/releases/latest | grep -oP '"tag_name":\s*"\K[^"]+')
curl -fsSL "https://github.com/docker/buildx/releases/download/${BUILDX}/buildx-${BUILDX}.linux-${ARCH}" -o "$PLUGINS/docker-buildx"
chmod +x "$PLUGINS"/*

if [ ! -f /swapfile ]; then
  fallocate -l 2G /swapfile && chmod 600 /swapfile && mkswap /swapfile && swapon /swapfile
  echo '/swapfile none swap sw 0 0' >> /etc/fstab
fi

cd /home/ec2-user
git clone "$REPO_URL" slotbook
cd slotbook
cp .env.example .env
sed -i "s|^POSTGRES_PASSWORD=.*|POSTGRES_PASSWORD=$(openssl rand -hex 16)|" .env
sed -i "s|^RABBITMQ_PASSWORD=.*|RABBITMQ_PASSWORD=$(openssl rand -hex 16)|" .env
sed -i "s|^JWT_KEY=.*|JWT_KEY=$(openssl rand -hex 32)|" .env
sed -i "s|^ADMIN_EMAIL=.*|ADMIN_EMAIL=${ADMIN_EMAIL}|" .env
sed -i "s|^ADMIN_PASSWORD=.*|ADMIN_PASSWORD=${ADMIN_PASSWORD}|" .env
sed -i "s|^WEB_PORT=.*|WEB_PORT=80|" .env
chown -R ec2-user:ec2-user /home/ec2-user/slotbook

docker compose up -d --build
docker compose ps
