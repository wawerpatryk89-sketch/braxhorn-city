#!/usr/bin/env python3
"""MIASTO MISTRZÓW - drzewa właściciela z zaszyfrowanych paczek na ich miejsca w projekcie Unity (tylko w Actions).

Właściciel 7.12.2026 22:36: „Wysyłam ci drzewa, tylko akceptujemy modele, które są dobrej jakości”.
Paczki (unity-tools/mistrzowie/zapisz_drzewa.py) trzymają pliki paczek Unity pod ich własnymi ścieżkami Assets/... razem z
.meta - tak wracają, żeby prefaby znalazły swoje siatki, materiały i shadery. Katalogi docelowe są ignorowane przez Gita.
Brak klucza albo paczki = kod 1: build idzie dalej bez tych drzew (DO POPRAWKI DRZEWA_WLASCICIELA w logu Unity)."""
import shutil
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
# paczka -> jedyne ścieżki, które wolno z niej postawić
PACZKI = {"braxhorn-mistrzowie-drzewa-iglaki-20261207": ("Assets/Forst/", "Assets/Forst.meta"),
          # brzozy: tylko modele z ich teksturami (materiały i shadery paczki są dla URP - gra składa własne)
          "braxhorn-mistrzowie-drzewa-brzozy-zrodla-20261207": ("Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/",)}


def main():
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    import install_owner_media as iom
    zle = 0
    for nazwa, dozwolone in PACZKI.items():
        with tempfile.TemporaryDirectory() as tmp:
            out = iom.open_pack(nazwa, Path(tmp))
            if out is None:
                print("BRAX_MISTRZOWIE_DRZEWA BRAK " + nazwa); zle += 1; continue
            n = 0
            for p in sorted(Path(out).rglob("*")):
                if not p.is_file(): continue
                rel = p.relative_to(out).as_posix()
                if not any(rel == d or rel.startswith(d) for d in dozwolone): continue
                cel = ROOT / "unity-city" / rel
                cel.parent.mkdir(parents=True, exist_ok=True); shutil.copyfile(p, cel); n += 1
            print("BRAX_MISTRZOWIE_DRZEWA %s: %d plików na miejscu" % (nazwa, n))
    return 1 if zle else 0


if __name__ == "__main__":
    sys.exit(main())
