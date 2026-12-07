#!/usr/bin/env python3
"""MIASTO MISTRZÓW — kontrola modeli rafy i ryb właściciela przed wgraniem (właściciel 5.12: "w morzu rafy koralowe ...
ryby powinny pływać", "tak, daj rafę koralową z licencją", "niektórym rybom trzeba dodać ruch, płaszczkę też mam bez ruchu").

Uruchamia GPT / Codex po skopiowaniu plików GLB do unity-city/Assets/Source/Mistrzowie/Rafa/ i wypełnieniu rafa.json
(wzór: unity-tools/mistrzowie/rafa_szablon.json). Tylko biblioteka standardowa Pythona.

  python3 rafa_sprawdz.py            # sprawdza rafa.json i każdy GLB; kod wyjścia 1 = błędy do poprawy
  python3 rafa_sprawdz.py --zapisz   # to samo + .meta ze stałymi GUID (z nazwy pliku) i ATTRIBUTION.txt z listy

Sprawdza (gra robi to samo w BraxChampionsRafaBuild, ale dopiero w buildzie): licencja CC0 / domena publiczna / CC BY /
CC BY-SA (NC, ND, brak = błąd), autor, adres, tytuł; rodzaj (koral, gabka, roslina, kamien, ryba, plaszczka), prawdziwy
rozmiar w metrach (wysokosc_m dla tego, co stoi na dnie, dlugosc_m dla tego, co pływa), przod (+z, -z, +x, -x: oś, w którą
patrzy głowa ryby w pliku); GLB 2.0 z teksturami w środku (bez zewnętrznych plików), bez kompresji Draco i WebP (projekt
ich nie czyta: glTFast bez pakietu Draco), tekstury najwyżej 1024 px (ZASADA-1, Android), trójkąty: koralowiec / kamień /
roślina do 15 000, ryba / płaszczka do 5 000 (całe stado rysowane naraz).
"""
import hashlib
import json
import re
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / "unity-city/Assets/Source/Mistrzowie/Rafa"
RODZAJE = ("koral", "gabka", "roslina", "kamien", "ryba", "plaszczka")
PLYWA = ("ryba", "plaszczka")
PRZODY = ("+z", "-z", "+x", "-x")
TEKSTURA_MAX = 1024
TROJKATY_MAX = {"ryba": 5000, "plaszczka": 5000}
TROJKATY_STOI = 15000
ROZMIAR = {"koral": (.05, 3.), "gabka": (.05, 2.5), "roslina": (.05, 3.), "kamien": (.1, 3.), "ryba": (.03, 3.), "plaszczka": (.3, 5.)}
ZAKAZANE_ROZSZERZENIA = ("KHR_draco_mesh_compression", "EXT_texture_webp")


def licencja_ok(lic):
    """CC0, domena publiczna, CC BY i CC BY-SA; nigdy NC (niekomercyjna) ani ND (bez zmian: model jest skalowany)."""
    s = (lic or "").strip().upper().replace("_", " ").replace("-", " ")
    if not s:
        return False
    slowa = s.split()
    if "NC" in slowa or "ND" in slowa or "NONCOMMERCIAL" in s.replace(" ", "") or "NODERIV" in s.replace(" ", ""):
        return False
    return s.startswith("CC0") or "PUBLIC DOMAIN" in s or s == "PD" or s.startswith("CC BY") or s.startswith("CC ATTRIBUTION")


def guid(nazwa):
    """Stały GUID .meta z nazwy pliku (ten sam przy każdym uruchomieniu i u każdego wykonawcy)."""
    return hashlib.md5(("braxhorn-mistrzowie-rafa/" + nazwa).encode("utf-8")).hexdigest()


def czytaj_glb(dane):
    """(json, bin) z pliku GLB 2.0; ValueError, gdy to nie GLB."""
    if len(dane) < 20 or dane[:4] != b"glTF":
        raise ValueError("to nie jest plik GLB (brak nagłówka glTF)")
    wersja, dlugosc = struct.unpack_from("<II", dane, 4)
    if wersja != 2:
        raise ValueError("glTF w wersji %d (potrzebna 2)" % wersja)
    pos, js, binarne = 12, None, b""
    while pos + 8 <= min(dlugosc, len(dane)):
        n, typ = struct.unpack_from("<II", dane, pos)
        kawalek = dane[pos + 8:pos + 8 + n]
        if typ == 0x4E4F534A:
            js = json.loads(kawalek.decode("utf-8"))
        elif typ == 0x004E4942:
            binarne = kawalek
        pos += 8 + n
    if js is None:
        raise ValueError("GLB bez części JSON")
    return js, binarne


def wymiary_obrazu(b):
    """(szer, wys) z nagłówka PNG / JPEG, None gdy nieznany format."""
    if b[:8] == b"\x89PNG\r\n\x1a\n" and len(b) >= 24:
        return struct.unpack(">II", b[16:24])
    if b[:2] == b"\xff\xd8":
        i = 2
        while i + 9 < len(b):
            if b[i] != 0xFF:
                i += 1
                continue
            znak = b[i + 1]
            if znak in (0xD8, 0x01) or 0xD0 <= znak <= 0xD7:
                i += 2
                continue
            dl = struct.unpack(">H", b[i + 2:i + 4])[0]
            if znak in (0xC0, 0xC1, 0xC2, 0xC3, 0xC5, 0xC6, 0xC7, 0xC9, 0xCA, 0xCB, 0xCD, 0xCE, 0xCF):
                h, w = struct.unpack(">HH", b[i + 5:i + 9])
                return w, h
            i += 2 + dl
    return None


def sprawdz_glb(sciezka):
    """Słownik: trojkaty, tekstury [(szer, wys)], bledy [], uwagi []."""
    wynik = {"trojkaty": 0, "tekstury": [], "bledy": [], "uwagi": []}
    try:
        js, binarne = czytaj_glb(sciezka.read_bytes())
    except (ValueError, json.JSONDecodeError, struct.error) as e:
        wynik["bledy"].append(str(e))
        return wynik
    for r in js.get("extensionsRequired", []) + js.get("extensionsUsed", []):
        if r in ZAKAZANE_ROZSZERZENIA:
            wynik["bledy"].append("rozszerzenie %s - projekt go nie czyta (zapisz bez kompresji Draco / WebP)" % r)
    akcesory = js.get("accessors", [])
    for mesh in js.get("meshes", []):
        for p in mesh.get("primitives", []):
            if p.get("mode", 4) != 4:
                continue
            if "indices" in p:
                wynik["trojkaty"] += akcesory[p["indices"]]["count"] // 3
            elif "POSITION" in p.get("attributes", {}):
                wynik["trojkaty"] += akcesory[p["attributes"]["POSITION"]]["count"] // 3
    widoki = js.get("bufferViews", [])
    for i, img in enumerate(js.get("images", [])):
        if "uri" in img and not str(img["uri"]).startswith("data:"):
            wynik["bledy"].append("tekstura %d w osobnym pliku (%s) - zapisz GLB z teksturami w środku" % (i, img["uri"]))
            continue
        if "bufferView" in img:
            v = widoki[img["bufferView"]]
            kawalek = binarne[v.get("byteOffset", 0):v.get("byteOffset", 0) + v["byteLength"]]
            wym = wymiary_obrazu(kawalek)
            if wym is None:
                wynik["uwagi"].append("tekstura %d: format %s (nie PNG/JPEG) - rozmiaru nie sprawdzono" % (i, img.get("mimeType", "?")))
                continue
            wynik["tekstury"].append(wym)
            if max(wym) > TEKSTURA_MAX:
                wynik["bledy"].append("tekstura %d ma %dx%d px - najwyżej %d (gltf-transform resize --width %d --height %d)"
                                      % (i, wym[0], wym[1], TEKSTURA_MAX, TEKSTURA_MAX, TEKSTURA_MAX))
    if not js.get("meshes"):
        wynik["bledy"].append("brak siatki")
    return wynik


def sprawdz(folder=FOLDER):
    """(bledy, uwagi, modele) dla rafa.json w folderze."""
    bledy, uwagi = [], []
    manifest = folder / "rafa.json"
    if not manifest.is_file():
        return ["brak %s (wzór: unity-tools/mistrzowie/rafa_szablon.json)" % manifest], uwagi, []
    try:
        lista = json.loads(manifest.read_text(encoding="utf-8"))
    except json.JSONDecodeError as e:
        return ["rafa.json: zły JSON: %s" % e], uwagi, []
    modele = lista.get("modele") or []
    if not modele:
        bledy.append("rafa.json: pusta lista modele")
    pliki = set()
    for m in modele:
        plik = m.get("plik", "")
        nazwa = plik or "(bez pliku)"
        if not plik:
            bledy.append("model bez pola plik")
            continue
        if plik in pliki:
            bledy.append("%s: dwa razy na liście" % plik)
        pliki.add(plik)
        rodzaj = m.get("rodzaj")
        if rodzaj not in RODZAJE:
            bledy.append("%s: rodzaj '%s' - jeden z %s" % (nazwa, rodzaj, ", ".join(RODZAJE)))
            continue
        if not licencja_ok(m.get("licencja")):
            bledy.append("%s: licencja '%s' - tylko CC0 / domena publiczna / CC BY / CC BY-SA" % (nazwa, m.get("licencja")))
        for pole in ("tytul", "autor", "url"):
            if not str(m.get(pole) or "").strip():
                bledy.append("%s: brak pola %s (uznanie autorstwa)" % (nazwa, pole))
        klucz = "dlugosc_m" if rodzaj in PLYWA else "wysokosc_m"
        rozmiar = float(m.get(klucz) or 0)
        lo, hi = ROZMIAR[rodzaj]
        if rozmiar <= 0:
            bledy.append("%s: brak %s (prawdziwy rozmiar w metrach)" % (nazwa, klucz))
        elif not lo <= rozmiar <= hi:
            uwagi.append("%s: %s = %.2f m - nietypowo dla rodzaju %s (%.2f-%.2f m), sprawdź" % (nazwa, klucz, rozmiar, rodzaj, lo, hi))
        if rodzaj in PLYWA and m.get("przod", "+z") not in PRZODY:
            bledy.append("%s: przod '%s' - jeden z %s" % (nazwa, m.get("przod"), ", ".join(PRZODY)))
        # 7.12 (owner: "rafę kolorową"): the living colony's colours over a pale scan - the same rule as the build (Zywe)
        barwy = m.get("barwy")
        if barwy is not None:
            if rodzaj in PLYWA:
                bledy.append("%s: barwy tylko dla tego, co stoi na dnie" % nazwa)
            if not isinstance(barwy, list) or not barwy or len(barwy) > 3 or not all(isinstance(b, str) and re.fullmatch(r"#[0-9A-Fa-f]{6}", b) for b in barwy):
                bledy.append("%s: barwy - od 1 do 3 kolorów \"#RRGGBB\"" % nazwa)
            skan = m.get("barwa_skanu")
            if not isinstance(skan, list) or len(skan) != 3 or not all(isinstance(x, (int, float)) and 0 < x <= 1 for x in skan):
                bledy.append("%s: barwy bez barwa_skanu [r, g, b] (średni kolor mapy skanu, 0-1)" % nazwa)
        sciezka = folder / plik
        if not sciezka.is_file():
            bledy.append("%s: brak pliku w %s" % (nazwa, folder))
            continue
        if sciezka.suffix.lower() != ".glb":
            bledy.append("%s: tylko pliki .glb" % nazwa)
            continue
        w = sprawdz_glb(sciezka)
        bledy += ["%s: %s" % (nazwa, b) for b in w["bledy"]]
        uwagi += ["%s: %s" % (nazwa, u) for u in w["uwagi"]]
        limit = TROJKATY_MAX.get(rodzaj, TROJKATY_STOI)
        if w["trojkaty"] > limit:
            bledy.append("%s: %d trójkątów - najwyżej %d dla rodzaju %s (gltf-transform simplify)" % (nazwa, w["trojkaty"], limit, rodzaj))
        m["_trojkaty"], m["_tekstury"], m["_bajty"] = w["trojkaty"], w["tekstury"], sciezka.stat().st_size
    if modele and not any(m.get("rodzaj") in PLYWA for m in modele):
        uwagi.append("na liście nie ma ryb ani płaszczki - sama rafa")
    if modele and all(m.get("rodzaj") in PLYWA for m in modele):
        uwagi.append("na liście nie ma koralowców / roślin / kamieni - same ryby")
    return bledy, uwagi, modele


META_PLIKU = "fileFormatVersion: 2\nguid: {g}\n"
META_TEKSTU = ("fileFormatVersion: 2\nguid: {g}\nTextScriptImporter:\n  externalObjects: {{}}\n  userData: \n"
               "  assetBundleName: \n  assetBundleVariant: \n")


def zapisz(folder, modele):
    """.meta ze stałym GUID dla każdego GLB, rafa.json i ATTRIBUTION.txt (z listy)."""
    linie = ["BRAXHORN CITY - Miasto Mistrzów: rafa koralowa i ryby (modele 3D na wolnych licencjach)"]
    strony = {"CC BY 4.0": "https://creativecommons.org/licenses/by/4.0/",
              "CC BY 3.0": "https://creativecommons.org/licenses/by/3.0/",
              "CC0 1.0": "https://creativecommons.org/publicdomain/zero/1.0/"}
    for licencja in sorted({m.get("licencja", "") for m in modele}):
        if licencja in strony:
            linie.append(licencja + ": " + strony[licencja])
    linie.append("")
    for m in modele:
        linie.append('"%s" - %s - %s - %s' % (m.get("tytul", ""), m.get("autor", ""), m.get("licencja", ""), m.get("url", "")))
        zmiany = m.get("zmiany", "skala, tekstury do 1024 px / uproszczenie siatki, jeśli było potrzebne")
        linie.append("  plik: %s (zmieniono: %s)" % (m.get("plik", ""), zmiany))
    autorzy = "\n".join(linie) + "\n"
    (folder / "ATTRIBUTION.txt").write_text(autorzy, encoding="utf-8")
    if folder.resolve() == FOLDER.resolve():
        pakiet = FOLDER.parents[2] / "StreamingAssets/Mistrzowie/Rafa-Autorzy.txt"
        pakiet.parent.mkdir(parents=True, exist_ok=True)
        pakiet.write_text(autorzy, encoding="utf-8")
    for nazwa in ["rafa.json", "ATTRIBUTION.txt"] + [m["plik"] for m in modele if m.get("plik")]:
        meta = folder / (nazwa + ".meta")
        szablon = META_PLIKU if nazwa.lower().endswith(".glb") else META_TEKSTU
        if not meta.exists():
            meta.write_text(szablon.format(g=guid(nazwa)), encoding="utf-8")


def main(argv):
    folder = FOLDER
    if "--folder" in argv:
        folder = Path(argv[argv.index("--folder") + 1])
    bledy, uwagi, modele = sprawdz(folder)
    for m in modele:
        if "_trojkaty" in m:
            print("OK? %-40s %-9s %6d trójkątów, tekstury %s, %.1f MB, %s"
                  % (m["plik"], m["rodzaj"], m["_trojkaty"], m["_tekstury"] or "-", m["_bajty"] / 1e6, m.get("licencja")))
    for u in uwagi:
        print("UWAGA:", u)
    for b in bledy:
        print("BŁĄD:", b)
    if "--zapisz" in argv and not bledy:
        zapisz(folder, modele)
        print("zapisano .meta i ATTRIBUTION.txt w", folder)
    print("WYNIK: %d błędów, %d uwag, %d modeli" % (len(bledy), len(uwagi), len(modele)))
    return 1 if bledy else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
