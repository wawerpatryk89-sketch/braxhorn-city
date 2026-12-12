#!/usr/bin/env bash
# Przenosi projekt Gradle między maszynami. Klucz podpisu zostaje na maszynie podpisującej.
set -euo pipefail
root=build/Android/gradle-export
marker=build/Android/gradle-export.gotowe
dir="${RUNNER_TEMP:?}/r1-gradle"
: "${GITHUB_SHA:?}" "${GITHUB_RUN_NUMBER:?}" "${KLUCZ:?}"
mkdir -p "$dir"
case "${1:?pack lub restore}" in
  pack)
    test -s "$root/settings.gradle" && test -s "$root/launcher/build.gradle" && test -s "$root/unityLibrary/build.gradle" || exit 1
    test "$(cat "$marker")" = "$GITHUB_RUN_NUMBER"
    python3 - "$root" <<'PY'
import os, sys
from pathlib import Path
root = Path(sys.argv[1])
secret = os.environ["KLUCZ"].encode()
for f in root.rglob("*"):
    if f.is_symlink() or f.name.lower().endswith((".jks", ".keystore", ".keystore.pass")):
        sys.exit("Eksport zawiera dowiązanie lub plik klucza")
    if f.is_file() and f.suffix in (".gradle", ".kts", ".properties", ".xml"):
        data = f.read_bytes()
        if secret in data or b"braxhorn.keystore" in data:
            sys.exit("W eksporcie pozostały dane podpisu")
PY
    # Unity może zostawić build/Android tylko do odczytu dla konta runnera.
    meta=$(mktemp -d "${RUNNER_TEMP}/r1-meta.XXXXXXXX")
    trap 'rm -rf "$meta"' EXIT
    mkdir -p "$meta/build/Android"
    printf '%s\n' "$GITHUB_SHA" > "$meta/build/Android/gradle-export.sha"
    files=("$root" "$marker" -C "$meta" build/Android/gradle-export.sha)
    size=unity-city/Assets/PlayableGenerated/build-size-miastogl.txt
    if [ -s "$size" ]; then
        cp "$size" "$meta/build/Android/gradle-size.txt"
        files+=(build/Android/gradle-size.txt)
    fi
    tar -cf - "${files[@]}" | zstd -q -T2 -1 -c | openssl enc -aes-256-cbc -pbkdf2 -salt -pass env:KLUCZ -out "$dir/project.tar.zst.enc"
    (cd "$dir" && sha256sum project.tar.zst.enc > SHA256SUMS)
    ;;
  restore)
    (cd "$dir" && sha256sum --check --strict SHA256SUMS)
    openssl enc -d -aes-256-cbc -pbkdf2 -pass env:KLUCZ -in "$dir/project.tar.zst.enc" | zstd -qd -c | tar --no-same-owner -xf -
    test "$(cat build/Android/gradle-export.sha)" = "$GITHUB_SHA"
    test "$(cat "$marker")" = "$GITHUB_RUN_NUMBER"
    for f in settings.gradle launcher/build.gradle unityLibrary/build.gradle; do test -s "$root/$f"; done
    ;;
  *) exit 2 ;;
esac
