#!/usr/bin/env bash
set -euo pipefail

if [ -z "${1:-}" ]; then
    echo "Usage: build-admiral.sh <tag>"
    echo "Example: build-admiral.sh v1.0.0"
    exit 1
fi

TAG="$1"
IMAGE="jchristn77/armada-server"

cd "$(dirname "${BASH_SOURCE[0]}")"

# Build on the cloud builder for both architectures and push the multi-arch manifest to Docker Hub.
echo "Building ${IMAGE}:latest and ${IMAGE}:${TAG}..."
docker buildx build \
    --builder cloud-jchristn77-jchristn77 \
    --platform linux/amd64,linux/arm64/v8 \
    -t "${IMAGE}:latest" \
    -t "${IMAGE}:${TAG}" \
    -f src/Armada.Server/Dockerfile \
    --label "org.opencontainers.image.version=${TAG#v}" \
    --label "org.opencontainers.image.revision=$(git rev-parse HEAD)" \
    --label "org.opencontainers.image.created=$(date -u +%Y-%m-%dT%H:%M:%SZ)" \
    --annotation "index:org.opencontainers.image.title=Armada Admiral" \
    --annotation "index:org.opencontainers.image.description=Armada Admiral 2.0: run an organization of AI agents and coding agents across your git repos." \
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
