#!/usr/bin/env bash
# Compares the API with the one on the target branch, and fails if it changed without raising the version.
# Usage: check-api.sh <old api.json> <new api.json>
set -euo pipefail

old=$1 new=$2
oasdiff() { go run github.com/oasdiff/oasdiff@v1.46.0 "$@"; }
current() { jq -r '.info.version | tonumber' "$1"; }
oldest() { jq -r '."x-oldest-supported"' "$1"; }

# Only the parts an app can notice, so not the version numbers themselves.
if diff -q <(jq -S '{paths, components}' "$old") <(jq -S '{paths, components}' "$new") >/dev/null; then
  echo "The API didn't change."
  exit 0
fi

oasdiff changelog "$old" "$new"

if (( $(current "$new") <= $(current "$old") )); then
  echo "::error::The API changed. Raise Current in ApiVersion.cs, then run 'npm run api' in frontend/."
  exit 1
fi

if ! oasdiff breaking --fail-on WARN "$old" "$new" >/dev/null && (( $(oldest "$new") <= $(current "$old") )); then
  echo "::error::This breaks older apps. Set OldestSupported to the new Current in ApiVersion.cs, then run 'npm run api' in frontend/."
  exit 1
fi

echo "The API changed, and the version was raised."
