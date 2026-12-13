#!/usr/bin/env python3
"""Region R1 „na gotowo”: dodatkowe tekstury i modele CC0 z Poly Haven (uzupełnienie fetch_polyhaven.py).

Każdy wpis jest OPCJONALNY: brak w katalogu lub błąd pobierania nie przerywa buildu, tylko trafia
do raportu (kod C# ma zamienniki). Skany PBR w 2K z kopią 1K w razie braku 2K.
Grupy modeli mają ustawienia domyślne. R1 Android sprawdza wszystkie glTF na poziomie minimum 2K.
Wynik: unity-city/Assets/Source/Claude/PolyHaven/{textures,models}/<id>/
"""
import json
import pathlib
import sys
import time
import urllib.request

UA = {"User-Agent": "BraxhornCity-UnityBuild/1.0 (github.com/wawerpatryk89-sketch/braxhorn-city)"}
ROOT = pathlib.Path("unity-city/Assets/Source/Claude/PolyHaven")

TEXTURES = [
    # pawilon sportowy
    "exterior_wall_cladding_02", "wood_plank_wall", "concrete_floor_02", "white_plaster_02",
    "floor_tiles_06", "square_tiles", "rubber_tiles", "leather_white", "dark_wood",
    "painted_metal_shutter", "metal_plate", "wooden_planks",
    # taras, plaża, wnętrza
    "sparse_grass", "brown_mud_leaves_01", "wood_planks_grey", "plank_flooring_02", "wood_floor", "granite_tile_02",
    # front klubu NOVA, siłownia
    "leather_red_02", "leather_red_03", "tatami_mat", "concrete_wall_008",
    # plaża: parasole (płótno), leżaki (drewno), ręczniki
    "rough_linen", "terry_cloth", "gingham_check", "teak_veneer", "fabric_pattern_05",
    # mural w sklepie: cegła pod farbą
    "brick_wall_001", "red_brick_03",
    # tyły siłowni: wzgórze za wiaduktem
    "rock_wall_08", "rock_face_03",
    # biedne mieszkanie Braxa nad NOVA: łuszcząca się farba, stara tapeta, linoleum, brudne kafle, spękany tynk, chodnik,
    # rdzawe schody zewnętrzne, zniszczone szafki kuchenne
    "peeling_painted_wall", "decrepit_wallpaper", "old_linoleum_flooring_01", "dirty_tiles", "worn_cracked_plaster", "dirty_carpet",
    "rusty_painted_metal", "wood_cabinet_worn_long",
    # wieżowce nowych dzielnic z kodu (10.11): biały tynk, wapień, piaskowiec, okładzina panelowa, granit, czysta cegła
    "white_stucco", "marble_01", "sandstone_blocks_08", "exterior_wall_cladding_03", "granite_tile", "granite_tile_03",
]
# DWORZEC R1 (11.11, właściciel 15:53: „Poly Haven, tylko i wyłącznie Poly Haven. Do wszystkiego, materiałów, obić”): plac
# i perony z granitu, chodniki, asfalt, tłuczeń, podkłady, pas z wypustkami, okleina dębowa, trawa pasa lasu (lista =
# BraxMiastoDworzec.Materialy; blue_metal_plate, metal_plate_02, corrugated_iron, brown_leather są też w liście faweli).
TEXTURES_DWORZEC = [
    "granite_tile_04", "concrete_pavement_02", "asphalt_track", "clean_asphalt", "gravel_stones", "concrete_floor_01", "anti_skid_tiles",
    "oak_veneer_01", "leafy_grass", "blue_metal_plate", "metal_plate_02", "corrugated_iron", "brown_leather",
    "floor_tiles_02",   # płytki ścienne WC dworca (marmur jasny)
]
# WYSPA R1 (12.11, właściciel 14:04–14:05: „domki powinny być drewniane, w środku lamele”, „zakaz poduszek kwadratowych”,
# „okno ma być oknem”): elewacja z deski malowanej, boazeria sosnowa, sufit z białych desek, podłoga z szerokiej deski dębowej,
# dach z łupka, tkaniny (pled waflowy, dywan bouclé, zasłony lniane). Lista = BraxMiastoWyspaDomki (Domek, Wnetrze, Aneks).
TEXTURES_WYSPA = [
    "white_planks_clean", "hinoki_planks", "oak_wood_planks", "roof_slates_02", "waffle_pique_cotton", "wool_boucle", "hessian_230",
    "coast_sand_02",   # piaskownica placu zabaw (dotąd kolor bez tekstury)
    "long_white_tiles", "large_floor_tiles_02",   # WC areny i plaży: płytki ścian (białe długie) i posadzki (wielki format)
]
# OSIEDLE BYDGOSKIE (23.11, właściciel: osiedle przy Skłodowskiej-Curie od nowa; ZASADY 5.8 — lista MATERIALY-WLASCICIELA):
# tynk elewacji, beton cokołów i balkonów, kostka chodników (BraxBydgoszcz, paleta osiedle_bdg/paleta.py).
TEXTURES_BYDGOSZCZ = ["painted_plaster_wall", "fabric_leather_02", "cobblestone_pavement", "concrete_pavement", "medieval_wall_01", "white_rough_plaster", "preconcrete_wall_001", "rough_concrete", "rough_plaster_broken",
                      "rough_plaster_03", "rough_plaster_brick", "rough_plaster_brick_02", "red_plaster_weathered", "blue_plaster_wall",
                      "blue_plaster_weathered",   # 7.12: stare tynki wybrane przez właściciela (w swoich kolorach)
                      "gravelly_sand", "dirt_floor",   # 8.12: stadion żużlowy — nawierzchnia toru i pas obiegowy z ubitej ziemi
                      "blue_painted_planks", "concrete_wall_001",   # 9.12: banda z desek (granatowa), krawężnik z białego betonu
                      "painted_concrete", "painted_concrete_02", "plastered_wall_02",   # 8.12 wieczór: stadion — kratownica, szare ściany, budynek klubowy
                      "white_stucco_02", "brushed_concrete_04", "concrete_pavers", "clay_roof_tiles_02",
                      "bitumen", "gravel_floor_02", "painted_metal_shutter", "exterior_wall_cladding_03", "corrugated_iron_02", "red_bricks_04",
                      "herringbone_pavement_03", "red_brick_pavers", "playground_sand", "blue_metal_plate", "grey_tiles", "box_profile_metal_sheet", "weathered_brown_planks", "granite_tile", "granite_tile_04",
                      # Stary Rynek (21:56–21:59, lista właściciela): stare cegły, kamień, tynk z fakturą, dachówki, łupek, bruk
                      "red_brick", "medieval_red_brick", "brick_wall_006", "brick_wall_02", "stacked_brick_wall", "whitewashed_brick",
                      "castle_wall_varriation", "rustic_stone_wall", "stone_wall_04", "rock_wall_13", "plastered_wall_05",
                      "clay_roof_tiles_03", "ceramic_roof_01", "roof_tiles", "grey_roof_01", "stone_tiles_03", "brick_pavement_02",
                      "pavement_02", "rough_linen", "dark_paneled_wood",
                      # 24.11: belki muru pruskiego — dark_paneled_wood ma kasetony (kwadraty widoczne na belkach z bliska);
                      # lacquered_cherry_wood z listy właściciela (drewno wykończeniowe): same słoje, bez podziałów
                      "lacquered_cherry_wood",
                      # 24.11, 01:15 („spichrze chujowo… bardzo źle”): stary tynk z zaciekami. Spoza listy właściciela (ZASADY 5.8) —
                      # na liście są tylko tynki czyste (plastered_wall_05, white_stucco_02), żaden zabrudzony.
                      "plaster_grey_04",
                      "hexagonal_concrete_paving",   # 30.11 (o133): płyty sześciokątne przy szczycie bloku 34
                      "hessian_230"]                 # 30.11 (o140): siatka osłonowa na bramie przy bloku 32


BERMUDA_KARTY = [(94, 846, 299, 275), (561, 816, 394, 298), (1091, 726, 388, 405), (1385, 212, 568, 287), (1580, 646, 348, 488), (78, 314, 568, 288)]


def kepy_bermuda(report: dict) -> None:
    """Trawa miasta (23.11, właściciel: trawa jak w Mieście Mistrzów — Grass Bermuda 01): karty kęp z diffuse + alfa 2K
    (prostokąty kęp znalezione w masce alfa), ten sam format atlasu co kepy_atlas osiedla (BraxRegionTrawa: KepyPng)."""
    d = ROOT / "detail"
    if (d / "kepy_bermuda.png").exists():
        report["textures"]["kepy_bermuda"] = "already"; return
    import io
    from PIL import Image
    import fetch_osiedle as F
    f = files("grass_bermuda_01")
    diff = Image.open(io.BytesIO(get(pick(f["Diffuse"], "2k")["png"]["url"]))); alfa = Image.open(io.BytesIO(get(pick(f["Alpha"], "2k")["png"]["url"])))
    d.mkdir(parents=True, exist_ok=True)
    stare = F.KARTY; F.KARTY = BERMUDA_KARTY
    try: kom = F.kepy_atlas(diff, alfa, d / "kepy_bermuda.png", d / "kepy_bermuda.json")
    finally: F.KARTY = stare
    report["textures"]["kepy_bermuda"] = f"grass_bermuda_01 (Poly Haven CC0): {len(kom)} kart"


# BraxRegion.Pbr rozpoznaje materiał po diffuse.jpg. Komplet publikujemy od normalnej i ARM.
_MAPY_PBR = ("normal.jpg", "arm.jpg", "diffuse.jpg")


def _sprawdz_mapy(folder: pathlib.Path) -> tuple:
    from PIL import Image
    wymiary = []
    for nazwa in _MAPY_PBR:
        with Image.open(folder / nazwa) as obraz:
            obraz.load()  # brak, pusty lub urwany JPEG nie jest trafieniem pamięci
            wymiary.append(obraz.size)
    return tuple(wymiary)


def _odbarw_kolor(src: pathlib.Path, wynik: pathlib.Path, srednia: float, kontrast: float, bez_plam: float) -> None:
    import numpy as np
    from PIL import Image
    with Image.open(src / "diffuse.jpg") as obraz:
        d = np.asarray(obraz.convert("RGB"), float) / 255
    L = (d ** 2.2) @ np.array([.2126, .7152, .0722])
    if L.max() <= 0:
        raise ValueError("brak luminancji źródła")
    if bez_plam > 0:                      # filtr górnoprzepustowy: zostają fugi i drobna faktura, znikają zacieki i plamy
        from PIL import ImageFilter
        tlo = np.asarray(Image.fromarray((L / L.max() * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(bez_plam)), float) / 255 * L.max()
        L = L / np.maximum(tlo, 1e-4)
    L = L / L.mean(); L = (1 + (L - 1) * kontrast) * (srednia ** 2.2)
    g = (np.clip(L, 0, 1) ** (1 / 2.2) * 255).astype(np.uint8)
    Image.fromarray(np.dstack([g] * 3)).save(wynik, quality=92)


def odbarwiona(report: dict, zrodlo: str, cel: str, srednia: float = .75, kontrast: float = 1.0, bez_plam: float = 0.0) -> None:
    """Osiedle bydgoskie (23.11, „dosłownie wszystko ma mieć tekstury premium”): skan bez barwy — luminancja źródła
    (średnia sRGB `srednia`), normalne i ARM bez zmian; barwę daje _Color z palety (osiedle_bdg/paleta.py). Dzięki temu
    odcień palety nie wzmacnia plam barwnych skanu (zgłoszenie 19:18 „co to na ścianach?”). Ta sama operacja w podglądzie."""
    from filecmp import cmp
    from shutil import copyfile
    from tempfile import TemporaryDirectory

    src, dst = ROOT / "textures" / zrodlo, ROOT / "textures" / cel
    try:
        try:
            rozmiar = _sprawdz_mapy(dst)
        except (OSError, ValueError):
            # Stara wersja potrafiła pozostawić kolor bez map PBR. Nie dotykamy oryginału.
            (dst / "diffuse.jpg").unlink(missing_ok=True)
        else:
            # Po awaryjnym skopiowaniu skanu następny przebieg ponowi obróbkę.
            # Po wymianie skanu 1K na 2K odtwórz również jego pochodne.
            try:
                zgodny = _sprawdz_mapy(src) == rozmiar and all(
                    cmp(dst / n, src / n, shallow=False) for n in ("normal.jpg", "arm.jpg"))
            except (OSError, ValueError):
                report["textures"][cel] = "already"
                return
            if zgodny and not cmp(dst / "diffuse.jpg", src / "diffuse.jpg", shallow=False):
                report["textures"][cel] = "already"
                return

        _sprawdz_mapy(src)
        dst.mkdir(parents=True, exist_ok=True)
        with TemporaryDirectory(dir=dst.parent, prefix=".r1-pbr-") as tymczasowy:
            tmp = pathlib.Path(tymczasowy)
            for nazwa in ("normal.jpg", "arm.jpg"):
                copyfile(src / nazwa, tmp / nazwa)
            opis = f"pochodna {zrodlo} (odbarwiona)"
            try:
                _odbarw_kolor(src, tmp / "diffuse.jpg", srednia, kontrast, bez_plam)
                _sprawdz_mapy(tmp)
            except Exception as exc:
                copyfile(src / "diffuse.jpg", tmp / "diffuse.jpg")
                opis = f"pełny skan źródłowy {zrodlo} (bez odbarwienia)"
                print("UWAGA TEKSTURA", cel, opis, exc)
                _sprawdz_mapy(tmp)
            for nazwa in _MAPY_PBR:
                (tmp / nazwa).replace(dst / nazwa)
            report["textures"][cel] = opis
    except Exception as exc:
        # Niezależnie dla każdego materiału. Uszkodzona blacha nie wyłącza płyt ani płótna.
        report.setdefault("missing", []).append(f"tex:{cel} ({zrodlo}): {exc}")
        print("BRAK TEKSTURY", cel, zrodlo, exc)


def lakier_blacha(report: dict) -> None:
    odbarwiona(report, "blue_metal_plate", "lakier_blacha", kontrast=.35)   # 19:18: plamy lakieru na dużych płaszczyznach za mocne
    odbarwiona(report, "grey_tiles", "plyty_szare", srednia=.8, kontrast=2.4, bez_plam=48)   # 19:38–19:58: bez zacieków, wyraźne fugi
    odbarwiona(report, "rough_linen", "plotno_parasol", srednia=.85, kontrast=.7)                    # parasole ogródków Rynku
    odbarwiona(report, "box_profile_metal_sheet", "blacha_rabek")   # 30.11: blacha w pasy (daszek i kondygnacja techniczna SOR), z listy właściciela


# 8.12 22:12 (właściciel: „to nie są tekstury… zakazane w grze, wszystkie”): pochodne tynki z odbarwionych skanów (tynk_plamy,
# tynk_kamienica, tynk_stary) nie są już budowane — w palecie zastąpione skanami z listy właściciela (paleta.TYNKI_SKANY).


# FAWELA (9.11, właściciel: „z Poly Haven wykończenia, tekstury wszędzie”): stare tynki, cegła, pustak, beton, blacha falista,
# rdzawe drzwi i rolety, okiennice, asfalt, ziemia, płótno, skóra — lista = Materialy w BraxRegionFawela.cs (TylkoFawela).
# Historyczna nazwa grupy. Dla R1 skany PBR mają pierwszeństwo w 2K.
TEXTURES_FAWELA_1K = [
    "brown_mud_dry", "stony_dirt_path", "painted_plaster_wall", "plastered_wall", "damaged_plaster", "red_brick_plaster_patch_02",
    "white_rough_plaster", "rough_plaster_broken", "red_plaster_weathered", "blue_plaster_weathered", "rebar_reinforced_concrete", "red_bricks_02",
    "slumped_mortar_brick", "concrete_block_wall", "concrete_layers", "rusty_corrugated_iron", "rusty_metal_03", "corrugated_iron_02",
    "corrugated_iron", "wood_peeling_paint_weathered", "old_planks_02", "rusty_metal_04", "green_metal_rust", "blue_metal_plate",
    "rusty_metal_shutter", "rusted_shutter", "wooden_garage_door", "wood_shutter", "metal_plate_02", "asphalt_03",
    "asphalt_04", "concrete_floor_worn_001", "damaged_concrete_floor", "wood_table_worn", "cotton_jersey", "brown_leather",
    "fabric_leather_02", "fabric_leather_01", "weathered_brown_planks",
]
MODELS_2K = [  # drzewa i krzewy: pełna jakość (2K); reszta roślin w 1K, bo edytor Unity na GitHubie ma 16 GB
    "shrub_01", "shrub_02", "shrub_03", "shrub_04",   # shrub_04: donice placu dworca i podszyt lasu (11.11)
    # island_tree_03 / pine_tree_01 / fir_tree_01: skany 2–17 mln trójkątów — w grze drzewo_verdant (Library)
]
MODELS_1K_PLANTS = [
    "grass_medium_01", "grass_medium_02",
    "flower_gazania", "flower_ursinia", "periwinkle_plant", "celandine_01",
    "anthurium_botany_01", "calathea_orbifolia_01", "potted_plant_01", "fern_02", "pachira_aquatica_01",
    "tree_stump_01", "tree_stump_02",   # las między miastem a fawelą (11.11): pniaki w podszycie
]
MODELS_1K = [  # mała architektura, wyposażenie, kamienie
    "rock_moss_set_01", "boulder_01", "stone_01",
    "coast_rocks_01", "coast_rocks_03", "sand_rocks_small_01",
    "planter_box_02", "planter_box_03", "planter_pot_clay",
    "painted_wooden_bench", "wooden_picnic_table", "street_lamp_01", "street_lamp_02",
    "metal_trash_can", "fire_hydrant", "lifebuoy", "ocean_buoy", "lateral_sea_marker",
    "wooden_crate_01", "wooden_crate_02", "wooden_barrels_01",
    "steel_frame_shelves_01", "steel_frame_shelves_02", "worn_metal_rack",
    "metal_stool_01", "metal_stool_02", "wooden_stool_01",
    "mounted_fluorescent_lights", "modern_ceiling_lamp_01", "korean_fire_extinguisher_01", "WetFloorSign_01",
    "wall_clock", "dartboard", "football", "dirty_football", "standing_chalkboard_01",
    "coffee_table_round_01", "modern_coffee_table_01", "industrial_coffee_table",
    "modern_arm_chair_01", "ArmChair_01", "mid_century_lounge_chair",
    "hanging_picture_frame_01", "hanging_picture_frame_02", "hanging_picture_frame_03",
    # MUZEUM w zabytku KINNAIRD (11.11, właściciel 20:06: „muzeum… ta Poly Haven pod to”) — eksponaty w gablotach (wpisy opcjonalne)
    # (wazy, serwis, talerz, telewizor, radio, okulary, lupa, zegar, kasa — już w liście niżej / wyżej)
    "marble_bust_01", "horse_statue_01", "antique_ceramic_vase_01",   # bez mosiężnych waz (zasada 10.11 — bez złota)
    # 12.11 00:53 (właściciel: „jak coś możesz ściągnąć z Polyheaven zabytkowego, to ściągnij do tej muzeum”) — zabytki CC0 bez złota
    # i mosiądzu (bez zegarków kieszonkowych, mikroskopu, kompasu, skrzyni ze złotem, złotych ram, mosiężnego żyrandola i lampy) i bez najcięższych siatek (książki, szachy, galeony)
    "dutch_ship_medium", "Lantern_01", "wooden_lantern_01",
    "gothic_statue", "bronze_whale_statue", "bronze_shark_statue", "horse_head", "bull_head",
    "antique_estoc", "antique_katana_01", "ornate_medieval_dagger", "ornate_medieval_mace", "ornate_war_hammer", "kite_shield",
    "Camera_01", "filmstrip_projector_8mm", "vintage_video_camera", "old_gas_mask", "binoculars", "vintage_radio_transceiver", "vintage_telephone_wall_clock",
    "GothicCabinet_01", "ClassicConsole_01", "mantel_clock_01", "ornate_mirror_01", "spinning_wheel_01",
    "industrial_wall_lamp", "industrial_wall_sconce", "security_camera_01",
    # tyły siłowni: biura w wieżowcu A, warsztaty pod wiaduktem, wzgórze
    "rollershutter_door", "metal_office_desk", "classic_laptop", "desk_lamp_arm_01", "office_notepads", "stationery_supplies",
    "SchoolChair_01", "modern_wooden_cabinet", "drawer_cabinet", "Sofa_01", "sofa_02", "dining_table", "WoodenTable_01", "WoodenTable_02",
    "tool_cart", "metal_tool_chest", "hand_truck", "old_tyre", "rusted_wheel_rim_01", "bench_vice_01", "barrel_03", "Barrel_02", "coast_land_rocks_02",
    # biedne mieszkanie Braxa nad NOVA (właściciel 31.10, 21:09–21:10): stare łóżko, telewizor kineskopowy, kuchenka, mikrofala,
    # czajnik, szafa, regał, krzesło, stół, budzik, kartony, skrzynka, konserwy, goła żarówka, radio
    "old_bed_frame", "Television_01", "electric_stove", "vintage_microwave", "vintage_electric_kettle", "painted_wooden_cabinet_02",
    "Shelf_01", "WoodenTable_03", "alarm_clock_01", "cardboard_box_01", "plastic_crate_01", "russian_food_cans_01", "lightbulb_01", "boombox",
    # 3.11 bosmanat — okienko z przekąskami (sprawdzone w API Poly Haven 3.11: hot-doga nie ma; są rogaliki, bułki, owoce)
    "croissant", "hamburger_buns", "food_apple_01", "lemon", "food_pears_asian_01", "carved_wooden_plate", "wooden_cutting_board",
    # 3.11 13:27 towar w sklepach ulicy (BraxSklepyTowar; lista z katalogu Poly Haven 3.11): piekarnia, cukiernia, warzywniak, delikatesy, kawiarnia, bary
    "bananas", "carrot_cake", "strawberry_chocolate_cake", "long_life_food", "wine_bottles_01", "CheeseBox_01", "multi_cleaner_bottle",
    "bleach_bottle", "wicker_basket_01", "wicker_basket_02", "tea_set_01", "jug_01", "wooden_bowl_01", "ceramic_vase_01",
    # FAWELA (9.11, właściciel: „wszystko, co się przydaje, z biblioteki — żeby wyglądało jak najbardziej realnie”): klimatyzatory,
    # krzesła z tworzywa, worki ze śmieciami, butle gazowe, baniaki, skrzynki, worki cementu, drabiny, kasa sklepowa, fotel
    # fryzjerski, pompka, tarcza do rzutek; stara sala bokserska: wentylatory, lampy przemysłowe, ławki, zegar, gaśnica, młot, lampa
    "exterior_aircon_unit", "plastic_monobloc_chair_01", "trashbag", "propane_tank", "small_lpg_tank", "plastic_crate_02",
    "plastic_jerrycan", "plastic_bottle_gallon", "metal_jerrycan", "cement_bag", "wooden_ladder", "folding_wooden_stool",
    "CashRegister_01", "BarberShopChair_01", "tire_pump", "medical_box", "ceiling_fan", "hanging_industrial_lamp", "security_light",
    "sledgehammer_01",
    # 10.11 sklepy pełne (MIASTO R1): fawela — naprawa telefonów (stare RTV), wszystko dla domu (chemia, garnki, konewki, szufelki);
    # ulica miasta — kwiaciarnia (wazony, mała roślina w doniczce), optyk (okulary, lupa), warsztat rowerowy (narzędzia, smary),
    # hotel (zegar stojący, walizki); rośliny w doniczkach, skrzynki z owocami, pieczywo — w bibliotece (skrzynki_owocow.py)
    "television_02", "gamepad", "all_purpose_cleaner", "drain_cleaner", "multi_cleaner_5_litre", "pot_enamel_01", "watering_can_metal_01",
    "dustpan", "metal_jug", "spray_paint_bottles", "potted_plant_04", "ceramic_vase_02", "ceramic_vase_03", "ceramic_vase_04",
    "round_spectacles", "magnifying_glass_01", "metal_toolbox", "lubricant_spray", "small_oil_can_01", "combination_wrench", "pipe_wrench",
    "ratchet_wrench", "vintage_suitcase", "vintage_grandfather_clock_01",
]


def get(url: str) -> bytes:
    for attempt in range(4):
        try:
            req = urllib.request.Request(url, headers=UA)
            with urllib.request.urlopen(req, timeout=180) as r:
                return r.read()
        except Exception as exc:  # noqa: BLE001
            if attempt == 3:
                raise
            print(f"retry {attempt + 1} {url}: {exc}")
            time.sleep(3 * (attempt + 1))
    raise RuntimeError(url)


def files(asset: str) -> dict:
    return json.loads(get(f"https://api.polyhaven.com/files/{asset}"))


def pick(res: dict, *keys):
    for k in keys:
        if k in res:
            return res[k]
    raise KeyError(f"brak rozdzielczości {keys} w {list(res)}")


def texture(slug: str, report: dict, res=("2k", "1k"), root=None) -> None:
    d = (root or ROOT) / "textures" / slug
    # Cache z poprzedniego przebiegu może zawierać nagłówki bez obrazu
    # albo stronę błędu zapisaną jako JPG. Sprawdzamy wszystkie trzy mapy.
    try:
        rozmiar = _sprawdz_mapy(d)
    except (OSError, ValueError):
        pass
    else:
        # W starszym zapisie np. kolor bywa 2K, a mapa normalnych nadal 1K.
        if res[0] == "2k" and any(max(w) < 2048 for w in rozmiar):
            try:
                _pobierz_teksture(slug, d, report, ("2k",), poprzednie=rozmiar)
            except Exception as exc:
                _sprawdz_mapy(d)
                report["textures"][slug] = "cache NIE SPEŁNIA 2K " + str(rozmiar)
                report.setdefault("texturesBelow2k", {})[slug] = min(map(max, rozmiar))
                print("::warning::R1 NIE SPEŁNIA 2K, pozostaje sprawdzona kopia", slug, exc)
            return
        report["textures"][slug] = "already"
        return
    _pobierz_teksture(slug, d, report, res)


def _dane_mapy(item: dict, fmt: str, zachowaj_png=False) -> bytes:
    """Normalne OpenGL i ARM są danymi liniowymi. Pomijamy korekcję gamma."""
    import hashlib
    import io
    from PIL import Image
    dane = get(item["url"])
    if not dane or (item.get("size") and len(dane) != item["size"]):
        raise ValueError("niepełny transfer mapy PBR")
    if item.get("md5") and hashlib.md5(dane).hexdigest() != item["md5"].lower():
        raise ValueError("suma pliku nie zgadza się z metadanymi Poly Haven")
    if fmt == "jpg" or (zachowaj_png and fmt == "png"):
        return dane
    if fmt == "exr":
        import os
        import numpy as np
        # Wersja OpenCV z zadania pobierania CC0. RGB w pliku normalnych
        # jest już zakodowane w przedziale 0..1, OpenCV czyta kanały jako BGR.
        os.environ.setdefault("OPENCV_IO_ENABLE_OPENEXR", "1")
        import cv2
        a = cv2.imdecode(np.frombuffer(dane, dtype=np.uint8), cv2.IMREAD_UNCHANGED)
        if a is None or a.ndim != 3 or a.shape[2] < 3 or not np.isfinite(a).all():
            raise ValueError("nieprawidłowa mapa normalnych EXR")
        img = Image.fromarray(np.rint(np.clip(a[:, :, 2::-1], 0., 1.) * 255.).astype(np.uint8))
    else:
        with Image.open(io.BytesIO(dane)) as ob:
            img = ob.convert("RGB")
    with io.BytesIO() as buf:
        img.save(buf, "JPEG", quality=98, subsampling=0)
        return buf.getvalue()


def _wybierz_mape(src, key, res, slug, sprawdz=False):
    # Pierwszeństwo rozdzielczości przed formatem. Tu wcześniejszy filtr
    # potrafił pominąć 2K EXR i pobrać 1K JPG albo odrzucić cały zestaw.
    fmt = ("jpg", "png")
    if key == "nor_gl":
        fmt = ("png", "jpg", "exr")
    elif key == "arm":
        fmt = ("png", "jpg")
    blad = None
    rezerwa = None
    for r in res:
        for f in fmt:
            item = src.get(r, {}).get(f)
            if not item or not item.get("url"):
                continue
            try:
                dane = _dane_mapy(item, f)
                if sprawdz:
                    import io
                    from PIL import Image
                    with Image.open(io.BytesIO(dane)) as obraz:
                        obraz.load()
                        rozmiar = max(obraz.size)
                    if rozmiar < 2048:
                        if rezerwa is None or rozmiar > rezerwa[0]:
                            rezerwa = (rozmiar, dane)
                        continue
                return dane
            except Exception as e:
                blad = e
                print(f"::warning::R1 {slug} {key} {r}/{f} — {e}")
    if rezerwa is not None:
        return rezerwa[1]
    if blad is not None:
        raise blad
    raise KeyError(f"{slug}: brak mapy {key} {res}")


def _pobierz_teksture(slug, d, report, res, poprzednie=None):
    from fetch_polyhaven import cached_edges, r1_android
    r1 = r1_android()
    stare = cached_edges(d, _MAPY_PBR) if r1 else {}
    if r1:
        res = ("4k", "2k") if max(stare.values()) > 2048 else ("2k", "4k")
    f = files(slug)
    d.mkdir(parents=True, exist_ok=True)
    maps = {}
    for key, out in (("Diffuse", "diffuse.jpg"), ("nor_gl", "normal.jpg"), ("arm", "arm.jpg")):
        if stare.get(out, 0) > 2048:
            maps[out] = (d / out).read_bytes()
            continue
        src = f.get(key)
        if src is None and key == "Diffuse":
            src = f.get("diff") or f.get("Color")
            # Te trzy zasoby mają nazwane warianty bazowego koloru zamiast Diffuse.
            if not src and slug in ("leather_red_02", "leather_red_03"):
                src = f.get("coll1") or f.get("coll2")
            if not src and slug == "fabric_pattern_05":
                src = f.get("col_01") or f.get("col_02") or f.get("col_03")
        if src is None:
            raise KeyError(f"{slug}: brak mapy {key} ({list(f)})")
        maps[out] = _wybierz_mape(src, key, res, slug, sprawdz=r1)
    # Bez publikacji urwanych JPEG i bez pozostawiania plików .part w zasobach.
    from tempfile import TemporaryDirectory
    with TemporaryDirectory(dir=d.parent, prefix=".r1-pbr-") as temp:
        stage = pathlib.Path(temp)
        for out in _MAPY_PBR:
            (stage / out).write_bytes(maps[out])
        nowe = _sprawdz_mapy(stage)
        if r1 and min(map(max, nowe)) < 2048:
            report["textures"][slug] = "NIE SPEŁNIA 2K " + str(nowe)
            report.setdefault("texturesBelow2k", {})[slug] = min(map(max, nowe))
            raise ValueError(f"{slug}: brak kompletu 2K, odrzucono {nowe}")
        if any(max(size) < stare.get(name, 0) for name, size in zip(_MAPY_PBR, nowe)):
            raise ValueError("Spadek jakości mapy R1")
        if poprzednie:
            if any(max(n) < max(2048, max(p)) for p,n in zip(poprzednie,nowe)):
                raise ValueError("Brak pełnego kompletu 2K")
            # W obrębie tego samego systemu plików zachowaj stare wersje
            # do chwili podmiany wszystkich trzech plików. Nie ruszaj .meta.
            from shutil import copyfile
            for out in _MAPY_PBR:
                copyfile(d / out, stage / ("old_" + out))
        try:
            (d / "diffuse.jpg").unlink(missing_ok=True)
            for out in _MAPY_PBR:
                (stage / out).replace(d / out)
        except OSError:
            if poprzednie:
                for out in _MAPY_PBR:
                    (stage / ("old_" + out)).replace(d / out)
            raise
    if "texturesBelow2k" in report:
        report["texturesBelow2k"].pop(slug, None)
    report["textures"][slug] = "ok"
    print("TEX", slug, "OK")


def model(mid: str, res: str, report: dict) -> None:
    from fetch_polyhaven import fetch_model_mm, r1_android
    d = ROOT / "models" / mid
    if r1_android():
        return fetch_model_mm(d, mid, report, files, get)
    if (d / f"{mid}.gltf").exists() or (d / f"{mid}.glb").exists():
        report["models"][mid] = "already"
        return
    f = files(mid)
    g = pick(f["gltf"], res, "1k", "2k")["gltf"]
    d.mkdir(parents=True, exist_ok=True)
    (d / f"{mid}.gltf").write_bytes(get(g["url"]))
    n = 1
    for rel, info in (g.get("include") or {}).items():
        p = d / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_bytes(get(info["url"]))
        n += 1
    report["models"][mid] = f"ok ({res}, {n} plików)"
    print("MODEL", mid, res, "files", n)


def main() -> int:
    report = {"source": "Poly Haven (CC0), wpisy opcjonalne", "textures": {}, "models": {}, "missing": []}
    skany = dict.fromkeys(TEXTURES + TEXTURES_DWORZEC + TEXTURES_WYSPA + TEXTURES_BYDGOSZCZ)
    for t in skany:
        try:
            texture(t, report)
        except Exception as exc:  # noqa: BLE001
            report["missing"].append(f"tex:{t}: {exc}")
            print("BRAK TEKSTURY", t, exc)
    for krok in (kepy_bermuda,):
        try: krok(report)
        except Exception as exc:  # noqa: BLE001
            report["missing"].append(f"{krok.__name__}: {exc}"); print("BRAK", krok.__name__, exc)
    lakier_blacha(report)
    # Dawne zasoby faweli są też używane na fasadach w innych rejonach miasta.
    for t in TEXTURES_FAWELA_1K:
        if t in report["textures"]:
            continue
        try:
            texture(t, report, ("2k", "1k"))
        except Exception as exc:  # noqa: BLE001
            report["missing"].append(f"tex:{t}: {exc}")
            print("BRAK TEKSTURY", t, exc)
    for m in MODELS_2K:
        try:
            model(m, "2k", report)
        except Exception as exc:  # noqa: BLE001
            report["missing"].append(f"model:{m}: {exc}")
            print("BRAK MODELU", m, exc)
    for m in MODELS_1K_PLANTS + MODELS_1K:
        try:
            model(m, "1k", report)
        except Exception as exc:  # noqa: BLE001
            report["missing"].append(f"model:{m}: {exc}")
            print("BRAK MODELU", m, exc)
    out = ROOT / "region-fetch.json"
    out.write_text(json.dumps(report, indent=2, ensure_ascii=False))
    print("REGION FETCH:", len(report["textures"]), "tekstur,", len(report["models"]), "modeli, brakuje:", len(report["missing"]))
    return 0


if __name__ == "__main__":
    sys.exit(main())
