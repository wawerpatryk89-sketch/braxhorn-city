#!/usr/bin/env python3
"""OBÓZ — trener (właściciel 2.12.2026, 01:08): model i animacje z PRYWATNEGO szkicu wydania.
WYJĄTEK (właściciel 2.12.2026, ok. 17:25, wybór „Tak, wrzuć publicznie”): sesja wykonawcy nie może wgrać pliku do
szkicu (bramka GitHuba przepuszcza tylko JSON: 415 / 403), więc paczka V4 z mimiką leży też w repozytorium
(unity-tools/oboz/trener/BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip, publicznie — za zgodą właściciela). Najpierw sprawdzamy lokalną kopię V4.
Jeśli jej brakuje, szukamy tego samego wydania V4 w szkicu (rozmiar i SHA-256).

Paczka właściciela BRAXHORN_CAMP_TRENER_MODEL_ANIMACJE_ODCHUDZONY.zip:
  Model/tripo_convert_….fbx      Tripo, szkielet Mixamo (65 kości), 18 576 trójkątów, tekstury PBR WBUDOWANE w FBX
  Animacje/TrainerCamp_*.fbx     26 klipów innego wykonawcy + Sitting_V6_zrodlo.fbx (same ruchy, bez skóry)

Instalacja (poza gitem, .gitignore: unity-city/Assets/Source/Prywatne/):
  Oboz/characters/trener/<model>.fbx                    → BraxObozImport: Humanoid, awatar z tego modelu
  Oboz/characters/trener/tekstury/trainer_…_{basecolor,normal,roughness,metallic}.png   (wyjęte z FBX bez zmiany bajtów)
  Oboz/animations/trener/<klip>.fbx                     → BraxObozImport: Humanoid + import animacji
Każdy plik dostaje stały .meta (GUID z nazwy), żeby prefab i klipy nie gubiły odwołań między buildami.

Polecenia:
  preflight            czy paczka leży w szkicu wydania i ma właściwy rozmiar (bez pobierania)
  restore              pobierz ze szkicu, sprawdź SHA-256 i spis plików, zainstaluj
  lokalnie <zip>       to samo z pliku na dysku (test bez GitHuba)
Trener V4 jest wymagany do zbudowania sceny i odprawy. Zgłaszamy brak przed importem Unity.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import struct
import subprocess
import sys
import tempfile
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TARGET = ROOT / "unity-city/Assets/Source/Prywatne/Oboz"
# Paczka może leżeć w bibliotece postaci (tam, gdzie Brax i Nyxa) albo w szkicu zasobów obozu — sprawdzane oba,
# zawsze tylko prywatne szkice i zawsze ten sam plik (rozmiar + SHA-256).
WYDANIA = ((443180649, "postacie-globalne-20261112"), (435486352, "oboz-owner-remodel-20261105"))
RELEASE_ID, TAG = WYDANIA[1]
KOPIA_V4 = ROOT / "unity-tools/oboz/trener/BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip"   # zgoda właściciela 2.12, ok. 17:25
NAME = "BRAXHORN_CAMP_TRENER_MODEL_ANIMACJE_ODCHUDZONY.zip"
BYTES = 41154829
SHA256 = "a14d7ff058aa82d726d03bc3247388e0e1d6c76c19ccb33cabfec310de26501b"
MODEL = "tripo_convert_282e043e-6e24-4ac7-87ba-7ccd4fa0f7e1.fbx"
KLIPY = [
    "TrainerCamp_Idle_fb2ab37c561a", "TrainerCamp_Walk_a87c79f90322", "TrainerCamp_Run_0901cda64b78",
    "TrainerCamp_TrainingJog_c7fb699a6539", "TrainerCamp_Jump_42b4a316a6c1", "TrainerCamp_SitDown_24082b3ca220",
    "TrainerCamp_SeatedIdle_ca846248da90", "TrainerCamp_RiseFromSeat_1d337c91ba86", "TrainerCamp_Talk_1253544b1844",
    "TrainerCamp_Talk2_a89bfa49f93e", "TrainerCamp_Talk3_55c7299857c8", "TrainerCamp_Shout_d22b71e5cfb9",
    "TrainerCamp_FirmInstruction_bb614693c3c3", "TrainerCamp_FirmInstruction2_83b02642f8f9",
    "TrainerCamp_Point_3ff1aa0620cf", "TrainerCamp_Point2_4b4287b76924", "TrainerCamp_Wave_a461701d1ac0",
    "TrainerCamp_Wave2_95561882e402", "TrainerCamp_Clap_a61428be620b", "TrainerCamp_Drink_ec9365dab674",
    "TrainerCamp_SeatedTalk_42c097301779", "TrainerCamp_WarmUp_8d6235835f2d", "TrainerCamp_JumpingJacks_8a14789ff442",
    "TrainerCamp_SquatDemo_aa45ae073f17", "TrainerCamp_PunchDemo_a5007f3098fb", "TrainerCamp_Disappointed_009fd7f5b9aa",
    "Sitting_V6_zrodlo",
]
# tekstury wbudowane w FBX modelu: nazwa → (szerokość, wysokość); mapa „rm” 4K nie jest używana przez shader postaci
TEKSTURY = {
    "trainer_character_3d_model_basecolor.png": (2048, 2048),
    "trainer_character_3d_model_normal.png": (2048, 2048),
    "trainer_character_3d_model_roughness.png": (2048, 2048),
    "trainer_character_3d_model_metallic.png": (2048, 2048),
}
PNG = b"\x89PNG\r\n\x1a\n"

# PACZKA V4 — trener z mimiką od GPT (właściciel 2.12.2026, 03:58: „Tu jest mimika trenera, którą stworzył ChatGPT”).
# Model GLB (BRAXHORN_CAMP_Trener_Mimika_V4.glb) przeniesiony 1:1 do FBX w Blenderze 5.3 (Claude, 2.12.2026): ta sama siatka,
# szkielet Mixamo 65 kości (nazwy mixamorig:…), kształty MouthOpen_V4 i Blink_V4, 8 materiałów (skóra + 7 części wnętrza ust);
# tekstury z GLB jako osobne PNG (szorstkość = kanał G, metal = kanał B mapy metallicRoughness), 27 klipów jak w paczce właściciela.
# Pierwszeństwo przed paczką bez mimiki, gdy leży w którymś szkicu.
NAME_V4 = "BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip"
BYTES_V4 = 25231629
SHA256_V4 = "85a399f9edbec96f03d86973035314522337673b7670259a29133d17dd6bbc87"
MODEL_V4 = "trener_mimika_v4.fbx"
IDLE_ROKOKO = "TrainerCamp_Idle_RokokoRegularMedium"
ROKOKO_SHA256 = "a6ba96a15603ed2b11e0885cc7428a11f8258791217284cc46485b1b818bedcf"


def spis() -> set[str]:
    return {"Model/" + MODEL} | {"Animacje/" + k + ".fbx" for k in KLIPY}


def spis_v4() -> set[str]:
    return ({"Model/" + MODEL_V4} | {"Model/tekstury/" + t for t in TEKSTURY} |
            {"Animacje/" + k + ".fbx" for k in KLIPY})


def zainstaluj_v4(paczka: Path, cel: Path = TARGET) -> dict:
    if not paczka.is_file() or paczka.stat().st_size != BYTES_V4 or sha_pliku(paczka) != SHA256_V4:
        raise ValueError("Paczka trenera V4: inny rozmiar albo SHA-256 niż przygotowana 2.12.2026")
    with zipfile.ZipFile(paczka) as z:
        nazwy = z.namelist()
        if len(nazwy) != len(set(nazwy)) or set(nazwy) != spis_v4():
            raise ValueError("Paczka trenera V4: spis plików inny niż uzgodniony")
        if z.testzip() is not None:
            raise ValueError("Paczka trenera V4: błąd CRC")
        pliki: dict[str, bytes] = {"characters/trener/" + MODEL_V4: z.read("Model/" + MODEL_V4)}
        for t, (w, h) in TEKSTURY.items():
            b = z.read("Model/tekstury/" + t)
            if b[:8] != PNG or struct.unpack(">II", b[16:24]) != (w, h):
                raise ValueError(t + ": nie PNG " + str((w, h)))
            pliki["characters/trener/tekstury/" + t] = b
        for k in KLIPY:
            pliki["animations/trener/" + k + ".fbx"] = z.read("Animacje/" + k + ".fbx")
    # Właściciel 18.12: trener ma ten sam spoczynek Rokoko co cała dziesiątka (Regular_Medium, BA-0087).
    # Dawca Humanoid jak pozostałe klipy trenera; plik i suma te same co CAMP_REST w camp_motion.py.
    rokoko = ROOT / "unity-tools/oboz/animacje/rokoko/Rokoko_Regular_Medium_idle.fbx"
    if rokoko.is_file() and sha_pliku(rokoko) == ROKOKO_SHA256:
        pliki["animations/trener/" + IDLE_ROKOKO + ".fbx"] = rokoko.read_bytes()
    else:   # trener zostaje na dotychczasowym Idle V4 (BraxObozTrenerBudowa sprawdza obecność pliku)
        print("BRAXHORN_OBOZ_TRENER_ROKOKO brak pliku albo inna suma — Idle V4 bez zmian")
    for kat in ("characters/trener", "characters/trener/tekstury", "animations/trener"):
        (cel / kat).mkdir(parents=True, exist_ok=True)
        meta(cel / kat, kat, katalog=True)
    for wzgl, bajty in pliki.items():
        (cel / wzgl).write_bytes(bajty)
        meta(cel / wzgl, wzgl)
    raport = {"paczka": NAME_V4, "sha256": SHA256_V4, "pliki": len(pliki), "klipy": len(KLIPY), "mimika": ["MouthOpen_V4", "Blink_V4"],
              "bajty": sum(len(b) for b in pliki.values())}
    print("BRAXHORN_OBOZ_TRENER_ZAINSTALOWANY " + json.dumps(raport, ensure_ascii=False))
    return raport


def sha_pliku(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for kawalek in iter(lambda: f.read(1024 * 1024), b""):
            h.update(kawalek)
    return h.hexdigest()


def tekstury_z_fbx(dane: bytes) -> dict[str, bytes]:
    """PNG-i wbudowane w binarny FBX (bloki surowych bajtów): każdy opisany nazwą pliku tuż przed blokiem."""
    wynik: dict[str, bytes] = {}
    p = dane.find(PNG)
    while p >= 0:
        koniec = dane.find(b"IEND", p)
        if koniec < 0:
            raise ValueError("Ucięty PNG w FBX trenera")
        koniec += 8
        przed = dane[max(0, p - 700):p]
        nazwa = max(TEKSTURY, key=lambda n: przed.rfind(n.encode()))
        if przed.rfind(nazwa.encode()) >= 0 and nazwa not in wynik:
            w, h = struct.unpack(">II", dane[p + 16:p + 24])
            if (w, h) != TEKSTURY[nazwa]:
                raise ValueError(f"{nazwa}: {w}x{h}, oczekiwano {TEKSTURY[nazwa]}")
            wynik[nazwa] = dane[p:koniec]
        p = dane.find(PNG, koniec)
    brak = sorted(set(TEKSTURY) - set(wynik))
    if brak:
        raise ValueError("Brak tekstur w FBX trenera: " + ", ".join(brak))
    return wynik


def meta(sciezka: Path, wzgledna: str, katalog: bool = False) -> None:
    guid = hashlib.md5(("braxhorn-oboz-trener:" + wzgledna).encode()).hexdigest()
    tresc = "fileFormatVersion: 2\nguid: " + guid + "\n"
    if katalog:
        tresc += "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
    Path(str(sciezka) + ".meta").write_text(tresc, encoding="utf-8")


def zainstaluj(paczka: Path, cel: Path = TARGET) -> dict:
    if not paczka.is_file() or paczka.stat().st_size != BYTES or sha_pliku(paczka) != SHA256:
        raise ValueError("Paczka trenera: inny rozmiar albo SHA-256 niż plik właściciela z 2.12.2026")
    with zipfile.ZipFile(paczka) as z:
        nazwy = z.namelist()
        if len(nazwy) != len(set(nazwy)) or set(nazwy) != spis():
            raise ValueError("Paczka trenera: spis plików inny niż uzgodniony")
        if z.testzip() is not None:
            raise ValueError("Paczka trenera: błąd CRC")
        model = z.read("Model/" + MODEL)
        klipy = {k: z.read("Animacje/" + k + ".fbx") for k in KLIPY}
    tekstury = tekstury_z_fbx(model)
    pliki: dict[str, bytes] = {"characters/trener/" + MODEL: model}
    pliki.update({"characters/trener/tekstury/" + n: b for n, b in tekstury.items()})
    pliki.update({"animations/trener/" + k + ".fbx": b for k, b in klipy.items()})
    for kat in ("characters/trener", "characters/trener/tekstury", "animations/trener"):
        (cel / kat).mkdir(parents=True, exist_ok=True)
        meta(cel / kat, kat, katalog=True)
    for wzgl, bajty in pliki.items():
        (cel / wzgl).write_bytes(bajty)
        meta(cel / wzgl, wzgl)
    raport = {"paczka": NAME, "sha256": SHA256, "pliki": len(pliki), "klipy": len(klipy), "tekstury": sorted(tekstury),
              "bajty": sum(len(b) for b in pliki.values())}
    print("BRAXHORN_OBOZ_TRENER_ZAINSTALOWANY " + json.dumps(raport, ensure_ascii=False))
    return raport


def zasob(repo: str) -> tuple[dict, str, str] | None:
    wydania = {}
    for ident, tag in WYDANIA:
        proc = subprocess.run(["gh", "api", f"repos/{repo}/releases/{ident}"], capture_output=True, text=True, check=True)
        wydanie = json.loads(proc.stdout)
        if not wydanie.get("draft") or wydanie.get("tag_name") != tag:
            raise ValueError("Wydanie " + tag + " nie jest prywatnym szkicem — nie pobieram")
        wydania[tag] = wydanie
    for nazwa, rozmiar in ((NAME_V4, BYTES_V4), (NAME, BYTES)):
        for _, tag in WYDANIA:
            a = next((a for a in wydania[tag].get("assets", []) if a.get("name") == nazwa and a.get("size") == rozmiar), None)
            if a:
                return a, tag, nazwa
    return None


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("command", choices=("preflight", "restore", "lokalnie"))
    ap.add_argument("zip", nargs="?")
    ap.add_argument("--repo", default="wawerpatryk89-sketch/braxhorn-city")
    ap.add_argument("--target", type=Path, default=TARGET)
    a = ap.parse_args()
    try:
        if a.command == "lokalnie":
            plik = Path(a.zip)
            (zainstaluj_v4 if plik.name == NAME_V4 else zainstaluj)(plik, a.target)
            return 0
        if KOPIA_V4.is_file():
            if KOPIA_V4.stat().st_size != BYTES_V4 or hashlib.sha256(KOPIA_V4.read_bytes()).hexdigest() != SHA256_V4:
                raise ValueError("kopia paczki trenera w repozytorium ma inny rozmiar lub SHA-256")
            if a.command == "preflight":
                print("BRAXHORN_OBOZ_TRENER_PREFLIGHT=PASS zrodlo=repozytorium paczka=" + NAME_V4)
                return 0
            print("BRAXHORN_OBOZ_TRENER zrodlo=repozytorium (zgoda właściciela 2.12) paczka=" + NAME_V4)
            zainstaluj_v4(KOPIA_V4, a.target)
            return 0
        z = zasob(a.repo)
        if z is None or z[2] != NAME_V4:
            raise ValueError("BRAXHORN_OBOZ_TRENER_BRAK wymaganej paczki " + NAME_V4)
        z, tag, nazwa = z
        if a.command == "preflight":
            print("BRAXHORN_OBOZ_TRENER_PREFLIGHT=PASS private_draft=True paczka=" + nazwa)
            return 0
        with tempfile.TemporaryDirectory(prefix="brx-trener-") as tmp:
            subprocess.run(["gh", "release", "download", tag, "--repo", a.repo, "--pattern", nazwa, "--dir", tmp], check=True)
            (zainstaluj_v4 if nazwa == NAME_V4 else zainstaluj)(Path(tmp) / nazwa, a.target)
        return 0
    except (OSError, ValueError, KeyError, zipfile.BadZipFile, subprocess.CalledProcessError, json.JSONDecodeError) as e:
        print("::error::BRAXHORN_OBOZ_TRENER " + str(e), file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
