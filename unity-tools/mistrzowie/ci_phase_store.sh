#!/usr/bin/env bash
# Run only on the exact, restored part-1 world. Each delta follows its verified predecessor.
set -euo pipefail
export LC_ALL=C
cd unity-city
state="$RUNNER_TEMP/mm-phases"
mkdir -p "$state"
tag=mistrzowie-world-cache
base=$(cat "$RUNNER_TEMP/mm-part1-digest")
[[ $base =~ ^[0-9a-f]{64}$ && $GITHUB_SHA =~ ^[0-9a-f]{40}$ ]]
stem="mm-phase-$GITHUB_SHA-$base"
repo=(--repo "$GITHUB_REPOSITORY")
phases=(import gracz 2a 2b)
snapshot() {
    find Assets ProjectSettings -type f -print0 | sort -z > "$state/before"
    touch "$state/start"
}
validate() {
    local phase=$1
    if [[ $phase == import ]]; then
        test "$(cat mistrzowie-import-gotowy.txt)" = "$SOURCE_SHA"
        test -s Library/SourceAssetDB && test -s Library/ArtifactDB && test -d Library/Artifacts || return 1
    else
        test -s Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Explore.unity
        test -s Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Explore.unity.meta
        python3 - "$phase" <<'PY'
import json, os, sys
from pathlib import Path
p = Path(f'mistrzowie-{sys.argv[1]}.json')
if not p.is_file():
    evidence = Path('../mistrzowie-evidence/unity-validation.json')
    reason = json.loads(evidence.read_text()).get('status') if evidence.exists() else 'no Unity report'
    sys.exit(f'Missing {p}: {reason}')
report = json.loads(p.read_text())
if (report.get('sourceCommit'), report.get('status'), report.get('unity')) != (os.environ['SOURCE_SHA'], p.name, '6000.0.85f2'):
    sys.exit(f'Incompatible {p}')
PY
    fi
}
download_parts() {
    local manifest=$1 sum file
    while read -r sum file; do
        [[ $sum =~ ^[[:xdigit:]]{64}$ && $file == "$prefix-"* && $file != */* ]] || return 1
        gh release download "$tag" "${repo[@]}" -p "$file" -D "$state" >&2 || return 1
        (cd "$state" && echo "$sum  $file" | sha256sum -c --status) || return 1
        cat "$state/$file" || return 1
        rm "$state/$file"
    done < "$manifest"
}
shadow=mistrzowie-shadow-progress
upload_shadows() {
    local file index encrypted digest asset
    shopt -s nullglob
    for file in "$shadow"/[0-9]*.bin; do
        index=${file##*/}; index=${index%.bin}
        [[ $index =~ ^[0-9]{9}$ ]] || return 1
        [[ ! -f "$state/shadow-$index.sent" ]] || continue
        encrypted="$state/shadow.enc"
        openssl enc -aes-256-cbc -pbkdf2 -salt -pass env:KLUCZ -in "$file" -out "$encrypted"
        digest=$(sha256sum "$encrypted" | cut -d' ' -f1)
        asset="$stem-shadow-$index-$GITHUB_RUN_ID-$GITHUB_RUN_ATTEMPT-$digest.enc"
        mv "$encrypted" "$state/$asset"
        gh release upload "$tag" "${repo[@]}" "$state/$asset"
        touch "$state/shadow-$index.sent"
        rm "$state/$asset"
        echo "BRAX_SHADOW_UPLOADED $index"
    done
}
if [[ $1 == watch ]]; then
    while [[ ! -e "$state/shadow-stop" ]]; do upload_shadows; sleep 15; done
    upload_shadows
    touch "$state/shadow-done"
    exit 0
fi
if [[ $1 == restore ]]; then
    # Distinguish a missing checkpoint from an unavailable GitHub API.
    rid=$(gh api "repos/$GITHUB_REPOSITORY/releases/tags/$tag" --jq .id)
    gh api --paginate "repos/$GITHUB_REPOSITORY/releases/$rid/assets?per_page=100" --jq '.[].name' > "$state/assets"
    player_stem=$stem
    # #112 and this runner share only the unchanged import and player stages.
    # Require the same game, base archive digest and both verified predecessors.
    previous="mm-phase-0edbead21956a22b29fd4e29906f588d4375db44-$base"
    if [[ $SOURCE_SHA == 988aff0c67a3bf4872e35e001aa17973f4a71701 ]] &&
       ! grep -Fxq "$stem-import.sha256" "$state/assets" &&
       grep -Fxq "$previous-import.sha256" "$state/assets" &&
       grep -Fxq "$previous-gracz.sha256" "$state/assets"; then
        player_stem=$previous
    fi
    for phase in "${phases[@]}"; do
        prefix="$stem-$phase"
        if [[ $phase == import || $phase == gracz ]]; then prefix="$player_stem-$phase"; fi
        manifest="$prefix.sha256"
        grep -Fxq "$manifest" "$state/assets" || break
        gh release download "$tag" "${repo[@]}" -p "$manifest" -D "$state"
        test -s "$state/$manifest"
        # Local disposable checkout only. A failed stream aborts this job before Unity.
        if [[ $phase == import ]]; then
            sudo rm -rf Library
        fi
        download_parts "$state/$manifest" | openssl enc -d -aes-256-cbc -pbkdf2 -pass env:KLUCZ | zstd -dc | sudo tar --no-same-owner -xf -
        while IFS= read -r -d '' f; do
            case "$f" in Assets/*|ProjectSettings/*) ;; *) exit 2 ;; esac
            [[ "/$f/" != */../* ]] || exit 2
            sudo rm -f -- "$f"
        done < "mistrzowie-phase-deleted"
        validate "$phase"
        echo "$phase=true" >> "$GITHUB_OUTPUT"
        echo "BRAX_PHASE_RESTORED $phase"
    done
    if grep -Fxq "$player_stem-gracz.sha256" "$state/assets" && ! grep -Fxq "$stem-2a.sha256" "$state/assets"; then
        asset=$(awk -v prefix="$stem-shadow-" 'index($0,prefix)==1' "$state/assets" | sort | tail -1)
        if [[ -n $asset ]]; then
            [[ $asset =~ ^[a-z0-9-]+-([0-9a-f]{64})\.enc$ ]]
            digest=${BASH_REMATCH[1]}
            gh release download "$tag" "${repo[@]}" -p "$asset" -D "$state"
            (cd "$state" && echo "$digest  $asset" | sha256sum -c --status)
            mkdir -p "$shadow"
            openssl enc -d -aes-256-cbc -pbkdf2 -pass env:KLUCZ -in "$state/$asset" -out "$shadow/resume.bin"
        fi
    fi
    snapshot
    exit 0
fi
[[ $1 == save ]]
phase=${2:?phase}
case "$phase" in import|gracz|2a|2b) ;; *) exit 2 ;; esac
validate "$phase"
prefix="$stem-$phase"
find Assets ProjectSettings -type f -print0 | sort -z > "$state/after"
comm -z -23 "$state/before" "$state/after" > "$state/deleted"
sudo cp "$state/deleted" mistrzowie-phase-deleted
{
    comm -z -13 "$state/before" "$state/after"
    find Assets ProjectSettings -type f -cnewer "$state/start" -print0
    printf 'mistrzowie-phase-deleted\0'
    if [[ $phase == import ]]; then
        find Assets -type f -name '*.meta' -print0
        printf 'Library\0mistrzowie-import-gotowy.txt\0'
    else
        printf 'mistrzowie-%s.json\0' "$phase"
    fi
} | sort -zu > "$state/files"
# Only one encrypted chunk on local disk. Parts are immutable. Publish the manifest last.
export tag state GITHUB_REPOSITORY
export manifest="$state/$prefix.sha256"
: > "$manifest"
sudo tar --exclude=Library/Bee --exclude=Library/Il2cppBuildCache -cf - --null -T "$state/files" |
    zstd -T2 -3 | openssl enc -aes-256-cbc -pbkdf2 -salt -pass env:KLUCZ |
    (cd "$state" && split -d -a 3 -b "${PHASE_PART_BYTES:-1900m}" --filter='
        set -eu
        cat > "$FILE"
        sha256sum "$FILE" >> "$manifest"
        gh release upload "$tag" --repo "$GITHUB_REPOSITORY" "$FILE" >&2
        rm "$FILE"
    ' - "$prefix-$GITHUB_RUN_ID-$GITHUB_RUN_ATTEMPT.part")
test -s "$manifest"
gh release upload "$tag" "${repo[@]}" "$manifest"
echo "BRAX_PHASE_SAVED $phase"
snapshot
