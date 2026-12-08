#!/usr/bin/env python3
"""MIASTO MISTRZÓW - PULS: the owner's music into the repository, encrypted as every pack of his (owner 8.12.2026 21:12:
"Tu masz muzykę, którą musimy dać do pulsa. Wszystko ma być zapętlone, ale żeby nie leciała tylko jedna muzyka zawsze ...
za każdym razem jak się wejdzie, to leci inna"; 21:12 "Jak powiedzmy wejście i wyjście, przełącza muzykę. Ale jest
wszystko razem zapętlone").

    python3 zapisz_muzyke.py NAZWA_PACZKI KATALOG "SKĄD (zdanie do manifestu)"

KATALOG holds muzyka/<plik>.mp3 (his files byte for byte, renamed to plain names), muzyka/<plik>.json (mapa_uderzen.py),
muzyka/lista.json (the playlist: file, title, tempo, length) and oryginal/zrodlo.txt (his original names). The repository is
public: only tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (the certificate of every owner pack; its key
opens only in Actions) -> parts of 90 MB + manifest.json with each file's SHA-256 go to Git. Staged in CI by
install_owner_media.py to Assets/Source/Prywatne/Miasto/puls_muzyka/ (outside Git)."""
import hashlib
import json
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
WZOR = "unity-city/Prywatne/braxhorn-sklep-bydgoszcz-balkon-dj-01"
CZESC = 90 * 1024 * 1024


def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""): h.update(b)
    return h.hexdigest()


def main(nazwa, katalog, source):
    katalog = Path(katalog)
    pack = ROOT / "unity-city/Prywatne" / nazwa
    if pack.exists(): raise SystemExit("MUZYKA: paczka już jest (oryginałów się nie nadpisuje): " + nazwa)
    pliki = {p.relative_to(katalog).as_posix(): p for p in sorted(katalog.rglob("*")) if p.is_file()}
    if not any(k.startswith("muzyka/") and k.endswith(".mp3") for k in pliki): raise SystemExit("MUZYKA: brak muzyka/*.mp3 w " + str(katalog))
    pack.mkdir(parents=True)
    for f in ("recipient.crt", "recipient.pem.enc"):
        (pack / f).write_bytes(subprocess.run(["git", "-C", str(ROOT), "show", "HEAD:" + WZOR + "/" + f], capture_output=True, check=True).stdout)
    with tempfile.TemporaryDirectory() as tmp:
        tar = Path(tmp) / "pack.tar"; cms = Path(tmp) / "pack.cms"
        with tarfile.open(tar, "w") as t:                                       # mp3 does not compress: a plain tar
            for rel in sorted(pliki):
                info = t.gettarinfo(str(pliki[rel]), arcname=rel); info.uid = info.gid = 0; info.uname = info.gname = ""; info.mode = 0o644; info.mtime = 0
                with open(pliki[rel], "rb") as f: t.addfile(info, f)
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms), str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("MUZYKA: zaszyfrowana paczka krótsza niż tar")
        parts = []
        with open(cms, "rb") as f:
            i = 0
            while True:
                b = f.read(CZESC)
                if not b: break
                name = "part-%03d.cms" % i; (pack / name).write_bytes(b)
                parts.append({"name": name, "bytes": len(b), "sha256": hashlib.sha256(b).hexdigest()}); i += 1
        manifest = {"source": source, "target": "Assets/Source/Prywatne/Miasto/puls_muzyka (install_owner_media.py; BraxChampionsPulsEfekty.Playlista)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": {rel: sha256(pliki[rel]) for rel in sorted(pliki)},
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("MUZYKA %s: %d plików, %d części, %.1f MB" % (nazwa, len(pliki), len(parts), sum(p["bytes"] for p in parts) / 1e6))


if __name__ == "__main__":
    if len(sys.argv) != 4: raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2], sys.argv[3])
