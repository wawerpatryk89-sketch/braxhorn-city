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
           "stone_tiles_03": [.478, .427, .317], "brick_pavement_02": [.312, .286, .255], "pavement_02": [.588, .502, .414],
           "dark_paneled_wood": [.163, .084, .069], "lacquered_cherry_wood": [.184, .110, .059]}


def tint(v):
    """_Color (sRGB) taki, że tekstura x _Color daje barwę docelową w przestrzeni liniowej (projekt Unity: Linear)."""
    if not v.get("tex"): return [round(c / 255, 4) for c in v["kol"]]
    a = SREDNIE[v["tex"]]
    return [round(((c / 255) ** 2.2 / (s ** 2.2)) ** (1 / 2.2), 4) for c, s in zip(v["kol"], a)]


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
P["bruk"] = {"tex": "stone_tiles_03", "m": 1.92, "kol": [128, 120, 106], "szorst": 1.0}             # ulice Starówki i jezdnia mostu
# skrzyżowanie Focha × Gdańska × Jagiellońska (22:02, zdjęcia IMG_1983–1992): jasny kamień okładziny, piaskowy tynk Focha 2,
# brązowa miedź hełmu kościoła, szyld klubu w podcieniach
P["s_jasny"] = {"tex": "granite_tile_04", "m": 2.4, "kol": [178, 174, 164], "szorst": .85}          # okładzina z ciosów (Jagiellońska 2)
P["k_piaskowy"] = {"tex": "tynk_plamy", "m": 2.0, "kol": [178, 166, 142], "szorst": 1.0}
P["kb_piaskowy"] = {"tex": "granite_tile_04", "m": 2.4, "kol": [158, 146, 122], "szorst": .9}       # ciosy podcieni Focha 2
P["miedz_braz"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [104, 80, 62], "szorst": .55}
P["szyld_klub"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [24, 22, 26], "szorst": .6, "nakl": "szyld_klub.png"}
P["balustrada_most"] = {"tex": None, "kol": [30, 32, 32], "szorst": .5, "metal": .5, "alfa": "balustrada_most.png"}
P["beton_most"] = {"tex": "brushed_concrete_04", "m": 2.0, "kol": [184, 182, 176], "szorst": .9}       # belka mostu (m28)
P["beton_opera"] = {"tex": "white_stucco_02", "m": 3.0, "kol": [212, 211, 205], "szorst": .85}     # Opera Nova: jasnoszary beton kręgów, żebra, wieża (m44–m45)
P["alu_fasada"] = {"tex": "lakier_blacha", "m": 2.0, "kol": [176, 178, 180], "szorst": .4, "metal": .5}      # IV krąg Opery: aluminiowe elementy fasady
P["witraz"] = {"tex": None, "kol": [46, 52, 58], "szorst": .15, "metal": .3}                         # szkło okien kościoła (ciemne, odbija niebo)
P["kadlub"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [36, 34, 34], "szorst": .6}                 # barka: kadłub stalowy
P["kadlub_pas"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [150, 32, 28], "szorst": .6}
P["kabina_biala"] = {"tex": "lakier_blacha", "m": 2.5, "kol": [226, 224, 216], "szorst": .6}
# 24.11, 01:15 („spichrze chujowo”): stary tynk z zaciekami (plaster_grey_04, fetch_region.lakier_blacha → tynk_stary)
# 24.11, 12:40 pomiar IMG_2010 (pochmurno): tynk spichrzy ten sam odcień (R/B ≈ 1,38): parter ceglanego 179/158/133,
# szczyt holenderskiego góra 164/142/118, dół 144/125/104 (ok. 12% ciemniej, nie brąz)
# w podglądzie (niebieskie niebo) R/B spada o ok. 1/4 — przy 1,38 tynk wychodził szary; barwa podniesiona do R/B ≈ 1,5,
# żeby w słońcu czytał się jak beż ze zdjęcia
P["k_szarobez"] = {"tex": "tynk_stary", "m": 3.0, "kol": [206, 178, 136], "szorst": 1.0}       # spichrze: beżowy tynk
# cegła spichrza Grodzka 9: na IMG_2010 cegła/tynk parteru = 0,91/0,73/0,71 (w podglądzie było 0,62/0,48/0,47 — za ciemna)
P["c_spichrz"] = {"tex": "red_brick", "m": 1.4, "kol": [182, 128, 102], "szorst": .95}
P["k_szarobez_dol"] = {"tex": "tynk_stary", "m": 3.0, "kol": [188, 160, 122], "szorst": 1.0}   # dół szczytu: lekko zabrudzony (IMG_2010)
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
P["krawoznik"] = {"tex": "granite_tile", "m": 1.0, "kol": [150, 148, 144], "szorst": .8}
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

for _k, _v in P.items():
    _v["tint"] = tint(_v)

# 30.11 (właściciel 15:17: „wszystko ma mieć swoją teksturę — trawa jest trawą, okno oknem, elewacja elewacją”): ostatnie gładkie
# materiały, które nie są szkłem ani światłem, dostają skan — blacha lakierowana, tynk, liście. Gładkie zostają tylko szyby,
# ekrany, klosze, soczewki sygnalizatorów, poliwęglan i woda (odbijają niebo albo świecą).
for _k in ("tablica_bar", "paczkomat_szczelina", "wiata_smiec_panel", "market_bialy", "wozek_raczka", "b40_okap"):
    if _k in P and not P[_k].get("tex"): P[_k] = dict(P[_k], tex="lakier_blacha", m=2.5, szorst=max(.45, P[_k].get("szorst", .5)))
if "p38_sufit" in P and not P["p38_sufit"].get("tex"): P["p38_sufit"] = dict(tynk(P["p38_sufit"]["kol"]), szorst=.9)
if "zywoplot_donica" in P: P["zywoplot_donica"] = dict(P["zywoplot"])

if __name__ == "__main__":
    out = Path(sys.argv[1] if len(sys.argv) > 1 else "."); out.mkdir(parents=True, exist_ok=True)
    (out / "paleta.json").write_text(json.dumps(P, ensure_ascii=False, indent=0), encoding="utf-8")
    (out / "srednie.json").write_text(json.dumps(SREDNIE), encoding="utf-8")          # podgląd: średnie tekstur do odcienia
    print(len(P), "materiałów")
