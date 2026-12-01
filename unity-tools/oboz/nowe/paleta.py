"""OBÓZ — jedna paleta materiałów dla podglądu i dla gry (Unity czyta paleta.json).

Właściciel 30.11.2026, 23:31: „wszystkie tekstury bierzemy z Poly Haven, jak coś tworzymy”, „ławki obijamy skórą,
materiałem”, „żadnych klocków nie stawiamy”. Dlatego każdy materiał ma teksturę z Poly Haven (tex = identyfikator),
nawet stal i skóra. Wyjątek: szyba (przezroczysta, bez tekstury) i maska siatki klatki (alfa z kodu na teksturze stali).

Pola: tex = identyfikator Poly Haven, m = rozmiar kafla w metrach, kol = docelowa średnia barwa sRGB (tekstura jest
przemnażana do tej barwy, jak w R1), szorst / metal, alfa = maska wycinania (plik z gen/), przezr = przezroczystość.
"""
import json
import sys
from pathlib import Path


def pt(tex, m, kol, szorst=1.0, metal=0.0, **kw):
    d = {"tex": tex, "m": m, "kol": kol, "szorst": szorst}
    if metal: d["metal"] = metal
    d.update(kw)
    return d


P = {
    # drewno konstrukcji i bali
    "bal_kora": pt("bark_brown_02", 1.2, [92, 72, 56]),
    "bal_ciety": pt("rough_wood", 1.0, [128, 96, 66]),
    "belka": pt("rough_wood", 1.2, [112, 82, 56]),
    "deski_podest": pt("weathered_brown_planks", 2.0, [118, 92, 70]),
    "deski_podloga": pt("old_wooden_floor_03", 2.0, [112, 86, 64]),
    "deski_sciana": pt("weathered_plank_siding", 2.0, [104, 80, 60]),
    "deski_skrzynia": pt("green_rough_planks", 1.0, [86, 92, 60]),
    "sklejka": pt("plywood", 1.2, [176, 146, 106]),
    "blat": pt("wood_table", 1.0, [128, 92, 60]),
    # metal
    "stal_czarna": pt("metal_plate", 1.0, [38, 38, 40], .45, .85),
    "stal_ocynk": pt("metal_plate_02", 1.0, [128, 130, 132], .4, .9),
    "stal_oliwka": pt("painted_metal_shutter", 1.0, [76, 84, 58], .55, .5),
    "stal_rdza": pt("rusty_metal_02", 1.0, [104, 76, 58], .8, .4),
    "blacha_dach": pt("box_profile_metal_sheet", 2.0, [62, 70, 58], .5, .6),
    "mosiadz": pt("metal_plate", 1.0, [176, 140, 72], .35, .95),
    "siatka_klatki": pt("metal_plate_02", 1.0, [36, 36, 38], .45, .85, alfa="siatka_klatki.png"),
    # skóra i tkaniny (obicia ławek, narożniki, liny, materace, koce)
    "skora_czarna": pt("fabric_leather_02", .6, [30, 30, 32], .55),
    "skora_brazowa": pt("brown_leather", .6, [92, 58, 38], .55),
    "skora_czerwona": pt("leather_red_02", .6, [150, 26, 30], .5),
    "skora_niebieska": pt("leather_white", .6, [30, 56, 128], .5),
    "skora_biala": pt("leather_white", .6, [226, 222, 212], .5),
    "skora_bordo": pt("leather_red_02", .6, [110, 28, 32], .5),
    "skora_zlota": pt("leather_white", .6, [192, 156, 70], .45),           # łapy czarno-złote (lamówki, cel)
    "plotno_ringu": pt("rough_linen", .8, [206, 200, 186], .9),
    "drewno_orzech": pt("wood_table", 1.0, [70, 43, 30], .55),            # tablice premium: ciemny orzech
    "blacha_bordo": pt("metal_plate_02", 1.0, [104, 24, 28], .45, .35),    # tablice premium: pas bordo (malowana blacha)
    "plotno_ringu_granat": pt("rough_linen", .8, [36, 54, 94], .9),       # płótno ringu hali (1.12: „nie białe”)
    "mata_bordo": pt("rough_linen", .6, [94, 28, 30], .95),               # maty treningowe (tarcze, asekuracja), matowe
    "mata_klatki": pt("fabric_leather_01", .8, [26, 26, 28], .7),
    "plotno_klatki": pt("rough_linen", 1.2, [172, 168, 160], .9),
    "koc_wojskowy": pt("wool_boucle", .5, [82, 88, 60], 1.0),
    "materac": pt("rough_linen", .6, [150, 146, 120], 1.0),
    "brezent": pt("rough_linen", 1.0, [92, 96, 64], 1.0),
    "flaga_bordo": pt("rough_linen", 1.0, [122, 30, 30], 1.0),
    "dywan_bordo": pt("rough_linen", .6, [98, 22, 26], 1.0),
    # klosz lampy nad ringiem (mleczny dyfuzor): świeci sam — emisja = mnożnik barwy (gra: _EmissionColor)
    "lampa_klosz": pt("rough_linen", .3, [250, 242, 222], .4, emisja=2.0),
    "guma": pt("rubber_tiles", 1.0, [36, 36, 38], .9),
    # 1.12 sprzęt premium i rekwizyty (te same tekstury Poly Haven, inne barwy)
    "opona": pt("rubber_tiles", .35, [28, 28, 30], .85),
    "lina": pt("rough_linen", .3, [170, 148, 108], 1.0),
    "recznik": pt("rough_linen", .4, [212, 208, 198], 1.0),
    "recznik_bordo": pt("rough_linen", .4, [118, 30, 34], 1.0),
    "stal_zeliwo": pt("metal_plate", 1.0, [50, 50, 52], .6, .7),
    "bloto": pt("mud_forest", 2.0, [66, 46, 26], .5),
    # grunt i kamień
    "piasek_areny": pt("forrest_sand_01", 2.0, [168, 146, 112]),
    "ziemia_ubita": pt("raked_dirt", 3.0, [110, 90, 68]),
    "kamien": pt("stone_wall_04", 2.0, [126, 120, 110]),
    "kamien_plyta": pt("rock_tile_floor", 2.0, [138, 132, 122]),
    "zwir": pt("gravel_floor_02", 2.0, [128, 124, 118]),
    "trawa_wyspy": pt("grass_ground", 2.0, [96, 112, 62]),
    # podgląd: obrysy istniejących budowli z kodu (w grze ich nie ma w tym pliku)
    "obrys": pt("brushed_concrete_04", 2.0, [190, 186, 176]),
    "obrys_dach": pt("box_profile_metal_sheet", 2.0, [70, 76, 66], .5, .6),
    "teren": pt("forest_ground_04", 4.0, [92, 86, 64]),
    # bez tekstury z natury rzeczy
    "szyba": {"tex": None, "kol": [180, 200, 210], "szorst": .05, "metal": .1, "przezr": .25},

}


def tekstury():
    return sorted({v["tex"] for v in P.values() if v.get("tex")})


if __name__ == "__main__":
    out = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent / "gen"
    out.mkdir(parents=True, exist_ok=True)
    (out / "paleta.json").write_text(json.dumps(P, ensure_ascii=False, indent=0), encoding="utf-8")
    print(len(P), "materiałów,", len(tekstury()), "tekstur Poly Haven")
