#!/usr/bin/env bash
# Starts a new, empty server from the Docker image, runs the browser tests against it, and removes it again.
# Usage: run.sh [playwright options]. Set IMAGE to test another image, and PORT to use another port.
set -euo pipefail

export CONTAINER="wardrobe-manager-e2e-$$"
port=${PORT:-5103}
export SERVER_URL="http://localhost:$port"

# --volumes also removes the data, because the volume belongs to this container only.
trap 'docker rm --force --volumes "$CONTAINER" >/dev/null' EXIT
docker run --detach --name "$CONTAINER" --publish "127.0.0.1:$port:8080" "${IMAGE:-wardrobe-manager}" >/dev/null

npx playwright test "$@" || { docker logs --tail 50 "$CONTAINER"; exit 1; }
