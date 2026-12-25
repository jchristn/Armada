#!/usr/bin/env bash
set -euo pipefail

if [ -z "${1:-}" ]; then
    echo "Usage: build-dashboard.sh <tag>"
    echo "Example: build-dashboard.sh v1.0.0"
    exit 1
fi

TAG="$1"
IMAGE="jchristn77/armada-dashboard"

cd "$(dirname "${BASH_SOURCE[0]}")"

# Build on the cloud builder for both architectures and push the multi-arch manifest to Docker Hub.
echo "Building ${IMAGE}:latest and ${IMAGE}:${TAG}..."
docker buildx build \
    --builder cloud-jchristn77-jchristn77 \
    --platform linux/amd64,linux/arm64/v8 \
    -t "${IMAGE}:latest" \
    -t "${IMAGE}:${TAG}" \
    -f src/Armada.Dashboard/Dockerfile \
    --label "org.opencontainers.image.version=${TAG#v}" \
    --label "org.opencontainers.image.revision=$(git rev-parse HEAD)" \
    --label "org.opencontainers.image.created=$(date -u +%Y-%m-%dT%H:%M:%SZ)" \
    --annotation "index:org.opencontainers.image.title=Armada dashboard" \
    --annotation "index:org.opencontainers.image.description=Armada 2.0 web dashboard: talk to executives, answer Needs You, and review agent work." \
    --annotation "index:org.opencontainers.image.source=https://github.com/jchristn/Armada" \
    --annotation "index:org.opencontainers.image.licenses=MIT" \
    --annotation "index:org.opencontainers.image.version=${TAG#v}" \
    --push \
    .

# Pull the pushed tags back from Docker Hub to update the local copy.
echo "Pulling ${IMAGE}:latest..."
docker pull "${IMAGE}:latest"

echo "Pulling ${IMAGE}:${TAG}..."
docker pull "${IMAGE}:${TAG}"

echo "Done."
