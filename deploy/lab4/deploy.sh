#!/bin/bash
set -euo pipefail

cd "$(dirname "$0")/../.."
TAG="${1:-latest}"
REGISTRY=$(grep '^IMAGE_PREFIX=' .env | cut -d= -f2 | cut -d/ -f1)
REGION=$(echo "$REGISTRY" | cut -d. -f4)

aws ecr get-login-password --region "$REGION" | docker login --username AWS --password-stdin "$REGISTRY"
export IMAGE_TAG="$TAG"
docker compose pull
docker compose up -d --no-build --remove-orphans
docker image prune -f
docker compose ps
