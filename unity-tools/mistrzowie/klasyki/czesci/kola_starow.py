#!/usr/bin/env python3
"""MIASTO MISTRZÓW - stajnia PRL: nowe koła Stara 200 i Stara 28 (właściciel 2.12.2026 22:43 "każdy samochód ma mieć koła z
bieżnikiem ... żeby opony były oponami", 22:46 "Koła możesz zrobić ty sam").

    python3 kola_starow.py KATALOG_PACZKI_KLASYKOW OUT_DIR

Czyta katalog.json paczki klasyków (osie i promienie kół obu Starów) i zapisuje do OUT_DIR osiem plików
klasyk_star_*_kolo_*.glb - koło ciężarowe z kola.py ("ciezarowa3d": bieżnik z klocków jako geometria, tarcza z otworami,
piasta ze śrubami) w tym samym miejscu, tej samej średnicy i z tym samym atlasem kół co dotąd. Gra bierze je z paczki
pojazdy_stajnia_01 zamiast gładkich kół z paczki klasyków (BraxChampionsKlasyki.Siatka); dalekie LOD-y zostają stare.
Nadwozia Starów nie są ruszane."""
import json
import struct
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import kola as KO  # noqa: E402

STARY = ("star_zielony", "star_pomaranczowy")


def glb(plik, nazwa, P, N, U, I):
    P = P.astype("<f4"); N = N.astype("<f4"); U = U.astype("<f4"); I = I.astype("<u2" if len(P) < 65536 else "<u4").ravel()
    b = bytearray(); widoki = []
    for a, t in ((P, 34962), (N, 34962), (U, 34962), (I, 34963)):
        while len(b) % 4: b.append(0)
        widoki.append({"buffer": 0, "byteOffset": len(b), "byteLength": a.nbytes, "target": t}); b += a.tobytes()
    while len(b) % 4: b.append(0)
    j = {"asset": {"version": "2.0", "generator": "BRAXHORN kola_starow.py"}, "scene": 0, "scenes": [{"nodes": [0]}], "nodes": [{"name": nazwa, "mesh": 0}],
         "meshes": [{"name": nazwa, "primitives": [{"attributes": {"POSITION": 0, "NORMAL": 1, "TEXCOORD_0": 2}, "indices": 3, "material": 0}]}],
         "materials": [{"name": "braxhorn " + nazwa, "doubleSided": True, "pbrMetallicRoughness": {"metallicFactor": 0.0, "roughnessFactor": 0.6}}],
         "bufferViews": widoki,
         "accessors": [{"bufferView": 0, "componentType": 5126, "count": len(P), "type": "VEC3", "min": P.min(0).tolist(), "max": P.max(0).tolist()},
                       {"bufferView": 1, "componentType": 5126, "count": len(N), "type": "VEC3"}, {"bufferView": 2, "componentType": 5126, "count": len(U), "type": "VEC2"},
                       {"bufferView": 3, "componentType": 5123 if I.dtype.itemsize == 2 else 5125, "count": len(I), "type": "SCALAR"}],
         "buffers": [{"byteLength": len(b)}]}
    js = json.dumps(j, separators=(",", ":")).encode(); js += b" " * (-len(js) % 4)
    Path(plik).write_bytes(b"glTF" + struct.pack("<II", 2, 28 + len(js) + len(b)) + struct.pack("<I", len(js)) + b"JSON" + js + struct.pack("<I", len(b)) + b"BIN\0" + bytes(b))


def main(paczka, out):
    out = Path(out); out.mkdir(parents=True, exist_ok=True); kat = json.loads((Path(paczka) / "katalog.json").read_text(encoding="utf-8")); wynik = {}
    for m in kat["modele"]:
        if m["model"] not in STARY: continue
        for c in m["czesci"]:
            if not c["nazwa"].startswith("kolo"): continue
            P, N, U, I = KO.kolo(c["promien"], c["szerokosc"], 20, "ciezarowa3d", "grafit")
            # the pack's wheels: the left one (catalogue x < 0: glTFast's x negated) has its face to +x, the right one mirrored
            P, N, U, I = KO.zamontuj(P, N, U, I, 0.0, 0.0, 0.0, c["nazwa"].endswith("prawe"))
            glb(out / (c["plik"] + ".glb"), c["plik"], P, N, U, I); wynik[c["plik"]] = {"trojkaty": int(len(I)), "promien": c["promien"], "szerokosc": c["szerokosc"]}
            print("KOLA_STAROW %-44s R %.3f m, szer. %.2f m, %d trójkątów" % (c["plik"], c["promien"], c["szerokosc"], len(I)))
    (out / "kola_starow.json").write_text(json.dumps(wynik, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
