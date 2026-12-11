"""MIASTO R1 — osiedle bydgoskie: jedna paleta materiałów dla podglądu i dla gry (C# czyta paleta.json).

Każdy materiał: tex = tekstura z listy właściciela (Poly Haven, ZASADY 5.8) albo None (gładki), m = rozmiar kafla w metrach,
kol = barwa sRGB docelowa (średnia tekstury przemnożona do tej barwy), szorst, metal, brud = mapa zacieków (UV1),
nakl = naklejka RGBA na UV1 (graffiti, napisy), alfa = wycinanie (balustrada z prętów).
Kolory elewacji — pomiar ze zdjęć właściciela (mediany pól ściany), 32a przyciemnione na jego prośbę (23.11, 15:32).
"""
import json
import sys
from pathlib import Path

ST = "white_stucco_02"; BET = "brushed_concrete_04"


def tynk(kol, brud=None, nakl=None):
    return {"tex": ST, "m": 2.0, "kol": kol, "szorst": 1.0, "brud": brud, "nakl": nakl}


def tynk4(kol, brud=None, nakl=None):
    """Bloki 28–38 (25.11, właściciel: „kasza” — white_stucco_02 w kaflu 2 m daje ciemne ziarno): drobny tynk z miękkimi
    plamami (fetch_region.tynk_plamy: plastered_wall_05 × plamy painted_plaster_wall), jak gładki tynk na IMG_2124."""
    return {"tex": "tynk_plamy", "m": 2.0, "kol": kol, "szorst": 1.0, "brud": brud, "nakl": nakl}


P = {
    # wieżowce (kolory ze zdjęć: 32a IMG_1427/1624, 28a IMG szczyt od Leclerca, 30a w tle IMG_1427, 34a nad barem)
    "tynk_32a": tynk([208, 168, 104], "brud_32a_wejscie.png"), "szczyt_32a": tynk([200, 182, 136], "brud_32a_slepa.png"),
    "napis_32a": tynk([200, 182, 136], None, "napis_32a.png"), "graffiti_32a": tynk([214, 184, 104], None, "graffiti_32a.png"),
    "tynk_28a": tynk([172, 186, 160], "brud_32a_wejscie.png"), "szczyt_28a": tynk([178, 172, 152], "brud_32a_slepa.png"),
    "napis_28a": tynk([178, 172, 152], None, "napis_28a.png"),
    "tynk_30a": tynk([214, 182, 98], "brud_32a_wejscie.png"), "szczyt_30a": tynk([206, 186, 122], "brud_32a_slepa.png"),
    "napis_30a": tynk([206, 186, 122], None, "napis_30a.png"),
    "tynk_34a": tynk([202, 186, 150], "brud_32a_wejscie.png"), "szczyt_34a": tynk([214, 184, 110], "brud_32a_slepa.png"),
    "napis_34a": tynk([214, 184, 110], None, "napis_34a.png"),
    "opaska": tynk([198, 194, 184]), "tynk_zolty": tynk([214, 184, 104]),
    "cokol": {"tex": BET, "m": 1.5, "kol": [118, 123, 130], "szorst": 1.0},
    "cokol4": {"tex": BET, "m": 1.5, "kol": [128, 130, 132], "szorst": 1.0},
    "klatka4": tynk4([150, 132, 120]),
    "komin": tynk([150, 140, 130]),
    "beton_daszek": {"tex": BET, "m": 1.5, "kol": [170, 168, 160], "szorst": 1.0},
    "beton_schody": {"tex": BET, "m": 1.5, "kol": [150, 148, 142], "szorst": 1.0},
    "beton_balkon": {"tex": BET, "m": 1.5, "kol": [168, 164, 154], "szorst": 1.0},
    "plycina": {"tex": None, "kol": [158, 160, 158], "szorst": .55}, "listwa_braz": {"tex": None, "kol": [92, 62, 46], "szorst": .6},
    "pcv": {"tex": None, "kol": [236, 236, 232], "szorst": .35}, "parapet": {"tex": None, "kol": [150, 152, 154], "szorst": .4, "metal": .5},
    "obrobka": {"tex": None, "kol": [140, 142, 144], "szorst": .45, "metal": .5},
    "drzwi_czerwone": {"tex": None, "kol": [168, 28, 30], "szorst": .45}, "drzwi_braz": {"tex": None, "kol": [104, 66, 46], "szorst": .5},
    "drzwi_stal": {"tex": None, "kol": [90, 92, 95], "szorst": .5, "metal": .4},
    "szyba_drzwi": {"tex": None, "kol": [40, 46, 50], "szorst": .08, "metal": .2}, "szyba_piwnica": {"tex": None, "kol": [30, 32, 34], "szorst": .2},
    "stal": {"tex": None, "kol": [60, 62, 64], "szorst": .45, "metal": .7}, "kratka": {"tex": None, "kol": [25, 25, 25], "szorst": .8},
    "skrzynka_gaz": {"tex": None, "kol": [212, 172, 40], "szorst": .5}, "rura_gaz": {"tex": None, "kol": [212, 172, 40], "szorst": .5},
    "papa": {"tex": "bitumen", "m": 10.0, "kol": [62, 62, 64], "szorst": 1.0}, "lampa": {"tex": None, "kol": [240, 240, 236], "szorst": .4},
    "tabliczka": {"tex": None, "kol": [40, 70, 150], "szorst": .4}, "domofon": {"tex": None, "kol": [120, 122, 124], "szorst": .4, "metal": .4},
    "zwir": {"tex": "gravel_floor_02", "m": 2.0, "kol": [128, 124, 118], "szorst": 1.0},
    "stal_balustrada": {"tex": None, "kol": [62, 64, 66], "szorst": .45, "metal": .6},
    "balustrada_prety": {"tex": None, "kol": [58, 60, 62], "szorst": .45, "metal": .6, "alfa": "balustrada_prety.png"},
    "balustrada_blacha_zielona": {"tex": None, "kol": [52, 128, 74], "szorst": .5, "metal": .2},
    "balustrada_blacha_ciemna": {"tex": None, "kol": [38, 38, 40], "szorst": .5, "metal": .2},
    "balustrada_blacha_biala": {"tex": None, "kol": [222, 220, 212], "szorst": .5, "metal": .1},
    "balustrada_blacha_braz": {"tex": None, "kol": [118, 62, 46], "szorst": .5, "metal": .2},
    "kostka": {"tex": "concrete_pavers", "m": 1.0, "kol": [150, 146, 140], "szorst": 1.0},
    "kraweznik": {"tex": BET, "m": 1.5, "kol": [160, 158, 152], "szorst": 1.0},
    "asfalt": {"tex": "clean_asphalt", "m": 4.0, "kol": [92, 92, 94], "szorst": 1.0},
    "trawa_podglad": {"tex": None, "kol": [86, 112, 58], "szorst": 1.0},   # tylko tło podglądu (1,2 km), w grze horyzont
    # bar mleczny 34b (IMG_1631–1634), garaże (IMG_1418–1429, IMG_1632), pawilony przy głównej ulicy
    "tynk_bar": tynk([222, 196, 120], "brud_32a_wejscie.png"), "mural_zawisza": tynk([222, 196, 120], None, "mural_zawisza.png"),
    "tablica_bar": {"tex": None, "kol": [22, 22, 24], "szorst": .4, "nakl": "tablica_bar.png"},
    "okap_blacha": {"tex": None, "kol": [118, 122, 126], "szorst": .45, "metal": .5},
    "pilaster": tynk([226, 224, 216]), "garaz_a": tynk([214, 172, 142], "brud_32a_slepa.png"), "garaz_b": tynk([222, 204, 170], "brud_32a_slepa.png"),
    "brama_drewno_czerw": {"tex": "weathered_brown_planks", "m": 1.2, "kol": [128, 58, 44], "szorst": .9},
    "brama_drewno_braz": {"tex": "weathered_brown_planks", "m": 1.2, "kol": [104, 68, 46], "szorst": .9},
    "brama_uchylna": {"tex": "painted_metal_shutter", "m": 2.0, "kol": [112, 74, 50], "szorst": .8},
    "tynk_paw_a": tynk([232, 232, 228]), "tynk_paw_b": tynk([226, 214, 170]),
    "pas_pomarancz": {"tex": None, "kol": [222, 110, 40], "szorst": .5}, "pas_granat": {"tex": None, "kol": [36, 52, 110], "szorst": .5},
    # teren (OSM + zdjęcia)
    "asfalt_parking": {"tex": "clean_asphalt", "m": 4.0, "kol": [84, 84, 86], "szorst": 1.0},
    "linia_biala": {"tex": None, "kol": [232, 232, 228], "szorst": .6},
    "boisko": {"tex": BET, "m": 2.0, "kol": [150, 150, 148], "szorst": 1.0},
    "plac_zabaw": {"tex": None, "kol": [196, 170, 128], "szorst": 1.0},
    "stal_ocynk": {"tex": None, "kol": [178, 182, 186], "szorst": .4, "metal": .8},
    # wyposażenie ulic (wyposazenie.py: położenia z OSM, wygląd ze zdjęć właściciela)
    "sygnal_szary": {"tex": None, "kol": [120, 124, 128], "szorst": .5, "metal": .5}, "sygnal_czarny": {"tex": None, "kol": [24, 24, 26], "szorst": .5},
    "swiatlo_czerwone": {"tex": None, "kol": [150, 20, 16], "szorst": .2}, "swiatlo_zolte": {"tex": None, "kol": [120, 90, 20], "szorst": .2},
    "swiatlo_zielone": {"tex": None, "kol": [40, 200, 110], "szorst": .2},
    "wiata_rama": {"tex": None, "kol": [30, 40, 70], "szorst": .45, "metal": .5}, "szyba_wiata": {"tex": None, "kol": [150, 168, 174], "szorst": .05, "metal": .1, "przezr": .28},   # 25.11: prawdziwe szkło (przezroczyste)
    "szlaban_pomarancz": {"tex": None, "kol": [226, 112, 28], "szorst": .45}, "szlaban_czerwony": {"tex": None, "kol": [196, 30, 30], "szorst": .45},
    "szlaban_bialy": {"tex": None, "kol": [236, 236, 232], "szorst": .45},
    "beton_lawka": {"tex": BET, "m": 1.5, "kol": [160, 158, 152], "szorst": 1.0},
    "lawka_drewno": {"tex": "weathered_brown_planks", "m": 1.2, "kol": [128, 88, 58], "szorst": .8},
    "paczkomat": {"tex": None, "kol": [238, 238, 236], "szorst": .35, "metal": .3}, "paczkomat_bok": {"tex": None, "kol": [34, 36, 38], "szorst": .45, "metal": .3}, "paczkomat_szczelina": {"tex": None, "kol": [150, 152, 154], "szorst": .5}, "paczkomat_ekran": {"tex": None, "kol": [44, 52, 60], "szorst": .08, "metal": .3},
    "kontener_zielony": {"tex": None, "kol": [40, 110, 56], "szorst": .6}, "kontener_zolty": {"tex": None, "kol": [222, 186, 40], "szorst": .6},
    "kontener_niebieski": {"tex": None, "kol": [36, 76, 150], "szorst": .6},
    "hydrant": {"tex": None, "kol": [190, 30, 26], "szorst": .5, "metal": .3},
    "plot_rama": {"tex": None, "kol": [112, 50, 42], "szorst": .5, "metal": .4},
    "plot_prety": {"tex": None, "kol": [112, 50, 42], "szorst": .5, "metal": .4, "alfa": "plot_prety.png"},
    "zywoplot": {"tex": None, "wlasna": "zywoplot_lisc.png", "m": 1.0, "kol": [255, 255, 255], "szorst": .9},
    "zywoplot_brzeg": {"tex": None, "kol": [255, 255, 255], "szorst": .9, "alfa": "zywoplot_brzeg.png"},
    "zywoplot_galazki": {"tex": None, "kol": [255, 255, 255], "szorst": .85, "alfa": "zywoplot_galazki.png"},   # karty gałązek
    "latarnia_beton": {"tex": BET, "m": 1.5, "kol": [150, 150, 146], "szorst": 1.0},
    "latarnia_stal": {"tex": None, "kol": [70, 74, 78], "szorst": .45, "metal": .6},
    "oprawa": {"tex": None, "kol": [90, 94, 98], "szorst": .4, "metal": .5},
    # budynki z obrysu (ogolny.py) — kolory: zdjęcia właściciela IMG_1669–1677, lotnicze IMG_1664–1668; reszta ZAŁOŻENIE
    "szpital_bialy": tynk([226, 228, 226], "brud_32a_wejscie.png"), "szpital_szary": tynk([196, 198, 200], "brud_32a_wejscie.png"),
    "market_elewacja": {"tex": "exterior_wall_cladding_03", "m": 1.96, "kol": [210, 206, 198], "szorst": .8},
    "tynk_szary": tynk([196, 194, 186], "brud_32a_wejscie.png"), "tynk_kremowy": tynk([222, 210, 180], "brud_32a_wejscie.png"),
    "tynk_bialy": tynk([232, 230, 224], "brud_32a_wejscie.png"), "tynk_attyka": tynk([180, 178, 172]),
    # bloki przy Wyszyńskiego (IMG_1722–1726, 23.11): pola kolorów — żółty, łososiowy, szaroliliowy, jasnozielony; nadbudówki beż
    "wysz_zolty": tynk([212, 204, 140], "brud_32a_wejscie.png"), "wysz_losos": tynk([218, 166, 128], "brud_32a_wejscie.png"),
    "wysz_lawenda": tynk([180, 180, 198], "brud_32a_wejscie.png"), "wysz_ziel": tynk([190, 200, 140], "brud_32a_wejscie.png"),
    "wysz_bez": tynk([220, 200, 182], "brud_32a_slepa.png"), "wysz_pas": tynk([90, 120, 170]),
    "asfalt_czerwony": {"tex": "clean_asphalt", "m": 4.0, "kol": [150, 76, 70], "szorst": 1.0},
    # zdjęcia 23.11, 17:07–17:09: szkoła budowlana jasnozielona (IMG_1729–1735), market biały z niebieskim pasem (IMG_1730),
    # SOR biały z lądowiskiem (IMG_1727), przedszkole kremowe (IMG_1736–1737)
    "szkola_ziel": tynk([166, 192, 146], "brud_32a_wejscie.png"), "market_niebieski": {"tex": None, "kol": [196, 200, 204], "szorst": .45, "metal": .3},   # 25.11: bez niebieskiego (właściciel 15:41)
    "market_rama": {"tex": None, "kol": [190, 192, 194], "szorst": .5, "metal": .2}, "market_szklo": {"tex": None, "kol": [112, 126, 136], "szorst": .06, "metal": .55},
    "dach_ciemny": {"tex": "corrugated_iron_02", "m": 2.7, "kol": [70, 74, 80], "szorst": .8},
    "lamele": {"tex": None, "kol": [150, 155, 160], "szorst": .45, "metal": .6}, "szpital_panel": {"tex": "exterior_wall_cladding_03", "m": 1.96, "kol": [112, 116, 122], "szorst": .8},
    "szpital_krem": tynk([226, 216, 196], "brud_32a_wejscie.png"), "szpital_cegla": {"tex": "red_bricks_04", "m": 2.5, "kol": [160, 86, 62], "szorst": 1.0},
    "ladowisko_krzyz_tlo": {"tex": None, "kol": [190, 40, 36], "szorst": .8}, "ladowisko_krzyz": {"tex": None, "kol": [236, 236, 232], "szorst": .8},
    "pole_logo": {"tex": None, "kol": [236, 238, 240], "szorst": .4},
    "ladowisko_okrag": {"tex": None, "kol": [232, 196, 40], "szorst": .8},
    "ladowisko": {"tex": BET, "m": 2.0, "kol": [168, 170, 172], "szorst": 1.0}, "przedszkole": tynk([218, 204, 176], "brud_32a_wejscie.png"),
    "dachowka": {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [168, 70, 44], "szorst": .8},
    "palik": {"tex": "weathered_brown_planks", "m": 1.2, "kol": [150, 118, 84], "szorst": .9},
    "trawa": {"tex": "grass004", "m": 2.5, "kol": [86, 112, 58], "szorst": 1.0, "gra": "BraxRegionTrawa"},
}
# bloki czterokondygnacyjne: palety ze zdjęć (1 = blok 30 IMG_1611, 2 = blok 32 IMG_1605, 3 = blok przy garażach IMG_1420, 4 = blok 28 kremowy)
for k, (dol, a, b, sz) in {# 1 = blok 30 (o141, Street View 10.2025; przeliczone z cienia, cień = 0,63 — pas dołu z tego samego
                           # odcinka w słońcu na szczycie): szarobeżowy pas, beżowe pola jednolite, biały szczyt
                           1: ([200, 182, 166], [226, 208, 176], [224, 206, 174], [240, 237, 232]),
                           # 2 = blok 32 (o140, Street View 10.2025, przeliczone z cienia): łososiowo-szarobeżowy pas dołu, pola
                           # ochrowe i jasnobeżowe, biały szczyt (było: ciemny pas, żółty szczyt — zdjęcie IMG_1605 z daleka)
                           2: ([204, 184, 168], [238, 226, 200], [212, 180, 136], [238, 236, 232]),
                           # 3 = blok 34 (o133; front i szczyt w cieniu, barwy względem białego szczytu): pola jasnoochrowe
                           # jednolite do cokołu (bez ciemnego pasa), szczyt biały
                           3: ([234, 218, 170], [234, 218, 170], [232, 216, 168], [236, 236, 232]),
                           4: ([170, 160, 140], [226, 214, 186], [214, 200, 160], [222, 210, 180]),
                           # 5 = blok 38 (o18, o20, Street View 10.2025): jasnoszary tynk, pola prawie jednolite, miętowy cokół osobno
                           5: ([212, 208, 198], [216, 212, 202], [208, 204, 194], [214, 210, 200]),   # ciepła szarość (o19, o20)
                           # 6 = blok 36 (o22, Street View 10.2025): jasnoszary, dół (parter) beżowo-khaki, szczyt biały
                           # 30.11 (o134 z bliska): dół parteru żółty jak pasy stropów i klatek, szczyt biały
                           6: ([224, 206, 156], [214, 212, 206], [210, 208, 202], [238, 238, 234]),
                           # 1.12: Pestalozziego 8 i 8a (Street View 09.2025 p01, p13, p34, p35, p37): jasnoszary ciepły tynk
                           # jednolity, szczyt jaśniejszy; pasy klatek pomarańczowe osobno (klatka_pest)
                           7: ([206, 203, 194], [208, 205, 196], [206, 203, 194], [216, 214, 208]),
                           # 1.12: Pestalozziego 8b–8d i Wyszyńskiego 5 (p41, p42, p47–p50, p52, p55): ochra; dół parteru
                           # ciemniejszy, brązowawy (p49, p50)
                           8: ([198, 152, 98], [222, 188, 112], [220, 186, 110], [224, 192, 118])}.items():
    P["pas_dol_%d" % k] = tynk4(dol); P["pole_a_%d" % k] = tynk4(a, "brud_32a_wejscie.png"); P["pole_b_%d" % k] = tynk4(b, "brud_32a_wejscie.png")
    P["szczyt4_%d" % k] = tynk4(sz, "brud_32a_slepa.png")
P["cokol_mieta"] = tynk4([168, 214, 176])   # blok 38: miętowy cokół (o18, o20)
P["klatka_oliwka"] = tynk4([188, 180, 120])  # blok 38: pasy klatek (o19, o21; pomiar: oliwka/szary = .89/.86/.66)
P["garaz_szary"] = tynk([184, 186, 182], "brud_32a_slepa.png")   # garaże między 38 a 40 (o18, o20)
P["plac_beton"] = {"tex": BET, "m": 3.0, "kol": [178, 176, 168], "szorst": 1.0}   # plac przed garażami 34–36 (o22)
P["klatka_wrzos"] = tynk4([226, 200, 192])   # blok 34: pasy klatek bladoróżowe (o133; względem białego szczytu .97/.86/.84)
P["klatka_30"] = tynk4([203, 186, 173])     # blok 30: pasy klatek szarobeżowe (o141)
P["klatka_32"] = tynk4([176, 156, 148])     # blok 32: pasy klatek taupe (o140)
# 30.11 (właściciel: „każda jedna rzecz ma mieć swoją teksturę”): ogrodzenia przed klatkami 32–40 (o133–o141) — rama z blachy
# lakierowanej (jak plot_rama_ziel z listy LAKIER), pręty (alfa), siatka osłonowa z tkaniny, murek z betonu, płyty sześciokątne
P["plot_rama_szara"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [168, 170, 168], "szorst": .5, "metal": .4}
P["plot_rama_ciemnoziel"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [36, 74, 52], "szorst": .5, "metal": .4}   # o138 (blok 40)
P["plot_prety_ciemnoziel"] = {"tex": None, "kol": [36, 74, 52], "szorst": .5, "metal": .4, "alfa": "plot_prety.png"}
P["plot_prety_szare"] = {"tex": None, "kol": [168, 170, 168], "szorst": .5, "metal": .4, "alfa": "plot_prety.png"}
P["zamek_furtki"] = {"tex": "lakier_blacha", "m": .5, "kol": [60, 62, 64], "szorst": .4, "metal": .6}
P["brama_siatka"] = {"tex": "hessian_230", "m": .6, "kol": [44, 84, 74], "szorst": .9}
P["tablica_czerwona"] = {"tex": "lakier_blacha", "m": .5, "kol": [196, 40, 36], "szorst": .5, "metal": .2}
P["murek"] = {"tex": BET, "m": 1.5, "kol": [158, 156, 148], "szorst": 1.0}
P["barierka"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [150, 152, 150], "szorst": .5, "metal": .5}
P["plyty_szesc"] = {"tex": "hexagonal_concrete_paving", "m": 1.2, "kol": [150, 148, 142], "szorst": 1.0}
P["klatka_bez"] = tynk4([224, 206, 156])   # blok 36: pasy klatek żółte (o134; względem pól .. 1,05/.98/.77)
P["pas_zolty_36"] = tynk4([224, 206, 156])  # blok 36: poziome pasy na stropach (o134)
P["rowek_36"] = tynk4([196, 196, 192])      # blok 36: rowki białego szczytu (o134)
P["cokol_36"] = tynk4([186, 136, 104])      # blok 36: cokół ceglasty (o134)   # blok 36: pasy klatek (o22; klatka/góra = .91/.85/.73)
for nr, k in (("28", 4), ("30", 1), ("32", 2), ("34", 3), ("36", 6), ("38", 5)):
    P["napis_blok_" + nr] = tynk4(P["szczyt4_%d" % k]["kol"], None, "napis_blok_%s.png" % nr)
P["murek_cegla"] = {"tex": "red_bricks_04", "m": 1.2, "kol": [168, 94, 72], "szorst": .95}   # 1.12: murki ogródków bloku 8 (p34, p37)
P["willa_zolta"] = tynk([214, 188, 128])     # 1.12: wille Pestalozziego 19–25 (p31–p33)
P["willa_szara"] = tynk([170, 172, 172])     # 1.12: willa 27 (p29)
P["kamienica_krem"] = tynk([226, 212, 182])  # 1.12: narożnik na końcu Pestalozziego (p38, p39)
P["nowy_bez"] = tynk4([226, 206, 160])       # 1.12: Pestalozziego 16 (p25–p28)
P["nowy_szary"] = tynk4([176, 178, 178])
P["dachowka_grafit"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [74, 74, 78], "szorst": .8}
P["brama_uchylna_ziel"] = {"tex": "painted_metal_shutter", "m": 2.0, "kol": [46, 124, 82], "szorst": .7}   # 1.12: garaże przy 16 (p07–p09)
P["kamienica_oliwka"] = tynk([206, 202, 174])   # 1.12: narożnik na końcu Pestalozziego (p38, p39)
P["cegla_rozowa"] = {"tex": "red_bricks_04", "m": 1.2, "kol": [236, 186, 176], "szorst": .9}   # przybudówka narożnika (p38)
P["slup_ocynk"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [158, 160, 164], "szorst": .45, "metal": .6}   # lustro drogowe (p38)
P["lustro_rama"] = {"tex": None, "kol": [198, 40, 36], "szorst": .5}
P["lustro_szklo"] = {"tex": None, "kol": [200, 208, 214], "szorst": .05, "metal": 1.0}
P["hala_zolta"] = tynk4([226, 202, 136])
P["graffiti_wks"] = {"tex": None, "kol": [255, 255, 255], "szorst": .8, "alfa": "graffiti_wks.png"}   # 1.12: p55 — WKS na wieżowcu 7     # 1.12: hale po płd. stronie Zamenhofa (p16–p18, p43, p44)
P["plot_rama_czarna"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [34, 34, 36], "szorst": .5, "metal": .4}   # p43, p44: płot z prętów
P["plot_prety_czarne"] = {"tex": None, "kol": [34, 34, 36], "szorst": .5, "metal": .4, "alfa": "plot_prety.png"}
P["klatka_pest"] = tynk4([222, 148, 60])      # 1.12: pasy klatek Pestalozziego 8 / 8a — pomarańcz (p34, p35, p37)
P["klatka_ochra"] = tynk4([228, 196, 122])    # 1.12: klatki bloków ochrowych — odrobinę jaśniejsze od pól (p47, p52)
P["napis_pest8"] = tynk4(P["szczyt4_7"]["kol"], None, "napis_pest8.png")          # p01, p37: „PESTALOZZIEGO 8” na szczycie
# mural na płn. szczycie Wyszyńskiego 5: plik właściciela z 1.12 01:26 (paczka szyfrowana braxhorn-sklep-bydgoszcz-mural-wysz5-01);
# bez klucza mural z kodu (tekstury_32a.mural_wysz5, jawny Naklejki/napis_mural_wysz5.png)
P["napis_mural_wysz5"] = tynk4(P["szczyt4_8"]["kol"], None, "mural_wysz5.png")

# średnie barwy tekstur (sRGB średniej liniowej, pomiar plików 2K Poly Haven 23.11) — do przeliczenia barwy docelowej na _Color
SREDNIE = {"hexagonal_concrete_paving": [.672, .614, .53], "hessian_230": [.566, .483, .361], "white_stucco_02": [.683, .679, .666], "brushed_concrete_04": [.409, .368, .327], "concrete_pavers": [.409, .372, .328],
           "clean_asphalt": [.270, .274, .276], "weathered_brown_planks": [.380, .300, .232],
           "clay_roof_tiles_02": [.590, .323, .177],
           # 23.11 wieczorem (właściciel: „tekstury wszędzie, jak najbardziej realistycznie”) — pomiar plików 2K jak wyżej
           "bitumen": [.230, .214, .206], "gravel_floor_02": [.672, .656, .613], "painted_metal_shutter": [.502, .516, .527],
           "exterior_wall_cladding_03": [.678, .654, .607], "corrugated_iron_02": [.348, .345, .319], "red_bricks_04": [.386, .243, .145],
           "grass004": [.384, .431, .197], "herringbone_pavement_03": [.264, .232, .195], "red_brick_pavers": [.455, .250, .198],
           "playground_sand": [.485, .411, .276], "lakier_blacha": [.745, .745, .745], "blacha_rabek": [.747, .747, .747], "grey_tiles": [.432, .378, .287], "plyty_szare": [.80, .80, .80], "granite_tile": [.306, .307, .308], "granite_tile_04": [.443, .396, .339],
           "rectangular_paving": [.499, .424, .336], "sandstone_blocks_04": [.774, .647, .501], "plotno_parasol": [.847, .847, .847],
           # Stary Rynek 21:57 (lista właściciela, MATERIALY-WLASCICIELA): stare cegły, kamień, tynk z fakturą, dachówki, bruk
           "red_brick": [.557, .403, .315], "medieval_red_brick": [.509, .388, .312], "brick_wall_006": [.676, .456, .326],
           "brick_wall_02": [.636, .559, .463], "stacked_brick_wall": [.442, .273, .177], "whitewashed_brick": [.650, .601, .551],
           "castle_wall_varriation": [.535, .499, .417], "rustic_stone_wall": [.466, .401, .300], "stone_wall_04": [.436, .403, .371],
           "rock_wall_13": [.298, .259, .223], "tynk_kamienica": [.744, .744, .744], "tynk_plamy": [.744, .744, .744], "tynk_stary": [.714, .714, .714], "clay_roof_tiles_03": [.555, .334, .215],
           "ceramic_roof_01": [.557, .462, .322], "roof_tiles": [.675, .556, .430], "grey_roof_01": [.341, .336, .322],
           "stone_tiles_03": [.478, .427, .317], "granite_tile_03": [.39, .353, .319], "brick_pavement_02": [.312, .286, .255], "pavement_02": [.588, .502, .414],
           "dark_paneled_wood": [.163, .084, .069], "lacquered_cherry_wood": [.184, .110, .059]}


TINT_MAKS = 1.0


def tint(v):
    """_Color (sRGB) taki, że tekstura x _Color daje barwę docelową w przestrzeni liniowej (projekt Unity: Linear).
    9.12.2026 (właściciel: „U ciebie wszystko jest sztuczne jak zabawka… brak tekstur”): mnożnik nigdy nie rozjaśnia skanu.
    444 materiały miały _Color > 1 (biała banda 1,44, krawężnik 2,78): jasna połowa skanu wychodziła ponad 1 i ścinała się do
    gładkiej plamy — faktura znikała. Teraz każdy kanał jest co najwyżej 1,0: gdzie barwa docelowa jest jaśniejsza od skanu,
    zostaje własna barwa skanu (jak stare tynki wybrane przez właściciela 7.12 — „w swoim kolorze”), faktura zostaje cała.
    Jasne powierzchnie wymagają jasnego skanu (np. białe deski, biały beton), nie ciemnego rozjaśnianego."""
    if not v.get("tex"): return [round(c / 255, 4) for c in v["kol"]]
    a = SREDNIE[v["tex"]]
    return [round(min(TINT_MAKS, (c / 255) ** 2.2 / (s ** 2.2)) ** (1 / 2.2), 4) for c, s in zip(v["kol"], a)]


# 25.11 (zdjęcia właściciela IMG_2118/2122/2123/2127/2128): zielony płot z prętów przy bloku 32, wiaty śmietnikowe
# (rama ze stali, siatka, panele z nadrukiem liści, daszek z blachy), kontener brązowy 1100 l, blokady parkingowe
P["plot_rama_ziel"] = {"tex": None, "kol": [96, 176, 64], "szorst": .5, "metal": .3}
P["plot_prety_ziel"] = {"tex": None, "kol": [96, 176, 64], "szorst": .5, "metal": .3, "alfa": "plot_prety.png"}
P["wiata_smiec_rama"] = {"tex": None, "kol": [62, 66, 68], "szorst": .5, "metal": .5}
P["wiata_smiec_siatka"] = {"tex": None, "kol": [52, 56, 58], "szorst": .5, "metal": .5, "alfa": "plot_prety.png"}
P["wiata_smiec_panel"] = {"tex": None, "kol": [150, 170, 132], "szorst": .7}
P["wiata_smiec_dach"] = {"tex": "painted_metal_shutter", "m": 1.2, "kol": [70, 74, 78], "szorst": .6}
P["kontener_braz"] = {"tex": None, "kol": [104, 66, 40], "szorst": .6}
P["kiosk_granat"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [40, 48, 70], "szorst": .6}
P["kiosk_listwa"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [214, 130, 56], "szorst": .6}
P["roleta_biala"] = {"tex": "painted_metal_shutter", "m": 1.0, "kol": [226, 226, 222], "szorst": .6}
P["przyczepa_zolta"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 222, 120], "szorst": .6}
P["pas_czarny"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [28, 28, 30], "szorst": .6}
P["kontener_czarny"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [36, 38, 42], "szorst": .6}
P["drewno_pawilon"] = {"tex": "weathered_brown_planks", "m": 1.2, "kol": [176, 128, 78], "szorst": .8}
P["paleta_drewno"] = {"tex": "weathered_brown_planks", "m": 1.2, "kol": [96, 74, 56], "szorst": .9}
P["zarowka"] = {"tex": None, "kol": [255, 236, 190], "szorst": .3, "emisja": 1.5}
P["szyld_bar"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 236, 232], "szorst": .5, "nakl": "szyld_bar.png"}
P["szyld_kebab"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [40, 40, 44], "szorst": .5, "nakl": "szyld_kebab.png"}
P["szyld_kawa"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [30, 30, 32], "szorst": .5, "nakl": "szyld_kawa.png"}
P["plot_blacha_czarna"] = {"tex": "painted_metal_shutter", "m": 1.0, "kol": [40, 42, 46], "szorst": .6}
P["bluszcz"] = {"tex": None, "kol": [255, 255, 255], "szorst": .9, "alfa": "zywoplot_galazki.png"}
P["balustrada_biala"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 236, 232], "szorst": .6}
# 25.11 budynek 38B (IMG_2152/2153): szara elewacja, jaśniejsze żebra, ciemne ramy i balustrada, słup ogłoszeniowy
P["p38_elewacja"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [130, 134, 139], "szorst": 1.0}   # 30.11: ciemniejszy szary jak na IMG_2152
P["p38_zebro"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [170, 173, 177], "szorst": 1.0}
P["p38_sufit"] = {"tex": None, "kol": [190, 190, 186], "szorst": .9}
P["p38_slup"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [140, 144, 148], "szorst": 1.0}
P["rama_ciemna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [52, 54, 58], "szorst": .6}
P["balustrada_panel"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [70, 76, 80], "szorst": .6}
P["pas_sklep"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [12, 46, 14], "szorst": .6}
P["p38_szyld_tlo"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [24, 24, 26], "szorst": .6}
P["slup_ogloszen"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [200, 180, 150], "szorst": .8}
P["napis_38b"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 154, 158], "szorst": .9, "nakl": "napis_38b.png"}
P["szyld_sklep"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [30, 120, 50], "szorst": .6, "nakl": "szyld_sklep.png"}
P["szyld_sushi"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [24, 24, 26], "szorst": .6, "nakl": "szyld_sushi.png"}
# 25.11 20:09–20:11 (właściciel): szyldy z jego plików — paczka szyfrowana braxhorn-sklep-bydgoszcz-szyldy-01 (nie w gicie jawnie)
P["szyld_zabka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [10, 40, 10], "szorst": .5, "nakl": "szyld_zabka.png", "prywatny": True}
P["szyld_market"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [235, 236, 240], "szorst": .5, "nakl": "szyld_market.png", "prywatny": True}
P["litery_kebab"] = {"tex": None, "kol": [244, 244, 240], "szorst": .5, "alfa": "litery_kebab.png"}
P["kontener_odziez"] = {"tex": None, "kol": [206, 194, 160], "szorst": .6}
P["kontener_odziez_klapa"] = {"tex": None, "kol": [70, 66, 56], "szorst": .6}
P["blokada_parking"] = {"tex": None, "kol": [180, 182, 184], "szorst": .4, "metal": .6}
P["tablica_biala"] = {"tex": None, "kol": [236, 236, 232], "szorst": .5}

# 23.11, 17:58 właściciel: „dosłownie wszystko ma mieć tekstury premium”. Malowana blacha, stal, PCV, farba na jezdni,
# drzwi i drobne wyposażenie dostają skan lakierowanej blachy (blue_metal_plate z Poly Haven odbarwiony do szarości —
# lakier_blacha: ta sama faktura, nierówności i normalne, barwę daje kol). Bez tekstury zostaje tylko szkło (gładkie,
# odbija niebo — tak jak prawdziwe) i świecące soczewki lamp/sygnalizatorów.
LAKIER = ["plycina", "listwa_braz", "pcv", "parapet", "obrobka", "drzwi_czerwone", "drzwi_braz", "drzwi_stal", "stal", "kratka",
          "skrzynka_gaz", "rura_gaz", "tabliczka", "domofon", "stal_balustrada", "balustrada_blacha_zielona", "balustrada_blacha_ciemna",
          "balustrada_blacha_biala", "balustrada_blacha_braz", "okap_blacha", "pas_pomarancz", "pas_granat", "linia_biala",
          "stal_ocynk", "sygnal_szary", "sygnal_czarny", "wiata_rama", "szlaban_pomarancz", "szlaban_czerwony", "szlaban_bialy",
          "paczkomat", "kontener_zielony", "kontener_zolty", "kontener_niebieski", "hydrant", "plot_rama", "latarnia_stal", "oprawa",
          "market_niebieski", "market_rama", "lamele", "plot_rama_ziel", "wiata_smiec_rama", "kontener_braz", "blokada_parking", "kontener_odziez", "kontener_odziez_klapa", "paczkomat_bok", "tablica_biala", "ladowisko_krzyz_tlo", "ladowisko_krzyz", "ladowisko_okrag", "pole_logo"]
for _k in LAKIER:
    if _k in P and not P[_k].get("tex"):
        P[_k] = dict(P[_k], tex="lakier_blacha", m=2.5, szorst=max(.6, P[_k].get("szorst", .6)))
# budki z jedzeniem przed marketem (budki.py) — lakierowana blacha, szyldy z naklejką
for _k, _c in (("kiosk_bialy", [232, 230, 224]), ("kiosk_dach", [70, 72, 76]), ("kiosk_wnetrze", [52, 50, 48]), ("kiosk_blat", [180, 182, 184]),
               ("markiza", [196, 40, 36]), ("przyczepa_biala", [236, 236, 232]), ("przyczepa_czerwona", [190, 34, 30]), ("opona", [26, 26, 28]),
               ("slupek_zolty", [226, 188, 30]), ("kontener_zolty", [232, 206, 84]), ("kontener_zolty_rel", [214, 196, 96]),
               ("markiza_pasy", [226, 222, 214]), ("slupek_bialy", [236, 236, 232]), ("slupek_czerwony", [196, 30, 30])):
    P[_k] = {"tex": "lakier_blacha", "m": 2.5, "kol": _c, "szorst": .6}
P["szyld_bosna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 196, 40], "szorst": .6, "nakl": "szyld_bosna.png"}
P["szyld_burger"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [28, 28, 30], "szorst": .6, "nakl": "szyld_burger.png"}
P["szyld_zapiekanki"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [196, 40, 34], "szorst": .6, "nakl": "szyld_zapiekanki.png"}
# przystanki (24.11 00:50): nazwy z OSM (publiczne nazwy przystanków, nie marki), ostatnia = ogólna
PRZYSTANKI = ["Skłodowskiej-Curie / Jurasza", "Rondo Skrzetuskie", "Rondo Fordońskie", "Wyszyńskiego / Powstańców Wielkopolskich", "PRZYSTANEK"]
for _k in range(len(PRZYSTANKI)):
    P["tabl_przyst_%d" % _k] = {"tex": "lakier_blacha", "m": 2.5, "kol": [24, 44, 96], "szorst": .6, "nakl": "tabl_przyst_%d.png" % _k}
P["znak_d15"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [0, 88, 168], "szorst": .5, "nakl": "znak_d15.png"}
P["rozklad"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [244, 242, 236], "szorst": .6, "nakl": "rozklad.png"}
P["menu_bosna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [26, 28, 28], "szorst": .7, "nakl": "menu_bosna.png"}   # tablica busa z bosną
P["szyld_lody"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 44, 46], "szorst": .6, "nakl": "szyld_lody.png"}
P["deska"] = {"tex": "weathered_brown_planks", "m": 2.0, "kol": [120, 96, 72], "szorst": 1.0}
P["trawa_ozdobna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [200, 184, 140], "szorst": 1.0}
# 25.11: budka z burgerami — kontener z blachy falistej, rama, stal nierdzewna, jasne wnętrze, tablice menu
P["kontener_falisty"] = {"tex": "corrugated_iron_02", "m": 1.2, "kol": [226, 188, 44], "szorst": .55}
P["kontener_rama"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [200, 168, 36], "szorst": .6}
P["stal_nierdzewna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [196, 198, 200], "szorst": .3}
P["kiosk_wnetrze_jasne"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [228, 226, 220], "szorst": .5}
P["tablica_menu"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [34, 34, 36], "szorst": .5}
P["napis_sor"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [116, 120, 126], "szorst": .5, "nakl": "napis_sor.png"}   # 25.11: nazwa szpitala na panelu SOR
P["market_elewacja"] = {"tex": "plyty_szare", "m": 4.4, "kol": [226, 226, 222], "szorst": 1.0}   # 25.11: biała jak na Street View   # kwadratowe płyty ~1,1 m (zdjęcia 18:47)
P["slup_grafit"] = {"tex": "granite_tile", "m": 2.3, "kol": [72, 74, 76], "szorst": .35}   # 20:34: słupy podcienia — polerowany ciemny granit (płyty z fugami)
P["posadzka"] = {"tex": BET, "m": 2.0, "kol": [168, 166, 160], "szorst": .8}
P["pas_zielony"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [40, 120, 70], "szorst": .6}
P["pas_niebieski_szyld"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [28, 66, 150], "szorst": .6}   # m07: niebieski pas szyldu na wschodnim końcu marketu
for _k in range(1, 5):
    P["baner_%d" % _k] = {"tex": "lakier_blacha", "m": 2.5, "kol": [30, 70, 150], "szorst": .7, "nakl": "baner_%d.png" % _k}
# 25.11 20:29–20:30 (właściciel: „tyle zdjęć tego marketu… wejście, gdzie jest… wszystkie szczegóły?”, m02/m21/m22/m25):
# front marketu — beżowe płyty, parter z oklejonymi witrynami i plakatami, banery w pasie nad parterem (2:1, po jednym na
# przęsło), numer „26”, niebieski bankomat, czerwona skrzynka, znak P, biała wieża
P["market_plytki"] = {"tex": "plyty_szare", "m": 4.4, "kol": [236, 216, 180], "szorst": .9}       # m21/m25: beżowe płyty frontu
P["market_bialy"] = {"tex": None, "kol": [238, 238, 235], "szorst": .45}                           # biała wieża, ściana przy drzwiach
P["market_parter"] = tynk4([226, 212, 188])                                                       # m21: kremowa ściana parteru w przęsłach
P["market_rama_dach"] = {"tex": "brushed_concrete_04", "m": 1.5, "kol": [122, 126, 132], "szorst": 1.0}   # m21/IMG_2192: szara rama nad dachem
P["wozek_siatka"] = {"tex": None, "kol": [186, 190, 194], "szorst": .4, "metal": .6, "alfa": "plot_prety.png"}
P["wozek_raczka"] = {"tex": None, "kol": [28, 60, 140], "szorst": .5}
# przeszklenie nad wejściem (białe poziome lamele, słupki, okno bez lameli) i pas małych kwater przy wieży — w teksturze
# 25.11 20:31–20:42 / 30.11 (IMG_2192/2193 z 10.2025): budki przy Skłodowskiej — fronty w teksturach (bez cienkich pasków z brył)
P["burger_e"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 222, 120], "szorst": .6, "nakl": "burger_e.png"}
P["burger_w"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 222, 120], "szorst": .6, "nakl": "burger_w.png"}
P["cito_front"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 110, 64], "szorst": .15, "nakl": "cito_front.png"}
P["litery_kawa"] = {"tex": None, "kol": [244, 244, 240], "szorst": .5, "alfa": "litery_kawa.png"}
P["drewno_sosna"] = {"tex": "weathered_brown_planks", "m": 1.2, "kol": [214, 168, 106], "szorst": .8}   # jasna sosna kawiarni (zdjęcia 20:33)
P["zywoplot_donica"] = {"tex": None, "kol": [62, 104, 50], "szorst": .95}
# 8.12 (właściciel 02:44: „market… lepiej wyglądać… tekstury są zjebane, trzeba to wymienić”): elewacja marketu ze skanów
# Poly Haven zamiast pochodnej plyty_szare i gładkiej bieli — płyty elewacyjne z fugami (exterior_wall_cladding_03, kafel 2,5 m,
# odcień ≤ ×1,2 średniej skanu), parter w przęsłach z tynku white_rough_plaster (stary, chropowaty, jak w mieście)
_CLAD = [.677, .654, .607]
for _k, _c in (("market_elewacja", [206, 202, 192]), ("market_plytki", [214, 196, 166]), ("market_bialy", [212, 210, 204])):
    P[_k] = {"tex": "exterior_wall_cladding_03", "m": 2.5, "kol": [min(c_, round(255 * a_ * 1.2)) for c_, a_ in zip(_c, _CLAD)], "szorst": .8}
SREDNIE["exterior_wall_cladding_03"] = _CLAD
P["market_parter"] = {"tex": "white_rough_plaster", "m": 2.5, "kol": [196, 186, 168], "szorst": .95}
P["market_lamele"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 176, 200], "szorst": .2, "nakl": "market_lamele.png"}
P["market_pas_szkla"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 176, 200], "szorst": .2, "nakl": "market_pas_szkla.png"}
for _k, _c in ((1, [22, 24, 30]), (2, [226, 232, 228]), (3, [244, 244, 240]), (4, [24, 70, 160]), (5, [24, 70, 160])):
    P["baner_f%d" % _k] = {"tex": "lakier_blacha", "m": 2.5, "kol": _c, "szorst": .7, "nakl": "baner_f%d.png" % _k}
for _k, _c in ((1, [214, 40, 36]), (2, [240, 120, 30]), (3, [250, 200, 40])):
    P["plakat_%d" % _k] = {"tex": "lakier_blacha", "m": 2.5, "kol": _c, "szorst": .5, "nakl": "plakat_%d.png" % _k}
P["numer_26"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [244, 244, 240], "szorst": .5, "nakl": "numer_26.png"}
P["znak_p"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [0, 88, 168], "szorst": .5, "nakl": "znak_p.png"}
P["bankomat"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [22, 70, 150], "szorst": .35}
P["bankomat_ekran"] = {"tex": None, "kol": [24, 34, 44], "szorst": .08, "metal": .2}
P["skrzynka_czerwona"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [196, 32, 36], "szorst": .45}
# Stary Rynek (rynek_bdg/rynek.py): tynki kamienic wg zdjęć właściciela (zdjecia/stare_miasto 01–13), płyty Rynku, nabrzeża Brdy
# 21:56–21:59 właściciel: „nie wyglądają, jakby miały teksturę” → tynk z wyraźną fakturą (plastered_wall_05 z listy,
# odbarwiony jak lakier_blacha — barwę daje paleta), parter z kamienia z listy (rustic_stone_wall) w odcieniu tynku.
for _k, _c in (("k_zolty", [222, 196, 120]), ("k_krem", [232, 220, 190]), ("k_szaroniebieski", [170, 182, 190]), ("k_rozowy", [222, 172, 160]),
               ("k_bialy", [236, 232, 222]), ("k_ochra", [206, 168, 104]), ("k_zielony", [188, 202, 168]), ("k_terakota", [196, 128, 96]),
               ("k_kremowy2", [226, 206, 160]), ("k_jasnozolty", [228, 212, 150]), ("k_losos", [226, 194, 180]), ("k_niebieskoszary", [176, 186, 194])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}   # 24.11: faktura + miękkie plamy (fetch_region.tynk_plamy)
    P["kb" + _k[1:]] = {"tex": "rustic_stone_wall", "m": 1.52, "kol": [int((c + s_ * 255) / 2 * .92) for c, s_ in zip(_c, [.466, .401, .300])], "szorst": .95}
# 7.12 (właściciel: „Długa ci została… od chuja roboty”): DŁUGA 1:1 — tynki kamienic odczytane ze zdjęć IMG_3056–3065 (V 2025),
# odcienie z mediany lica w świetle rozproszonym, wyrównane do jasności tynku (rynek.DLUGA)
for _k, _c in (("dl_33", [192, 190, 186]), ("dl_35", [234, 233, 230]), ("dl_37", [228, 224, 212]), ("dl_39", [224, 220, 192]),
               ("dl_41", [232, 212, 150]), ("dl_43", [222, 150, 112]), ("dl_45", [228, 218, 190]), ("dl_47", [232, 224, 200]),
               ("dl_49", [226, 210, 196]), ("dl_51", [208, 198, 186]), ("dl_53", [200, 222, 204]), ("dl_55", [222, 200, 186]),
               ("dl_52", [214, 218, 220]), ("dl_54", [196, 206, 214]), ("dl_56", [232, 214, 196]),
               ("dl_58", [176, 182, 160]), ("dl_60", [190, 186, 140]), ("dl_62", [230, 214, 180]), ("dl_52_parter", [150, 156, 162]),
               ("dl_58_parter", [128, 140, 104]), ("dl_43_cokol", [96, 62, 56])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}   # 7.12: Długa 1:1 (IMG_3056–3089)
P["dl_35_parter"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [50, 52, 56], "szorst": .5}       # Długa 35: grafitowy parter lokalu
P["dl_37_parter"] = {"tex": "rustic_stone_wall", "m": 1.52, "kol": [212, 208, 200], "szorst": .95}   # Długa 37: jasny boniowany parter
P["dl_47_parter"] = {"tex": "rustic_stone_wall", "m": 1.52, "kol": [222, 214, 198], "szorst": .95}   # Długa 47: jasne boniowanie
for _k, _c in (("dl_45_parter", [92, 94, 98]), ("dl_53_parter", [70, 62, 56]), ("dl_55_parter", [80, 74, 70]),
               ("dl_54_parter", [46, 56, 50]), ("dl_56_parter", [128, 64, 56]), ("dl_62_parter", [96, 98, 102])):
    P[_k] = {"tex": "granite_tile", "m": 2.3, "kol": _c, "szorst": .4}   # 7.12: polerowany granit parterów Długiej
for _k, _c in (("dl_64", [224, 196, 172]), ("dl_66", [228, 220, 200]), ("dl_68", [150, 142, 134]), ("dl_70", [228, 228, 224]),
               ("dl_72", [232, 220, 196]), ("dl_74", [232, 222, 200]), ("dl_76", [222, 176, 72]), ("dl_p15", [236, 236, 232]),
               ("dl_p15_r", [214, 178, 170])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}   # 7.12: wschodni koniec Długiej (IMG_3090–3104)
for _k, _c in (("dl_68_parter", [110, 110, 112]), ("dl_72_parter", [88, 90, 94])):
    P[_k] = {"tex": "granite_tile", "m": 2.3, "kol": _c, "szorst": .4}
P["dl_64_parter"] = {"tex": "granite_tile_04", "m": 2.4, "kol": [214, 200, 176], "szorst": .8}       # Długa 64: trawertynowy parter
P["dl_74_cokol"] = {"tex": "red_bricks_04", "m": 1.2, "kol": [150, 78, 60], "szorst": .95}         # Długa 74: ceglany cokół
P["dl_57"] = {"tex": "whitewashed_brick", "m": 2.0, "kol": [228, 220, 204], "szorst": .9}          # nowy blok z jasnej cegły (IMG_3090, 3094)
P["rk_cokol"] = {"tex": "rustic_stone_wall", "m": 1.52, "kol": [round(c * 255) for c in SREDNIE["rustic_stone_wall"]], "szorst": .9}   # 7.12 (właściciel 21:11: „fundamenty od dołu z kostki, płytki”): cokół kamienic z ciosów
for _k, _c in (("dl_31", [238, 236, 230]), ("dl_32", [224, 210, 188]), ("dl_34", [184, 196, 118]), ("dl_36", [234, 230, 220]),
               ("dl_38", [236, 232, 222]), ("dl_40", [200, 112, 88]), ("dl_42", [168, 140, 118]), ("dl_32_parter", [110, 76, 58]),
               ("dl_36_parter", [120, 44, 38])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}   # 7.12: Długa przy Batorego i Przesmyku (IMG_3050–3055)
P["dl_34_cokol"] = {"tex": "granite_tile", "m": 2.3, "kol": [40, 40, 44], "szorst": .4}            # Długa 34: czarny granitowy cokół
# stare cegły z listy właściciela — każda w swojej barwie (kol = średnia skanu), kilka odmian, żeby nie było jednej
for _k, (_t, _m) in {"c_czerwona": ("red_brick", 1.4), "c_sredniowieczna": ("medieval_red_brick", 2.0), "c_ceglasta": ("brick_wall_006", 3.0),
                     "c_mieszana": ("brick_wall_02", 2.0), "c_stara": ("stacked_brick_wall", 1.73), "c_bielona": ("whitewashed_brick", 2.0)}.items():
    P[_k] = {"tex": _t, "m": _m, "kol": [round(c * 255) for c in SREDNIE[_t]], "szorst": .95}
# elewacje kamienne z listy (21:58 „taki kamień na elewację w kolorze”, 21:59 „gdzieniegdzie”): naturalne i barwione
for _k, (_t, _m, _c) in {"s_piaskowiec": ("rustic_stone_wall", 1.52, None), "s_szary": ("stone_wall_04", 1.7, None),
                         "s_zamkowy": ("castle_wall_varriation", 2.0, None), "s_grafit": ("rock_wall_13", 2.0, None),
                         "s_ochra": ("stone_wall_04", 1.7, [176, 150, 108]), "s_rozowy": ("rustic_stone_wall", 1.52, [184, 140, 120])}.items():
    P[_k] = {"tex": _t, "m": _m, "kol": _c or [round(c * 255) for c in SREDNIE[_t]], "szorst": .95}
# dachy z listy: trzy dachówki i łupek
P["dachowka_03"] = {"tex": "clay_roof_tiles_03", "m": 2.6, "kol": [146, 86, 58], "szorst": .85}
P["dachowka_ceram"] = {"tex": "ceramic_roof_01", "m": 3.5, "kol": [150, 96, 66], "szorst": .85}
P["dachowka_karpiowka"] = {"tex": "roof_tiles", "m": 2.0, "kol": [158, 94, 66], "szorst": .85}
P["lupek"] = {"tex": "grey_roof_01", "m": 8.0, "kol": [82, 84, 86], "szorst": .8}
# 9.12, 14:17 (właściciel na arkuszu Podwala 15: „Zwróć uwagę na drogi!!!”): jezdnie Starówki to szara kostka granitowa
# ok. 10 cm w rzędach (IMG_3098, 3103: średnio 110/110/115 w słońcu), nie drobna brązowa kostka brick_pavement_02
P["bruk"] = {"tex": "cobblestone_pavement", "m": 1.7, "kol": [102, 100, 94], "szorst": 1.0}
# 9.12, 17:09 (IMG_3103/3104): nowy biały budynek przy pl. Kościeleckich (pl_koscieleckich.py)
P["k3_tynk"] = {"tex": "white_stucco", "m": 3.0, "kol": [214, 212, 206], "szorst": .9}                # gładki biały tynk (ślepa ściana od parkingu)
P["k3_kamien"] = {"tex": "long_white_tiles", "m": 1.6, "kol": [204, 198, 184], "szorst": .7}         # jasny kamień elewacji od placu
P["k3_grafit"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [54, 57, 60], "szorst": .45}               # grafitowe płyty cofniętego piętra
P["k3_rama"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [40, 42, 44], "szorst": .45}                 # ramy okien
# 9.12 (IMG_3103/3104): słup ze znakami przy narożniku Podwala 15 — czerwony otok B-21, środek z naklejką, D-3, tabliczka
P["znak_otok"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [200, 30, 36], "szorst": .45}
P["znak_b21"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [244, 244, 240], "szorst": .45, "nakl": "znak_b21.png"}
P["znak_d3"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [0, 88, 168], "szorst": .45, "nakl": "znak_d3.png"}
P["znak_tabl"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [244, 244, 240], "szorst": .45, "nakl": "znak_tabl_rower.png"}
P["znak_tyl"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 152, 154], "szorst": .5}
P["dl_chodnik"] = {"tex": "concrete_pavement", "m": 2.0, "kol": [124, 118, 108], "szorst": .95}   # 9.12 16:00: chodniki Długiej — jasnoszare prostokątne płytki (IMG_3103)
P["dl_plyty"] = {"tex": "large_floor_tiles_02", "m": 2.4, "kol": [176, 176, 174], "szorst": .85}   # 9.12: płyty deptaka Długiej przy domach (IMG_3098: chłodna szarość)               # ulice Starówki i jezdnia mostu
# 9.12 (Długa, IMG_3101: drobna kostka granitowa w rzędach, szara z rudymi kamieniami, wąskie spoiny): zamiast stone_tiles_03
# (duże jasne kostki z omszałymi spoinami — w podglądzie kremowe kafle) skan kostki rzędowej jak jezdnia Rynku, w swojej barwie
# skrzyżowanie Focha × Gdańska × Jagiellońska (22:02, zdjęcia IMG_1983–1992): jasny kamień okładziny, piaskowy tynk Focha 2,
# brązowa miedź hełmu kościoła, szyld klubu w podcieniach
P["s_jasny"] = {"tex": "granite_tile_04", "m": 2.4, "kol": [178, 174, 164], "szorst": .85}          # okładzina z ciosów (Jagiellońska 2)
P["k_piaskowy"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [178, 166, 142], "szorst": 1.0}
P["kb_piaskowy"] = {"tex": "granite_tile_04", "m": 2.4, "kol": [158, 146, 122], "szorst": .9}       # ciosy podcieni Focha 2
P["miedz_braz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [104, 80, 62], "szorst": .55}
P["szyld_klub"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [24, 22, 26], "szorst": .6, "nakl": "szyld_klub.png"}
P["most_kostka"] = {"tex": "stone_tiles_03", "m": .95, "kol": [138, 134, 128], "szorst": 1.0}                   # jezdnia mostu: drobna kostka granitowa
P["zeliwo_most"] = {"tex": "lakier_blacha", "m": 2.0, "kol": [44, 50, 48], "szorst": .55, "metal": .45}             # Most Staromiejski: żeliwo
P["most_kamien"] = {"tex": "granite_tile", "m": 1.6, "kol": [206, 200, 188], "szorst": .7}                       # cokoły, krawężnik balustrady
P["most_odwodnienie"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [104, 66, 46], "szorst": .75, "metal": .3}      # odwodnienie liniowe (rdza)
P["mo_tablica_brazowa"] = {"tex": "lakier_blacha", "m": 2.0, "kol": [70, 52, 36], "szorst": .45, "metal": .5}      # tablica na cokole
P["balustrada_most"] = {"tex": None, "kol": [30, 32, 32], "szorst": .5, "metal": .5, "alfa": "balustrada_most.png"}
P["beton_most"] = {"tex": "brushed_concrete_04", "m": 2.0, "kol": [184, 182, 176], "szorst": .9}       # belka mostu (m28)
P["beton_opera"] = {"tex": "white_stucco_02", "m": 3.0, "kol": [212, 211, 205], "szorst": .85}     # Opera Nova: jasnoszary beton kręgów, żebra, wieża (m44–m45)
P["alu_fasada"] = {"tex": "lakier_blacha", "m": 2.0, "kol": [176, 178, 180], "szorst": .4, "metal": .5}      # IV krąg Opery: aluminiowe elementy fasady
P["witraz"] = {"tex": None, "kol": [46, 52, 58], "szorst": .15, "metal": .3}                         # szkło okien kościoła (ciemne, odbija niebo)
P["kadlub"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [18, 18, 20], "szorst": .88}                 # barka: kadłub stalowy
P["kadlub_pas"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 32, 28], "szorst": .6}
P["kabina_biala"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [226, 224, 216], "szorst": .6}
# 2.12 (IMG_2949, 2953–2957, 3110–3117): barka Lemara z napisem BYDGOSZCZ przy nabrzeżu Spichlernej
# 2.12 (IMG_2957–3043): pierzeja Starego Portu (stary_port.py)
P["sp_krem3"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [236, 222, 184], "szorst": .85}          # Stary Port 3: krem
P["sp_parter3"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [226, 208, 166], "szorst": .85}        # boniowany parter
P["sp_krem7"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [240, 232, 206], "szorst": .85}          # Stary Port 7: jasny krem
P["sp_parter7"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [228, 216, 186], "szorst": .85}
P["sp_apart"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [228, 230, 230], "szorst": .85}          # Pocztowa 1: biało-szara
P["sp_apart_parter"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [214, 216, 216], "szorst": .85}
P["sp_gzyms"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [246, 242, 232], "szorst": .8}           # gzymsy, opaski
P["sp_kwiaty"] = {"tex": "hessian_230", "m": .5, "kol": [222, 168, 186], "szorst": .9}              # łuk z kwiatów restauracji
P["sp_cegla_poczta"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [188, 92, 64], "szorst": .85}
P["sp_glazura"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [66, 76, 70], "szorst": .45}            # Poczta: zielonoszara glazura pasów
P["sp_dach_ciemny"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [92, 54, 44], "szorst": .8}  # daszki lukarn, hełm wieżyczki      # Poczta: czerwona cegła
P["sp_cegla_ciemna"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [66, 44, 40], "szorst": .85}        # wzory z zendrówki
P["sp_granit"] = {"tex": "granite_tile_03", "m": 1.0, "kol": [150, 146, 140], "szorst": .8}         # cokół Poczty
P["sp_dach_poczta"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [196, 98, 66], "szorst": .8}
P["sp_dach_kamienica"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [160, 92, 70], "szorst": .8}
P["sp_zegar"] = {"tex": None, "kol": [236, 232, 220], "szorst": .5}
P["sp_cegla_spichrz"] = {"tex": "red_brick", "m": 1.4, "kol": [170, 88, 66], "szorst": .95}         # spichrz 13: cegła w murze pruskim
P["sp_okiennica"] = {"tex": "lacquered_cherry_wood", "m": 1.0, "kol": [30, 28, 28], "szorst": .7}
P["sp_dach"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [176, 88, 60], "szorst": .8}
P["sp_scoria"] = {"tex": "stacked_brick_wall", "m": 1.2, "kol": [96, 94, 92], "szorst": .9}         # Stary Port 15: ciemnoszara cegła
P["sp_scoria_jasna"] = {"tex": "stacked_brick_wall", "m": 1.2, "kol": [134, 132, 128], "szorst": .9}
P["sp_czarne_szklo"] = {"tex": None, "kol": [26, 30, 34], "szorst": .06, "metal": .55}
P["sp_szary17"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [214, 216, 210], "szorst": .85}
P["sp_ziel19"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [200, 210, 180], "szorst": .85}
P["sp_cegla19"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [206, 118, 98], "szorst": .9}        # Stary Port 19: różowawa cegła (IMG_2998)
P["sp_cegla19_ciemna"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [176, 90, 74], "szorst": .9}
P["sp_grafit"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [88, 90, 94], "szorst": .5}
P["sp_cegla_hotel"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [190, 84, 52], "szorst": .85}
P["sp_szklo_hotel"] = {"tex": None, "kol": [44, 86, 150], "szorst": .05, "metal": .6}
# 2.12 (IMG_2990–3005): Most Bernardyński (most_bernardynski.py)
P["mb_ziel"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 70, 56], "szorst": .5}            # ciemnozielona balustrada
P["mb_torowisko"] = {"tex": "granite_tile_03", "m": 1.0, "kol": [128, 126, 122], "szorst": .85}
P["mb_beton_jasny"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [196, 196, 192], "szorst": .9}
P["mb_przyczolek"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [232, 232, 228], "szorst": .9}  # biała ściana pod mostem
P["mb_graffiti_czerw"] = {"tex": None, "kol": [204, 30, 36], "szorst": .7}
P["mb_graffiti_czarne"] = {"tex": None, "kol": [24, 24, 26], "szorst": .7}
# 2.12 (IMG_2962–2999): lewy brzeg od Rybiego Rynku do Mostu Bernardyńskiego (grodzka_brzeg.py)
SREDNIE.update({"sandstone_blocks_08": [.647, .574, .456], "roof_slates_02": [.565, .525, .46], "concrete_wall_008": [.552, .523, .437],
                "brown_mud_leaves_01": [.395, .329, .201], "leafy_grass": [.592, .515, .35], "hinoki_planks": [.599, .465, .322]})       # pomiar plików 2K (jak wyżej)
P["gb_lloyd_cegla"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [206, 112, 82], "szorst": .85}        # Pałacyk Lloyda: czerwona cegła
P["gb_cegla_murek"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [176, 84, 62], "szorst": .9}         # murek rabaty przy schodach
P["gb_piaskowiec"] = {"tex": "sandstone_blocks_08", "m": 1.6, "kol": [226, 206, 168], "szorst": .85}  # opaski, boniowanie, fryz
P["gb_lupek"] = {"tex": "roof_slates_02", "m": 2.0, "kol": [78, 82, 88], "szorst": .7}               # dach i hełm Pałacyku
# 7.12 (właściciel: „szkło musi być takie same jak tam jest”; Street View z mostu IV 2023): szkło przydymione, ciemne (ściany na zdjęciu
# 45/53/64 sRGB — widać ciemne wnętrze), gładkie, mocno odbijające (sklepienie jasne od nieba); było jasnoniebieskie [176,196,206]
P["gb_szklo"] = {"tex": None, "kol": [44, 54, 62], "szorst": .05, "metal": .55}                       # Nowe Spichrze: szkło
P["gb_rama_szkla"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [118, 122, 126], "szorst": .4, "metal": .5}  # 9.12 (IMG_4250–4254, V 2025): srebrnoszare słupki i rygle szkła
P["gb_szklo_zadaszenie"] = {"tex": None, "kol": [170, 196, 204], "szorst": .05, "metal": .3, "przezr": .45}
P["gb_alu"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [156, 160, 164], "szorst": .35, "metal": .55} # siatka fasady, obróbki łuku, balustrada pomostu
P["gb_terakota"] = {"tex": "long_white_tiles", "m": 2.4, "kol": [176, 102, 86], "szorst": .8}         # płyty terakoty skrzydła wschodniego (7.12: odcień ze zdjęcia z mostu, było pomarańczowe [232,128,80])
P["gb_zaluzje"] = {"tex": "painted_metal_shutter", "m": 1.0, "kol": [150, 154, 158], "szorst": .6}    # cokół z żaluzji, klatka schodowa
P["gb_kamien"] = {"tex": "granite_tile_03", "m": 1.0, "kol": [128, 128, 126], "szorst": .8}
P["gb_stopnie"] = {"tex": "granite_tile_03", "m": 1.0, "kol": [134, 132, 128], "szorst": .85}        # schody z pomostu
P["gb_nosek"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [52, 54, 56], "szorst": .7}               # ciemne paski krawędzi stopni
P["gb_porecz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 154, 158], "szorst": .35, "metal": .6}
P["gb_porecz_czerw"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [176, 36, 32], "szorst": .45}      # pochwyt schodów na parking (IMG_2978)
P["gb_beton"] = {"tex": "concrete_wall_008", "m": 2.0, "kol": [176, 174, 168], "szorst": .9}         # mur oporowy parkingu
P["gb_deski"] = {"tex": "hinoki_planks", "m": 1.4, "kol": [160, 156, 148], "szorst": .85}    # pomost z szarych desek
P["gb_deski_podest"] = {"tex": "weathered_brown_planks", "m": 1.2, "kol": [150, 116, 84], "szorst": .85}
P["gb_rabata"] = {"tex": "brown_mud_leaves_01", "m": 2.0, "kol": [92, 84, 60], "szorst": 1.0}
P["gb_jalowiec"] = {"tex": "leafy_grass", "m": 2.0, "kol": [46, 74, 44], "szorst": 1.0}             # skarpa z jałowcami
P["gb_zwir"] = {"tex": "gravel_floor_02", "m": 2.0, "kol": [200, 192, 176], "szorst": .95}          # ścieżki parku (IMG_2990)
P["gb_pzu"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [228, 230, 214], "szorst": .85}           # PZU: bladozielony tynk
P["gb_cokol_pzu"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [150, 152, 146], "szorst": .9}
P["gb_opaska_biala"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [244, 244, 238], "szorst": .8}
P["gb_g25"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [232, 218, 182], "szorst": .85}           # Grodzka 25: kremowy tynk
P["gb_dachowka"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [184, 86, 58], "szorst": .8}
P["gb_krata"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 40, 38], "szorst": .6}              # kraty okien parteru od schodów
P["gb_cegla_gmach"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [190, 96, 66], "szorst": .85}      # Grodzka 18–20: czerwona cegła
SREDNIE.update({"plaster_grey_04": [.58, .561, .504], "metal_plate": [.241, .196, .11], "rough_linen": [.569, .671, .806],
                "white_plaster_02": [.556, .531, .48], "white_stucco": [.843, .827, .814]})                                               # 2.12 wieczór: pomiar plików
P["gb_teatr"] = {"tex": "plaster_grey_04", "m": 1.2, "kol": [98, 100, 106], "szorst": .85}            # teatr: ciemnoszary tynk (IMG_2962b)
P["gb_teatr_ciemny"] = {"tex": "plaster_grey_04", "m": 1.2, "kol": [72, 74, 80], "szorst": .85}       # wysunięta część okienna, pas pod attyką
P["gb_mleczne"] = {"tex": "white_plaster_02", "m": 1.0, "kol": [222, 224, 226], "szorst": .2, "metal": .1}   # mleczne panele nad oknami
P["gb_roleta"] = {"tex": "rough_linen", "m": 1.0, "kol": [214, 98, 50], "szorst": .9}                 # pomarańczowe rolety w oknach
P["gb_mozaika_rama"] = {"tex": "metal_plate", "m": 2.0, "kol": [44, 46, 50], "szorst": .5, "metal": .4}
P["gb_teatr_bialy"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [238, 238, 234], "szorst": .85}     # stara sala teatru (IMG_3239)
P["gb_teatr_opaska"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [222, 222, 216], "szorst": .8}     # opaski, gzymsy
P["gb_teatr_cokol"] = {"tex": "granite_tile_03", "m": 1.0, "kol": [178, 178, 174], "szorst": .8}      # cokół z jasnych płyt
P["gb_dom_cokol"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [242, 242, 238], "szorst": .85}       # Grodzka 16: biały cokół
P["gb_drzwi"] = {"tex": "dark_wood", "m": 1.0, "kol": [74, 42, 32], "szorst": .6}                     # drzwi z ciemnego drewna
P["gb_sowa_cegla"] = {"tex": "brick_wall_02", "m": 1.2, "kol": [212, 192, 158], "szorst": .85}        # Rezydencja: jasna cegła
P["gb_sowa_parter"] = {"tex": "metal_plate", "m": 2.0, "kol": [74, 76, 80], "szorst": .5, "metal": .3} # parter w ciemnych płytach
P["gb_sowa_rama"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 46, 50], "szorst": .45, "metal": .3}
P["rr_zaulek"] = {"tex": "red_brick_pavers", "m": 1.4, "kol": [176, 98, 80], "szorst": 1.0}        # zaułek przy Pałacyku (IMG_3250)
P["rr_parking"] = {"tex": "concrete_pavers", "m": 1.6, "kol": [168, 166, 160], "szorst": 1.0}       # parking Rybiego Rynku z kostki (2023)
P["rr_latarnia_szara"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [132, 136, 140], "szorst": .45, "metal": .5}   # latarnie Grodzkiej (IMG_3245)
P["rr_slup_czerwony"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [190, 44, 38], "szorst": .55, "metal": .1}     # słup ogłoszeniowy (IMG_3245)
P["rr_cokol_ciemny"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [48, 48, 50], "szorst": .5, "metal": .3}
P["rr_ekran"] = {"tex": None, "kol": [30, 44, 60], "szorst": .1, "metal": .2}
P["rr_plot_antracyt"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [62, 66, 70], "szorst": .45, "metal": .5}   # płot panelowy (IMG_3229)
# 2.12 22:00 Kubryk (Podwale 3, IMG_3219–3222): ciemnografitowy tynk pawilonu, biała plandeka namiotu zimowego, folia ścian
P["kub_sciana"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [66, 68, 72], "szorst": 1.0}
P["kub_namiot"] = {"tex": "plotno_parasol", "m": 1.2, "kol": [240, 240, 236], "szorst": .9}
P["kub_folia"] = {"tex": None, "kol": [190, 196, 198], "szorst": .1, "metal": .0, "przezr": .25}
P["kub_rama_bial"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [232, 232, 228], "szorst": .5}
P["p5_tynk"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [226, 208, 172], "szorst": 1.0}          # Podwale 5: beżowy tynk (IMG_3218)
P["kr_plakaty"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [230, 230, 226], "szorst": .5, "nakl": "kr_plakaty.png"}     # gablota klubu (IMG_3238)
P["kub_potykacz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [230, 230, 226], "szorst": .5, "nakl": "kub_potykacz.png"}  # potykacz pubu (IMG_3221)
P["rr_beton_krawez"] = {"tex": "concrete_wall_008", "m": 2.0, "kol": [170, 168, 162], "szorst": .9}
P["pd_cegla"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [126, 70, 56], "szorst": .9}             # Podwale 1–2, Kręta 3: czerwona cegła (IMG_3233)
P["pd_cegla_ciemna"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [98, 54, 44], "szorst": .9}
SREDNIE.update({"painted_plaster_wall": [.67, .638, .626]})
P["pd_zielona"] = {"tex": "painted_plaster_wall", "m": 1.4, "kol": [78, 138, 80], "szorst": .9}   # 19:20: zielony tynk, nie cegła            # Podwale 2: cegła malowana na zielono (IMG_3240)
P["pd_rama_drewno"] = {"tex": "dark_wood", "m": 1.0, "kol": [96, 62, 40], "szorst": .6}
P["pd_okiennica"] = {"tex": "weathered_brown_planks", "m": 1.0, "kol": [150, 118, 84], "szorst": .9}
P["pd_skrzynka"] = {"tex": "weathered_brown_planks", "m": 1.0, "kol": [120, 86, 58], "szorst": .9}
P["pd_zielen"] = {"tex": "leafy_grass", "m": 1.0, "kol": [60, 100, 50], "szorst": 1.0}
P["pd_drzwi_kute"] = {"tex": "dark_wood", "m": 1.0, "kol": [58, 40, 30], "szorst": .6}
P["gb_teatr_rama"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 150, 148], "szorst": .45}
P["gb_mur_bialy"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [236, 234, 226], "szorst": .85}    # pola muru pruskiego skrzydła teatru
P["gb_mozaika_b"] = {"tex": "metal_plate", "m": 2.0, "kol": [228, 230, 232], "szorst": .25, "metal": .6}   # mozaika: srebro, biel, szarość, grafit (IMG_2962b)
P["gb_mozaika_n"] = {"tex": "metal_plate", "m": 2.0, "kol": [34, 36, 40], "szorst": .25, "metal": .6}   # mozaika: srebro, biel, szarość, grafit (IMG_2962b)
P["gb_mozaika_s"] = {"tex": "metal_plate", "m": 2.0, "kol": [168, 172, 178], "szorst": .25, "metal": .6}   # mozaika: srebro, biel, szarość, grafit (IMG_2962b)
P["gb_mozaika_z"] = {"tex": "metal_plate", "m": 2.0, "kol": [120, 124, 130], "szorst": .25, "metal": .6}   # mozaika: srebro, biel, szarość, grafit (IMG_2962b)
P["barka_braz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [104, 60, 52], "szorst": .6}      # burta Lemary (bordo-brąz)
P["barka_ziel"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [82, 150, 128], "szorst": .55}    # pokład i pas burty (morska zieleń)
P["barka_luk"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [148, 132, 126], "szorst": .6}     # pokrywy ładowni
P["barka_litery"] = {"tex": "hessian_230", "m": .6, "kol": [222, 172, 84], "szorst": .4, "metal": .45}   # złote litery BYDGOSZCZ (IMG_3113–3115)
P["barka_beczka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [28, 64, 150], "szorst": .45}   # niebieskie beczki
P["barka_flaga_b"] = {"tex": None, "kol": [236, 236, 236], "szorst": .8}
P["barka_flaga_c"] = {"tex": None, "kol": [214, 22, 52], "szorst": .8}
P["barka_flaga_ue"] = {"tex": None, "kol": [20, 52, 150], "szorst": .8}
# 24.11, 01:15 („spichrze chujowo”): stary tynk z zaciekami (plaster_grey_04, fetch_region.lakier_blacha → tynk_stary)
# 24.11, 12:40 pomiar IMG_2010 (pochmurno): tynk spichrzy ten sam odcień (R/B ≈ 1,38): parter ceglanego 179/158/133,
# szczyt holenderskiego góra 164/142/118, dół 144/125/104 (ok. 12% ciemniej, nie brąz)
# w podglądzie (niebieskie niebo) R/B spada o ok. 1/4 — przy 1,38 tynk wychodził szary; barwa podniesiona do R/B ≈ 1,5,
# żeby w słońcu czytał się jak beż ze zdjęcia
P["k_szarobez"] = {"tex": "tynk_stary", "m": 3.0, "kol": [200, 178, 154], "szorst": 1.0}   # 7.12: szarobeżowy jak IMG_2859 (było [206, 178, 136] — „musztardowy”)       # spichrze: beżowy tynk
# cegła spichrza Grodzka 9: na IMG_2010 cegła/tynk parteru = 0,91/0,73/0,71 (w podglądzie było 0,62/0,48/0,47 — za ciemna)
P["c_spichrz"] = {"tex": "red_brick", "m": 1.4, "kol": [182, 128, 102], "szorst": .95}
P["k_szarobez_dol"] = {"tex": "tynk_stary", "m": 3.0, "kol": [186, 160, 133], "szorst": 1.0}   # 7.12: odcień jak IMG_2859 (było [188, 160, 122])   # dół szczytu: lekko zabrudzony (IMG_2010)
P["k_wypelnienie"] = {"tex": "tynk_stary", "m": 2.5, "kol": [214, 200, 172], "szorst": 1.0}    # wypełnienie muru pruskiego (kremowe)
P["deska_ciemna"] = {"tex": "weathered_brown_planks", "m": 1.6, "kol": [66, 54, 44], "szorst": .85}   # wrota, okiennice spichrzy
P["szyna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [118, 116, 112], "szorst": .4}                # szyny i przewody trakcji
# mur pruski spichrzy (24.11, 12:55: lacquered_cherry_wood zamiast dark_paneled_wood — kasetony wyglądały na belkach jak
# tabliczka czekolady; kolor belek z IMG_2010 ciemny brąz)
P["belka_ciemna"] = {"tex": "lacquered_cherry_wood", "m": 1.4, "kol": [62, 46, 36], "szorst": .7}
P["dachowka_braz"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [150, 84, 62], "szorst": .8}
P["dachowka_stara"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [128, 70, 54], "szorst": .85}
P["cegla_komin"] = {"tex": "red_bricks_04", "m": 1.5, "kol": [150, 84, 62], "szorst": .95}
P["blacha_miedz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [96, 140, 120], "szorst": .6}          # patyna na daszkach wykuszy
P["krawoznik"] = {"tex": "large_floor_tiles_02", "m": 1.0, "kol": [150, 150, 148], "szorst": .85}   # 9.12 16:00: jasny matowy granit (IMG_3098, 3103), nie ciemny pas
P["latarnia_czarna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [30, 30, 32], "szorst": .6}
P["klosz"] = {"tex": None, "kol": [240, 230, 200], "szorst": .2}                                    # szkło latarni (nocą świeci — BraxLampyNoc)
P["parasol"] = {"tex": "plotno_parasol", "m": 1.2, "kol": [236, 232, 222], "szorst": .9}
P["donica"] = {"tex": "weathered_brown_planks", "m": 1.0, "kol": [118, 72, 48], "szorst": .85}
P["balustrada_kuta"] = {"tex": None, "kol": [34, 36, 36], "szorst": .5, "metal": .5, "alfa": "balustrada_kuta.png"}
P["meble_ogrodka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 42, 40], "szorst": .6}
# 24.11, 13:20 (zdjęcia 01–04 Rynku): duże gładkie płyty granitowe na drobną fugę; pavement_02 to „szalony bruk”
# z nieregularnych kamieni, a na liście właściciela nie ma gładkich płyt (rock_tile_floor — kamień łupany z mchem
# w fugach). granite_tile_04 spoza listy (ZASADY 5.8), już w TEXTURES_BYDGOSZCZ; kafel 4,5 m = 5 płyt po 0,9 m.
# Pomiar zdjęcia 03 (pochmurno): jasne płyty 187/180/170, ciemniejsze prostokąty 164/151/143 (tu o ok. 5% jaśniej i cieplej).
P["rynek_plyty"] = {"tex": "granite_tile_04", "m": 4.5, "kol": [196, 188, 176], "szorst": .8}
P["rynek_pas"] = {"tex": "granite_tile_04", "m": 4.5, "kol": [166, 152, 140], "szorst": .8}
# drogi rowerowe (zdjęcia 11, 13 — Focha): czerwony asfalt
P["droga_rowerowa"] = {"tex": "clean_asphalt", "m": 4.0, "kol": [150, 74, 64], "szorst": 1.0}
# balkon z DJ-em na Rynku (24.11, 14:09; rynek_bdg/balkon_dj.py): sprzęt w lakierowanej czerni, membrany i baner z płótna,
# diody różowo-fioletowe świecą (emisja; w grze pulsują w rytm — BraxPulsSwiatla); baner bez prawdziwej nazwy lokalu
P["dj_czarny"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [26, 26, 28], "szorst": .6}
P["dj_szary"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [56, 58, 62], "szorst": .6}
P["dj_metal"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [170, 172, 176], "szorst": .4, "metal": .8}
P["dj_membrana"] = {"tex": "plotno_parasol", "m": .5, "kol": [36, 36, 38], "szorst": .9}
P["dj_led"] = {"tex": None, "kol": [255, 72, 205], "szorst": .4, "emisja": 2.6}
P["dj_plotno"] = {"tex": "plotno_parasol", "m": 1.0, "kol": [236, 234, 228], "szorst": .95}
P["dj_baner"] = {"tex": "plotno_parasol", "m": 1.0, "kol": [236, 234, 228], "szorst": .95, "nakl": "dj_baner.png"}
# stary kiosk Ruchu (24.11, 17:29, wzór IMG_2056; osiedle_bdg/kiosk_ruchu.py): zielony lakier, kremowe narożniki, aluminium;
# naklejki wystawy, szyldu „KIOSK RUCH”, gabloty i tabliczki telefonu (plik = nazwa materiału, rysuje kiosk_ruchu.naklejki)
P["kp_zielony"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [46, 112, 72], "szorst": .6}
P["kp_drzwi"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [40, 100, 64], "szorst": .6}
P["kp_krem"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [228, 218, 188], "szorst": .6}
P["kp_alu"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [178, 180, 182], "szorst": .45, "metal": .6}
P["kp_cokol"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 46, 44], "szorst": .7}
P["kp_bialy"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [238, 238, 232], "szorst": .6}
for _k, _s in (("kp_wystawa", .15), ("kp_szyld", .5), ("kp_ogloszenia", .9), ("kp_telefon", .5)):
    P[_k] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 234, 228], "szorst": _s, "nakl": _k + ".png"}
P["nabrzeze"] = {"tex": "granite_tile_04", "m": 2.0, "kol": [150, 146, 140], "szorst": .9}
P["mur_nabrzeza"] = {"tex": "granite_tile", "m": 2.3, "kol": [128, 126, 122], "szorst": .8}
P["woda_brda"] = {"tex": None, "kol": [30, 42, 36], "szorst": .14, "metal": .0, "woda": "HarbourWater"}   # w grze: materiał wody portu (fale, odbicia)
P["rama_witryny"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [58, 56, 54], "szorst": .6}   # witryny kamienic: rama grafitowa
P["deska_podbitka"] = {"tex": "weathered_brown_planks", "m": 1.6, "kol": [120, 92, 66], "szorst": .8}   # podbitka okapu kamienic
P["kostka_jezdnia"] = {"tex": "herringbone_pavement_03", "m": 2.4, "kol": [124, 122, 118], "szorst": 1.0}   # IMG_1758–1765
P["kostka_parking"] = {"tex": "red_brick_pavers", "m": 1.8, "kol": [128, 82, 70], "szorst": 1.0}            # zatoki IMG_1760–1761
P["plac_zabaw"] = {"tex": "playground_sand", "m": 2.07, "kol": [196, 170, 128], "szorst": 1.0}
# blok Skłodowskiej 40 (30.11; o15/o16 w pochmurny dzień, o18 w słońcu): pomarańcz z łososiowymi pasami, łososiowy cokół,
# białe ościeża, jasna płyta balkonu, ceglaste płyciny w ciemnej ramie, jasny okap, przydymiony daszek z poliwęglanu
P["b40_pomarancz"] = tynk4([198, 140, 46]); P["b40_losos"] = tynk4([192, 118, 96]); P["b40_cokol"] = tynk4([184, 132, 112])
P["b40_opaska"] = tynk4([232, 230, 224]); P["b40_plyta"] = {"tex": BET, "m": 1.5, "kol": [206, 204, 196], "szorst": 1.0}
P["b40_panel"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 74, 52], "szorst": .6}
P["b40_okap"] = {"tex": None, "kol": [196, 204, 198], "szorst": .45, "metal": .4}
P["b40_poliweglan"] = {"tex": None, "kol": [122, 110, 98], "szorst": .2, "metal": .2}
P["b40_tabliczka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [24, 60, 150], "szorst": .5, "nakl": "b40_tabliczka.png"}
# SOR szpitala Jurasza (30.11; o114–o117, o44–o46, o95): przeszklenie wejścia i pasy szkła w teksturze, dolny poziom
# pomarańczowy, murki ramp z jasnego betonu, daszek i kondygnacja techniczna z blachy
P["sor_witryna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [52, 62, 70], "szorst": .15, "nakl": "sor_witryna.png"}
P["sor_pas_szkla"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 176, 200], "szorst": .2, "nakl": "sor_pas_szkla.png"}
P["szpital_brzoskwinia"] = tynk([222, 178, 142])   # pawilon łóżkowy: parter (o45, Street View 10.2025)
P["szpital_okno_pom"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [214, 138, 52], "szorst": .5}   # małe okna ostatniej kondygnacji: pomarańczowe rolety (o45, o95)
P["sor_dol"] = tynk([214, 150, 84]); P["sor_beton"] = {"tex": BET, "m": 1.4, "kol": [188, 190, 188], "szorst": 1.0}
# 30.11 06:53 (właściciel: „jakby tam w ogóle tekstur nie było”): blacha w pasy na rąbek = box_profile_metal_sheet z listy
# właściciela, odbarwiona (fetch_region.blacha_rabek), barwę daje paleta; panel z napisem = płyty z fugami (plyty_szare)
P["sor_daszek"] = {"tex": "blacha_rabek", "m": 3.6, "kol": [128, 134, 138], "szorst": .55}
P["sor_blacha"] = {"tex": "blacha_rabek", "m": 3.6, "kol": [196, 200, 204], "szorst": .55}
P["sor_podbitka"] = {"tex": "blacha_rabek", "m": 3.6, "kol": [222, 224, 224], "szorst": .6}
P["sor_panel"] = {"tex": "plyty_szare", "m": 4.4, "kol": [116, 120, 126], "szorst": .8}
P["sor_rama"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [78, 84, 90], "szorst": .45}
# 30.11 07:05 (właściciel: „co słabe, poprawić”): jezdnia podjazdu i ramp z jasnej kostki betonowej (satelita o80 i lotnicze
# o116: jaśniejsza niż asfalt ulic; concrete_pavers z listy właściciela), ciemniejsza korona murków, szkło jaśniejsze z odbiciem
P["sor_jezdnia"] = {"tex": "concrete_pavers", "m": 2.0, "kol": [156, 156, 150], "szorst": 1.0}
P["sor_korona"] = {"tex": BET, "m": 1.4, "kol": [128, 130, 130], "szorst": 1.0}
P["sor_szyba"] = {"tex": None, "kol": [34, 50, 62], "szorst": .03, "metal": .3, "przezr": .58}   # 07:17: przezroczyste, przyciemnione — widać hol
P["sor_oprawa"] = {"tex": None, "kol": [255, 250, 236], "szorst": .4, "emisja": 2.2}                     # oprawy w suficie holu        # przeszklenie wejścia: ciemne szkło z odbiciem (o114)
P["sor_szyba_pas"] = {"tex": None, "kol": [104, 138, 166], "szorst": .06, "metal": .55}   # pasy szkła przy panelu: niebieskawe (o114, o46)
P["sor_litery"] = {"tex": None, "kol": [246, 247, 248], "szorst": .5, "alfa": "sor_litery.png"}
# pierzeja Skłodowskiej 14–22A, aneks GOLDEN DRAGON, nr 24 z warzywniakiem (30.11; o147–o152, Street View IX.2025 — zdjęcia pod
# słońce, barwy przeliczone względem jasnego tynku nr 20). Każdy materiał ze skanem z listy właściciela: tynki tynk_plamy /
# tynk_stary, cegła red_bricks_04 / red_brick / whitewashed_brick, dachówka clay_roof_tiles_03, płyta falista corrugated_iron_02,
# drewno weathered_brown_planks, płótno plotno_parasol, blacha lakier_blacha / blacha_rabek. Gładkie tylko klosz lampy.
P["r14_tynk_22"] = tynk4([228, 216, 178]); P["r14_rowek"] = tynk4([240, 238, 230]); P["r14_cokol"] = tynk4([176, 170, 158])
P["r14_tynk_20"] = tynk4([236, 231, 216]); P["r14_tynk_18"] = tynk4([234, 216, 170]); P["r14_tynk_aneks"] = tynk4([236, 216, 166])
P["r14_pomarancz"] = tynk4([222, 150, 84]); P["r14_tynk_wiezy"] = tynk4([236, 236, 232])
P["r14_klinkier"] = {"tex": "red_brick", "m": 1.6, "kol": [170, 96, 70], "szorst": 1.0}
P["r14_cegla"] = {"tex": "red_bricks_04", "m": 2.5, "kol": [136, 74, 58], "szorst": 1.0}
P["r14_czapka"] = {"tex": BET, "m": 1.5, "kol": [140, 78, 62], "szorst": 1.0}
P["r14_wieza_cegla"] = {"tex": "whitewashed_brick", "m": 2.0, "kol": [224, 216, 204], "szorst": 1.0}
P["r14_dachowka"] = {"tex": "clay_roof_tiles_03", "m": 2.0, "kol": [104, 70, 60], "szorst": .8}
P["r14_onduline"] = {"tex": "corrugated_iron_02", "m": 1.4, "kol": [112, 60, 48], "szorst": .8}
P["r14_onduline_spod"] = {"tex": "corrugated_iron_02", "m": 1.4, "kol": [88, 50, 42], "szorst": .9}
P["r14_belka"] = {"tex": "weathered_brown_planks", "m": 1.2, "kol": [84, 58, 44], "szorst": .9}
P["r14_firana"] = {"tex": "plotno_parasol", "m": .6, "kol": [244, 242, 236], "szorst": .95}
P["r14_krata"] = {"tex": None, "kol": [30, 30, 32], "szorst": .5, "metal": .5, "alfa": "r14_krata.png"}
P["r14_furtka"] = {"tex": None, "kol": [30, 30, 32], "szorst": .5, "metal": .5, "alfa": "r14_furtka.png"}
P["r14_kute"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [34, 34, 36], "szorst": .55, "metal": .5}
P["r14_klosz"] = {"tex": None, "kol": [214, 214, 208], "szorst": .15}
P["r14_listwa"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [24, 24, 26], "szorst": .6}
P["r14_drzwi_braz"] = {"tex": "weathered_brown_planks", "m": 1.2, "kol": [120, 72, 46], "szorst": .8}
P["r14_drzwi_rama"] = {"tex": "weathered_brown_planks", "m": 1.2, "kol": [92, 56, 38], "szorst": .8}
P["r14_drzwi_ciemne"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 40, 38], "szorst": .6}
P["r14_drzwi_szare"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 156, 164], "szorst": .6}
P["r14_daszek"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [60, 56, 54], "szorst": .6}
P["r14_krawedz"] = {"tex": BET, "m": 1.5, "kol": [96, 84, 76], "szorst": 1.0}
P["gd_baner"] = {"tex": "plotno_parasol", "m": 1.0, "kol": [14, 14, 16], "szorst": .8, "nakl": "gd_baner.png"}
P["gd_szyld"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [14, 14, 16], "szorst": .5, "nakl": "gd_szyld.png"}
P["gd_plakaty"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 236, 232], "szorst": .4, "nakl": "gd_plakaty.png"}
P["r14_tablica_bar"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [240, 240, 236], "szorst": .5, "nakl": "r14_tablica_bar.png"}
P["r14_tynk_24"] = tynk4([160, 156, 148], "brud_32a_slepa.png")   # o150/o151: szary tynk cementowy z zaciekami (17:36: bez plam tynk_stary)
P["r14_zolty_24"] = tynk4([204, 186, 108])
P["r14_cegla_24"] = {"tex": "red_brick", "m": 1.6, "kol": [136, 74, 60], "szorst": 1.0}
P["r14_graffiti"] = {"tex": None, "kol": [255, 255, 255], "szorst": .8, "alfa": "r14_graffiti.png"}
P["r14_klima"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [226, 226, 222], "szorst": .5}
P["r14_szafka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [228, 228, 224], "szorst": .6}
P["r14_drewno"] = {"tex": "weathered_brown_planks", "m": 1.2, "kol": [86, 58, 40], "szorst": .9}
P["r14_blacha_dach"] = {"tex": "blacha_rabek", "m": 2.4, "kol": [214, 214, 210], "szorst": .55}
P["r14_warzywa"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [120, 92, 62], "szorst": .8, "nakl": "r14_warzywa.png"}
P["r14_skrzynki"] = {"tex": "weathered_brown_planks", "m": .8, "kol": [150, 116, 78], "szorst": .9}
# GOLDEN DRAGON — wnętrze (30.11 17:36, golden_dragon.py; projekt bez zdjęć: czerń, złoto, jasny tynk): posadzka z gumowych płyt
# (rubber_tiles), mata tatami czerwona z niebieskim brzegiem (tatami_mat), ławki i półki z ciemnego drewna (dark_wood), ściany
# tynk, złote listwy z lakierowanej blachy; gładkie tylko szyba i klosze opraw (przezroczysta albo świecą)
SREDNIE.update({"rubber_tiles": [.125, .129, .144], "tatami_mat": [.559, .511, .376], "dark_wood": [.364, .167, .092],
                "long_white_tiles": [.805, .778, .713], "large_floor_tiles_02": [.461, .464, .451], "leather_white": [.587, .574, .501]})
# 30.11 22:53 (właściciel: „ławki możesz ładnie obić materiałem z Poly Haven… poduszki robiliśmy miękkie”): siedziska ławek szatni —
# czarna skóra (Poly Haven leather_white, barwiona), drewniana rama, mosiężne stopki
P["gd_skora"] = {"tex": "leather_white", "m": .8, "kol": [30, 28, 28], "szorst": .55}
P["gd_sciana_czarna"] = tynk4([38, 38, 42]); P["gd_sciana_jasna"] = tynk4([228, 224, 214]); P["gd_sufit"] = tynk4([238, 236, 230])
P["gd_zloto"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [206, 164, 62], "szorst": .35, "metal": .7}
P["gd_podloga"] = {"tex": "rubber_tiles", "m": 2.0, "kol": [112, 110, 106], "szorst": .9}   # 18:24: jaśniejsza — czarny ring i lamperia odcinają się od posadzki
P["gd_guma_plyta"] = {"tex": "rubber_tiles", "m": 1.0, "kol": [24, 24, 26], "szorst": .95}
P["gd_mata"] = {"tex": "tatami_mat", "m": 2.0, "kol": [168, 44, 38], "szorst": .9}
P["gd_mata_brzeg"] = {"tex": "tatami_mat", "m": 2.0, "kol": [34, 60, 132], "szorst": .9}
# 7.12 (właściciel: „normalny ring, w normalnej skali”): ring z kodu — mata ringu, fartuch, poduszki narożne, liny
P["gd_ring_mata"] = {"tex": "plotno_parasol", "m": 1.0, "kol": [46, 46, 50], "szorst": .85}
P["gd_ring_fartuch"] = {"tex": "plotno_parasol", "m": 1.0, "kol": [18, 18, 20], "szorst": .8}
P["gd_poducha_czerw"] = {"tex": "leather_white", "m": .8, "kol": [160, 28, 26], "szorst": .5}
P["gd_poducha_nieb"] = {"tex": "leather_white", "m": .8, "kol": [30, 52, 140], "szorst": .5}
P["gd_poducha_biala"] = {"tex": "leather_white", "m": .8, "kol": [228, 226, 220], "szorst": .5}
P["gd_ring_lina"] = {"tex": "leather_white", "m": .5, "kol": [22, 22, 24], "szorst": .55}
P["gd_drewno"] = {"tex": "dark_wood", "m": 1.2, "kol": [96, 60, 40], "szorst": .7}
P["gd_guma"] = {"tex": "lakier_blacha", "m": .5, "kol": [20, 20, 22], "szorst": .9}
P["gd_szyba"] = {"tex": None, "kol": [150, 170, 178], "szorst": .04, "metal": .1, "przezr": .22}
P["gd_oprawa"] = {"tex": None, "kol": [255, 246, 226], "szorst": .4, "emisja": 2.4}
# mural = plik właściciela z 18:23 (paczka szyfrowana braxhorn-sklep-bydgoszcz-golden-dragon-01); bez klucza: napis z kodu (jawny gd_mural.png)
P["gd_mural"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [16, 16, 18], "szorst": .9, "nakl": "gd_mural.png", "prywatny": True}
P["gd_tabliczki"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [16, 16, 18], "szorst": .6, "nakl": "gd_tabliczki.png"}
# szatnie i prysznice (18:23): szafki z lakierowanej blachy, płytki ścian i posadzki, ścianki kabin, blat z granitu, ceramika
P["gd_szafka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [36, 36, 40], "szorst": .6}
P["gd_szafka_drzwi"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [62, 64, 70], "szorst": .5}
P["gd_plytki"] = {"tex": "long_white_tiles", "m": 1.2, "kol": [232, 230, 224], "szorst": .4}
P["gd_plytki_podloga"] = {"tex": "large_floor_tiles_02", "m": 1.6, "kol": [124, 124, 122], "szorst": .6}
P["gd_scianka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [226, 226, 222], "szorst": .5}
P["gd_blat"] = {"tex": "granite_tile", "m": 2.3, "kol": [58, 58, 62], "szorst": .35}
P["gd_ceramika"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [244, 244, 240], "szorst": .25}
P["gd_napis_tyl"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [228, 224, 214], "szorst": 1.0, "nakl": "gd_napis_tyl.png"}
P["gd_napis_aneks"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [228, 224, 214], "szorst": 1.0, "nakl": "gd_napis_aneks.png"}
P["gd_grafik"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [16, 16, 18], "szorst": .6, "nakl": "gd_grafik.png"}
P["gd_lada"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [38, 38, 42], "szorst": .9, "nakl": "gd_lada.png"}

# 1.12 (właściciel 16:53, IMG_2631–2640, Street View 06.2025): Stary Rynek — pierzeja wschodnia 1:1 (rynek_bdg/pierzeja_wsch.py).
# Barwy: mediany pól ściany ze zdjęć po odjęciu zamglenia (≈ 20/25/32) i wyrównaniu do bieli gzymsu B1; szyldy z nazwami
# zmienionymi (17:19: „te nazwy firm trochę pozmieniaj, żeby problemu nie było”).
for _k, _c in (("pw_zolty", [206, 184, 122]), ("pw_niebieski", [176, 192, 210]), ("pw_bez", [228, 206, 176]), ("pw_ochra", [208, 164, 96]),
               ("pw_krem", [228, 218, 194]), ("pw_krem7", [236, 222, 186]), ("pw_bialy", [240, 236, 226]), ("pw_gzyms", [224, 220, 208]),
               ("pw_opaska_ziel", [168, 172, 118]), ("pw_plycina_ziel", [190, 200, 150]), ("pw_opaska_nieb", [128, 144, 166]),
               ("pw_plycina_nieb", [150, 168, 196]), ("pw_opaska_ochra", [200, 154, 82]), ("pw_kamien", [196, 190, 176]),
               ("pw_fartuch", [150, 84, 62]), ("pw_komin", [168, 150, 132])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}
P["pw_granat"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [32, 44, 68], "szorst": .5}            # lokal B6 (IMG_2638)
P["pw_rama_braz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [96, 60, 40], "szorst": .55}        # łuk B5, witryna B4
P["pw_ziel_ciemna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [52, 72, 56], "szorst": .5}       # parapety B6
P["pw_wspornik"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [70, 56, 46], "szorst": .6}          # wsporniki gzymsu B6
P["pw_tabliczka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [40, 80, 168], "szorst": .4}        # niebieska tabliczka B7
P["pw_lukarna"] = {"tex": "grey_roof_01", "m": 3.0, "kol": [64, 64, 70], "szorst": .8}            # okładzina lukarn B1–B4
P["pw_dachowka"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [182, 106, 82], "szorst": .8}
P["pw_mural"] = dict(P["pw_zolty"], nakl="mural_rzeka.png", prywatny=True)   # 2.12 19:25: mural właściciela na szczycie B1 od Podwala (IMG_3228)
P["pw_tyl_taupe"] = {"tex": "plaster_grey_04", "m": 1.4, "kol": [140, 126, 108], "szorst": .9}       # tyły B1–B4 od Podwala (IMG_3228–3229)
P["pw_dachowka_braz"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [142, 104, 90], "szorst": .8}   # górna połać mansardy B7
P["pw_cynk"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [150, 156, 162], "szorst": .45, "metal": .6}  # pasy na murach ogniowych
P["pw_szyld_b1"] = {"tex": "tynk_plamy", "m": 2.0, "kol": P["pw_zolty"]["kol"], "szorst": 1.0, "nakl": "pw_szyld_b1.png"}
P["pw_szyld_b3"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [226, 222, 212], "szorst": 1.0, "nakl": "pw_szyld_b3.png"}
P["pw_szyld_b4"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [92, 58, 38], "szorst": .6, "nakl": "pw_szyld_b4.png"}
P["pw_szyld_b6"] = {"tex": "lakier_blacha", "m": 2.5, "kol": P["pw_granat"]["kol"], "szorst": .5, "nakl": "pw_szyld_b6.png"}
P["pw_szyld_b7"] = {"tex": "tynk_plamy", "m": 2.0, "kol": P["pw_bialy"]["kol"], "szorst": 1.0, "nakl": "pw_szyld_b7.png"}
# przed pierzeją (18:17 właściciel: „zrób przed tym jeszcze popraw”): chodnik z płyt, pas kostki, donice, rośliny-karty
P["pw_chodnik"] = {"tex": "concrete_pavers", "m": 1.0, "kol": [172, 170, 164], "szorst": 1.0}
P["pw_kostka_pas"] = {"tex": "stone_tiles_03", "m": 1.2, "kol": [118, 114, 108], "szorst": 1.0}
P["pw_corten"] = {"tex": "lakier_blacha", "m": 1.5, "kol": [132, 70, 44], "szorst": .85}
P["pw_donica_ciemna"] = {"tex": "lakier_blacha", "m": 1.5, "kol": [52, 46, 42], "szorst": .7}
for _k in ("pw_kwiaty", "pw_bambus", "pw_trawa_ozd", "pw_drzewko"):
    P[_k] = {"tex": None, "kol": [255, 255, 255], "szorst": .85, "alfa": _k + ".png"}
P["pw_szczyt_graffiti"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [222, 214, 198], "szorst": 1.0, "nakl": "pw_szczyt_graffiti.png"}

# 1.12 (właściciel 18:26, IMG_2661–2674): pierzeja południowa Starego Rynku i narożnik Jana Kazimierza × Zaułek
# (rynek_bdg/pierzeja_pld.py); nazwy lokali zmienione
for _k, _c in (("pl_bib", [222, 196, 136]), ("pl_bib_cokol", [214, 198, 162]), ("pl_zolta2", [226, 204, 140]), ("pl_krem_sf", [226, 216, 192]),
               ("pl_krem_sf2", [212, 202, 180]), ("pl_rozowa", [232, 206, 200]), ("pl_roz_parter", [228, 210, 198]), ("pl_nieb", [184, 196, 206]),
               ("pl_nieb_ciemna", [146, 158, 168]), ("pl_bialy_got", [228, 226, 218]), ("pl_krem7", [236, 226, 200]), ("pl_zaulek", [230, 206, 142])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}
P["pl_kamien"] = {"tex": "granite_tile_04", "m": 2.4, "kol": [184, 178, 166], "szorst": .9}                # schody biblioteki, podest
P["pl_granit"] = {"tex": "granite_tile", "m": 2.3, "kol": [56, 64, 62], "szorst": .45}                    # parter L5 (ciemny kamień)
P["pl_granit_jasny"] = {"tex": "granite_tile", "m": 2.3, "kol": [150, 148, 146], "szorst": .6}           # cokół i stopnie Z1
P["pl_czerwien"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [178, 40, 36], "szorst": .5}                # lokal L2
P["pl_rama_czerw"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 36, 32], "szorst": .5}              # ramy okien L2
P["pl_dachowka_sf"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [134, 72, 60], "szorst": .8}          # mansarda L3
P["pl_wrota"] = {"tex": "weathered_brown_planks", "m": 1.0, "kol": [214, 196, 152], "szorst": .8}         # wrota i drzwi Z1
P["pl_wrota_cien"] = {"tex": "weathered_brown_planks", "m": 1.0, "kol": [168, 148, 108], "szorst": .85}   # zagłębienia płycin wrót Z1
P["pl_szyld_bib"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [222, 196, 136], "szorst": 1.0, "nakl": "pl_szyld_bib.png"}
P["pl_szyld_sfinks"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [96, 60, 40], "szorst": .6, "nakl": "pl_szyld_sfinks.png"}
P["pl_szyld_burito"] = {"tex": "granite_tile", "m": 2.3, "kol": [56, 64, 62], "szorst": .45, "nakl": "pl_szyld_burito.png"}
P["pl_szyld_szpak"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [228, 226, 218], "szorst": 1.0, "nakl": "pl_szyld_szpak.png"}

# 1.12 (właściciel 19:59, IMG_2714–2734): zachodnia strona Rynku — Urząd Miasta z parkiem i ulica Niedźwiedzia
# (rynek_bdg/pierzeja_zach.py); nazwy lokali zmienione
for _k, _c in (("pz_krem", [232, 222, 196]), ("pz_krem_bon", [222, 211, 186]), ("pz_zolty_s2", [236, 214, 136]), ("pz_bialy_n3", [238, 232, 220]),
               ("pz_mieta_n5", [222, 232, 220]), ("pz_bez_n7", [224, 212, 196]), ("pz_n9", [230, 210, 164]), ("pz_skrzydlo", [232, 224, 204])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}
P["pz_cokol"] = {"tex": "granite_tile", "m": 2.3, "kol": [146, 142, 136], "szorst": .8}
P["pz_rama"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [92, 50, 38], "szorst": .55}                 # ramy okien urzędu i Pozytywki
P["pz_rama_ziel"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [74, 108, 72], "szorst": .55}           # ramy okien nr 5
P["pz_dach"] = {"tex": "grey_roof_01", "m": 8.0, "kol": [92, 84, 80], "szorst": .8}                   # dachy urzędu (ciemnobrązowoszare)
P["pz_dachowka"] = {"tex": "clay_roof_tiles_02", "m": 2.0, "kol": [168, 86, 64], "szorst": .8}         # Pozytywka, nr 9
P["pz_skrzynka"] = {"tex": "lakier_blacha", "m": 1.5, "kol": [66, 48, 40], "szorst": .7}             # skrzynki na kwiaty pod oknami
P["pz_granit"] = {"tex": "granite_tile", "m": 1.2, "kol": [132, 130, 128], "szorst": .8}             # murki parku, krawędzie
P["pz_plyty"] = {"tex": "granite_tile", "m": 1.0, "kol": [156, 156, 154], "szorst": .9}               # alejki parku
P["pz_kostka"] = {"tex": "stone_tiles_03", "m": 1.0, "kol": [168, 164, 156], "szorst": 1.0}             # podjazd urzędu (jasna kostka)
P["pz_plyta_czerw"] = {"tex": "granite_tile", "m": 1.0, "kol": [146, 80, 72], "szorst": .6}           # tablica w alejce
P["pz_deska"] = {"tex": "weathered_brown_planks", "m": 1.2, "kol": [150, 100, 62], "szorst": .8}    # siedziska ławek, donice
P["pz_bluszcz_grunt"] = {"tex": None, "kol": [255, 255, 255], "szorst": .9, "alfa": "pz_bluszcz_grunt.png"}   # nieprzezroczysta; gra: ścieżka alfa (tekstura własna)
P["pz_krem_fuga"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [168, 158, 136], "szorst": 1.0}            # spoiny boniowania urzędu (głębokie bruzdy)
# 1.12 (właściciel 20:43, IMG_2743–2752): nawierzchnia Starego Rynku jak w rzeczywistości (rynek_bdg/plac_rynku.py)
P["rynek_bruk"] = {"tex": "brick_pavement_02", "m": 1.1, "kol": [150, 138, 126], "szorst": 1.0}       # jezdnia dookoła płyty: kostka rzędowa granitowa
P["rynek_pas_jasny"] = {"tex": "granite_tile_03", "m": 2.4, "kol": [204, 198, 188], "szorst": .85}     # pas długich jasnych płyt przy jezdni
P["rynek_braz"] = {"tex": "granite_tile_04", "m": 4.5, "kol": [168, 138, 124], "szorst": .8}          # zarys dawnego ratusza (brązowe płyty)
P["rynek_kostka_jasna"] = {"tex": "brick_pavement_02", "m": .7, "kol": [184, 174, 156], "szorst": 1.0}    # pas drobnej jasnej kostki przy krawężniku
P["rynek_metal"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [140, 142, 140], "szorst": .35}          # tablica w pasie, punkty
P["pz_pomnik_granit"] = {"tex": "granite_tile", "m": 1.5, "kol": [54, 54, 56], "szorst": .25}         # cokół pomnika: ciemny polerowany granit
P["pz_pomnik_napis"] = {"tex": "granite_tile", "m": 1.5, "kol": [54, 54, 56], "szorst": .25, "nakl": "pz_pomnik_napis.png"}
P["pz_plyty_ciemne"] = {"tex": "granite_tile", "m": 1.0, "kol": [96, 96, 98], "szorst": .7}            # posadzka wokół pomnika (IMG_2770)
# 1.12 (właściciel 21:17–21:20, IMG_2771–2791): pierzeja północna Rynku (Stary Rynek 1–7 do Mostowej) i Farna 2–8
# (rynek_bdg/pierzeja_pn.py); nazwy lokali zmienione na ogólne
for _k, _c in (("pn_sr1", [228, 224, 178]), ("pn_sr1_orn", [242, 238, 214]), ("pn_sr3", [236, 214, 160]), ("pn_sr3_parter", [226, 208, 188]),
               ("pn_sr5", [238, 218, 218]), ("pn_sr5_pas", [218, 168, 172]), ("pn_sr5_parter", [198, 180, 160]), ("pn_sr7", [240, 240, 236]),
               ("pn_f2", [214, 152, 142]), ("pn_f2_parter", [232, 222, 200]), ("pn_f4", [212, 206, 168]), ("pn_f6", [234, 222, 176]),
               ("pn_f8", [232, 214, 200]), ("pn_oficyna", [222, 214, 196])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}
P["pn_rama_ziel"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 196, 140], "szorst": .5}          # apteka: jasnozielone ramy
P["pn_rama_ciemna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [40, 42, 44], "szorst": .5}           # witryny PIZZA / RETRO BAR
P["pn_witryna_braz"] = {"tex": "weathered_brown_planks", "m": 1.0, "kol": [104, 66, 44], "szorst": .7} # arkady antykwariatu, drzwi
for _k, _b in (("pn_szyld_antykw", "pn_sr3_parter"), ("pn_szyld_antyki", "pn_f4")):
    P[_k] = dict(P[_b], nakl=_k + ".png")
P["pn_szyld_apteka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [226, 98, 56], "szorst": .5, "nakl": "pn_szyld_apteka.png"}
P["pn_szyld_retro"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 44, 46], "szorst": .5, "nakl": "pn_szyld_retro.png"}
P["pn_szyld_pizza"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 44, 46], "szorst": .5, "nakl": "pn_szyld_pizza.png"}
P["pn_szyld_kaw"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [120, 70, 44], "szorst": .5, "nakl": "pn_szyld_kaw.png"}
P["pn_zegar"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [44, 44, 46], "szorst": .5, "nakl": "pz_zegar.png"}  # „Czas bydgoski” — tarcza

P["mo_drewno_czerw"] = {"tex": "lacquered_cherry_wood", "m": 1.0, "kol": [104, 40, 28], "szorst": .4}       # budka z lodami
P["mo_wafel"] = {"tex": "weathered_brown_planks", "m": .3, "kol": [204, 154, 88], "szorst": .8, "nakl": "mo_wafel.png"}   # rożek: kratka wafla
P["mo_lodziarnia_kafle"] = {"tex": "grey_tiles", "m": 1.2, "kol": [238, 232, 218], "szorst": .35}        # wnętrze lodziarni
P["mo_lodziarnia_sufit"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [246, 244, 238], "szorst": 1.0}
P["mo_lampa"] = {"tex": None, "kol": [255, 248, 230], "szorst": .4, "emisja": 2.0}
P["mo_szyba_lodziarnia"] = {"tex": None, "kol": [190, 205, 210], "szorst": .04, "metal": .1, "przezr": .18}   # szyby okienka i lady
P["mo_chlodziarka"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [226, 228, 230], "szorst": .3}
for _k in ("mo_lody_karta1", "mo_lody_karta2"):                                             # karty smaków na okiennicach
    P[_k] = {"tex": "lakier_blacha", "m": 2.5, "kol": [40, 16, 12], "szorst": .45, "nakl": _k + ".png"}
P["mo_witryna_slodycze"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [250, 236, 240], "szorst": .4, "nakl": "mo_witryna_slodycze.png"}
P["mo_lody_menu"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [30, 30, 32], "szorst": .5, "nakl": "mo_lody_menu.png"}
for _k, _c in (("mo_lody_sm", [248, 242, 222]), ("mo_lody_cz", [104, 62, 40]), ("mo_lody_tr", [238, 128, 150]), ("mo_lody_pi", [170, 206, 120]),
               ("mo_lody_ma", [250, 186, 70]), ("mo_lody_ja", [128, 72, 150]),
               ("mo_lody_cy", [246, 236, 150]), ("mo_lody_ml", [214, 70, 104]), ("mo_lody_ka", [196, 140, 82]), ("mo_lody_st", [244, 240, 232])):
    P[_k] = {"tex": "tynk_plamy", "m": .4, "kol": _c, "szorst": .55}
P["mo_wafel_brzeg"] = {"tex": "weathered_brown_planks", "m": .3, "kol": [186, 132, 70], "szorst": .8}           # brzeg rożka
P["mo_drewno_ciemne"] = {"tex": "lacquered_cherry_wood", "m": 1.0, "kol": [70, 28, 22], "szorst": .45}       # portal lodziarni: cokół, ramki
P["mo_czarny_lak"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [24, 22, 22], "szorst": .3}                  # owalna tablica „Lody”
P["mo_lody_obraz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [214, 170, 112], "szorst": .5, "nakl": "mo_lody_obraz.png"}
P["mo_lody_foto"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [238, 176, 196], "szorst": .35, "nakl": "mo_lody_foto.png"}
P["mo_lody_plakaty"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 40, 36], "szorst": .5, "nakl": "mo_lody_plakaty.png"}
P["mo_przejazd"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [150, 60, 52], "szorst": 1.0}                    # przejazd za bramą (czerwone wnętrze)
P["mo_cegla_nowa"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [146, 70, 52], "szorst": .85}              # Jatki 6: czerwona cegła licowa
P["mo_cegla_wieza"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [255, 150, 96], "szorst": .85}             # wieża Jatki 6: cegła w skali
P["mo_cegla_m2"] = {"tex": "red_bricks_04", "m": 1.0, "kol": [128, 66, 56], "szorst": .85}                # 2 Kręta: ciemnoczerwona cegła licowa (IMG_3238)
# 2.12 19:56: figury muzyków na Kręta 3 / Podwale 1 (pliki właściciela, prywatne, do zaszyfrowanej paczki)
P["ej_perkusista"] = {"tex": None, "kol": [255, 255, 255], "szorst": .8, "alfa": "ej_perkusista.png", "prywatny": True}
P["ej_sax_kaszkiet"] = {"tex": None, "kol": [255, 255, 255], "szorst": .8, "alfa": "ej_sax_kaszkiet.png", "prywatny": True}
P["ej_wokalista"] = {"tex": None, "kol": [255, 255, 255], "szorst": .8, "alfa": "ej_wokalista.png", "prywatny": True}
P["ej_gitarzysta"] = {"tex": None, "kol": [255, 255, 255], "szorst": .8, "alfa": "ej_gitarzysta.png", "prywatny": True}
P["ej_sax_stojacy"] = {"tex": None, "kol": [255, 255, 255], "szorst": .8, "alfa": "ej_sax_stojacy.png", "prywatny": True}
P["ej_kontrabasista"] = {"tex": None, "kol": [255, 255, 255], "szorst": .8, "alfa": "ej_kontrabasista.png", "prywatny": True}
P["ej_sopranista"] = {"tex": None, "kol": [255, 255, 255], "szorst": .8, "alfa": "ej_sopranista.png", "prywatny": True}
P["mo_brama_miedz"] = {"tex": "lakier_blacha", "m": 1.0, "kol": [196, 112, 70], "szorst": .5, "metal": .4}   # brama garażu z blachy perforowanej (IMG_3238)
P["mo_cegla_otwor"] = {"tex": None, "kol": [34, 22, 18], "szorst": 1.0}                                         # otwory ażuru (ciemne wnęki)
P["mo_cegla_azur"] = {"tex": "stacked_brick_wall", "m": 1.0, "kol": [172, 84, 54], "szorst": .85, "nakl": "mo_cegla_azur.png"}   # ażurowa cegła wieży
# 1.12 (właściciel 22:28 „w 3D te szyldy”): litery przestrzenne i tablice (rynek_bdg/szyldy3d.py)
for _k, _c in (("mo_litery_biale", [244, 244, 240]), ("mo_litery_pomar", [236, 112, 40]), ("mo_litery_niebieskie", [36, 74, 170]),
               ("mo_litery_ciemne", [70, 54, 44]), ("mo_litery_zolte", [242, 198, 58]), ("mo_litery_zlote", [212, 174, 88]),
               ("mo_litery_kremowe", [240, 232, 212]), ("mo_tablica_szara", [212, 212, 208]), ("mo_tablica_pomar", [226, 98, 56]),
               ("mo_litery_grafit", [86, 88, 92]), ("mo_litery_rozowe", [214, 70, 110]), ("mo_litery_miedz", [176, 104, 62]),
               ("mo_litery_czerwone", [192, 48, 44]), ("mo_tablica_kremowa", [236, 224, 214]), ("pw_szyld_tlo_braz", [92, 58, 38]),
               ("pw_szyld_tlo_granat", [40, 48, 72]), ("pl_szyld_tlo", [96, 60, 40]),
               ("mo_litery_morskie", [34, 150, 150]), ("mo_litery_zloto_ciemne", [176, 122, 26]), ("mo_zloto", [196, 158, 70]),
               ("mo_donica_biala", [236, 236, 232]), ("mo_lody_krem", [246, 240, 226])):
    P[_k] = {"tex": "lakier_blacha", "m": 2.5, "kol": _c, "szorst": .45}
# 1.12 (właściciel 22:00, IMG_2798–2825): blok z marketem na rogu Rynku i Mostowej, ul. Mostowa po obu stronach
# (rynek_bdg/mostowa.py); nazwy firm zmienione
for _k, _c in (("mo_tynk_b", [236, 233, 224]), ("mo_zielona", [198, 202, 180]), ("mo_zielona_orn", [228, 226, 206]), ("mo_ochra", [232, 206, 156]),
               ("mo_ochra_orn", [212, 168, 116]), ("mo_bialy_parter", [238, 236, 230]), ("mo_roz", [234, 194, 180]), ("mo_roz_orn", [238, 226, 208]),
               ("mo_rest", [234, 226, 206]), ("mo_rest_orn", [244, 238, 224]), ("mo_rest_parter", [204, 196, 182]), ("mo_krem", [232, 218, 184]),
               ("mo_czerw", [168, 92, 74]), ("mo_lody", [238, 238, 234]), ("mo_krem_bal", [230, 220, 194])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}
# 2.12 Plac Teatralny i Focha (plac_teatralny.py, IMG_2885–2897)
for _k, _c in (("pt_savoy", [236, 232, 222]), ("pt_savoy_orn", [244, 242, 236]), ("pt_nieb", [196, 208, 210]), ("pt_nieb_jasny", [224, 230, 230]),
               ("pt_nieb_ciemny", [150, 172, 178]), ("pt_nieb_parter", [120, 156, 166]), ("pt_roz", [236, 190, 182]), ("pt_roz_orn", [244, 238, 232]),
               ("pt_roz_parter", [222, 176, 168]), ("f2_tynk", [182, 172, 154]), ("f2_orn", [200, 192, 174]), ("f4_bialy", [238, 236, 230]),
               ("f4_orn", [246, 244, 240]), ("f4_parter", [226, 222, 214]), ("f6_krem", [238, 230, 210]), ("f6_parter", [228, 222, 206]),
               ("f8_piask", [224, 198, 142]), ("f8_orn", [236, 222, 186]), ("f10_szary", [204, 196, 180]), ("f10_orn", [222, 216, 202])):
    P[_k] = {"tex": "tynk_plamy", "m": 2.0, "kol": _c, "szorst": 1.0}
P["f2_tynk"]["tex"] = "tynk_stary"
P["pt_kamien"] = {"tex": "granite_tile_03", "m": 2.2, "kol": [178, 172, 158], "szorst": .85}        # okładzina parteru Savoy
P["f2_kamien"] = {"tex": "castle_wall_varriation", "m": 2.6, "kol": [158, 150, 134], "szorst": .9}         # arkady Focha 2
P["pt_kolumna"] = {"tex": "white_stucco_02", "m": 1.0, "kol": [242, 240, 234], "szorst": .8}
P["pt_rama"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [86, 54, 36], "szorst": .55}
P["pt_rama_jasna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 236, 232], "szorst": .5}
P["f6_rama"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [104, 30, 30], "szorst": .5}
P["f2_miedz"] = {"tex": "blacha_rabek", "m": 1.0, "kol": [92, 150, 128], "szorst": .55}
P["pt_litery_savoy"] = {"tex": None, "kol": [238, 230, 214], "szorst": .5}
for _k, _c in (("pt_czerwony", [204, 40, 46]), ("pt_grafit", [64, 64, 68]), ("pt_nieb_szyld", [30, 86, 164])):
    P[_k] = {"tex": "lakier_blacha", "m": 2.5, "kol": _c, "szorst": .45}
P["mo_kamien"] = {"tex": "granite_tile_03", "m": 1.8, "kol": [214, 200, 176], "szorst": .8}          # okładzina z jasnego piaskowca (blok z marketem)
P["mo_miedz"] = {"tex": "blacha_rabek", "m": 1.0, "kol": [92, 156, 136], "szorst": .55}               # zielona miedź cofniętych pięter
P["mo_rama_grafit"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [58, 60, 62], "szorst": .5}            # ramy okien i ścian kurtynowych
P["mo_fascia"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [46, 48, 50], "szorst": .5}                 # ciemne pasy szyldów
P["mo_roleta"] = {"tex": "painted_metal_shutter", "m": 1.0, "kol": [118, 80, 56], "szorst": .6}       # roleta okna sklepu w wieżyczce
P["mo_corten"] = {"tex": "lakier_blacha", "m": 1.5, "kol": [134, 70, 42], "szorst": .85}               # donice z cortenu na Rynku
for _k, _b in (("mo_szyld_market", "mo_fascia"), ("mo_szyld_moda", "mo_fascia"), ("mo_szyld_bank", "mo_fascia"), ("mo_szyld_piekno", "mo_fascia"), ("mo_szyld_sushi", "mo_fascia"), ("mo_szyld_parking", "mo_fascia"),
               ("mo_szyld_gier", "mo_fascia"), ("mo_szyld_kwiaty", "mo_fascia"), ("mo_szyld_biura", "mo_fascia"), ("mo_szyld_delik", "mo_fascia"), ("mo_szyld_gsm", "mo_zielona"),
               ("mo_szyld_pijalnia", "mo_zielona"), ("mo_szyld_zabawki", "mo_roz"), ("mo_szyld_rest", "mo_rest_parter"), ("mo_szyld_lody", None),
               ("mo_lody_plakat", None)):
    _baza = dict(P[_b]) if _b else {"tex": "lakier_blacha", "m": 2.5, "kol": [96, 52, 38], "szorst": .5}
    if _k == "mo_lody_plakat": _baza["kol"] = [236, 222, 186]
    _baza["nakl"] = _k + ".png"; P[_k] = _baza
P["pz_deska_lawka"] = {"tex": "weathered_brown_planks", "m": 1.0, "kol": [168, 112, 68], "szorst": .7} # ławki przy murku parku
for _k in ("sliwa", "swierk", "cis", "tuja", "rodo", "jalowiec", "zurawki", "pelargonie"):      # karty roślin parku: pz_ros_* bez kolizji (BraxBydgoszcz.Kolizja)
    P["pz_ros_" + _k] = {"tex": None, "kol": [255, 255, 255], "szorst": .9, "alfa": "pz_" + _k + ".png"}
P["pz_kora"] = {"tex": "weathered_brown_planks", "m": .6, "kol": [86, 68, 56], "szorst": .95}                # pnie drzew parku (kolizja)
P["pz_zegar"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [232, 222, 196], "szorst": 1.0, "nakl": "pz_zegar.png"}
P["pz_flaga_miasto"] = {"tex": None, "kol": [245, 245, 245], "szorst": .9, "nakl": "pz_flaga_miasto.png"}
P["pz_flaga_pl"] = {"tex": None, "kol": [245, 245, 245], "szorst": .9, "nakl": "pz_flaga_pl.png"}
P["pz_flaga_ue"] = {"tex": None, "kol": [0, 51, 153], "szorst": .9, "nakl": "pz_flaga_ue.png"}
for _k, _b in (("pz_szyld_info", "pz_zolty_s2"), ("pz_szyld_kat", "pz_bialy_n3"), ("pz_szyld_kat2", "pz_bialy_n3"), ("pz_szyld_kat3", "pz_mieta_n5"),
               ("pz_szyld_flara", "pz_mieta_n5"), ("pz_szyld_opt", "pz_bez_n7")):
    P[_k] = dict(P[_b], nakl=_k + ".png")
P["pz_szyld_fryz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [22, 22, 26], "szorst": .5, "nakl": "pz_szyld_fryz.png"}
P["pz_szyld_biuro"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [70, 44, 32], "szorst": .5, "nakl": "pz_szyld_biuro.png"}

# 7.12 (właściciel 20:50–21:10: „tekstury mają być na wszystkich… upływ czasu ma być widać… te są lepsze” — wybrał na Poly
# Haven chropowate, stare tynki): elewacje Starego Rynku, Długiej, Podwala, Mostowej, Focha i Grodzkiej na jego skanach zamiast
# pochodnej tynk_plamy (z ulicy płaska farba). Skan wybierany po jasności barwy i stały dla budynku (ozdoby, parter i cokół
# tego samego budynku — ten sam skan). Odcień najwyżej ×1,15 średniej skanu: jaśniejsze barwy lekko przygaszone, bo w grze
# odcień > 1 przepalał jasne ściany do płaskiej farby (właściciel: „te jasne to nie są tekstury”). Bloki 28–38 bez zmian.
import zlib
RYNEK_ELEWACJE = ("k_", "dl_", "pw_", "pn_", "pt_", "pz_", "pl_", "mo_", "f4_", "f6_", "f8_", "f10_", "kub_", "p5_")
TYNKI_SKANY = {"jasne": ("medieval_wall_01", "white_rough_plaster", "rough_concrete", "preconcrete_wall_001"),
               "zolte": ("rough_plaster_broken", "rough_plaster_broken", "medieval_wall_01"),
               "czerwone": ("red_plaster_weathered", "red_plaster_weathered", "preconcrete_wall_001"),
               "zielone": ("blue_plaster_weathered",),
               "niebieskie": ("blue_plaster_wall", "blue_plaster_weathered"),
               "oficyny": ("rough_plaster_brick", "rough_plaster_brick_02", "rough_plaster_03")}
SREDNIE.update({"medieval_wall_01": [.789, .693, .567], "white_rough_plaster": [.716, .71, .681], "preconcrete_wall_001": [.715, .615, .516],
                "rough_concrete": [.723, .71, .613], "rough_plaster_broken": [.599, .494, .349], "rough_plaster_03": [.568, .502, .439],
                "rough_plaster_brick": [.473, .41, .304], "rough_plaster_brick_02": [.503, .424, .321], "red_plaster_weathered": [.583, .405, .32],
                "blue_plaster_wall": [.45, .592, .668], "blue_plaster_weathered": [.53, .645, .626]})
_DOPISKI = ("_orn", "_parter", "_bal", "_fuga", "_bon", "_cokol", "_pas", "_sufit", "_ma", "_ja", "_ml", "_tr", "_cy", "_cz", "_ka", "_pi", "_sm", "_st")
_KOL0 = {k: list(v["kol"]) for k, v in P.items() if "kol" in v}


def _jas(c): return (.2126 * c[0] + .7152 * c[1] + .0722 * c[2]) / 255


def _skan_elewacji(k, v):
    """21:23 (właściciel: „wysłałem ci fajne tynki z fajnymi kolorami… te kolory mi się nie podobają”): tynk w SWOIM kolorze
    ze skanu (odcień 1), wybrany z rodziny barwy budynku ze zdjęcia; parter, cokół i ozdoby — ten sam skan, przyciemniony tak
    jak na zdjęciu względem ściany."""
    baza = k
    for d in _DOPISKI:
        if baza.endswith(d): baza = baza[: -len(d)]
    c0 = _KOL0.get(baza, v["kol"]); r, g, b = (x / 255 for x in c0)
    if "oficyna" in baza: rod = "oficyny"
    elif b > r + .02: rod = "niebieskie"
    elif g > r + .02 and g > b: rod = "zielone"
    elif r - b > .25 and r - g > .2: rod = "czerwone"
    elif r - b > .2: rod = "zolte"
    else: rod = "jasne"
    t = TYNKI_SKANY[rod][zlib.crc32(baza.encode()) % len(TYNKI_SKANY[rod])]
    f = 1.0 if baza == k else min(1.1, max(.35, _jas(v["kol"]) / max(_jas(c0), 1)))
    return t, [round(255 * a * f) for a in SREDNIE[t]]


# 8.12 22:12–22:15 (właściciel na zbliżeniu tynku bloku: „to nie są tekstury, wszystkie te gówniane zakazane w grze, wszystkie…
# to szpeci moją grę”, „Stary Rynek — tekstury moje, zaakceptowane, w dobrej jakości, wszędzie”, „tak samo ma być widać upływ
# czasu w grze”, „jeżeli gdzie zobaczę tę teksturę w twoim mieście…”): pochodne tynki robione przeze mnie z odbarwionych skanów
# (tynk_plamy, tynk_kamienica, tynk_stary) są ZAKAZANE W CAŁYM MIEŚCIE — 7.12 zeszły tylko ze starówki, zostały na blokach
# 28–40, Pestalozziego, szpitalu, Golden Dragon i spichrzach. Teraz każdy taki materiał dostaje skan z listy właściciela
# (TYNKI_SKANY, wybrane przez niego 7.12 — stare tynki, widać upływ czasu):
#   • starówka (RYNEK_ELEWACJE) — jak od 7.12: tynk w swoim kolorze ze skanu;
#   • reszta miasta (bloki, szpital, wnętrza) — skan z rodziny barwy materiału, jeden na cały blok; barwa materiału ze zdjęcia
#     zostaje (pasy bloków, czarne ściany sali), rozjaśnienie najwyżej ×1,15 średniej skanu (reguła 7.12: jaśniej = płaska farba).
ZAKAZANE_TYNKI = ("tynk_plamy", "tynk_kamienica", "tynk_stary")
import re as _re
_BLOK4 = _re.compile(r"^(?:pole_[ab]|szczyt4|pas_dol)_(\d+)$")


def _skan_poza_starowka(k, v):
    c0 = v["kol"]; r, g, b = (x / 255 for x in c0)
    if b > r + .02: rod = "niebieskie"
    elif g > r + .02 and g > b: rod = "zielone"
    elif r - b > .25 and r - g > .2: rod = "czerwone"
    elif r - b > .2: rod = "zolte"
    else: rod = "jasne"
    m = _BLOK4.match(k); baza = "blok4_" + m.group(1) if m else k
    t = TYNKI_SKANY[rod][zlib.crc32(baza.encode()) % len(TYNKI_SKANY[rod])]
    return t, [min(int(c), round(255 * a * 1.15)) for c, a in zip(c0, SREDNIE[t])]


# 22:16 („tylko i wyłącznie te, co ostatnio podesłałem, plus normalne cegły różnego typu, płytki, kamienie… nic, co psuje
# jakość”): tynk elewacji w R1 WYŁĄCZNIE ze skanów z jego listy — także tam, gdzie był skan white_stucco_02 (wieżowce 28a–34a,
# opaski, Stary Port; 25.11 na blokach nazwał go „kaszą”). Cegły, kamień, płytki, beton, drewno — zwykłe skany jak dotąd.
TYNK_SPOZA_LISTY = ZAKAZANE_TYNKI + (ST,)
for _k, _v in P.items():
    if _v.get("tex") not in TYNK_SPOZA_LISTY: continue
    if _k.startswith(RYNEK_ELEWACJE) and _v["tex"] != ST:
        _v["tex"], _v["kol"] = _skan_elewacji(_k, _v); _v["m"] = 2.5
    else:
        _v["tex"], _v["kol"] = _skan_poza_starowka(_k, _v)
        if _v.get("m", 2.0) >= 1.5: _v["m"] = 2.5

# 8.12 (właściciel 21:37, Street View 06.2025: „urząd miasta… sprawdź, czy zrobiłeś dobrze, bo on chyba nie wygląda podobnie”).
# Po regule 7.12 urząd dostał losowo skan betonowy (preconcrete_wall_001: 182/157/132 — szarobeżowy), a jest kremowobiały.
# 22:13 („tekstury moje, zaakceptowane… wszędzie”, „ma być widać upływ czasu”): urząd na JEGO jasnym tynku
# (white_rough_plaster z TYNKI_SKANY), rozjaśnionym do granicy ×1,15 — biały, ale stary tynk, nie świeża farba. Opaski
# i gzymsy urzędu w tym samym tynku (pz_bialy_urz); ramy okien wiśniowe jak na zdjęciu.
for _k, _f in (("pz_krem", 1.15), ("pz_krem_bon", 1.09), ("pz_skrzydlo", 1.13), ("pz_bialy_urz", 1.15)):
    P[_k] = {"tex": "white_rough_plaster", "m": 2.5, "kol": [round(255 * a * _f) for a in SREDNIE["white_rough_plaster"]], "szorst": 1.0}
P["pz_rama"] = dict(P["pz_rama"], kol=[124, 50, 42])

# 8.12 — STADION ŻUŻLOWY (stadion.py, zdjęcia IMG_3941–3945). 8.12 wieczór (właściciel: „nie chcę choćby jednej rzeczy bez
# tekstury”): każda powierzchnia ze skanu Poly Haven w jego fakturze — malowana stal i plastik: painted_plaster_wall
# (jasne barwy), blue_metal_plate (granat, niebieski), rusty_painted_metal (czerwień), green_metal_rust (zielone krzesełka
# trybuny głównej), painted_concrete (morska kratownica), metal_plate_02 (ciemne ramy, obudowy lamp); tynk budynku
# klubowego plastered_wall_02 (kremowy, IMG_3945); dach corrugated_iron; membrana hali rough_linen; bramy garaży
# painted_metal_shutter; nawierzchnia toru gravelly_sand, pas obiegowy dirt_floor, murawa grass004
SREDNIE.update({"leather_white": [.587, .575, .501], "white_planks_clean": [.708, .653, .617], "blue_painted_planks": [.333, .396, .398], "concrete_wall_001": [.575, .559, .529]})   # 9.12: banda, krawężnik
SREDNIE.update({"gravelly_sand": [.572, .434, .299], "dirt_floor": [.715, .547, .391],
                "green_metal_rust": [.247, .301, .203], "painted_plaster_wall": [.670, .638, .626], "painted_concrete": [.284, .415, .310],
                "painted_concrete_02": [.336, .325, .300], "rusty_painted_metal": [.426, .233, .171], "blue_metal_plate": [.161, .244, .300],
                "metal_plate_02": [.330, .285, .241], "plastered_wall_02": [.731, .695, .641], "rough_linen": [.569, .671, .806],
                "corrugated_iron": [.666, .701, .684], "painted_metal_shutter": [.502, .516, .527]})
_T = lambda tex, kol, sz=.95, m=1.5, met=0.0: {"tex": tex, "m": m, "kol": kol, "szorst": sz, **({"metal": met} if met else {})}
_BIEL = lambda kol, sz=.95, m=1.5: _T("painted_plaster_wall", kol, sz, m)
P.update({
    "st_zuzel": {"tex": "gravelly_sand", "m": 3.0, "kol": [155, 123, 91], "szorst": 1.0},
    "st_koleina": _T("gravelly_sand", [126, 97, 71], .91, 3.0),
    "st_luzny": _T("gravelly_sand", [167, 134, 103], 1., 3.0),
    "st_pas_ziemia": {"tex": "dirt_floor", "m": 3.0, "kol": [170, 140, 108], "szorst": 1.0},
    "st_murawa": {"tex": "grass004", "m": 3.0, "kol": [84, 132, 52], "szorst": 1.0},
    "st_linia_startu": {"tex": "white_rough_plaster", "m": 1.5, "kol": [232, 230, 222], "szorst": .95},   # 9.12: wapno na żużlu — jasny skan
    "st_kraweznik": {"tex": "concrete_wall_001", "m": 2.0, "kol": [236, 236, 232], "szorst": .8},
    "st_beton_trybuny": {"tex": "rough_concrete", "m": 3.0, "kol": [172, 170, 162], "szorst": .95},
    "st_schody": {"tex": "rough_concrete", "m": 3.0, "kol": [150, 148, 142], "szorst": .95},
    "st_front_tryb": _T("plastered_wall_02", [222, 218, 206], .9, 2.5),                 # IMG_3942: jasna ściana pod rzędami
    "st_front_szary": _T("painted_concrete_02", [176, 174, 168], .9, 2.5),
    "st_wejscie_czerw": _T("rusty_painted_metal", [176, 36, 38], .95, 2.0),               # IMG_3942: czerwone murki wejść
    "st_otwor": _T("metal_plate_02", [38, 38, 40], .95, 1.5),
    "st_krzeslo_ziel": _T("leather_white", [32, 115, 96], .42, .65),                   # IMG_3942: ciemnozielone
    "st_krzeslo_biale": _T("leather_white", [239, 240, 234], .44, .65),
    "st_krzeslo_czerw": _T("leather_white", [203, 33, 55], .43, .65),
    "st_krzeslo_nieb": _T("blue_metal_plate", [44, 76, 146], .95, 1.0),
    "st_krzeslo_szare": _T("painted_concrete_02", [150, 150, 152], .95, 1.0),
    "st_krzeslo_bordo": _T("rusty_painted_metal", [138, 50, 40], .95, 1.0),              # IMG_3943: stare, czerwonobrązowe
    "st_krzeslo_roz": _BIEL([206, 120, 132], .95, 1.0),
    "st_banda_biala": _T("white_planks_clean", [232, 232, 230], .9, 2.4), "st_banda_granat": _T("blue_painted_planks", [30, 44, 86], .9, 2.4),
    "st_banda_czerw": _T("rusty_painted_metal", [176, 36, 38], .95, 2.0), "st_banda_zolta": _BIEL([236, 196, 30], .95, 2.0),
    "st_banda_tyl": _T("white_planks_clean", [190, 188, 182], .9, 2.4),
    "st_banda_dmuch_b": _T("leather_white", [226, 228, 230], .6, 1.5), "st_banda_dmuch_g": _T("leather_white", [30, 46, 96], .6, 1.5),   # 9.12: poduszki z PCV (skan skóry/winylu)
    "st_bramka": _BIEL([240, 240, 238], .95, .2), "st_siatka": _BIEL([236, 236, 236], .95, .2),
    "st_tynk_klub": _T("plastered_wall_02", [196, 190, 160], .95, 3.0),                  # IMG_3945: kremowy z zielonkawym odcieniem
    "st_pawilon": _BIEL([236, 236, 232], .95, 2.0),
    "st_dach_plaski": {"tex": "bitumen", "m": 4.0, "kol": [70, 70, 72], "szorst": 1.0},
    "st_szklo": {"tex": None, "kol": [72, 117, 126], "szorst": .055, "metal": .17, "przezr": .39},                     # IMG_3945: zielononiebieskie, lustrzane
    "st_rama": _T("metal_plate_02", [62, 64, 66], .95, 1.0, .2), "st_rama_biala": _BIEL([236, 236, 232], .95, 1.0),
    "st_parapet": _T("metal_plate_02", [150, 150, 148], .95, 1.0, .2),
    "st_kratownica": _T("painted_concrete", [40, 100, 94], .95, 1.0),                    # IMG_3941/3942/3945: morska
    "st_dach": _T("corrugated_iron", [150, 188, 182], .95, 2.0, .2),                     # IMG_3943: od góry jasnomorska
    "st_dach_spod": _T("corrugated_iron", [92, 120, 116], .95, 2.0, .2),
    "st_maszt_czerw": _T("rusty_painted_metal", [188, 34, 38], .95, 1.0), "st_maszt_bialy": _BIEL([236, 236, 234], .95, 1.0),
    "st_lampa_obud": _T("metal_plate_02", [72, 70, 66], .95, 1.0, .2),
    # 9.12: maszyna startowa i sygnalizacja toru (FIM 79.7.3–79.7.5). Taśma: biała tkana (rough_linen); klosze świateł zgaszone są
    # ciemne, w grze zapala je emisja (BraxZuzelStart) — osobne materiały, bo świecą niezależnie
    "st_tasma": _T("leather_white", [244, 244, 240], .7, .3),
    # 9.12, 04:55 właściciel: „Szyld BDG klub Żużlowy” — baner na kratownicy dachu od parkingu i szyld na pawilonie od toru
    "st_baner_klub": {"tex": "leather_white", "m": 1.0, "kol": [240, 239, 234], "szorst": .75, "nakl": "st_baner_klub.png"},
    "st_szyld_klub": {"tex": "leather_white", "m": 1.0, "kol": [240, 239, 234], "szorst": .6, "nakl": "st_szyld_klub.png"},
    "st_baner_tyl": _T("leather_white", [200, 200, 196], .8, 1.0),
    "st_swiatlo_zielone": _T("blue_metal_plate", [24, 96, 44], .35, .5), "st_swiatlo_czerwone": _T("blue_metal_plate", [110, 22, 22], .35, .5),
    "st_swiatlo_zolte": _T("blue_metal_plate", [136, 98, 16], .35, .5),
    "st_wykl_czerwony": _T("blue_metal_plate", [110, 22, 22], .35, .5), "st_wykl_niebieski": _T("blue_metal_plate", [22, 44, 124], .35, .5),
    "st_wykl_zielony": _T("blue_metal_plate", [24, 96, 44], .35, .5), "st_wykl_zolty": _T("blue_metal_plate", [140, 122, 20], .35, .5),
    "st_porecz_biala": _BIEL([236, 236, 234], .95, .2), "st_porecz_szara": _T("painted_concrete_02", [150, 152, 154], .95, .2),
    "st_porecz_ciemna": _T("metal_plate_02", [60, 60, 62], .95, .5, .2),
    "st_hol": _T("large_floor_tiles_02", [146, 147, 148], .46, 2.4),
    "st_park_sciana": _T("white_rough_plaster", [222, 222, 215], .85, 1.8),
    "st_park_panel": _T("metal_plate_02", [55, 62, 71], .56, 1.2, .28),
    "st_park_mata": _T("rubber_tiles", [29, 31, 33], .93, .95),
    "st_park_stal": _T("metal_plate", [174, 180, 186], .29, .65, .65),
    "st_park_czerwony": _BIEL([198, 32, 38], .48),
    "st_park_niebieski": _BIEL([30, 88, 187], .48),
    "st_park_zielony": _BIEL([32, 142, 89], .48),
    "st_park_zolty": _BIEL([242, 184, 34], .48),
    **{"st_nr_%02d"%n: {"tex": "metal_plate_02", "kol": [255,255,255], "m": 1., "szorst": .54,
                           "nakl": "nr_%02d.png"%n} for n in range(1,21)},
    "st_brama_garaz": _T("painted_metal_shutter", [52, 94, 170], .95, 1.5, .2),          # IMG_3943: niebieskie bramy od placu
    "st_park_belka": _T("metal_plate_02", [60, 62, 66], .95, 1.0, .2), "st_park_posadzka": {"tex": BET, "m": 2.5, "kol": [150, 150, 148], "szorst": .9},
    "st_stol": {"tex": "metal_plate", "m": 1.0, "kol": [120, 122, 126], "szorst": .4, "metal": .6},
    "st_skrzynka": _T("rusty_painted_metal", [192, 40, 36], .95, 1.0), "st_opona": {"tex": "rubber_tiles", "m": 1.0, "kol": [34, 34, 36], "szorst": .9},
    "st_plot_nieb": _T("blue_metal_plate", [28, 84, 176], .95, 1.0, .2), "st_plot_zolty": _BIEL([236, 200, 40], .95, 1.0),   # IMG_3945
    "st_plot_braz": _T("rusty_painted_metal", [150, 92, 52], .95, 1.0),                   # IMG_3943: płot u stóp łuku płd.
    "st_membrana": _T("rough_linen", [226, 228, 206], .95, 2.0), "st_membrana_spod": _T("rough_linen", [200, 202, 186], .8, 2.0),
    "st_luk_namiotu": _T("metal_plate_02", [96, 98, 96], .95, 1.0, .2),
})

# 8.12 (właściciel 22:45: „rynny… detale wszędzie”): rynny i rury spustowe (rynny.py) ze skanów z listy pobierania —
# cynk naturalny z patyną, blacha grafitowa, stary brąz z zaciekami rdzy, dolny odcinek z żeliwa. Bez lakier_blacha.
P.update({
    "rynna_cynk": {"tex": "metal_plate_02", "m": 2.0, "kol": [132, 134, 134], "szorst": .65, "metal": .5},
    "rynna_grafit": {"tex": "metal_plate_02", "m": 2.0, "kol": [60, 62, 66], "szorst": .7, "metal": .3},
    "rynna_braz": {"tex": "rusty_painted_metal", "m": 2.0, "kol": [98, 64, 48], "szorst": .85, "metal": .1},
    "rynna_zeliwo": {"tex": "metal_plate_02", "m": 2.0, "kol": [46, 46, 48], "szorst": .9, "metal": .2},
})

# 9.12 (właściciel 05:34, Długa 76 ze zdjęcia IMG_3101: „jakie on ma gzymsy… tekstury… szyby… tragedia”): pierwszy budynek
# 1:1 metodą Miasta Mistrzów (rynek_bdg/dluga76.py). Barwy zmierzone na zdjęciu (elewacja północna w cieniu, sRGB). Każda
# barwa ≤ średniej skanu (mnożnik nigdy nie rozjaśnia — 9.12): tynk ochra na gładkim white_stucco (wybór właściciela 06:31),
# sztukateria na white_rough_plaster (lista, „jasne”), granit filarów — jasnoszary beton (concrete_wall_001
# 147/143/135; zmierzone 154/151/148 — najbliższy jasny skan kamienia), drewno witryn teak_veneer przyciemnione do ciemnego brązu.
SREDNIE.update({"teak_veneer": [.688, .509, .34], "floor_tiles_06": [.476, .437, .42], "oak_veneer_01": [.632, .494, .343]})
P.update({
    # 9.12, 06:31 właściciel (arkusz: 2 — skan z listy 7.12 medieval_wall_01, wyglądał jak marmur; 3 — gładki white_stucco):
    # „Może być 3” — gładki tynk jak na zdjęciu, upływ czasu z mapy zabrudzeń (brud.py)
    "d76_tynk": {"tex": "white_stucco", "m": 2.5, "kol": [196, 152, 81], "szorst": 1.0, "brud_uv2": "d76_brud.png"},
    "d76_tynk_pas": {"tex": "white_stucco", "m": 2.5, "kol": [201, 157, 74], "szorst": 1.0, "brud_uv2": "d76_brud.png"},
    "d76_tynk_bok": {"tex": "white_stucco", "m": 2.5, "kol": [190, 147, 79], "szorst": 1.0},
    "d76_sztukateria": {"tex": "white_rough_plaster", "m": 1.5, "kol": [176, 170, 160], "szorst": .95},
    "d76_granit": {"tex": "concrete_wall_001", "m": 1.2, "kol": [154, 151, 148], "szorst": .55},
    "d76_drewno": {"tex": "teak_veneer", "m": 1.0, "kol": [96, 64, 50], "szorst": .45},
    "d76_pcv": {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 236, 232], "szorst": .35},
    "d76_rama_okna": {"tex": "lakier_blacha", "m": 2.5, "kol": [232, 232, 228], "szorst": .4},
    "d76_roleta": {"tex": "lakier_blacha", "m": .8, "kol": [184, 184, 193], "szorst": .6},
    "d76_szyba": {"tex": None, "kol": [70, 82, 88], "szorst": .03, "metal": .0, "przezr": .3},
    "d76_dach": {"tex": "blacha_rabek", "m": 3.6, "kol": [84, 52, 48], "szorst": .55, "metal": .3},
    "d76_lampa": {"tex": None, "kol": [255, 214, 160], "szorst": .3, "emisja": 2.2},
    "d76_wn_posadzka": {"tex": "floor_tiles_06", "m": 1.2, "kol": [74, 70, 68], "szorst": .5},
    "d76_wn_sciana": {"tex": "plaster_grey_04", "m": 2.5, "kol": [118, 102, 88], "szorst": .9},
    "d76_wn_biala": {"tex": "white_rough_plaster", "m": 2.5, "kol": [182, 180, 174], "szorst": .9},
    "d76_wn_sufit": {"tex": "white_rough_plaster", "m": 2.5, "kol": [170, 168, 162], "szorst": .95},
    "d76_blat": {"tex": "dark_wood", "m": 1.0, "kol": [62, 34, 22], "szorst": .4},
    "d76_menu": {"tex": "lakier_blacha", "m": 1.0, "kol": [34, 34, 34], "szorst": .5},
    "d76_atm": {"tex": "lakier_blacha", "m": 1.0, "kol": [44, 44, 48], "szorst": .4, "metal": .4},
    "d76_stolek_zolty": {"tex": "lakier_blacha", "m": 1.0, "kol": [196, 160, 52], "szorst": .35, "metal": .2},
    "d76_stolek_czerwony": {"tex": "lakier_blacha", "m": 1.0, "kol": [160, 62, 58], "szorst": .35, "metal": .2},
    "d76_szyld_atm": {"tex": "lakier_blacha", "m": 1.0, "kol": [240, 240, 240], "szorst": .5, "nakl": "d76_szyld_atm.png"},
    "d76_szyld_asia": {"tex": "lakier_blacha", "m": 1.0, "kol": [240, 240, 240], "szorst": .5, "nakl": "d76_szyld_asia.png"},
})
# 9.12 (właściciel 10:22: „Pracuj dalej cały czas”): Długa 74 1:1 (rynek_bdg/dluga74.py), barwy zmierzone na IMG_3101 (cień):
# tynk kremowy gładki jak 76 (white_stucco), detal ochrowy na skanie piaskowca-tynku medieval_wall_01 (opaski, naczółek,
# gzymsy, obramienia szczytu), cokół z cegły, łupek dachu, hełm z blachy, szyba witryny zaklejona mleczną folią
P.update({
    "d74_tynk": {"tex": "white_stucco", "m": 2.5, "kol": [180, 168, 152], "szorst": 1.0, "brud_uv2": "d74_brud.png"},
    "d74_tynk_bok": {"tex": "white_stucco", "m": 2.5, "kol": [176, 164, 148], "szorst": 1.0},
    "d74_detal": {"tex": "medieval_wall_01", "m": 1.5, "kol": [160, 136, 100], "szorst": .95},
    "d74_cegla": {"tex": "red_bricks_04", "m": 1.2, "kol": [102, 51, 40], "szorst": .9},
    "d74_drewno": {"tex": "teak_veneer", "m": 1.0, "kol": [117, 79, 59], "szorst": .45},
    "d74_drzwi": {"tex": "dark_wood", "m": 1.0, "kol": [30, 18, 16], "szorst": .4},
    "d74_folia": {"tex": None, "kol": [148, 154, 145], "szorst": .4},
    "d74_dach": {"tex": "roof_slates_02", "m": 2.0, "kol": [71, 61, 59], "szorst": .7},
    "d74_helm": {"tex": "blacha_rabek", "m": 1.0, "kol": [136, 129, 115], "szorst": .5, "metal": .3},
})
# 9.12: Długa 72 1:1 (rynek_bdg/dluga72.py), barwy z IMG_3101 (cień)
P.update({
    "d72_tynk": {"tex": "white_stucco", "m": 2.5, "kol": [194, 186, 175], "szorst": 1.0, "brud_uv2": "d72_brud.png"},
    "d72_tynk_bok": {"tex": "white_stucco", "m": 2.5, "kol": [188, 180, 170], "szorst": 1.0},
    "d72_detal": {"tex": "medieval_wall_01", "m": 1.5, "kol": [160, 142, 119], "szorst": .95},
    "d72_granit": {"tex": "granite_tile", "m": 1.8, "kol": [90, 82, 74], "szorst": .35},
    "d72_dach": {"tex": "blacha_rabek", "m": 3.6, "kol": [150, 147, 146], "szorst": .5, "metal": .4},
    "d72_rama_okna": {"tex": "teak_veneer", "m": 1.0, "kol": [100, 66, 50], "szorst": .45},
    "d72_szyld": {"tex": "lakier_blacha", "m": 1.0, "kol": [240, 240, 240], "szorst": .5, "nakl": "d72_szyld.png"},
    "d72_znak": {"tex": "lakier_blacha", "m": 1.0, "kol": [240, 240, 240], "szorst": .5, "nakl": "d72_znak.png"},
})
# 9.12: Długa 70 (rynek_bdg/dluga70.py), barwy z IMG_3101/3102: tynk jasny szaroliliowy, opaski białe, dach szaroniebieski
P.update({
    "d70_tynk": {"tex": "white_stucco", "m": 2.5, "kol": [172, 166, 166], "szorst": 1.0, "brud_uv2": "d70_brud.png"},
    "d70_tynk_bok": {"tex": "white_stucco", "m": 2.5, "kol": [168, 162, 162], "szorst": 1.0},
    "d70_detal": {"tex": "white_stucco", "m": 1.5, "kol": [200, 197, 195], "szorst": .9},
    "d70_dach": {"tex": "blacha_rabek", "m": 3.6, "kol": [118, 128, 133], "szorst": .5, "metal": .4},
})
# 9.12: Długa 66 (rynek_bdg/dluga66.py), barwy z IMG_3091 (cień)
P.update({
    "d66_tynk": {"tex": "white_stucco", "m": 2.5, "kol": [170, 158, 146], "szorst": 1.0, "brud_uv2": "d66_brud.png"},
    "d66_tynk_bok": {"tex": "white_stucco", "m": 2.5, "kol": [166, 154, 142], "szorst": 1.0},
    "d66_detal": {"tex": "white_stucco", "m": 1.5, "kol": [176, 170, 164], "szorst": .9},
    "d66_okap": {"tex": "dark_wood", "m": 1.5, "kol": [46, 38, 36], "szorst": .6},
    "d66_drewno": {"tex": "dark_wood", "m": 1.0, "kol": [40, 28, 26], "szorst": .45},
})
# 9.12: Długa 64 (rynek_bdg/dluga64.py), barwy z IMG_3091 (cień)
SREDNIE.setdefault("sandstone_blocks_08", [.647, .574, .456])
SREDNIE.setdefault("cobblestone_pavement", [.42, .388, .345])
SREDNIE.setdefault("concrete_pavement", [.497, .455, .4])
P.update({
    "d64_tynk": {"tex": "white_stucco", "m": 2.5, "kol": [185, 159, 137], "szorst": 1.0, "brud_uv2": "d64_brud.png"},
    "d64_tynk_bok": {"tex": "white_stucco", "m": 2.5, "kol": [180, 155, 134], "szorst": 1.0},
    "d64_detal": {"tex": "white_stucco", "m": 1.5, "kol": [194, 188, 185], "szorst": .9},
    "d64_piaskowiec": {"tex": "sandstone_blocks_08", "m": 2.0, "kol": [165, 148, 132], "szorst": .9},
    "d64_drewno": {"tex": "dark_wood", "m": 1.0, "kol": [42, 22, 13], "szorst": .45},
    "d64_nadbudowa": {"tex": "lakier_blacha", "m": 2.0, "kol": [122, 62, 46], "szorst": .5, "metal": .3},
    "d64_rama_okna": {"tex": None, "kol": [64, 42, 32], "szorst": .75},
    "d64_okap": {"tex": "dark_wood", "m": 1.0, "kol": [46, 38, 46], "szorst": .6},
})
# 9.12: Podwale 15 (rynek_bdg/podwale15.py), barwy z IMG_3098/3103 (cień); różowa część obrysu w generatorze (dl_p15_r)
P.update({
    "p15_tynk_a": {"tex": "white_stucco", "m": 2.5, "kol": [222, 220, 214], "szorst": 1.0, "brud_uv2": "p15a_brud.png"},
    "p15_tynk_b": {"tex": "white_stucco", "m": 2.5, "kol": [222, 220, 214], "szorst": 1.0, "brud_uv2": "p15b_brud.png"},
    "p15_tynk_c": {"tex": "white_stucco", "m": 2.5, "kol": [222, 220, 214], "szorst": 1.0, "brud_uv2": "p15c_brud.png"},
    "p15_tynk_bok": {"tex": "white_stucco", "m": 2.5, "kol": [212, 210, 204], "szorst": 1.0},
    "p15_detal": {"tex": "white_stucco", "m": 1.5, "kol": [232, 230, 224], "szorst": .9},
    "p15_zolty": {"tex": "white_stucco", "m": 1.5, "kol": [196, 178, 128], "szorst": .95},
    "p15_bez": {"tex": "white_stucco", "m": 1.5, "kol": [190, 170, 130], "szorst": .95},
    "p15_okap": {"tex": "dark_wood", "m": 1.0, "kol": [70, 52, 40], "szorst": .6},
    "p15_drewno": {"tex": "dark_wood", "m": 1.0, "kol": [92, 50, 30], "szorst": .45},
    "p15_rama_sklepu": {"tex": "dark_wood", "m": 1.0, "kol": [86, 52, 34], "szorst": .45},
    "p15_szyld": {"tex": "lakier_blacha", "m": 1.0, "kol": [240, 240, 240], "szorst": .5, "nakl": "p15_szyld.png"},
})

# 9.12 (właściciel o froncie marketu: „najgorsze gówno… ma być sztos”; Street View 10.2025, 7 zdjęć): beżowe płyty z fugami
# w siatce (skan sandstone_blocks_08, rząd ok. 0,6 m — zamiast poziomych listew cladding_03), parter przęseł z czystych jasnych
# płyt kompozytowych (lakier_blacha — wcześniej white_rough_plaster z zaciekami, na zdjęciach tego nie ma), biała wieża
# i przychodnia z tych samych płyt, pergola na dachu i jej lamele z lakierowanej blachy; banery, plakaty i szyldy jako naklejki
P["market_plytki"] = {"tex": "sandstone_blocks_08", "m": 4.0, "kol": [214, 196, 164], "szorst": .85}   # 10.12 03:34–03:36 („za szary… nie płaskie”): ciepły kamień z reliefem   # 10.12 (wzór właściciela): gładkie beżowe płyty z cienką fugą
P["market_szklo_klatka"] = {"tex": None, "kol": [138, 160, 172], "szorst": .05, "metal": .45, "okno": True}   # 10.12: szyba jak na Rynku (BydgoszczOkno)
# 10.12 03:35 (właściciel: „szyby zjebałeś… nie trzymasz jak na Starym Rynku”): szyby okien marketu i przychodni jak okna
# Rynku — shader BydgoszczOkno (ciemny pokój za szybą, odbicie nieba i ulicy z Fresnelem); w podglądzie ten sam węzeł
P["market_szklo"] = dict(P["market_szklo"], okno=True)
# 10.12 04:11 (instrukcja Miasta Mistrzów): szkło jak w banku — przezroczyste, odbicie 0,6 (gra: BraxBydgoszcz, przezr), za
# szybą zbudowane wnętrze; rama okien aluminiowa z głębią; wnętrza biur i gabinetów ze skanów
SREDNIE.update({"oak_wood_planks": [.636, .461, .328], "fabric_leather_02": [.506, .305, .103]})   # 10.12: wnętrza biur marketu
P["biuro_sciana"] = {"tex": "white_stucco", "m": 2.5, "kol": [240, 238, 232], "szorst": .8}
# 10.12 04:30: szkło przeciwsłoneczne zespolone jak na wzorze (szyby ciemne szarozielone z odbiciem, wnętrze tylko prześwituje):
# przepuszcza ok. 55 %, odbicie podniesione metalicznością 0,3 (F0 ≈ 0,1 jak powłoka) + 0,6 nieba z Fresnela w grze
P["market_szyba"] = {"tex": None, "kol": [52, 64, 68], "szorst": .03, "metal": .3, "przezr": .45}
P["market_rama_okna"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [236, 236, 232], "szorst": .4}
P["biuro_podloga"] = {"tex": "oak_wood_planks", "m": 2.0, "kol": [150, 118, 88], "szorst": .6}
P["biuro_biurko"] = {"tex": "white_planks_clean", "m": 1.5, "kol": [214, 200, 178], "szorst": .5}
P["fotel_biuro"] = {"tex": "fabric_leather_02", "m": 1.0, "kol": [44, 44, 48], "szorst": .7}
P["market_kontener"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [228, 150, 20], "szorst": .5}      # 10.12: żółty kontener przy białej wieży (wzór)
P["market_parter"] = {"tex": "white_stucco", "m": 2.5, "kol": [236, 236, 232], "szorst": .55}
P["market_bialy"] = {"tex": "white_stucco", "m": 2.5, "kol": [246, 244, 240], "szorst": .55}        # 10.12: jasny gładki skan (jak Długa 76, 9.12 „Może być 3”) — biel jak na wzorze
P["market_pergola"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [148, 150, 154], "szorst": .55}
P["market_lamela"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [206, 208, 208], "szorst": .45}
P["rama_zielona"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [34, 128, 74], "szorst": .45}
P["parkomat"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [126, 130, 134], "szorst": .5}
P["market_pylon"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [104, 108, 112], "szorst": .55}          # m5/m6: szary pylon i belka portalu
# 9.12: przedsionek marketu wg układu właściciela z 8.12 (lastryko, sufit kasetonowy z kwadratowymi oprawami, GSM, gazetka)
P["lastryko"] = {"tex": "granite_tile_04", "m": 3.0, "kol": [200, 190, 172], "szorst": .35}
P["mk_sciana"] = {"tex": "white_stucco", "m": 2.5, "kol": [240, 240, 236], "szorst": .8}   # 10.12: wnętrze przedsionka czyste (gładki skan z listy, bez zacieków)
P["mk_oprawa"] = {"tex": None, "kol": [255, 250, 240], "szorst": .4, "emisja": 2.2}
P["mk_szyba"] = {"tex": None, "kol": [190, 206, 210], "szorst": .04, "metal": .1, "przezr": .25}
for _k in ("gsm_sciana", "gsm_szyld", "gazetka"):
    P[_k] = {"tex": "lakier_blacha", "m": 2.5, "kol": [240, 240, 240], "szorst": .6, "nakl": _k + ".png"}
for _k in ("fasada_szklo_5", "fasada_szklo_1"):                                                        # m5: ściana kurtynowa klatki
    P[_k] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 170, 190], "szorst": .15, "nakl": _k + ".png"}
for _k in ("baner_f1", "baner_f2", "baner_f3", "baner_f4", "baner_f5", "market_witamy", "apteka_szyld", "przychodnia_tablica",
           "baner_przychodnia", "szyld_przychodnia", "billboard_market", "szyld_wieza", "przychodnia_drzwi_szyld", "przychodnia_gabinety", "apteka_panel",
           "numer_26n", "plakat_wejscie") + tuple("plakat_m%d" % _i for _i in range(1, 7)):   # 10.12: szyldy wg wzoru właściciela
    P[_k] = {"tex": "lakier_blacha", "m": 2.5, "kol": [240, 240, 240], "szorst": .6, "nakl": _k + ".png"}

P["st_park_dab"] = {"tex": "oak_wood_planks", "m": 1.6, "kol": [168, 121, 78], "szorst": .52}
for _k, _v in P.items():
    _v["tint"] = tint(_v)

# 30.11 (właściciel 15:17: „wszystko ma mieć swoją teksturę — trawa jest trawą, okno oknem, elewacja elewacją”): ostatnie gładkie
# materiały, które nie są szkłem ani światłem, dostają skan — blacha lakierowana, tynk, liście. Gładkie zostają tylko szyby,
# ekrany, klosze, soczewki sygnalizatorów, poliwęglan i woda (odbijają niebo albo świecą).
for _k in ("tablica_bar", "paczkomat_szczelina", "wiata_smiec_panel", "market_bialy", "wozek_raczka", "b40_okap"):
    if _k in P and not P[_k].get("tex"): P[_k] = dict(P[_k], tex="lakier_blacha", m=2.5, szorst=max(.45, P[_k].get("szorst", .5)))
if "p38_sufit" in P and not P["p38_sufit"].get("tex"):                     # 8.12: tynk tylko z listy właściciela (jasny, stary)
    P["p38_sufit"] = {"tex": "white_rough_plaster", "m": 2.5, "szorst": .9,
                      "kol": [min(c, round(255 * a * 1.15)) for c, a in zip(P["p38_sufit"]["kol"], SREDNIE["white_rough_plaster"])]}
    P["p38_sufit"]["tint"] = tint(P["p38_sufit"])
if "zywoplot_donica" in P: P["zywoplot_donica"] = dict(P["zywoplot"])



# 10.12 04:35 (wzór właściciela, pomiar: płyty górnego pasa RGB 190/180/173 przy bieli wieży 206/207/219 → ×0,92/0,87/0,79
# bieli skanu): gładkie płyty elewacyjne ze skanu white_stucco, każda płyta osobno 2,5 cm przed licem z fugą 12 mm (cień w fudze
# z geometrii, nie z tekstury); moduł z wzoru: 1,125 m × ok. 0,55 m; tło fug ciemne
P["market_plytki"] = {"tex": "white_stucco", "m": 2.5, "kol": [198, 183, 164], "szorst": .6}
P["market_fuga"] = {"tex": "white_stucco", "m": 2.5, "kol": [92, 88, 82], "szorst": .9}
# upływ czasu (rynek_bdg/brud.py): mapy zabrudzeń lica frontu, białej wieży i przychodni (market_szyldy_wzor.py jawne)
P["market_plytki_front"] = dict(P["market_plytki"], brud_uv2="market_brud_front.png")
P["market_bialy_wieza"] = dict(P["market_bialy"], brud_uv2="market_brud_wieza.png")
P["market_bialy_przych"] = dict(P["market_bialy"], brud_uv2="market_brud_przych.png")
for _k in ("market_plytki", "market_fuga", "market_plytki_front", "market_bialy_wieza", "market_bialy_przych"):
    P[_k]["tint"] = tint(P[_k])

# 10.12 04:44 (właściciel: wnętrze „tak samo… cały sklep z wyposażeniem… sklepik z telewizorami albo z telefonami… pusty na razie”):
# pasaż za przedsionkiem — szyldy lokali i piktogramy toalet (naklejki jawne), meble ze skanów
for _k in ("pasaz_apteka", "pasaz_rtv", "pasaz_wc", "wc_damska", "wc_meska", "wc_niepeln", "apteka_krzyz"):
    P[_k] = {"tex": "lakier_blacha", "m": 2.5, "kol": [240, 240, 240], "szorst": .6, "nakl": _k + ".png"}
P["polka_biala"] = {"tex": "white_stucco", "m": 1.5, "kol": [236, 236, 232], "szorst": .45}
P["polka_biala_front"] = {"tex": "lakier_blacha", "m": 1.5, "kol": [236, 236, 232], "szorst": .35}
P["rtv_panel"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [38, 40, 44], "szorst": .4}
P["rtv_podloga"] = {"tex": "large_floor_tiles_02", "m": 1.2, "kol": [150, 152, 150], "szorst": .35}
P["szafki_bagaz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [120, 128, 134], "szorst": .45}
P["szafki_drzwi"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [156, 166, 174], "szorst": .4}
P["lawka_drewno"] = {"tex": "oak_wood_planks", "m": 1.2, "kol": [170, 120, 80], "szorst": .6}
P["drzwi_wc"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [226, 228, 226], "szorst": .4}
for _k in ("pasaz_apteka", "pasaz_rtv", "pasaz_wc", "wc_damska", "wc_meska", "wc_niepeln", "apteka_krzyz", "polka_biala", "polka_biala_front",
           "rtv_panel", "rtv_podloga", "szafki_bagaz", "szafki_drzwi", "lawka_drewno", "drzwi_wc"):
    P[_k]["tint"] = tint(P[_k])

for _nr in ("28a", "30a", "32a", "34a"):
    for _typ in ("tynk_", "szczyt_"):
        _sciana = P[_typ + _nr]
        _sciana["brud_uv2"] = _sciana["brud"]
    # Skan pod farbą adresu ten sam co na przyległej ścianie szczytowej.
    P["napis_" + _nr]["tex"] = P["szczyt_" + _nr]["tex"]
P["graffiti_32a"]["tex"] = P["tynk_32a"]["tex"]

P["ogien_beczki"] = {"kol": [255, 116, 35], "szorst": 1.0}

if __name__ == "__main__":
    out = Path(sys.argv[1] if len(sys.argv) > 1 else "."); out.mkdir(parents=True, exist_ok=True)
    (out / "paleta.json").write_text(json.dumps(P, ensure_ascii=False, indent=0), encoding="utf-8")
    (out / "srednie.json").write_text(json.dumps(SREDNIE), encoding="utf-8")          # podgląd: średnie tekstur do odcienia
    print(len(P), "materiałów")
