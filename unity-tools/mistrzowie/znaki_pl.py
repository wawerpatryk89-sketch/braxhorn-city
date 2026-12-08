#!/usr/bin/env python3
"""Polskie znaki drogowe dla Miasta Mistrzów (właściciel 8.12.2026 22:03: "latarnie światła, znaki na ulicach").

Wzory urzędowe z Wikimedia Commons ("PL road sign <kod>.svg", domena publiczna) jako PNG 960 px z przezroczystym tłem (kształt
tarczy w alfie) - tam, skąd czyta je BraxZnakiPL (unity-city/Assets/Source/Claude/PolyHaven/znaki_pl/, katalog ignorowany przez
git, wypełniany przed Unity). Ten sam sposób co w mieście R1 (unity-tools/claude/fetch_polyhaven.py) - tamtego pliku nie ruszamy;
ten pobiera tylko wzory, których Miasto Mistrzów używa (znaki_ulic.py), i tylko gdy ich jeszcze nie ma.
Brak wzoru = ostrzeżenie (BraxZnakiPL nie stawia wtedy znaku i loguje brak), build nie pada.
"""
import io
import pathlib
import sys
import time
import urllib.request

from PIL import Image

UA = {"User-Agent": "BraxhornCity-UnityBuild/1.0 (github.com/wawerpatryk89-sketch/braxhorn-city)"}
ROOT = pathlib.Path(__file__).resolve().parents[2]
DIR = ROOT / "unity-city/Assets/Source/Claude/PolyHaven/znaki_pl"
KODY = ["D-6", "D-18"]


def main() -> int:
    DIR.mkdir(parents=True, exist_ok=True)
    ok, brak = [], []
    for kod in KODY:
        out = DIR / f"{kod}.png"
        if out.exists() and out.stat().st_size > 1500:
            ok.append(kod)
            continue
        url = f"https://commons.wikimedia.org/wiki/Special:FilePath/PL_road_sign_{kod}.svg?width=960"
        data = None
        for proba in range(3):
            try:
                with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60) as r:
                    data = r.read()
                break
            except Exception as exc:  # noqa: BLE001
                print(f"ZNAK {kod} próba {proba + 1}: {exc}")
                time.sleep(4 * (proba + 1))
        try:
            im = Image.open(io.BytesIO(data)).convert("RGBA") if data else None
        except Exception as exc:  # noqa: BLE001
            print(f"ZNAK {kod}: nie obraz ({exc})")
            im = None
        if im is None or im.getextrema()[3][0] > 10:          # no transparent background = not a sign's outline
            brak.append(kod)
            continue
        im.save(out)
        ok.append(kod)
    zr = DIR / "ZRODLO.txt"
    if not zr.exists():
        zr.write_text("Polskie znaki drogowe: Wikimedia Commons, pliki „PL road sign <kod>.svg” (wzory urzędowe, domena publiczna).\n", encoding="utf-8")
    print("MISTRZOWIE_ZNAKI_PL ok", ok, "brak", brak)
    return 0


if __name__ == "__main__":
    sys.exit(main())
