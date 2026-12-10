#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the owner's own flags (10.12.2026 02:54 - 02:58, made by GPT for him: "GPT robi mi flagi, żebyś miał flagi
fajne"; "tych flag to porób w jednym miejscu, jak jest puls ... po parę sztuk ... podubluj"; "Tu masz flagę miasta mistrzów,
możesz powiesić w paru miejscach ... fajnie, że powiewały"; "Kasyno T11 to może być te przy tym wieżowcu"). His pictures are
cut out of their backgrounds (the cloth only: the hems, the hanging folds of the top and the white or dark ground around
them left out) and go, each as flagi/<name>.png, into the encrypted pack braxhorn-mistrzowie-flagi-20261210 (install_owner_
media.py -> Assets/Source/Mistrzowie/FlagiWlasciciel/flagi/; BraxChampionsFlagi.Wlasna). His originals stay in the pack
(zrodlo/). The repository is public: his pictures are never committed in the clear.

    python3 flagi_wlasciciela.py FOLDER_WITH_HIS_PICTURES OUT [--pack]

FOLDER: kolaz_piec_flag.png (five banners side by side: BRAXHORN AUTO red, BRAXHORN AUTO gold, PULS CLUB, CHAMPION ARENA
black, CHAMPION ARENA red), kasyno_t11.png, port_i_marina.png, tor_quadow.png, kasyno_wawer.png (banners) and
miasto_mistrzow.png (the city's flag, 2 : 1), braxhorn_miasto_mistrzow.png (03:06, the city's banner BRAXHORN MIASTO
MISTRZÓW), kolaz_r1_a.png and kolaz_r1_b.png (03:16, only BRAXHORN CITY and MARKET BRAXHORN taken), plaza_braxhorn.png and
braxhorn_tower_sky_kasyno.png (03:18, the last: "Dobra, tych flag już starczy"), kolaz_jachty.png (03:30, ten ensigns for
the yachts and the cruise ships). Never starts Unity, a build or a workflow."""
import json
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

import numpy as np
from PIL import Image

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "salon"))
from felgi_wlasciciela import ROOT, sha256                       # noqa: E402

PACK = "braxhorn-mistrzowie-flagi-20261210"
KOLAZ = ("braxhorn_auto_czerwona", "braxhorn_auto_zlota", "puls_club", "champion_arena_czarna", "champion_arena_czerwona")
# 03:16 (owner: "Tu są flagi, ale tylko bierzesz te, które są dla Ciebie, bo tam są też dla miasta R1"): two collages - of
# them only BRAXHORN CITY (the first's fifth) and MARKET BRAXHORN (the second's fourth; G1 has BRAXHORN MARKET) are this
# region's; BDG KLUB ŻUŻLOWY, KOMIS, SIŁOWNIA and BYDGOSZCZ are R1's (None: never cut, never packed)
KOLAZE = {"kolaz_piec_flag.png": (KOLAZ, .018),
          "kolaz_r1_a.png": ((None, None, None, None, "braxhorn_city"), .045),     # (brass grommets in their corners)
          "kolaz_r1_b.png": ((None, None, None, "market_braxhorn"), .045)}
WLASNE_Z_KOLAZY = ("braxhorn_city", "market_braxhorn")
BANERY = ("kasyno_t11", "port_i_marina", "tor_quadow", "kasyno_wawer", "braxhorn_miasto_mistrzow",
          "plaza_braxhorn", "braxhorn_tower_sky_kasyno")                     # (03:18, with "Dobra, tych flag już starczy")
MIASTO = "miasto_mistrzow"
# the arena's ten poles fly his two CHAMPION ARENA banners from one atlas: cell 0 the red (where the bordeaux hung), cell 1
# the black, each squeezed into 512 x 1024 (the banner's mesh takes his picture's own proportions back: BraxChampionsArenaFront)
ATLAS = "champion_arena_atlas"
# 03:30 (owner: "Tu masz flagi na jachty i na wycieczkowce"): ten ensigns in three rows (3, 4, 3), each waving on a white
# ground with brass grommets - each cut to its cloth's inner box (its waving edges and grommets left out); each yacht flies
# one at her stern (BraxChampionsFlagi.Bandera)
BANDERY = ("bandera_braxhorn_yacht_club", "bandera_polska", "bandera_roza_wiatrow",
           "bandera_unia", "bandera_szwajcaria", "bandera_piracka", "bandera_hiszpania",
           "bandera_wlochy", "bandera_regaty", "bandera_wielka_brytania")
NAMES = KOLAZ + WLASNE_Z_KOLAZY + BANERY + (MIASTO, ATLAS) + BANDERY
# a banner's long side in the game (its picture is 2 : 3 or so; the texture importer keeps it, the phone gets 1024 at most)
DLUGI_BOK = 1024
# pictures with no transparent ground, their cloth's own inner frame (left, top, right, bottom: share of the picture):
# kasyno_wawer.png fills the frame up to a dark glow; braxhorn_miasto_mistrzow.png (03:06, BRAXHORN MIASTO MISTRZÓW) has
# brass grommets in its four corners - cut above and below them (BRAXHORN runs nearly from edge to edge)
RAMKI = {"kasyno_wawer": (.035, .03, .035, .03), "braxhorn_miasto_mistrzow": (.014, .042, .014, .042),
         "plaza_braxhorn": (.02, .012, .02, .012), "braxhorn_tower_sky_kasyno": (.012, .008, .012, .008)}


def maska(a):
    """the cloth: opaque and not the white ground"""
    return (a[..., 3] > 200) & (a[..., :3].min(2) < 238)


def wnetrze(m, x0, y0, x1, y1, pokrycie=.985):
    """the largest box inside [x0,x1)x[y0,y1) whose every edge row and column is cloth (>= pokrycie): edges move in one by one"""
    for _ in range(4000):
        zmiana = False
        if m[y0, x0:x1].mean() < pokrycie: y0 += 1; zmiana = True
        if m[y1 - 1, x0:x1].mean() < pokrycie: y1 -= 1; zmiana = True
        if m[y0:y1, x0].mean() < pokrycie: x0 += 1; zmiana = True
        if m[y0:y1, x1 - 1].mean() < pokrycie: x1 -= 1; zmiana = True
        if not zmiana: break
    return x0, y0, x1, y1


def wytnij(im, box, zapas=.018):
    """the box, a little more inside (the hems and the sleeve), the cloth opaque, its long side DLUGI_BOK"""
    x0, y0, x1, y1 = box
    dx, dy = int((x1 - x0) * zapas), int((y1 - y0) * zapas)
    c = im.convert("RGB").crop((x0 + dx, y0 + dy, x1 - dx, y1 - dy))
    s = DLUGI_BOK / max(c.size)
    if s < 1: c = c.resize((round(c.size[0] * s), round(c.size[1] * s)), Image.LANCZOS)
    return c.convert("RGBA")


def wytnij_wszystkie(src, out):
    src, out = Path(src), Path(out); out.mkdir(parents=True, exist_ok=True)
    zrobione = {}
    for plik, (nazwy, zapas) in KOLAZE.items():
        im = Image.open(src / plik).convert("RGBA"); a = np.asarray(im).astype(int); m = maska(a)
        kol = m.mean(0) > .3; biegi = []; s = None                   # the banners: the runs of cloth across
        for x, k in enumerate(list(kol) + [False]):
            if k and s is None: s = x
            if not k and s is not None:
                if x - s > 100: biegi.append((s, x))
                s = None
        if len(biegi) != len(nazwy): raise SystemExit("FLAGI_WLASCICIELA: %s has %d banners, not %d" % (plik, len(biegi), len(nazwy)))
        for nazwa, (x0, x1) in zip(nazwy, biegi):
            if nazwa is None: continue                                 # R1's
            ys = np.where(m[:, x0:x1].mean(1) > .3)[0]
            zrobione[nazwa] = wytnij(im, wnetrze(m, x0, ys.min(), x1, ys.max() + 1), zapas)
    for nazwa in BANERY:
        im = Image.open(src / (nazwa + ".png")).convert("RGBA"); a = np.asarray(im).astype(int); m = maska(a)
        if nazwa in RAMKI:
            w, h = im.size; l, t, r, b = RAMKI[nazwa]
            box = (int(w * l), int(h * t), int(w * (1 - r)), int(h * (1 - b)))
            zrobione[nazwa] = wytnij(im, box, zapas=0)
        else:
            ys, xs = np.where(m)
            zrobione[nazwa] = wytnij(im, wnetrze(m, xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    if (src / "kolaz_jachty.png").exists():                          # the yachts' ensigns: one blob of cloth each
        from scipy import ndimage
        im = Image.open(src / "kolaz_jachty.png").convert("RGBA"); a = np.asarray(im).astype(int)
        m = ndimage.binary_opening(a[..., 3] > 200, iterations=2)          # (its ground transparent: white cloth counts)
        lab, n = ndimage.label(m)
        bloby = [(o, (lab[o] == i + 1).sum(), i + 1) for i, o in enumerate(ndimage.find_objects(lab))]
        bloby = [x for x in bloby if x[1] > 20000]
        if len(bloby) != len(BANDERY): raise SystemExit("FLAGI_WLASCICIELA: the yachts' collage has %d flags, not %d" % (len(bloby), len(BANDERY)))
        wiersz = lambda o: 0 if (o[0].start + o[0].stop) / 2 < a.shape[0] / 3 else 1 if (o[0].start + o[0].stop) / 2 < a.shape[0] * 2 / 3 else 2
        bloby.sort(key=lambda x: (wiersz(x[0]), x[0][1].start))
        for nazwa, (o, _, i) in zip(BANDERY, bloby):
            mm = lab == i
            zrobione[nazwa] = wytnij(im, wnetrze(mm, o[1].start, o[0].start, o[1].stop, o[0].stop, .97), .05)
    im = Image.open(src / (MIASTO + ".png")).convert("RGBA")         # the city's flag: the whole picture is its cloth
    zrobione[MIASTO] = wytnij(im, (0, 0) + im.size, zapas=0)
    atlas = Image.new("RGBA", (1024, 1024))
    for i, nazwa in enumerate(("champion_arena_czerwona", "champion_arena_czarna")):
        atlas.paste(zrobione[nazwa].resize((512, 1024), Image.LANCZOS), (512 * i, 0))
    zrobione[ATLAS] = atlas
    for nazwa, c in zrobione.items():
        c.save(out / (nazwa + ".png"), optimize=True)
        print("FLAGA_WLASCICIELA %s %dx%d" % (nazwa, c.size[0], c.size[1]), flush=True)
    return out


def spakuj(src, out):
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
    pack = ROOT / "unity-city/Prywatne" / PACK; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, pack / f)
    skad = {"flagi/" + n + ".png": Path(out) / (n + ".png") for n in NAMES}
    skad.update({"zrodlo/" + f.name: f for f in sorted(Path(src).glob("*.png"))})
    brak = [r for r, f in skad.items() if not f.exists()]
    if brak: raise SystemExit("FLAGI_WLASCICIELA: missing " + ", ".join(brak))
    with tempfile.TemporaryDirectory() as tmp:
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("FLAGI_WLASCICIELA: the encrypted pack is shorter than its tar")
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S = 90 * 1024 * 1024
        for i in range(0, len(data), S):
            name = "part-%03d.cms" % (i // S); (pack / name).write_bytes(data[i:i + S])
            parts.append({"name": name, "bytes": len(data[i:i + S]), "sha256": sha256(pack / name)})
        manifest = {"source": "owner 10.12.2026 02:54 - 03:30: his flags (made by GPT for him) - BRAXHORN AUTO red and gold, PULS CLUB, CHAMPION ARENA black and red, KASYNO T11, PORT I MARINA, TOR QUADÓW, KASYNO WAWER, the city's flag MIASTO MISTRZÓW and its banner BRAXHORN MIASTO MISTRZÓW, BRAXHORN CITY, MARKET BRAXHORN (of 03:16 only these two: the rest are R1's), PLAŻA BRAXHORN, BRAXHORN TOWER SKY KASYNO, ten yachts' ensigns (03:30); champion_arena_atlas = his two CHAMPION ARENA banners side by side for the arena's poles",
                    "target": "Assets/Source/Mistrzowie/FlagiWlasciciel/flagi (install_owner_media.py; BraxChampionsFlagi.Wlasna)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("FLAGI_WLASCICIELA_PACK %s: %d files, %d parts" % (pack.relative_to(ROOT), len(files), len(parts)))


if __name__ == "__main__":
    if len(sys.argv) < 3: raise SystemExit(__doc__)
    wytnij_wszystkie(sys.argv[1], sys.argv[2])
    if "--pack" in sys.argv[3:]: spakuj(sys.argv[1], sys.argv[2])
