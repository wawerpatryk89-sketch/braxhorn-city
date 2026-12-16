#!/usr/bin/env python3
"""OBÓZ — nowe części (30.11.2026): tekstury Poly Haven z palety do Unity, przed generatorem obozu w CI.

Każda tekstura z unity-tools/oboz/nowe/gen/paleta.json: Color, NormalGL, Roughness 2K JPEG do
unity-city/Assets/Source/Public/Oboz/nowe/<id>/. Plik sprawdzany z API Poly Haven (adres, rozmiar, MD5), .meta ze stałym
GUID (ta sama konwencja co public_materials.ensure_meta). Bez Unity, bez APK.

  python3 pobierz_do_unity.py            — pobierz brakujące mapy i dopisz .meta
  python3 pobierz_do_unity.py --tylko-meta — same .meta (do repozytorium), bez sieci
"""
from __future__ import annotations

import hashlib
import json
import sys
from pathlib import Path

# Run directly from nowe/ or import as a module in the offline checks.
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
try:
    from facility_public_materials import fetch_bytes, install_verified, official_bytes
finally:
    sys.path.pop(0)

ROOT = Path(__file__).resolve().parents[3]
BASE = ROOT / "unity-city/Assets/Source/Public/Oboz/nowe"
PALETA = Path(__file__).resolve().parent / "gen/paleta.json"
ROLE = {"Color": ("Diffuse", "diffuse", "diff", "coll1", "col_1"), "NormalGL": ("nor_gl",), "Roughness": ("Rough", "rough")}


def guid(rel):
    return hashlib.sha256(("braxhorn-public:" + rel).encode()).hexdigest()[:32]


def meta_pliku(cel: Path):
    m = cel.with_suffix(cel.suffix + ".meta")
    if not m.exists():
        m.write_text("fileFormatVersion: 2\nguid: " + guid(str(cel.relative_to(ROOT))) + "\n")


def meta_folderu(f: Path):
    m = f.parent / (f.name + ".meta")
    if not m.exists():
        m.write_text("fileFormatVersion: 2\nguid: " + guid(str(f.relative_to(ROOT))) + "\nfolderAsset: yes\n")


def pobierz(url, limit=40_000_000):
    return fetch_bytes(url, limit, timeout=120, agent="BraxhornUnity6-ObozNowe/1")


def tekstury():
    pal = json.loads(PALETA.read_text(encoding="utf-8"))
    return sorted({v["tex"] for v in pal.values() if v.get("tex")})


def main():
    tylko_meta = "--tylko-meta" in sys.argv
    BASE.mkdir(parents=True, exist_ok=True); meta_folderu(BASE)
    raport = []
    for tid in tekstury():
        folder = BASE / tid; folder.mkdir(exist_ok=True); meta_folderu(folder)
        api = None if tylko_meta else json.loads(pobierz("https://api.polyhaven.com/files/" + tid, 4_000_000))
        for rola, klucze in ROLE.items():
            cel = folder / (rola + ".jpg")
            meta_pliku(cel)
            if tylko_meta:
                continue
            wiersz = next((api[k]["2k"]["jpg"] for k in klucze if k in api and "2k" in api[k] and "jpg" in api[k]["2k"]), None)
            if not wiersz:
                print(f"::warning::OBÓZ nowe: brak mapy {rola} 2K dla {tid} w Poly Haven — materiał bez tej mapy"); continue
            if cel.is_file() and official_bytes(cel.read_bytes(), wiersz):
                continue
            dane = pobierz(wiersz["url"])
            if not official_bytes(dane, wiersz):
                raise ValueError(f"Poly Haven: rozmiar/MD5 nie zgadza się: {tid} {rola}")
            install_verified(cel, dane)
            raport.append({"id": tid, "rola": rola, "url": wiersz["url"], "bajty": len(dane), "sha256": hashlib.sha256(dane).hexdigest()})
    if not tylko_meta:
        (ROOT / "unity-city/oboz-nowe-polyhaven.json").write_text(json.dumps({"licencja": "CC0-1.0", "pliki": raport}, indent=1))
    print(f"BRAXHORN_OBOZ_NOWE_POLYHAVEN tekstury={len(tekstury())} pobrane={len(raport)} tylko_meta={tylko_meta}")


if __name__ == "__main__":
    main()
