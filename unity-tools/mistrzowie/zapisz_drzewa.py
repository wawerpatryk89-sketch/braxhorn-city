#!/usr/bin/env python3
"""MIASTO MISTRZÓW - drzewa właściciela (paczki Unity z Asset Store) do repozytorium, zaszyfrowane jak każda jego paczka.

    python3 zapisz_drzewa.py NAZWA_PACZKI KATALOG_Z_ASSETS "SKĄD (zdanie do manifestu)" [wzorzec_do_pominięcia ...]

Właściciel 7.12.2026 22:36: „Wysyłam ci drzewa, tylko akceptujemy modele, które są dobrej jakości”.
KATALOG_Z_ASSETS to rozpakowana paczka .unitypackage (pliki pod Assets/... razem z ich .meta - identyfikatory z .meta wiążą
prefaby z siatkami, materiałami i shaderami, więc pliki wracają w buildzie na te same ścieżki). Repozytorium jest publiczne:
do Gita idzie tylko tar.gz -> openssl cms -encrypt -aes256 (DER) do recipient.crt (ten sam certyfikat co inne paczki
właściciela; klucz otwiera się tylko w Actions) -> części po 90 MB + manifest.json z sumą każdego pliku.
Wzorce do pominięcia (fnmatch na ścieżce) - np. skrypty instalatora, dokumenty, sceny pokazowe."""
import fnmatch
import hashlib
import json
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WZOR = "unity-city/Prywatne/braxhorn-sklep-klasyki-01"
CZESC = 90 * 1024 * 1024


def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""): h.update(b)
    return h.hexdigest()


def wybierz(katalog, pomin):
    pliki = {}
    for p in sorted(Path(katalog).rglob("*")):
        if not p.is_file(): continue
        rel = p.relative_to(katalog).as_posix()
        if not rel.startswith("Assets/"): continue
        bez_meta = rel[:-5] if rel.endswith(".meta") else rel
        if any(fnmatch.fnmatch(bez_meta, w) for w in pomin): continue
        pliki[rel] = p
    return pliki


def main(nazwa, katalog, source, pomin):
    pack = ROOT / "unity-city/Prywatne" / nazwa
    if pack.exists(): raise SystemExit("DRZEWA: paczka już jest (oryginałów się nie nadpisuje): " + nazwa)
    pliki = wybierz(katalog, pomin)
    if not pliki: raise SystemExit("DRZEWA: nic do zapisania w " + str(katalog))
    pack.mkdir(parents=True)
    for f in ("recipient.crt", "recipient.pem.enc"):                       # z Gita: katalog paczek bywa poza rzadkim checkoutem
        (pack / f).write_bytes(subprocess.run(["git", "-C", str(ROOT), "show", "HEAD:" + WZOR + "/" + f], capture_output=True, check=True).stdout)
    with tempfile.TemporaryDirectory() as tmp:
        tar = Path(tmp) / "pack.tar.gz"; cms = Path(tmp) / "pack.cms"
        with tarfile.open(tar, "w:gz", compresslevel=6) as t:
            for rel in sorted(pliki): t.add(pliki[rel], arcname=rel)
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms), str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("DRZEWA: zaszyfrowana paczka krótsza niż tar")
        parts = []
        with open(cms, "rb") as f:
            i = 0
            while True:
                b = f.read(CZESC)
                if not b: break
                name = "part-%03d.cms" % i; (pack / name).write_bytes(b)
                parts.append({"name": name, "bytes": len(b), "sha256": hashlib.sha256(b).hexdigest()}); i += 1
        manifest = {"source": source, "content": "Assets/... z plikami .meta (te same ścieżki i identyfikatory co w paczce Unity)", "pominiete": list(pomin),
                    "format": "tar.gz -> openssl cms -encrypt -aes256 (DER) to recipient.crt (klucz recipient.pem.enc chroniony przez KLUCZ) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": {rel: sha256(pliki[rel]) for rel in sorted(pliki)},
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("DRZEWA %s: %d plików, %d części, %.1f MB" % (nazwa, len(pliki), len(parts), sum(p["bytes"] for p in parts) / 1e6))


if __name__ == "__main__":
    if len(sys.argv) < 4: raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4:])
