#!/usr/bin/env python3
"""MIASTO MISTRZÓW - salon: paczka aut właściciela zapisana ponownie z poprawionym plikiem (delikatne poprawki 2.12.2026,
cofnij_za_szybe.py). Nic nie ginie: plik sprzed poprawki zostaje w paczce pod oryginal/przed_poprawka_<data>/.

    python3 przepakuj_z_poprawka.py NAZWA_PACZKI ROZPAKOWANA_PACZKA KATALOG_POPRAWIONYCH DATA "OPIS POPRAWKI"

ROZPAKOWANA_PACZKA: folder z <target>/ i oryginal/ zgodny z manifestem paczki w repozytorium (każdy plik sprawdzany po
SHA-256 - inaczej stop). KATALOG_POPRAWIONYCH: pliki o nazwach jak w <target>/ (np. shooting_bx10012.glb). Zapisuje
zaszyfrowaną paczkę tak samo jak przygotuj_auta_salonu.spakuj (ten sam cel, to samo źródło + dopisek o poprawce)."""
import hashlib
import json
import shutil
import sys
import tempfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import przygotuj_auta_salonu as PS  # noqa: E402


def main(nazwa, rozpakowana, poprawione, data, opis):
    pack = PS.ROOT / "unity-city/Prywatne" / nazwa; m = json.loads((pack / "manifest.json").read_text(encoding="utf-8"))
    src = Path(rozpakowana); cel = m["target"]
    for rel, sha in m["files"].items():
        f = src / rel
        if not f.is_file() or hashlib.sha256(f.read_bytes()).hexdigest() != sha: raise SystemExit("PRZEPAKUJ: rozpakowana paczka różni się od manifestu: " + rel)
    nowe = sorted(p for p in Path(poprawione).iterdir() if p.is_file() and (src / cel / p.name).is_file())
    if not nowe: raise SystemExit("PRZEPAKUJ: brak poprawionych plików o nazwach z " + cel)
    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp); d = tmp / cel; shutil.copytree(src / cel, d); ory = tmp / "oryginaly"
        if (src / "oryginal").exists(): shutil.copytree(src / "oryginal", ory)
        else: ory.mkdir()
        stary_opis = (ory / "zrodlo.txt").read_text(encoding="utf-8") if (ory / "zrodlo.txt").exists() else ""
        (ory / "zrodlo.txt").unlink(missing_ok=True)
        przed = ory / ("przed_poprawka_" + data); przed.mkdir(parents=True, exist_ok=True)
        for p in nowe:
            shutil.copy2(d / p.name, przed / p.name); shutil.copy2(p, d / p.name)
            print("PRZEPAKUJ %s: %s -> %s (stary w oryginal/%s/)" % (p.name, hashlib.sha256((przed / p.name).read_bytes()).hexdigest()[:12], hashlib.sha256(p.read_bytes()).hexdigest()[:12], przed.name))
        dopisek = "\n%s: %s Pliki sprzed poprawki: oryginal/%s/ (%s).\n" % (data, opis, przed.name, ", ".join(p.name for p in nowe))
        PS.TARGET, PS.PACK, PS.ORYGINALY = cel, nazwa, ory
        PS.ZRODLO = m["source"] if data in m["source"] else m["source"] + " | POPRAWKA " + data + ": " + opis
        PS.ZRODLO_TXT = stary_opis.rstrip("\n") + "\n" + dopisek
        PS.spakuj(d)


if __name__ == "__main__":
    if len(sys.argv) != 6: raise SystemExit(__doc__)
    main(*sys.argv[1:6])
