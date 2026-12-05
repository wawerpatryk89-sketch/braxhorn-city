#!/usr/bin/env python3
"""MIASTO MISTRZÓW — prawdziwe nagranie fal morza (właściciel 5.12: "Prawdziwe nagranie fal zrób").

Uruchamia GPT / Codex (środowisko Claude nie ma dostępu do internetu). Tylko biblioteka standardowa Pythona + ffmpeg.

  python3 morze_nagranie.py kandydaci            # lista nagrań z Wikimedia Commons z wolną licencją -> morze_nagranie_kandydaci.json
  python3 morze_nagranie.py pobierz "File:...ogg"  # pobranie, kontrola SHA-1 z API Commons, OGG mono 32 kHz, 120 s,
                                                   # unity-city/Assets/Source/Mistrzowie/Audio/Morze/morze_fale.ogg,
                                                   # morze_fale.json (źródło, licencja, SHA, chwile uderzeń fal) + ATTRIBUTION.txt

Wybór (wpisz do raportu tytuł i licencję): fale na plaży słyszane z brzegu (szum przyboju, uderzenia fal, cofanie się
wody), bez głosów, muzyki, silników, mocnego wiatru w mikrofonie; najlepiej 60-300 s. Licencje dozwolone: CC0, domena
publiczna, CC BY (2.0/2.5/3.0/4.0), CC BY-SA (3.0/4.0). Niedozwolone: NC, ND, "fair use", brak licencji.
Gra (BraxChampionsSzumMorza) zapętla nagranie bez trzasku i gra z niego pojedyncze uderzenia fal (chwile znalezione
tutaj w głośności nagrania, "uderzenia" w morze_fale.json) zgrane z falami na obrazie.
"""
import hashlib
import json
import shutil
import subprocess
import sys
import tempfile
import urllib.parse
import urllib.request
from pathlib import Path

API = "https://commons.wikimedia.org/w/api.php"
UA = "BraxhornCity-asset-check/1.0 (game assets, license-checked)"
ROOT = Path(__file__).resolve().parents[2]
DEST = ROOT / "unity-city/Assets/Source/Mistrzowie/Audio/Morze"
OUT = DEST / "morze_fale.ogg"
KATEGORIE = ["Category:Sounds of waves", "Category:Audio files of waves", "Category:Sounds of the sea",
             "Category:Audio files of beaches", "Category:Ocean sounds", "Category:Sounds of beaches"]
ZAPYTANIA = ["ocean waves beach", "sea waves shore", "surf waves sound", "waves crashing beach", "fale morze plaża"]
PLUS = ("wave", "waves", "surf", "beach", "shore", "ocean", "sea", "coast", "breaking", "fale", "morze", "plaża")
MINUS = ("underwater", "hydrophone", "storm", "rain", "boat", "ship", "engine", "music", "voice", "people", "speech",
         "children", "radio", "synth", "drone", "harbor", "harbour", "whale", "dolphin")
LICENCJE = ("cc0", "public domain", "pd", "cc by 2.0", "cc by 2.5", "cc by 3.0", "cc by 4.0", "cc by-sa 3.0", "cc by-sa 4.0")


def api(**p):
    p.update(format="json", formatversion="2")
    req = urllib.request.Request(API + "?" + urllib.parse.urlencode(p), headers={"User-Agent": UA})
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.load(r)


def info(titles):
    out = []
    for i in range(0, len(titles), 40):
        q = api(action="query", titles="|".join(titles[i:i + 40]), prop="imageinfo",
                iiprop="url|size|mime|sha1|extmetadata|metadata", iiextmetadatafilter="LicenseShortName|Artist|ImageDescription|UsageTerms")
        for pg in q.get("query", {}).get("pages", []):
            if not pg.get("imageinfo"):
                continue
            ii = pg["imageinfo"][0]; em = ii.get("extmetadata", {})
            meta = {m.get("name"): m.get("value") for m in (ii.get("metadata") or []) if isinstance(m, dict)}
            dur = None
            for k in ("length", "playtime_seconds", "duration"):
                try:
                    dur = float(meta[k]); break
                except (KeyError, TypeError, ValueError):
                    pass
            out.append(dict(title=pg["title"], url=ii.get("url"), mime=ii.get("mime"), bytes=ii.get("size"), sha1=ii.get("sha1"),
                            license=(em.get("LicenseShortName") or {}).get("value", ""), artist=(em.get("Artist") or {}).get("value", ""),
                            description=(em.get("ImageDescription") or {}).get("value", "")[:300], duration=dur,
                            page="https://commons.wikimedia.org/wiki/" + urllib.parse.quote(pg["title"].replace(" ", "_"))))
    return out


def ocena(k):
    t = (k["title"] + " " + k["description"]).lower()
    lic = k["license"].lower()
    if not any(lic.startswith(l) or lic == l for l in LICENCJE) or "nc" in lic.split() or "-nd" in lic:
        return None
    if not (k["mime"] or "").startswith(("audio/", "application/ogg", "video/webm")):
        return None
    s = sum(2 for w in PLUS if w in t) - sum(6 for w in MINUS if w in t)
    d = k["duration"] or 0
    s += 3 if 60 <= d <= 300 else 1 if 30 <= d <= 900 else -5
    s += 1 if lic.startswith(("cc0", "public domain", "pd")) else 0
    return s


def kandydaci():
    tytuly = set()
    for c in KATEGORIE:
        try:
            for m in api(action="query", list="categorymembers", cmtitle=c, cmtype="file", cmlimit="500").get("query", {}).get("categorymembers", []):
                tytuly.add(m["title"])
        except Exception as e:
            print("kategoria", c, "-", e)
    for q in ZAPYTANIA:
        for m in api(action="query", list="search", srsearch=q + " filetype:audio", srnamespace="6", srlimit="50").get("query", {}).get("search", []):
            tytuly.add(m["title"])
    lista = []
    for k in info(sorted(tytuly)):
        s = ocena(k)
        if s is not None:
            k["ocena"] = s; lista.append(k)
    lista.sort(key=lambda k: -k["ocena"])
    (Path(__file__).with_name("morze_nagranie_kandydaci.json")).write_text(json.dumps(lista, ensure_ascii=False, indent=1), encoding="utf-8")
    for k in lista[:25]:
        print(f"{k['ocena']:3d}  {k['duration'] or 0:6.0f} s  {k['license']:14s}  {k['title']}")
    print(len(lista), "kandydatów z dozwoloną licencją -> morze_nagranie_kandydaci.json")


PRZED, PO = .9, 5.5          # BraxChampionsSzumMorza.PrzedUderzeniem, DlugoscFali
# stałe GUID-y Unity (zasada: każdy pobrany plik ma stałe .meta w repo) - zapisywane razem z plikami
META = {"": "aedfd318d68c4d4b98ac66e567bcbd16", "morze_fale.ogg": "cd9653eba22d4a3f9ad18655a1168c25",
        "morze_fale.json": "8db23ad37f5c4b9d9454184bfaa9c1d5", "ATTRIBUTION.txt": "9630cc9430dc4f30aec72582a8b37727"}


def meta():
    for nazwa, guid in META.items():
        p = DEST.parent / (DEST.name + ".meta") if nazwa == "" else DEST / (nazwa + ".meta")
        if p.exists():
            continue
        tekst = "fileFormatVersion: 2\nguid: " + guid + "\n"
        if nazwa == "":
            tekst += "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
        p.write_text(tekst, encoding="utf-8")


def uderzenia_fal(plik):
    """Chwile uderzeń fal (s): lokalne maksima głośności (okna 0,1 s) wyraźnie ponad środkową głośność nagrania,
    co najmniej 4 s od siebie, z miejscem na 0,9 s przed i 5,5 s po (tak gra je BraxChampionsSzumMorza)."""
    import array
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", str(plik), "-ac", "1", "-ar", "8000", "-f", "s16le", "-"],
                         check=True, capture_output=True).stdout
    a = array.array("h"); a.frombytes(raw[:len(raw) // 2 * 2])
    okno = 800
    rms = [(sum(x * x for x in a[i:i + okno]) / okno) ** .5 for i in range(0, len(a) - okno + 1, okno)]
    dl = len(a) / 8000.0
    if len(rms) < 10:
        return [], dl
    s = sorted(rms); med = s[len(s) // 2]; p90 = s[min(len(s) - 1, int(len(s) * .9))]
    prog = med + (p90 - med) * .6
    wynik, ost = [], -99.0
    for i in range(2, len(rms) - 2):
        t = i * .1
        if rms[i] < prog or rms[i] < max(rms[i - 2], rms[i - 1], rms[i + 1], rms[i + 2]):
            continue
        if t - ost < 4 or t < PRZED + .3 or t > dl - PO - .2:
            continue
        wynik.append(round(t, 2)); ost = t
    return wynik, dl


def pobierz(tytul):
    k = info([tytul])
    if not k:
        sys.exit("brak pliku " + tytul)
    k = k[0]
    if ocena(k) is None:
        sys.exit("licencja niedozwolona albo nie dźwięk: " + k["license"] + " " + str(k["mime"]))
    if not shutil.which("ffmpeg"):
        sys.exit("potrzebny ffmpeg")
    req = urllib.request.Request(k["url"], headers={"User-Agent": UA})
    with urllib.request.urlopen(req, timeout=300) as r:
        data = r.read()
    if hashlib.sha1(data).hexdigest() != k["sha1"]:
        sys.exit("SHA-1 pobranego pliku nie zgadza się z Commons")
    DEST.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as tmp:
        src = Path(tmp) / ("zrodlo" + Path(urllib.parse.urlparse(k["url"]).path).suffix)
        src.write_bytes(data)
        # mono 32 kHz Vorbis, najwyżej 120 s, bez zmian brzmienia (bez filtrów, bez kompresji dynamiki)
        subprocess.run(["ffmpeg", "-y", "-v", "error", "-i", str(src), "-t", "120", "-ac", "1", "-ar", "32000",
                        "-c:a", "libvorbis", "-q:a", "6", str(OUT)], check=True)
    sha256 = hashlib.sha256(OUT.read_bytes()).hexdigest()
    uderzenia, dlugosc = uderzenia_fal(OUT)
    if len(uderzenia) < 3:
        sys.exit("w nagraniu za mało wyraźnych uderzeń fal (" + str(len(uderzenia)) + ") - wybierz inne nagranie")
    zrodlo = dict(title=k["title"], page=k["page"], url=k["url"], artist=k["artist"], license=k["license"], source_sha1=k["sha1"],
                  source_bytes=k["bytes"], source_duration_seconds=k["duration"], unity_path=str(OUT.relative_to(ROOT)), sha256=sha256,
                  duration_seconds=round(dlugosc, 3), uderzenia=uderzenia,
                  processing="ffmpeg: mono, 32 kHz, Vorbis q6, max 120 s; no filters")
    (DEST / "morze_fale.json").write_text(json.dumps(zrodlo, ensure_ascii=False, indent=1), encoding="utf-8")
    (DEST / "ATTRIBUTION.txt").write_text(
        "BRAXHORN CITY — MIASTO MISTRZÓW — SZUM MORZA (prawdziwe nagranie)\n\nSource work:\n" + k["title"] + "\n" + k["page"] +
        "\nAuthor: " + k["artist"] + "\nLicense: " + k["license"] + "\nSource SHA-1 (Commons): " + k["sha1"] +
        "\n\nBRAXHORN derivative: morze_fale.ogg (mono, 32 kHz, Vorbis q6, max 120 s, no filters)\nSHA-256: " + sha256 + "\n",
        encoding="utf-8")
    meta()
    print("OK", OUT, sha256, k["license"], k["title"], "uderzeń:", len(uderzenia))


if __name__ == "__main__":
    if len(sys.argv) >= 2 and sys.argv[1] == "kandydaci":
        kandydaci()
    elif len(sys.argv) >= 3 and sys.argv[1] == "pobierz":
        pobierz(sys.argv[2])
    else:
        print(__doc__)
