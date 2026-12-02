#!/usr/bin/env python3
"""MIASTO MISTRZÓW - stajnia PRL: paczka gry z autami właściciela zrobionymi z GPT i nowymi kołami Starów.

    python3 spakuj_stajnie.py KATALOG_Z_AUTAMI_DO_GRY KATALOG_KOL_STAROW ROBOCZY [--pack]

KATALOG_Z_AUTAMI_DO_GRY: wyniki auto_gpt_do_gry.py (<klucz>.glb, <klucz>_lod1.glb, <klucz>.json) dla aut ze stajnia_auta.json.
Składa ROBOCZY/pojazdy_stajnia_01/: auta, auta.json i katalog.json (katalog_stajni.py), koła Starów (kola_starow.py);
obrazy wyjmuje z plików tak jak paczki salonu (salon/przygotuj_auta_salonu.py: _tekstury/<auto>/, "__lin" dla danych);
obraz o tej samej treści w kilku autach (tekstury Poly Haven wnętrz) zostaje JEDEN w _tekstury/_wspolne/ - gra nie trzyma
ośmiu kopii tej samej skóry; --pack: zaszyfrowana paczka braxhorn-sklep-stajnia-auta-01 (cel pojazdy_stajnia_01; instalator
sklepu stawia ją jak każdą braxhorn-sklep-*). Nie uruchamia Unity, buildu ani workflow."""
import hashlib
import json
import shutil
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE)); sys.path.insert(0, str(HERE.parents[1] / "salon"))
import katalog_stajni as KS  # noqa: E402
import przygotuj_auta_salonu as PS  # noqa: E402

CEL, PACZKA = "pojazdy_stajnia_01", "braxhorn-sklep-stajnia-auta-01"
ZRODLO = ("Właściciel 2.12.2026 21:20-23:13: jego auta do stajni PRL zrobione z GPT i zaakceptowane (\"te auta mają wejść tak, jak teraz "
          "wyglądają\") - Fiat 125p, Nysa MILICJA, Maluch 126p Classic i Tuning, Syrena 105, Polonez Caro Tuning, Trabant 601 Classic i Tuning: "
          "wersje do gry (klasyki/gpt/auto_gpt_do_gry.py: jego kształt i kolor wypalone z pełnego modelu, jego koła, szyby i drzwi; wnętrza "
          "wykończone teksturami Poly Haven CC0), przód +z, prawdziwe metry, opony na y = 0, LOD0 + LOD1; oraz koła Stara 200 i Stara 28 "
          "z bieżnikiem i felgą (klasyki/czesci/kola_starow.py). Oryginały: paczki braxhorn-mistrzowie-stajnia-zrodla-20261202-2/-3/-4.")


def wspolne(d):
    """one file for an image several cars carry (the interiors' Poly Haven maps): _tekstury/_wspolne/, the .glb links moved"""
    T = d / "_tekstury"; po = {}
    for f in sorted(p for p in T.rglob("*") if p.is_file()):
        po.setdefault(hashlib.sha256(f.read_bytes()).hexdigest(), []).append(f)
    zamiana = {}
    for h, pliki in po.items():
        if len({p.parent.name for p in pliki}) < 2: continue
        wzor = pliki[0]; nazwa = "wspolne_" + wzor.name[len(wzor.parent.name) + 1:]
        (T / "_wspolne").mkdir(exist_ok=True); shutil.copy2(wzor, T / "_wspolne" / nazwa)
        for p in pliki: zamiana["_tekstury/%s/%s" % (p.parent.name, p.name)] = "_tekstury/_wspolne/" + nazwa; p.unlink()
    n = 0
    for glb in sorted(d.glob("*.glb")):
        js, chunks = PS.czytaj(glb); zm = False
        for img in js.get("images") or []:
            if img.get("uri") in zamiana: img["uri"] = zamiana[img["uri"]]; zm = True; n += 1
        if zm: PS.zapisz(glb, js, next((c for t, c in chunks if t == PS.CH_BIN), b""))
    for k in [p for p in T.iterdir() if p.is_dir() and not any(p.iterdir())]: k.rmdir()
    return len(set(zamiana.values())), n


def main(gra, kola, rob, pack):
    gra, kola, rob = Path(gra), Path(kola), Path(rob); d = rob / CEL
    if d.exists(): shutil.rmtree(d)
    d.mkdir(parents=True); L = json.loads((HERE / "stajnia_auta.json").read_text(encoding="utf-8"))
    for a in L["auta"]:
        for s in (".glb", "_lod1.glb", ".json"): shutil.copy2(gra / (a["plik"] + s), d / (a["plik"] + s))
    KS.main(d, HERE / "stajnia_auta.json")
    for a in L["auta"]: (d / (a["plik"] + ".json")).unlink()
    for f in sorted(kola.glob("klasyk_star_*_kolo_*.glb")): shutil.copy2(f, d / f.name)
    shutil.copy2(kola / "kola_starow.json", d / "kola_starow.json")
    PS.TARGET, PS.PACK, PS.ZRODLO, PS.ZRODLO_TXT, PS.ORYGINALY = CEL, PACZKA, ZRODLO, ZRODLO + "\n", None
    PS.przygotuj(rob)
    ile, linki = wspolne(d)
    kat = json.loads((d / "katalog.json").read_text(encoding="utf-8"))
    for k in kat["auta"]:
        kat["auta"][k]["tekstury"] = sorted(p.name for p in (d / "_tekstury" / k).iterdir()) if (d / "_tekstury" / k).exists() else []
    kat["wspolne"] = sorted(p.name for p in (d / "_tekstury" / "_wspolne").iterdir()) if (d / "_tekstury" / "_wspolne").exists() else []
    (d / "katalog.json").write_text(json.dumps(kat, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    razem = sum(p.stat().st_size for p in d.rglob("*") if p.is_file())
    print("STAJNIA_PACZKA %d aut, %d wspólnych obrazów (%d linków), %.1f MB" % (len(kat["auta"]), ile, linki, razem / 1e6))
    if pack: PS.spakuj(d)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], sys.argv[3], "--pack" in sys.argv)
