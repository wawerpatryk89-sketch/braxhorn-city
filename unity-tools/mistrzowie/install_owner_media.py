#!/usr/bin/env python3
"""Stage the owner's media before Unity (CI): the G1 cinema's two films and the film library every TV in the game plays
(owner 11.11 19:00-19:09 films; 20:46-20:58 "w każdym jednym telewizorze, żeby coś leciało", "globalnie ... w całej grze";
rule docs/zasady/ZASADA_TELEWIZORY_FILMY_20261111.md). The repository is public, so the files live only encrypted (ZASADA:
assety od właściciela pakować od razu):

  unity-city/Prywatne/mistrzowie-kino-filmy-20261111/   bezprawie.mp4, bez_granic_1.mp4 (as approved, SHA-256 below)
  unity-city/Prywatne/braxhorn-wideo-20261111/          the TV library: tv/*.mp4 (640x360) and pion/*.mp4 (360x640), with
                                                        sound, -> Assets/StreamingAssets/BraxhornWideo/{tv,pion}
  unity-city/Prywatne/mistrzowie-reklamy-20261111/      the five 16:9 ads' originals (kept as the source; not staged)
  unity-city/Prywatne/mistrzowie-kino-reklamy-20261112/ the cinema's pre-show (owner 12.11 02:49 "przed kinem jako reklama"):
                                                        kino/reklama_0[1-3].mp4 with the real brand marks blurred ->
                                                        StreamingAssets/Mistrzowie/Kino (repertuar.json "reklamy")
  unity-city/Prywatne/braxhorn-mistrzowie-g1-grafiki-20261116/ the owner's own pictures (16.11 14:07-14:22): plakaty/*.png
                                                        (his shop posters, text his own) and pulpity/*.png (Windows-like
                                                        desktops) -> Assets/Source/Mistrzowie/G1Wlasciciel/ 1:1
  unity-city/Prywatne/braxhorn-mistrzowie-kasyno-grafiki-20261116/ the owner's casino art (16.11 19:13): paski/*.png (his six
                                                        reel strips, cut into the slot machines' reels) and bet/*.png (the
                                                        BRAXHORN BET posters, screen frame, logo) -> Assets/Source/Mistrzowie/
                                                        KasynoWlasciciel/ 1:1
  unity-city/Prywatne/braxhorn-mistrzowie-helikopter-20261116/ the BRAXHORN helicopter (16.11 22:00, his ec_135.glb, the EC135
                                                        by GRIP420, CC-BY 4.0, repainted by unity-tools/mistrzowie/helikopter):
                                                        Helikopter/braxhorn_ec135.glb + _tekstury/ -> Assets/Source/
                                                        Mistrzowie/Helikopter/ (the heliport of the BRAXHORN TOWER); zrodlo/
                                                        (his original) stays in the pack
  unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116/ his LOTOTO BRAX CASH poster (16.11 23:06) -> Assets/Source/Mistrzowie/
                                                        LototoWlasciciel/plakaty/ 1:1 (the poster, its logo on the studio's wall)
  unity-city/Prywatne/braxhorn-mistrzowie-nieruchomosci-20261116/ his WAWER NIERUCHOMOŚCI poster with Monika (16.11 23:12, private)
                                                        -> Assets/Source/Mistrzowie/NieruchomosciWlasciciel/plakaty/ 1:1
  unity-city/Prywatne/braxhorn-mistrzowie-salon-konfigurator-20261130/ his KONFIGURATOR picture (30.11 11:01, the showroom's
                                                        screen) and its PODGLĄD car in the eight paints -> Assets/Source/
                                                        Mistrzowie/SalonWlasciciel/konfigurator/ 1:1; zrodlo/ stays in the pack
  unity-city/Prywatne/braxhorn-mistrzowie-salon-felgi-20261130/ his photo of rims (30.11 17:38, the tuning wall's mural) and
                                                        the BRAXHORN centre cap (17:43) -> Assets/Source/Mistrzowie/
                                                        SalonWlasciciel/felgi/ (plakat_felgi.png, kapsel_braxhorn.png)
  unity-city/Prywatne/braxhorn-mistrzowie-salon-plakaty-20261130/ his poster BRAXHORN SALON SAMOCHODOWY - SPORT CARS (30.11
                                                        18:12: the hall's print, the street billboard) -> Assets/Source/
                                                        Mistrzowie/SalonWlasciciel/plakaty/plakat_sport_cars.png
  unity-city/Prywatne/braxhorn-mistrzowie-puls-grafiki-20261201/ his pictures for the discotheque PULS (1.12 16:56-17:00:
                                                        the DJ console's front, the stage's wall, the bars' back wall)
                                                        -> Assets/Source/Mistrzowie/PulsWlasciciel/grafiki/
                                                        (mural_konsola_dj.png, mural_scena.png, mural_bar.png)
  unity-city/Prywatne/braxhorn-mistrzowie-tablica-top-20261209/ his picture for the quad track's TOP 10 board (9.12 10:51: a
                                                        rider on a quad in a pine wood, the board's background) -> Assets/
                                                        Source/Mistrzowie/TablicaWlasciciel/grafiki/tlo_tablicy.png
  unity-city/Prywatne/braxhorn-mistrzowie-ognisko-20261209/ his animated campfire (9.12 17:26: ognisko_animowane_do_gry.gif) - its
                                                        flames keyed into a 4 x 3 flipbook -> Assets/Source/Mistrzowie/
                                                        OgniskoWlasciciel/ogien/ogien_klatki.png (the beach fire); zrodlo/ (his
                                                        GIF) stays in the pack
  unity-city/Prywatne/braxhorn-mistrzowie-flagi-20261210/ his flags (10.12 02:54 - 03:06, made by GPT for him), cut from their
                                                        grounds -> Assets/Source/Mistrzowie/FlagiWlasciciel/flagi/*.png
                                                        (BraxChampionsFlagi.Wlasna); zrodlo/ (his originals) stays in the pack
  unity-city/Prywatne/braxhorn-mistrzowie-puls-muzyka-20261208/ his music for PULS (8.12 21:12: five tracks, each with its
                                                        kick drums' map, and the playlist) -> Assets/Source/Prywatne/Miasto/
                                                        puls_muzyka/ (outside Git; BraxChampionsPulsEfekty.Playlista)

  unity-city/Prywatne/braxhorn-mistrzowie-konsola-20261210/ the BRAXHORN PLAY console (10.12 05:14-05:38): Konsola/wlasciciel.dat
                                                        (his menu's pieces, the cars from his models) and Konsola/start.mp4 (his
                                                        intro) -> Assets/StreamingAssets/Mistrzowie/Konsola/; zrodlo/ stays in the pack

Each pack: tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (the owner's CI transfer certificate "Braxhorn camp
input transfer", release oboz-transfer-key-41749904696) -> parts <= 90 MB with SHA-256 in manifest.json. The private key
recipient.pem.enc is itself encrypted with the KLUCZ secret (openssl enc, Salted__), so only Actions can open the packs.
Missing key / pack = the build goes on: the cinema says BRAK PLIKU FILMU, the TVs keep their still pictures. The file
names staged must match BraxWideo.Tv / BraxWideo.Pion in Assets/BraxhornWideo/BraxTelewizor.cs (checked here). Never starts
Unity, an APK build or another workflow.
"""
from pathlib import Path
import hashlib
import json
import os
import shutil
import subprocess
import sys
import tarfile
import tempfile

ROOT = Path(__file__).resolve().parents[2]
PACKS = ROOT / "unity-city/Prywatne"
WLASCICIEL = ROOT / "unity-city/Assets/Source/Mistrzowie/G1Wlasciciel"
GRAFIKI = "braxhorn-mistrzowie-g1-grafiki-20261116"
KASYNO = "braxhorn-mistrzowie-kasyno-grafiki-20261116"
# 16.11 20:46: the toppers of the new machine games, the chips, the card back and his court cards
KASYNO_2 = "braxhorn-mistrzowie-kasyno-grafiki-20261116-2"
KASYNO_DIR = ROOT / "unity-city/Assets/Source/Mistrzowie/KasynoWlasciciel"
# 16.11 22:00: the BRAXHORN EC135 on the BRAXHORN TOWER (BraxChampionsWiezowce.HeliModel)
HELIKOPTER = "braxhorn-mistrzowie-helikopter-20261116"
MISTRZOWIE_SRC = ROOT / "unity-city/Assets/Source/Mistrzowie"
# 16.11 23:06 / 23:12: his posters, each pack's files byte for byte into its folder
PLAKATY = (("braxhorn-mistrzowie-lototo-20261116", "LototoWlasciciel", "the LOTOTO studio and kolektura carry drawn names"),
           ("braxhorn-mistrzowie-nieruchomosci-20261116", "NieruchomosciWlasciciel", "the real estate office has no poster"),
           # 30.11 11:01: his KONFIGURATOR picture and its PODGLĄD car in the eight paints (salon/konfigurator_podglady.py)
           ("braxhorn-mistrzowie-salon-konfigurator-20261130", "SalonWlasciciel", "the showroom's configurator keeps its three catalogue screens"),
           # 30.11 17:38 / 17:43: his photo of rims (the STREFA TUNINGU mural) and the BRAXHORN centre cap of the rims made in
           # code (salon/felgi_wlasciciela.py)
           ("braxhorn-mistrzowie-salon-felgi-20261130", "SalonWlasciciel", "the tuning wall has no mural, the rims' caps are plain black"),
           # 30.11 18:12: his poster of our cars - the hall's print and the street billboard (salon/plakaty_wlasciciela.py)
           ("braxhorn-mistrzowie-salon-plakaty-20261130", "SalonWlasciciel", "no poster in the hall, no billboard on the street"),
           # 1.12 16:56: his pictures for the discotheque PULS - the mural on the DJ console's front (puls/grafiki_wlasciciela.py)
           ("braxhorn-mistrzowie-puls-grafiki-20261201", "PulsWlasciciel", "the DJ's console, the stage's wall and the bars have no murals"),
           # 9.12 10:51: his picture for the quad track's TOP 10 board - its background (tablica_grafiki_wlasciciela.py)
           ("braxhorn-mistrzowie-tablica-top-20261209", "TablicaWlasciciel", "the TOP 10 board has its dark ground without the picture"),
           # 9.12 17:26: his animated campfire - its flames as the beach fire's flipbook (ognisko/ogien_wlasciciela.py)
           ("braxhorn-mistrzowie-ognisko-20261209", "OgniskoWlasciciel", "the beach fire has its wood, coals and light, no flames"),
           # 10.12 02:54 - 03:06: his flags (made by GPT for him) cut from their grounds - BRAXHORN AUTO, PULS CLUB, CHAMPION ARENA
           # (and their atlas for the arena's poles), KASYNO T11, KASYNO WAWER, PORT I MARINA, TOR QUADÓW, the city's flag and
           # banner (flagi/flagi_wlasciciela.py; BraxChampionsFlagi.Wlasna); his originals (zrodlo/) stay in the pack
           ("braxhorn-mistrzowie-flagi-20261210", "FlagiWlasciciel", "every place flies its old flag: the BRAXHORN ensign, PULS's violet banner, the arena's swallowtails, G1's colours"))
# 8.12 21:12 (owner: "Tu masz muzykę, którą musimy dać do pulsa"): his tracks for the discotheque, played in turn
PULS_MUZYKA = "braxhorn-mistrzowie-puls-muzyka-20261208"
PULS_MUZYKA_DIR = ROOT / "unity-city/Assets/Source/Prywatne/Miasto/puls_muzyka"
# 8.12 21:28 (owner: "ten teraz godzinny set, co Ci wysłałem, to może go wypierdol i zostaw tylko tamte muzyki krótsze";
# "Ten jeden set, co mieliśmy i tamte muzyczki krótsze"): the hour-long HYSTERIA set stays only in the encrypted pack (his
# original) - never staged, so never imported and never in the APK; the hall plays his four short tracks and the balcony's set
PULS_MUZYKA_BEZ = ("hysteria_bydgoszcz_team_chomentowo_2003",)
SA = ROOT / "unity-city/Assets/StreamingAssets/Mistrzowie"
# 10.12 (owner 05:14-05:38, 06:04): the BRAXHORN PLAY console's own files - his menu's pieces and the cars photographed from his
# models (wlasciciel.dat) and his intro film (start.mp4) - read by the console in villa 1 (BraxChampionsKonsolaSalon) from
# StreamingAssets; publiczne.dat (the fonts, OFL) is in the repository beside them
KONSOLA = "braxhorn-mistrzowie-konsola-20261210"
WIDEO = ROOT / "unity-city/Assets/StreamingAssets/BraxhornWideo"
TELEWIZOR = ROOT / "unity-city/Assets/BraxhornWideo/BraxTelewizor.cs"
OPENSSL_VARIANTS = [
    ["openssl", "enc", "-d", "-aes-256-cbc", "-pbkdf2", "-iter", "200000", "-md", "sha256"],
    ["openssl", "enc", "-d", "-aes-256-cbc", "-pbkdf2", "-iter", "100000", "-md", "sha256"],
    ["openssl", "enc", "-d", "-aes-256-cbc", "-pbkdf2", "-md", "sha256"],
    ["openssl", "enc", "-d", "-aes-256-cbc", "-md", "sha256"],
]
FILMS = {
    "bezprawie.mp4": "3776901578c7599ee00240a51714d2983a6e7ba7347daafe15046e0e3adb8925",
    "bez_granic_1.mp4": "98f207add8ea2d77d6b5f8bbfb21bd4ed46310f5b2f89b81cd167ec6990228ac",
}

# the cinema's pre-show ads (BraxChampionsKino plays them before every film; AKCJA skips them)
ADS = {
    "reklama_01.mp4": "a976dacafc6dd8aef2a8e2acab8fea7ca05d35ff23429c6bea589c767432e150",
    "reklama_02.mp4": "09faf9a244198a1b881497d13ddc0637852322d3255d6337f7169974996889c1",
    "reklama_03.mp4": "0a051247edf7c89a091fd2526c652b343e2050aa7d623a4083130cc2bb01a35d",
}


def catalogue():
    """the film names BraxTelewizor plays (the shared script reads them from BraxWideo)"""
    sys.path.insert(0, str(ROOT / "unity-tools/wideo"))
    import install_braxhorn_wideo
    return install_braxhorn_wideo.catalogue()


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


# B2 has a separate cast pack so a new performance does not re-encrypt the room.
WAWER_B2 = "braxhorn-mistrzowie-wawer-b2-20261215"
WAWER_SHOW = "braxhorn-mistrzowie-wawer-b2-show-20261215"
WAWER_TARGET = MISTRZOWIE_SRC / "CasinoT11" / "PrivateClub"


def stage_wawer_b2(unpacked, out, pack_name):
    """Stage the checked manifest only. The Unity metadata is versioned independently."""
    manifest = json.loads((PACKS / pack_name / "manifest.json").read_text(encoding="utf-8"))
    files = [Path(rel) for rel in manifest["files"]]
    allowed = {"Models": (".glb",), "Audio": (".ogg",), "Voice": (".ogg", ".bytes", ".png")}
    if any(len(rel.parts) != 2 or rel.suffix not in allowed.get(rel.parts[0], ()) or
           not (unpacked / rel).is_file() for rel in files):
        raise ValueError("Invalid B2 asset path or missing file")
    if pack_name == WAWER_SHOW:
        # Three performers plus owner. Two restored lines for 02, three for each other character.
        required = {"Models/WAWER_Boss.glb", "Models/WAWER_Tancerka_01_Animacje.glb",
                    "Models/WAWER_Tancerka_02_Animacje.glb", "Models/WAWER_Tancerka_03_Animacje.glb"}
        required.update(f"Voice/B2_Face_{n:02d}.png" for n in (1, 2, 3, 4))
        required.update(f"Voice/B2_{n:02d}{suffix}" for n in range(1, 12)
                        for suffix in (".ogg", ".bytes", "_Gest.bytes"))
        if set(manifest["files"]) != required:
            raise ValueError("Unexpected B2 cast or missing dialogue assets")
    elif pack_name == WAWER_B2:
        required = {"Models/" + f + ".glb" for f in (
            "BRAXHORN_Prezent_B2_Lid40_OpenHoldClose", "BRAXHORN_Private_Audio_Full",
            "BRAXHORN_Tablica_Patryk_W", "WAWER_Cage", "WAWER_Marble_Table", "WAWER_Pole",
            "WAWER_Small_Dance_Stage_Animated", "sofa_burgundy_gold")}
        required.update(f"Audio/WAWER_Muzyka_0{n}_Unity.ogg" for n in (1, 2))
        required.add("Audio/WAWER_B2_Sub_Unity.ogg")
        if set(manifest["files"]) != required:
            raise ValueError("Unexpected B2 scenery or missing plaque, furniture or music")
    else:
        raise ValueError("Incomplete B2 pack " + pack_name)
    for rel in files:
        (out / rel.parent).mkdir(parents=True, exist_ok=True)
        shutil.copy2(unpacked / rel, out / rel)
    return len(files)


def private_key(pack, tmp):
    pem = Path(tmp) / "recipient.pem"
    for variant in OPENSSL_VARIANTS:
        r = subprocess.run(variant + ["-in", str(pack / "recipient.pem.enc"), "-out", str(pem), "-pass", "env:KLUCZ"], capture_output=True)
        if r.returncode == 0 and b"PRIVATE KEY" in pem.read_bytes()[:64]:
            return pem
    return None


def open_pack(name, tmp):
    pack = PACKS / name
    if not (pack / "manifest.json").exists():
        print("BRAX_OWNER_MEDIA_PACK_ABSENT " + name + " (not in this checkout)")
        return None
    manifest = json.loads((pack / "manifest.json").read_text())
    pem = private_key(pack, tmp)
    if pem is None:
        print("BRAX_OWNER_MEDIA_KEY_FAILED " + name + ": recipient.pem.enc did not open with KLUCZ")
        return None
    cms = Path(tmp) / (name + ".cms")
    with open(cms, "wb") as out:
        for part in manifest["parts"]:
            p = pack / part["name"]
            if not p.exists() or sha256(p) != part["sha256"]:
                print("BRAX_OWNER_MEDIA_PART_BAD " + name + "/" + part["name"])
                return None
            out.write(p.read_bytes())
    tar = Path(tmp) / (name + ".tar")
    r = subprocess.run(["openssl", "cms", "-decrypt", "-binary", "-inform", "DER", "-in", str(cms), "-out", str(tar),
                        "-inkey", str(pem), "-recip", str(pack / "recipient.crt")], capture_output=True)
    cms.unlink()
    if r.returncode != 0:
        print("BRAX_OWNER_MEDIA_DECRYPT_FAILED " + name + ": " + r.stderr.decode(errors="replace")[:200])
        return None
    # 2.12.2026: a source-only pack (braxhorn-mistrzowie-stajnia-zrodla-20261202) carries no per-file list - its manifest
    # was written without "files" and this function raised KeyError on it. Such a pack is checked as a whole (tarSha256).
    if "files" not in manifest and manifest.get("tarSha256") and sha256(tar) != manifest["tarSha256"]:
        print("BRAX_OWNER_MEDIA_TAR_BAD " + name)
        return None
    out = Path(tmp) / name
    with tarfile.open(tar) as t:
        t.extractall(out, filter="data")
    tar.unlink()
    for rel, digest in manifest.get("files", {}).items():
        f = out / rel
        if not f.exists() or sha256(f) != digest:
            print("BRAX_OWNER_MEDIA_FILE_BAD " + name + "/" + rel)
            return None
    return out


def stage_puls_music(muz, out):
    """his PULS tracks (muz: the opened pack) into out: every track and its beat map but those of PULS_MUZYKA_BEZ, and the
    playlist without them; returns (files copied, tracks on the list)"""
    n = 0
    out.mkdir(parents=True, exist_ok=True)
    for f in sorted((muz / "muzyka").glob("*")):
        if f.is_file() and f.stem not in PULS_MUZYKA_BEZ and f.name != "lista.json":
            shutil.copy2(f, out / f.name); n += 1
    lista = json.loads((muz / "muzyka" / "lista.json").read_text(encoding="utf-8"))
    lista["utwory"] = [u for u in lista["utwory"] if Path(u["plik"]).stem not in PULS_MUZYKA_BEZ]
    (out / "lista.json").write_text(json.dumps(lista, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    return n + 1, len(lista["utwory"])


def main():
    # the TV library is global (every region's build stages it the same way): the shared script
    sys.path.insert(0, str(ROOT / "unity-tools/wideo"))
    import install_braxhorn_wideo
    install_braxhorn_wideo.install()
    # the owner's shop models (clothes, bags, shoes; global for every shop in the game)
    sys.path.insert(0, str(ROOT / "unity-tools/sklep"))
    import install_sklep_modele
    install_sklep_modele.install()
    if not os.environ.get("KLUCZ", "").strip():
        print("BRAX_OWNER_MEDIA_SKIPPED: no KLUCZ (the cinema shows BRAK PLIKU FILMU, the TVs their still pictures)")
        return 0
    sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie/salon"))
    from drzwi_salonu import install as install_salon_doors
    install_salon_doors(install_sklep_modele.OUT)
    with tempfile.TemporaryDirectory() as tmp:
        for name in (WAWER_B2, WAWER_SHOW):
            try:
                contents = open_pack(name, tmp)
                if contents:
                    count = stage_wawer_b2(contents, WAWER_TARGET, name)
                    print("BRAX_WAWER_B2_OK %s files=%d" % (name, count))
            except (OSError, tarfile.TarError, KeyError, ValueError) as exc:
                print("BRAX_WAWER_B2_FAILED %s: %s" % (name, exc))
        films = open_pack("mistrzowie-kino-filmy-20261111", tmp)
        if films:
            (SA / "Kino").mkdir(parents=True, exist_ok=True)
            for n, d in FILMS.items():
                if sha256(films / n) == d:
                    shutil.copy2(films / n, SA / "Kino" / n); print("BRAX_KINO_FILM_OK " + n)
        # the owner's posters and desktops: every file of the pack, byte for byte (open_pack checked each SHA-256)
        pics = open_pack(GRAFIKI, tmp)
        if pics:
            n = 0
            for f in sorted(pics.rglob("*.png")):
                rel = f.relative_to(pics)
                dst = WLASCICIEL / rel
                dst.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(f, dst); n += 1
            print("BRAX_G1_GRAFIKI_OK files=%d -> %s" % (n, WLASCICIEL.relative_to(ROOT)))
        else:
            print("BRAX_G1_GRAFIKI_MISSING " + GRAFIKI + " (monitors keep the photographs, the shops their own windows)")
        # the casino art: his reel strips (BraxChampionsKasynoSprzet cuts them into the reels) and the BET art; the toppers of
        # the new games, the chips and the cards - byte for byte
        for name, without in ((KASYNO, "the slot reels show placeholder strips"),
                              (KASYNO_2, "the new games' toppers, the chips and the cards are drawn by the generator")):
            kas = open_pack(name, tmp)
            if kas:
                n = 0
                for f in sorted(kas.rglob("*.png")):
                    dst = KASYNO_DIR / f.relative_to(kas)
                    dst.parent.mkdir(parents=True, exist_ok=True)
                    shutil.copy2(f, dst); n += 1
                print("BRAX_KASYNO_GRAFIKI_OK %s files=%d -> %s" % (name, n, KASYNO_DIR.relative_to(ROOT)))
            else:
                print("BRAX_KASYNO_GRAFIKI_MISSING " + name + " (" + without + ")")
        # the helicopter: the model and its textures byte for byte (the generator reads Helikopter/braxhorn_ec135.glb)
        heli = open_pack(HELIKOPTER, tmp)
        if heli:
            n = 0
            for f in sorted((heli / "Helikopter").rglob("*")):
                if not f.is_file():
                    continue
                dst = MISTRZOWIE_SRC / f.relative_to(heli)
                dst.parent.mkdir(parents=True, exist_ok=True)
                shutil.copy2(f, dst); n += 1
            print("BRAX_HELIKOPTER_OK files=%d -> %s" % (n, (MISTRZOWIE_SRC / "Helikopter").relative_to(ROOT)))
        else:
            print("BRAX_HELIKOPTER_MISSING " + HELIKOPTER + " (the heliport of the BRAXHORN TOWER stays empty)")
        for name, folder, without in PLAKATY:
            pk = open_pack(name, tmp)
            if pk:
                n = 0
                for f in sorted(pk.rglob("*.png")):
                    if "zrodlo" in f.relative_to(pk).parts: continue          # his originals stay in the pack (never imported)
                    dst = MISTRZOWIE_SRC / folder / f.relative_to(pk)
                    dst.parent.mkdir(parents=True, exist_ok=True)
                    shutil.copy2(f, dst); n += 1
                print("BRAX_PLAKATY_OK %s files=%d -> %s" % (name, n, (MISTRZOWIE_SRC / folder).relative_to(ROOT)))
            else:
                print("BRAX_PLAKATY_MISSING " + name + " (" + without + ")")
        # his music for PULS: every track, its beat map and the playlist, byte for byte (open_pack checked each SHA-256)
        muz = open_pack(PULS_MUZYKA, tmp)
        if muz:
            n, ile = stage_puls_music(muz, PULS_MUZYKA_DIR)
            print("BRAX_PULS_MUZYKA_OK files=%d tracks=%d (left out: %s) -> %s" % (n, ile, ", ".join(PULS_MUZYKA_BEZ), PULS_MUZYKA_DIR.relative_to(ROOT)))
        else:
            print("BRAX_PULS_MUZYKA_MISSING " + PULS_MUZYKA + " (PULS plays the set from R1's balcony alone)")
        kon = open_pack(KONSOLA, tmp)
        if kon and (kon / "Konsola").is_dir():
            (SA / "Konsola").mkdir(parents=True, exist_ok=True)
            n = 0
            for f in sorted((kon / "Konsola").iterdir()):
                if f.is_file(): shutil.copy2(f, SA / "Konsola" / f.name); n += 1
            print("BRAX_KONSOLA_OK files=%d -> %s" % (n, (SA / "Konsola").relative_to(ROOT)))
        else:
            print("BRAX_KONSOLA_MISSING " + KONSOLA + " (the console in villa 1 runs on its public fonts: no covers, no cars' photos, no intro film)")
        ads = open_pack("mistrzowie-kino-reklamy-20261112", tmp)
        if ads:
            (SA / "Kino").mkdir(parents=True, exist_ok=True)
            for n, d in ADS.items():
                f = ads / "kino" / n
                if f.exists() and sha256(f) == d:
                    shutil.copy2(f, SA / "Kino" / n); print("BRAX_KINO_REKLAMA_OK " + n)
    return 0


if __name__ == "__main__":
    sys.exit(main())
