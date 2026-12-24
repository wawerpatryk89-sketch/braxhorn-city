#!/usr/bin/env bash
# 24.12.2026. #144 lost the data machine ("The hosted runner lost communication with the server"): Unity and its swap took
# all of the memory, the runner's own program starved, and the log was gone with the machine. This watcher runs beside
# Unity's container on the same machine:
#   - the container may use 13 GB of RAM and any amount of swap, so 2-3 GB always stay for the runner;
#   - when RAM and swap are both at their end for a minute, only the container is stopped: the job fails with its log;
#   - every three minutes the BRAX_PAMIEC / BRAX_RES lines go to the release with the saved stages, so even a lost machine
#     says how far it got. Only those lines: Unity's own log also holds licence data.
set -u
ram=${BRAX_STRAZNIK_RAM:-13g}
plik="${RUNNER_TEMP:?}/log-${MM_STAGE:?}-${GITHUB_RUN_ID:?}.txt"
znany=""; zle=0; n=0
: > "$plik"
pole() { awk -v k="$1:" '$1==k {print int($2/1024)}' /proc/meminfo; }
while true; do
  id=$(docker ps -q | head -1)
  if [ -n "$id" ] && [ "$id" != "$znany" ]; then
    znany=$id; zle=0
    if docker update --memory "$ram" --memory-swap -1 "$id" > /dev/null; then echo "$(date -u +%T) BRAX_STRAZNIK kontener ${id:0:12}: RAM $ram, swap bez limitu"
    else echo "$(date -u +%T) BRAX_STRAZNIK kontener ${id:0:12}: limit nieustawiony"; fi
    printf '=== kontener %s %s\n' "${id:0:12}" "$(date -u +%T)" >> "$plik"
  fi
  wolne=$(pole MemAvailable); swap=$(pole SwapFree)
  if [ -n "$id" ] && [ "$wolne" -lt 700 ] && [ "$swap" -lt 1000 ]; then zle=$((zle+1)); else zle=0; fi
  if [ "$zle" -ge 6 ]; then
    echo "::error::BRAX_STRAZNIK zatrzymuję Unity: wolne RAM $wolne MB, swap $swap MB przez minutę"
    docker kill "$id" > /dev/null; zle=0
  fi
  n=$((n+1))
  if [ $((n % 18)) -eq 0 ]; then
    echo "$(date -u +%T) BRAX_STRAZNIK wolne RAM $wolne MB, swap $swap MB, dysk $(df --output=avail -BG / | tail -1 | tr -d ' ')"
    if [ -n "$id" ]; then
      docker logs "$id" 2>&1 | grep -aE '^BRAX_(PAMIEC|RES)|^(Opening|Loaded) scene' | tail -300 > "$plik.nowe" || true
      { grep -a '^===' "$plik"; date -u; cat "$plik.nowe"; } > "$plik.wys" && cp "$plik.wys" "$RUNNER_TEMP/$(basename "$plik")"
      timeout 60 gh release upload "mistrzowie-etapy-${MM_ZAPISY:?}" "$plik" --clobber --repo "$GITHUB_REPOSITORY" > /dev/null 2>&1 || echo "BRAX_STRAZNIK log niewysłany"
    fi
  fi
  sleep 10
done
