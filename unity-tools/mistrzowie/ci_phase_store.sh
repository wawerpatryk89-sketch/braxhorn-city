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
part1=false
if [[ $SOURCE_SHA == 3b21b16c199a5ba8517770c68b175808e327173c ]]; then
    [[ $base == e946529a9213d97678a6a978c2fb9afa4e38efb8d0279156b6df9565da7a5d7c ]] || {
        echo 'BRAX_PART1_BASE_INVALID' >&2; exit 1;
    }
    part1=true
    phases=(import czesc1 gracz 2a 2b)
fi
checkpoint_validator=${MM_CHECKPOINT_VALIDATOR:-$RUNNER_TEMP/mm-checkpoint.py}
validate_part1() {
    python3 "$checkpoint_validator" --project . --source "$SOURCE_SHA" "$@"
}
# The numbered manifests form one immutable chain above the untouched #117 archive.
# Reject gaps before overlaying any delta; an orphaned upload without its manifest is ignored.
list_part1() {
    python3 - "$state/assets" "$stem" <<'PY'
from pathlib import Path
import re, sys
names = Path(sys.argv[1]).read_text().splitlines()
prefix = sys.argv[2] + '-czesc1-'
manifests = sorted(name for name in names if name.startswith(prefix) and name.endswith('.sha256'))
for expected, name in enumerate(manifests, 1):
    match = re.fullmatch(re.escape(prefix) + r'([0-9]{9})\.sha256', name)
    if not match or int(match[1]) != expected:
        sys.exit('BRAX_PART1_CHAIN_GAP_OR_INVALID: ' + name)
print('\n'.join(manifests), end='\n' if manifests else '')
PY
}
part1_result() {
    : > "$state/czesc1-validation.outputs"
    validate_part1 --github-output "$state/czesc1-validation.outputs"
    if grep -Fxq 'czesc1_gotowa=true' "$state/czesc1-validation.outputs"; then
        if [[ $(cat "$state/czesc1-index") -gt 0 ]]; then
            echo 'czesc1=true' >> "$GITHUB_OUTPUT"
            echo complete > "$state/czesc1-complete"
        fi
    else
        rm -f "$state/czesc1-complete"
        echo 'czesc1_partial=true' >> "$GITHUB_OUTPUT"
    fi
}
snapshot() {
    find Assets ProjectSettings -type f -print0 | sort -z > "$state/before"
    touch "$state/start"
}
validate() {
    local phase=$1
    if [[ $phase == czesc1 ]]; then
        [[ $part1 == true ]]
        # #117 has a journal even when completed. Never lose the evidence of its steps.
        test -s mistrzowie-postep.json
        validate_part1
    elif [[ $phase == import ]]; then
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
grass=mistrzowie-grass-progress
if [[ $1 == grass-save ]]; then
    # Every published object is a full, immutable scan snapshot. Never push a half-written temp file.
    shopt -s nullglob
    files=("$grass"/[0-9]*.bin)
    (( ${#files[@]} )) || { echo 'BRAX_GRASS no completed batch'; exit 1; }
    file=${files[-1]}
    idx=${file##*/}; idx=${idx%.bin}
    [[ $idx =~ ^[0-9]{9}$ && -s $file ]]
    if [[ -e $state/grass-$idx.sent ]]; then exit 0; fi
    openssl enc -aes-256-cbc -pbkdf2 -salt -pass env:KLUCZ -in "$file" -out "$state/grass.enc"
    digest=$(sha256sum "$state/grass.enc" | cut -d' ' -f1)
    asset="$stem-grass-$idx-$GITHUB_RUN_ID-$GITHUB_RUN_ATTEMPT-$digest.enc"
    mv "$state/grass.enc" "$state/$asset"
    gh release upload "$tag" "${repo[@]}" "$state/$asset"
    touch "$state/grass-$idx.sent"
    rm "$state/$asset"
    echo "BRAX_GRASS_UPLOADED $idx"
    exit 0
fi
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
    if [[ $part1 == true ]]; then
        list_part1 > "$state/czesc1-manifests"
        mapfile -t part1_manifests < "$state/czesc1-manifests"
        printf '0\n' > "$state/czesc1-index"
        rm -f "$state/czesc1-complete" "$state/czesc1-validation.outputs"
        if (( ${#part1_manifests[@]} )); then
            grep -Fxq "$stem-import.sha256" "$state/assets" || { echo 'BRAX_PART1_IMPORT_MISSING' >&2; exit 1; }
        fi
        if grep -Fxq "$stem-gracz.sha256" "$state/assets"; then
            (( ${#part1_manifests[@]} )) || { echo 'BRAX_PART1_CHAIN_MISSING_BEFORE_PLAYER' >&2; exit 1; }
        fi
        if grep -Fxq "$stem-2a.sha256" "$state/assets"; then
            grep -Fxq "$stem-gracz.sha256" "$state/assets" || { echo 'BRAX_PART1_PLAYER_MISSING_BEFORE_SHADOWS' >&2; exit 1; }
        fi
        if grep -Fxq "$stem-2b.sha256" "$state/assets"; then
            grep -Fxq "$stem-2a.sha256" "$state/assets" || { echo 'BRAX_PART1_SHADOWS_MISSING_BEFORE_GRASS' >&2; exit 1; }
        fi
    fi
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
    prefix_2a=$stem
    if [[ ${MM_RESTORE_113:-false} == true ]]; then
        [[ $SOURCE_SHA == 988aff0c67a3bf4872e35e001aa17973f4a71701 ]]
        [[ $base == 52740aba1b704a1e8ca283a3a5177a6fffe429b50c4a10774975b7979a67828c ]]
        player_stem=$previous
        prefix_2a="mm-phase-33d88084bcc5886d0d93f85ea70284b90a8c6a96-$base"
        # Verify existence of the complete chain before extracting even the import.
        for required in "$previous-import" "$previous-gracz" "$prefix_2a-2a"; do
            grep -Fxq "$required.sha256" "$state/assets" || { echo "BRAX_113_MISSING $required"; exit 1; }
        done
    fi
    for phase in "${phases[@]}"; do
        if [[ $phase == czesc1 ]]; then
            for manifest in "${part1_manifests[@]}"; do
                prefix=${manifest%.sha256}
                gh release download "$tag" "${repo[@]}" -p "$manifest" -D "$state"
                test -s "$state/$manifest"
                download_parts "$state/$manifest" | openssl enc -d -aes-256-cbc -pbkdf2 -pass env:KLUCZ | zstd -dc | sudo tar --no-same-owner -xf -
                while IFS= read -r -d '' f; do
                    case "$f" in Assets/*|ProjectSettings/*) ;; *) exit 2 ;; esac
                    [[ "/$f/" != */../* ]] || exit 2
                    sudo rm -f -- "$f"
                done < mistrzowie-phase-deleted
                validate czesc1
                index=${prefix##*-}
                printf '%s\n' "$((10#$index))" > "$state/czesc1-index"
                echo "BRAX_PHASE_RESTORED czesc1 index=$index"
            done
            part1_result
            if [[ ! -s $state/czesc1-complete ]]; then
                # A partial journal may advance across many fresh runners. The player
                # can only follow a complete, durably published part-1 delta.
                if grep -Fxq "$stem-gracz.sha256" "$state/assets"; then
                    echo 'BRAX_PART1_INCOMPLETE_BEFORE_PLAYER' >&2; exit 1
                fi
                break
            fi
            continue
        fi
        prefix="$stem-$phase"
        if [[ $phase == import || $phase == gracz ]]; then prefix="$player_stem-$phase"; fi
        if [[ $phase == 2a ]]; then prefix="$prefix_2a-2a"; fi
        manifest="$prefix.sha256"
        grep -Fxq "$manifest" "$state/assets" || break
        gh release download "$tag" "${repo[@]}" -p "$manifest" -D "$state"
        test -s "$state/$manifest"
        if [[ ${MM_RESTORE_113:-false} == true && $phase != 2b ]]; then
            case "$phase" in
                import) expected=84d29af31f8007e446761801db11e315eca988d28aa0681ca08ea86e5354b5bd ;;
                gracz) expected=f03314b1988ed8bf8280ccf5615011db632cdabcfcf80bc9be59b95062da9bef ;;
                2a) expected=1f4cf7ad42e7e89a55b2a16ecc9809b10a3d075081fc381a168c2c53dd2ac8b1 ;;
            esac
            echo "$expected  $state/$manifest" | sha256sum -c -
        fi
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
    if [[ $part1 == true && $(cat "$state/czesc1-index") == 0 && ! -e $state/czesc1-validation.outputs ]]; then
        # No import yet: validate the restored base, but do not claim a completed phase.
        part1_result
    fi
    if [[ ${MM_RESTORE_113:-false} == true ]]; then
        grep -Fxq '2a=true' "$GITHUB_OUTPUT"
        echo 'BRAX_113_CHAIN_VERIFIED import gracz 2a'
    fi
    if [[ -s $GITHUB_OUTPUT ]] && grep -Fxq '2a=true' "$GITHUB_OUTPUT" && ! grep -Fxq '2b=true' "$GITHUB_OUTPUT"; then
        asset=$(awk -v p="$stem-grass-" 'index($0,p)==1' "$state/assets" | sort | tail -1)
        if [[ -n $asset ]]; then
            [[ $asset =~ ^${stem}-grass-([0-9]{9})-[0-9]+-[0-9]+-([0-9a-f]{64})\.enc$ ]]
            idx=${BASH_REMATCH[1]}; digest=${BASH_REMATCH[2]}
            gh release download "$tag" "${repo[@]}" -p "$asset" -D "$state"
            echo "$digest  $state/$asset" | sha256sum -c -
            mkdir -p "$grass"
            openssl enc -d -aes-256-cbc -pbkdf2 -pass env:KLUCZ -in "$state/$asset" -out "$grass/$idx.tmp"
            gzip -t "$grass/$idx.tmp"
            mv "$grass/$idx.tmp" "$grass/$idx.bin"
            touch "$state/grass-$idx.sent"
            echo "BRAX_GRASS_RESTORED $idx"
        fi
    fi
    if grep -Fxq "$player_stem-gracz.sha256" "$state/assets" && ! grep -Fxq "$prefix_2a-2a.sha256" "$state/assets"; then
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
case "$phase" in import|czesc1|gracz|2a|2b) ;; *) exit 2 ;; esac
if [[ $part1 == true && $phase == gracz ]]; then
    test -s "$state/czesc1-complete" && [[ $(cat "$state/czesc1-index") -gt 0 ]] || {
        echo 'BRAX_PART1_CHAIN_MISSING_BEFORE_PLAYER' >&2; exit 1;
    }
    validate_part1 --require-complete
fi
validate "$phase"
prefix="$stem-$phase"
if [[ $phase == czesc1 ]]; then
    [[ ! -e $state/czesc1-complete ]] || { echo 'BRAX_PART1_ALREADY_COMPLETE' >&2; exit 1; }
    rid=$(gh api "repos/$GITHUB_REPOSITORY/releases/tags/$tag" --jq .id)
    gh api --paginate "repos/$GITHUB_REPOSITORY/releases/$rid/assets?per_page=100" --jq '.[].name' > "$state/assets"
    list_part1 > "$state/czesc1-manifests"
    grep -Fxq "$stem-import.sha256" "$state/assets" || { echo 'BRAX_PART1_IMPORT_MISSING' >&2; exit 1; }
    index=$(cat "$state/czesc1-index")
    [[ $index =~ ^[0-9]+$ && $index -eq $(wc -l < "$state/czesc1-manifests") ]] || {
        echo 'BRAX_PART1_CHAIN_CHANGED_SINCE_RESTORE' >&2; exit 1;
    }
    ! grep -Fxq "$stem-gracz.sha256" "$state/assets" || { echo 'BRAX_PART1_PLAYER_ALREADY_SAVED' >&2; exit 1; }
    index=$((index + 1))
    [[ $index -lt 1000000000 ]]
    printf -v number '%09d' "$index"
    prefix="$stem-czesc1-$number"
fi
find Assets ProjectSettings -type f -print0 | sort -z > "$state/after"
comm -z -23 "$state/before" "$state/after" > "$state/deleted"
sudo cp "$state/deleted" mistrzowie-phase-deleted
# -cnewer is strict. Include files changed in the same clock tick as snapshot().
touch -r "$state/start" -d '-0.000000001 seconds' "$state/inclusive"
{
    comm -z -13 "$state/before" "$state/after"
    find Assets ProjectSettings -type f -cnewer "$state/inclusive" -print0
    printf 'mistrzowie-phase-deleted\0'
    if [[ $phase == import ]]; then
        find Assets -type f -name '*.meta' -print0
        printf 'Library\0mistrzowie-import-gotowy.txt\0'
    elif [[ $phase == czesc1 ]]; then
        printf 'mistrzowie-czesc-1.json\0mistrzowie-postep.json\0'
        printf 'Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Foundation.unity\0Assets/PlayableGenerated/Mistrzowie/Mistrzowie_Foundation.unity.meta\0'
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
if [[ $phase == czesc1 ]]; then
    printf '%s\n' "$index" > "$state/czesc1-index"
    part1_result
fi
snapshot
