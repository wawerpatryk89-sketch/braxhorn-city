#!/usr/bin/env bash
# R1 #228: Docker Hub can rate-limit the token endpoint before any layer arrives.
# Retry only the pull, never Unity, Gradle or the signing step.
set -euo pipefail
image=${1:?Missing Unity image}
if docker image inspect "$image" >/dev/null 2>&1; then
  exit 0
fi
for delay in 60 120 240 480 0; do
  if output=$(docker pull --quiet "$image" 2>&1); then
    docker image inspect "$image" >/dev/null
    echo "BRAX_R1_DOCKER ready $image"
    exit 0
  else
    code=$?
  fi
  printf '%s\n' "$output" >&2
  if (( delay == 0 )) || ! grep -Eiq '(^|[^0-9])(429|500|502|503|504)([^0-9]|$)|too many requests|toomanyrequests|i/o timeout|TLS handshake timeout|connection reset by peer|unexpected EOF' <<<"$output"; then
    exit "$code"
  fi
  echo "::warning::BRAX_R1_DOCKER temporary pull failure, retry in ${delay}s"
  sleep "$delay"
done
