#!/usr/bin/env bash
# Przekazanie dużego prywatnego pliku (np. BRAXHORN_Restauracja_Marina_V3.zip) z jednej rozmowy do wykonawcy wersji Windows.
#   bash unity-tools/mistrzowie/windows/odbior/wyslij.sh <plik> <nazwa>        np. … BRAXHORN_Restauracja_Marina_V3.zip restauracja-marina-v3
# Szyfruje plik (AES-256, certyfikat odbior.crt obok), dzieli na części po 45 MB i wysyła je WYŁĄCZNIE na nową, pustą gałąź
# claude/mm-przekaz-<nazwa>. Nie rusza gałęzi wykonawcy, main ani plików roboczych; na tej gałęzi nie ma workflow, więc nic się nie uruchamia.
set -euo pipefail
plik=$(realpath "$1"); nazwa=$2; [[ "$nazwa" =~ ^[a-z0-9-]{3,40}$ ]]; test -s "$plik"
tu=$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd); cd "$tu"
galaz="refs/heads/claude/mm-przekaz-$nazwa"
if git ls-remote --exit-code origin "$galaz" > /dev/null; then echo "Gałąź $galaz już istnieje - podaj inną nazwę."; exit 1; fi
tmp=$(mktemp -d); trap 'rm -rf "$tmp"' EXIT
openssl cms -encrypt -binary -stream -aes256 -outform DER -in "$plik" -out "$tmp/x.cms" "$tu/odbior.crt"
mkdir "$tmp/c"; split -b 45m -d -a 3 "$tmp/x.cms" "$tmp/c/part-"
{ echo "plik $(basename "$plik")"; echo "bajty $(stat -c %s "$plik")"; echo "sha256 $(sha256sum "$plik" | cut -d' ' -f1)"; (cd "$tmp/c" && sha256sum part-*); } > "$tmp/c/SPIS.txt"
export GIT_INDEX_FILE="$tmp/index"; rodzic=()
for f in "$tmp"/c/part-* "$tmp/c/SPIS.txt"; do
  b=$(git hash-object -w "$f"); git update-index --add --cacheinfo "100644,$b,$(basename "$f")"
  k=$(git commit-tree "$(git write-tree)" "${rodzic[@]}" -m "Przekaz $nazwa: $(basename "$f") [skip ci]"); rodzic=(-p "$k")
  for proba in 1 2 3 4; do git push origin "$k:$galaz" && break; [ $proba = 4 ] && exit 1; sleep $((proba * 5)); done
done
echo "WYSŁANE: ${galaz#refs/heads/} ($(ls "$tmp/c" | wc -l) plików)"
