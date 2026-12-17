#!/usr/bin/env bash
# MIASTO MISTRZÓW - zapisany świat między dwoma przebiegami buildu (jak checkpoint miasta w Mieście R1).
# Owner 25.11.2026 17:22 "Go" on: "Build jak u R1: limit czasu: jak Unity nie zdąży, kończy czysto po zbudowaniu świata,
# zapis świata, także po przerwaniu, drugi przebieg robi tylko APK".
#   save:    after the Unity step, when Unity wrote mistrzowie-swiat-gotowy.txt (BraxChampionsEtapy: the world is complete),
#            all new or changed files (mtime or ctime), the entire generated Champions world regardless of timestamps,
#            a verified PBR inventory and the list of deleted files (excluding built bundles), as one archive
#            encrypted with the repository's key (AES-256) in parts < 2 GiB of the release mistrzowie-world-cache; the
#            manifest is uploaded LAST, so a half-finished upload is never restored; keep earlier checkpoints;
#   restore: before Unity, only the world of the same key (source commit + Unity + pipeline + packages): every part's
#            SHA-256 checked first, then extracted over the checkout (times kept), the deleted files removed and
#            mistrzowie-swiat-przywrocony.txt written - BraxChampionsBuild then builds only the APK. A miss or any mismatch
#            = a normal full run (never a failed build).
# usage: world_store.sh save|restore <unity project> <key>     (GH_TOKEN, GITHUB_REPOSITORY, KLUCZ; save: WORLD_START, WORLD_BEFORE)
set -euo pipefail
mode=${1:?save or restore}
project=$(realpath "${2:?Unity project path}")
key=${3:?world key}
: "${GH_TOKEN:?}" "${GITHUB_REPOSITORY:?}" "${KLUCZ:?}"
[[ "$key" =~ ^[0-9a-f]{16,64}$ ]] || { echo "BRAX_WORLD_STORE bad key: $key" >&2; exit 2; }
tag=mistrzowie-world-cache
assets=""  # PY_RESTORE populates this release listing on the runner.
name="mistrzowie-world-$key"
work=${RUNNER_TEMP:-/tmp}/champions-world-store
export LC_ALL=C
rm -rf "$work"; mkdir -p "$work"
trap 'rm -rf "$work"' EXIT

# #63: File.Copy can keep an older source mtime; never trust the timestamp for generated assets.
# Validate the full PBR file/meta set before packing and again in staging before overlay.
pbr_inventory() (
  cd "$1" || exit 1
  dir=Assets/PlayableGenerated/Mistrzowie/Textures
  [[ -d "$dir" ]] || { echo "BRAX_PBR_INTEGRITY missing $dir" >&2; exit 1; }
  count=0
  while IFS= read -r -d '' f; do
    case "$f" in
      *.meta)
        [[ -e "${f%.meta}" ]] || { echo "BRAX_PBR_INTEGRITY orphan $f" >&2; exit 1; }
        ;;
      *)
        [[ -s "$f" && -s "$f.meta" ]] || { echo "BRAX_PBR_INTEGRITY missing file/meta $f" >&2; exit 1; }
        grep -Eq '^guid: [0-9a-f]{32}[[:space:]]*$' "$f.meta" || { echo "BRAX_PBR_INTEGRITY invalid GUID $f.meta" >&2; exit 1; }
        count=$((count + 1))
        ;;
    esac
  done < <(find "$dir" -type f -print0)
  [[ "$count" -gt 0 ]] || { echo "BRAX_PBR_INTEGRITY empty $dir" >&2; exit 1; }
  # Compare with the independent inventory written by Unity before the world-ready marker.
  [[ -s mistrzowie-swiat-pbr-expected.txt ]] && \
    cmp -s <(find "$dir" -type f ! -name '*.meta' | sort) mistrzowie-swiat-pbr-expected.txt || {
      echo "BRAX_PBR_INTEGRITY map set differs from Unity stage 1" >&2; exit 1;
    }
  find "$dir" -type f -print0 | sort -z | xargs -0 -r sha256sum
)

# Both kinds of checkpoint are deltas over a clean checkout. Replay only the
# generator's recorded deletions, never a directory or a path outside this project.
apply_removed_files() {
    removed=0
    while IFS= read -r f; do
      case "$f" in Assets/*|ProjectSettings/*) ;; *) continue ;; esac
      [[ "/$f/" != */../* && -f "$project/$f" ]] || continue
      case "$(realpath -e -- "$project/$f")" in
        "$project/Assets/"*|"$project/ProjectSettings/"*)
          rm -- "$project/$f"
          removed=$((removed + 1))
          ;;
      esac
    done < "$project/mistrzowie-swiat-usuniete.txt"
}

case "$mode" in
  save)
    start=${WORLD_START:?marker touched right before Unity}
    before=${WORLD_BEFORE:?files under Assets and ProjectSettings before Unity}
    # 10.12.2026 (owner: "przed każdym padnięciem ma robić zapis miasta, żeby kontynuację robić, nie od nowa"; build 97 lost
    # 2 h 47 min of part 1 when part 2 ran out of time): a world not completed is saved too once part 1 wrote its state
    # (mistrzowie-czesc-1.json, its steps in mistrzowie-postep.json) - marked partial; the next run of this commit restores
    # it and runs only part 2, which continues from the first step not done (BraxChampionsPostep).
    czesciowy=0
    if [[ ! -f "$project/mistrzowie-swiat-gotowy.txt" ]]; then
      if [[ ! -f "$project/mistrzowie-czesc-1.json" ]]; then echo "BRAX_WORLD_STORE nothing to save: part 1 did not save its state"; exit 0; fi
      czesciowy=1; cat "$project/mistrzowie.source-commit" > "$project/mistrzowie-swiat-czesciowy.txt" 2>/dev/null || echo "${SOURCE_SHA:-unknown}" > "$project/mistrzowie-swiat-czesciowy.txt"
      echo "BRAX_WORLD_STORE partial world (part 1 done, part 2 not finished): saved to continue"
    fi
    cd "$project"
    find Assets ProjectSettings -type f | sort > "$work/after.txt"
    comm -23 "$before" "$work/after.txt" > mistrzowie-swiat-usuniete.txt
    if [[ $czesciowy = 1 ]]; then : > mistrzowie-swiat-pbr.sha256; : > mistrzowie-swiat-pbr-expected.txt; else pbr_inventory "$project" > mistrzowie-swiat-pbr.sha256; fi
    { find Assets ProjectSettings -type f ! -path 'Assets/StreamingAssets/*' \
        \( -newer "$start" -o -cnewer "$start" -o -path 'Assets/PlayableGenerated/Mistrzowie/*' -o -path 'Assets/PlayableGenerated/Mistrzowie.meta' \) -print0
      # New paths must be included even if their mtime predates the marker.
      comm -13 "$before" "$work/after.txt" | awk '!/^Assets\/StreamingAssets\//' | tr '\n' '\0'
      if [[ $czesciowy = 1 ]]; then
        printf 'mistrzowie-swiat-czesciowy.txt\0mistrzowie-czesc-1.json\0mistrzowie-swiat-usuniete.txt\0'
        [[ -f mistrzowie-postep.json ]] && printf 'mistrzowie-postep.json\0'
        # a partial world saved again: the files restored from the last save stay in it
        [[ -f mistrzowie-swiat-pliki.txt ]] && while IFS= read -r f; do [[ -f "$f" ]] && printf '%s\0' "$f"; done < mistrzowie-swiat-pliki.txt
        true
      else
        printf 'mistrzowie-swiat-gotowy.txt\0mistrzowie-swiat-usuniete.txt\0mistrzowie-swiat-pbr.sha256\0mistrzowie-swiat-pbr-expected.txt\0'
      fi; } | sort -zu > "$work/files"
    files=$(tr -cd '\0' < "$work/files" | wc -c)
    if ! gh release view "$tag" --repo "$GITHUB_REPOSITORY" >/dev/null 2>&1; then
      gh release create "$tag" --repo "$GITHUB_REPOSITORY" --prerelease --title "Miasto Mistrzów — zapisany świat buildu (zaszyfrowany)" \
        --notes "Zaszyfrowany świat Miasta Mistrzów między etapem 1 i 2 buildu. Nie jest grą ani zasobem do pobrania." >/dev/null
    fi
    # The APK workflow replaces the legacy cleanup line when it enables full/partial names.
    # Keep that anchor compatible, including on a standalone restore. Never prune older worlds.
    old=""
    for a in $old; do echo "Retained $a"; done
    run="${GITHUB_RUN_ID:-local}-${GITHUB_RUN_ATTEMPT:-1}-$(openssl rand -hex 4)"
    manifest="$work/$name.sha256"
    printf '# key %s\n# files %s\n' "$key" "$files" > "$manifest"
    export tag manifest
    df -h "$work" | tail -1
    # A full save used to hold the entire encrypted world before the first upload.
    # Backpressure on split bounds staging disk to one part even on slow connections.
    tar --null -T "$work/files" -cf - | zstd -T2 -3 | openssl enc -aes-256-cbc -pbkdf2 -salt -pass env:KLUCZ |
      (cd "$work" && split -b "${WORLD_PART_SIZE:-1024m}" -d -a 3 --filter='
        set -eu
        cat > "$FILE"
        test -s "$FILE"
        sha256sum "$FILE" >> "$manifest"
        stat -c %s "$FILE" >> sizes
        gh release upload "$tag" --repo "$GITHUB_REPOSITORY" "$FILE" >&2
        rm -- "$FILE"
      ' - "$name-$run.part")
    count=$(wc -l < "$work/sizes")
    bytes=$(awk '{n+=$1} END {printf "%.0f", n}' "$work/sizes")
    [[ "$count" -gt 0 && $(grep -vc '^#' "$manifest") -eq "$count" ]]
    # Verify the remote sizes and hashes if supplied. Do not publish a partial manifest.
    rid=$(gh api "repos/$GITHUB_REPOSITORY/releases/tags/$tag" --jq .id)
    gh api --paginate "repos/$GITHUB_REPOSITORY/releases/$rid/assets?per_page=100" --jq '.[] | [.name, .size, (.digest // "-")] | @tsv' > "$work/remote"
    python3 - "$manifest" "$work" <<'CHECK_WORLD'
from pathlib import Path
import sys
manifest, work = map(Path, sys.argv[1:])
remote = {n:(int(s),h) for n,s,h in (line.split('\t') for line in (work/'remote').read_text().splitlines())}
parts = [line.split() for line in manifest.read_text().splitlines() if not line.startswith('#')]
for (sha, name), size in zip(parts, (work/'sizes').read_text().splitlines(), strict=True):
    n, digest = remote.get(name, (0, '-'))
    if n != int(size) or digest not in ('-', 'sha256:' + sha):
        raise SystemExit('BRAX_WORLD_INCOMPLETE ' + name)
CHECK_WORLD
    # gh --clobber removes the previous file before uploading the replacement.
    # Keep an immutable, verified parts list in case that last request is lost.
    cp "$manifest" "$work/$name-$run.index"
    gh release upload "$tag" --repo "$GITHUB_REPOSITORY" "$work/$name-$run.index"
    gh release upload "$tag" --repo "$GITHUB_REPOSITORY" --clobber "$manifest"
    echo "BRAX_WORLD_STORE saved key=$key files=$files deleted=$(wc -l < mistrzowie-swiat-usuniete.txt) parts=$count bytes=$bytes"
    ;;
  restore)
    # On a runner, PY_RESTORE chooses -full only when its mutable pointer exists.
    # If --clobber lost that pointer, prefer the completed full index over the
    # earlier part-1 save. Match the entire key and run suffix, never a prefix.
    if [[ "$name" == "mistrzowie-world-$key" && -n "$assets" ]] &&
       grep -Eq "^$name-full-(local|[0-9]+)-[0-9]+-[a-f0-9]{8}[.]index$" <<< "$assets"; then
      name+="-full"
    fi
    if ! gh release download "$tag" --repo "$GITHUB_REPOSITORY" --pattern "$name.sha256" --dir "$work" 2>/dev/null; then
      # Never substitute a different key or a full world for a partial checkpoint.
      # Use the newest completed index only when the stable pointer is missing.
      backup=""
      if rid=$(gh api "repos/$GITHUB_REPOSITORY/releases/tags/$tag" --jq .id 2>/dev/null); then
        backup=$(gh api --paginate "repos/$GITHUB_REPOSITORY/releases/$rid/assets?per_page=100" \
          --jq '.[] | [.id, .name] | @tsv' | awk -v name="$name" \
          '$2 ~ ("^" name "-(local|[0-9]+)-[0-9]+-[a-f0-9]{8}[.]index$") && $1+0 > newest {newest=$1+0; found=$2} END {print found}') || backup=""
      fi
      if [[ -z "$backup" ]] || ! gh release download "$tag" --repo "$GITHUB_REPOSITORY" --pattern "$backup" --dir "$work"; then
        echo "BRAX_WORLD_STORE miss: no saved world for key $key; full run"; exit 0
      fi
      mv "$work/$backup" "$work/$name.sha256"
      echo "BRAX_WORLD_STORE recovered manifest $backup"
    fi
    stored=$(sed -n 's/^# key //p' "$work/$name.sha256")
    if [[ "$stored" != "$key" ]]; then echo "BRAX_WORLD_STORE miss: key $stored != $key; full run"; exit 0; fi
    parts=$(grep -v '^#' "$work/$name.sha256" | awk '{print $2}')
    [[ -n "$parts" ]] || { echo "BRAX_WORLD_STORE miss: empty manifest; full run"; exit 0; }
    for p in $parts; do
      if ! gh release download "$tag" --repo "$GITHUB_REPOSITORY" --pattern "$p" --dir "$work"; then
        echo "BRAX_WORLD_STORE miss: missing archive part $p; full run"; exit 0
      fi
    done
    if ! (cd "$work" && grep -v '^#' "$name.sha256" | sha256sum -c --quiet); then
      echo "BRAX_WORLD_STORE miss: a part failed its SHA-256; full run"; exit 0
    fi
    # decoded completely into a temporary folder first: a damaged archive never leaves half a world in the project
    mkdir -p "$work/x"
    if ! (cd "$work" && cat $parts | openssl enc -d -aes-256-cbc -pbkdf2 -pass env:KLUCZ | zstd -d -T0 | tar -xf - -C "$work/x"); then
      echo "BRAX_WORLD_STORE miss: the archive did not decode; full run"; exit 0
    fi
    (cd "$work" && rm -f $parts)
    if [[ ! -f "$work/x/mistrzowie-swiat-gotowy.txt" && -f "$work/x/mistrzowie-swiat-czesciowy.txt" && -f "$work/x/mistrzowie-czesc-1.json" ]]; then
      # the partial world: part 1's result and its steps - Unity runs only part 2, from the first step not done
      mkdir -p "$work/x/Assets" "$work/x/ProjectSettings"
      (cd "$work/x" && find Assets ProjectSettings -type f 2>/dev/null | LC_ALL=C sort) > "$work/pliki.txt"
      restored=$(cd "$work/x" && find . -type f | wc -l)
      if command -v rsync >/dev/null 2>&1; then rsync -a --remove-source-files "$work/x/" "$project/"; else cp -a "$work/x/." "$project/"; fi
      apply_removed_files
      cp "$work/pliki.txt" "$project/mistrzowie-swiat-pliki.txt"
      cp "$project/mistrzowie-swiat-czesciowy.txt" "$project/mistrzowie-swiat-czesciowy-przywrocony.txt"
      echo "BRAX_WORLD_STORE restored PARTIAL key=$key files=$restored - part 1 done, part 2 continues"
      exit 0
    fi
    test -f "$work/x/mistrzowie-swiat-gotowy.txt" || { echo "BRAX_WORLD_STORE miss: no world marker in the archive; full run"; exit 0; }
    if ! test -s "$work/x/mistrzowie-swiat-pbr.sha256" ||
       ! pbr_inventory "$work/x" > "$work/restored-pbr.sha256" ||
       ! cmp -s "$work/x/mistrzowie-swiat-pbr.sha256" "$work/restored-pbr.sha256"; then
      echo "BRAX_WORLD_STORE miss: missing or inconsistent PBR inventory; full run without restoring"; exit 0
    fi
    echo "BRAX_PBR_INTEGRITY checkpoint verified"
    restored=$(cd "$work/x" && find . -type f | wc -l)
    # moved file by file (never the decoded world twice on the disk - build 77 ran out of space on the save side)
    if command -v rsync >/dev/null 2>&1; then rsync -a --remove-source-files "$work/x/" "$project/"; else cp -a "$work/x/." "$project/"; fi
    apply_removed_files
    cp "$project/mistrzowie-swiat-gotowy.txt" "$project/mistrzowie-swiat-przywrocony.txt"
    echo "BRAX_WORLD_STORE restored key=$key files=$restored removed=$removed commit=$(cat "$project/mistrzowie-swiat-gotowy.txt")"
    ;;
  *) echo 'Use save or restore' >&2; exit 2 ;;
esac
