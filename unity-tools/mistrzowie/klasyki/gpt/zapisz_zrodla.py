#!/usr/bin/env python3
"""MIASTO MISTRZÓW - oryginały właściciela (auta zrobione z GPT) do repozytorium, zaszyfrowane jak każda jego paczka.

    python3 zapisz_zrodla.py NAZWA_PACZKI OPIS.md "SKĄD (zdanie do manifestu)" nazwa_w_paczce.glb=PLIK ...

Repozytorium jest publiczne: plik właściciela wchodzi tylko jako tar.gz -> openssl cms -encrypt -aes256 (DER) do recipient.crt
(ten sam certyfikat co braxhorn-sklep-klasyki-01; klucz otwiera się tylko w Actions) -> części po 90 MB + manifest.json.
Paczka źródeł nie ma "target": instalator sklepu i build jej nie stawiają; wykonawca dostaje ją przez etap=klasyki
(wyjmij_dla_claude.py). Pliki zapisane bez zmian: oryginal/gpt_wlasciciel/<nazwa>, opis: oryginal/<OPIS.md>."""
import hashlib
import json
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]
WZOR = ROOT / "unity-city/Prywatne/braxhorn-sklep-klasyki-01"
CZESC = 90 * 1024 * 1024


def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""): h.update(b)
    return h.hexdigest()


def main(nazwa, opis, pliki, source):
    pack = ROOT / "unity-city/Prywatne" / nazwa
    if pack.exists(): raise SystemExit("ZRODLA: paczka już jest (oryginałów się nie nadpisuje): " + nazwa)
    skad = {"oryginal/" + Path(opis).name: Path(opis)}
    for w in pliki:
        n, p = w.split("=", 1); skad["oryginal/gpt_wlasciciel/" + n] = Path(p)
    for p in skad.values():
        if not p.is_file(): raise SystemExit("ZRODLA: brak pliku " + str(p))
    pack.mkdir(parents=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(WZOR / f, pack / f)
    with tempfile.TemporaryDirectory() as tmp:
        tar = Path(tmp) / "pack.tar.gz"; cms = Path(tmp) / "pack.cms"
        with tarfile.open(tar, "w:gz", compresslevel=6) as t:
            for rel in sorted(skad): t.add(skad[rel], arcname=rel)
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms), str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("ZRODLA: zaszyfrowana paczka krótsza niż tar")
        parts = []
        with open(cms, "rb") as f:
            i = 0
            while True:
                b = f.read(CZESC)
                if not b: break
                name = "part-%03d.cms" % i; (pack / name).write_bytes(b)
                parts.append({"name": name, "bytes": len(b), "sha256": hashlib.sha256(b).hexdigest()}); i += 1
        manifest = {"source": source,
                    "content": "oryginal/ (tylko źródła; bez 'target' - instalator sklepu i CI tej paczki nie stawiają)",
                    "format": "tar.gz -> openssl cms -encrypt -aes256 (DER) to recipient.crt (ten sam certyfikat co braxhorn-sklep-klasyki-01; klucz "
                              "recipient.pem.enc chroniony przez KLUCZ) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": {rel: sha256(skad[rel]) for rel in sorted(skad)},
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("ZRODLA %s: %d plików, %d części, %.1f MB" % (nazwa, len(skad), len(parts), sum(p["bytes"] for p in parts) / 1e6))


if __name__ == "__main__":
    if len(sys.argv) < 5: raise SystemExit(__doc__)
    main(sys.argv[1], sys.argv[2], [a for a in sys.argv[4:]], sys.argv[3])
