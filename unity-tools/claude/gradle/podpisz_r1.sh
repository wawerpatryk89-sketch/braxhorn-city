#!/usr/bin/env bash
set -euo pipefail
: "${KS:?}" "${KP:?}" "${GITHUB_RUN_NUMBER:?}" "${GITHUB_SHA:?}"
trap 'echo "::error::Kontrola APK R1 nie powiodła się w linii $LINENO (kod $?)" >&2' ERR
apkdir=build/Android/gradle-export/launcher/build/outputs/apk/release
shopt -s nullglob
apks=("$apkdir"/*.apk)
printf 'Liczba wyjściowych APK Gradle: %d\n' "${#apks[@]}"
test "${#apks[@]}" -eq 1
tools=$(find "${ANDROID_HOME:?}/build-tools" -name apksigner | sort -V | tail -1)
tools=${tools%/*}
test -x "$tools/apksigner"
# Po assembleRelease obraz kompilatora zajmuje miejsce potrzebne do rozpakowania danych gry.
if [ -n "${ANDROID_IMAGE:-}" ]; then docker image rm "$ANDROID_IMAGE" >/dev/null || true; fi
df -h "$RUNNER_TEMP"
umask 077
key=$(mktemp)
trap 'rm -f "$key"' EXIT
printf '%s' "$KS" | base64 -d > "$key"
mkdir -p build/Android/dostawa
out="build/Android/dostawa/braxhorn-miastogl-${GITHUB_SHA:0:7}.apk"
echo "Wyrównanie i podpis APK"
"$tools/zipalign" -P 16 -f 4 "${apks[0]}" "$RUNNER_TEMP/r1-aligned.apk"
"$tools/apksigner" sign --ks "$key" --ks-key-alias braxhorn --ks-pass env:KP --key-pass env:KP --out "$out" "$RUNNER_TEMP/r1-aligned.apk"
rm -f "$RUNNER_TEMP/r1-aligned.apk"
echo "Weryfikacja podpisu APK"
"$tools/apksigner" verify --verbose --print-certs "$out" | tee "$RUNNER_TEMP/r1-signature.txt"
grep -Fxq 'Number of signers: 1' "$RUNNER_TEMP/r1-signature.txt"
certs=$(sed -nE 's/^(Signer #[0-9]+|V[0-9]+(\.[0-9]+)* Signer:?) certificate SHA-256 digest: ([[:xdigit:]]{64})$/\3/p' "$RUNNER_TEMP/r1-signature.txt" | sort -u)
test "$certs" = f3829d496e1bf4890ec64af78170c7e8b8696d1e49d4122df2b4fc1c80bd5ffe
"$tools/aapt" dump badging "$out" > "$RUNNER_TEMP/r1-badging.txt"
grep -E '^(package:|application-label:)' "$RUNNER_TEMP/r1-badging.txt"
grep -Fq "package: name='com.braxhorn.miastogl' versionCode='$GITHUB_RUN_NUMBER'" "$RUNNER_TEMP/r1-badging.txt"
echo "Weryfikacja danych sceny miasta"
df -h "$RUNNER_TEMP"
python3 unity-tools/claude/check_city_sea_payload.py "$out" | tee "$RUNNER_TEMP/r1-sea.json"
if [ -s build/Android/gradle-size.txt ]; then
    cp build/Android/gradle-size.txt "build/Android/dostawa/build-size-android-miastogl-${GITHUB_SHA:0:7}.txt"
fi
sha256sum "$out"
stat -c 'Podpisany APK: %s bajtów' "$out"
