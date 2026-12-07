#!/usr/bin/env python3
"""MIASTO MISTRZÓW — oryginalny model siłowni właściciela (bieżnia i rowerek z Obozu) do sal bokserskich.

Właściciel 7.12 22:13: „Weź tam w obozie jest bieżnia i rowerek tam jeszcze wstaw. Tylko ... ta bieżnia ma funkcjonować,
normalnie tablica się wyświetlać, wszystko.”

Bieżnia i rowerek Obozu to części „treadmill” i „exercise_bike” oryginalnego gym_environment.fbx właściciela. Plik NIE jest
w repozytorium (repo publiczne): leży w prywatnym szkicu wydania GitHub Obozu (ten sam plik, ten sam rozmiar i SHA-256 co w
unity-tools/oboz/owner_extra_assets.py na gałęzi Obozu). Ten skrypt pobiera go w CI (gh, GH_TOKEN z contents: write),
sprawdza rozmiar i sumy i wypakowuje TYLKO model siłowni i jego atlas do ignorowanego katalogu
unity-city/Assets/Source/Mistrzowie/SilowniaWlasciciela/. Niczego nie zmienia w Obozie i niczego nie zapisuje do Gita.

    python3 silownia_wlasciciela.py                # pobranie (CI)
    python3 silownia_wlasciciela.py --local X.zip  # z pliku (sprawdzenie bez sieci)

Błąd = kod 1: build idzie dalej bez bieżni i rowerka (DO POPRAWKI SPRZET_OBOZU w logu Unity), bez zamienników.
"""
import argparse
import hashlib
import io
import json
import os
import pathlib
import subprocess
import sys
import zipfile

RELEASE_ID = 435486352
TAG = "oboz-owner-remodel-20261105"
NAME = "oboz_silownia_opony.zip"
BYTES = 7298373
SHA256 = "8fee0543521a8ae6043a0c4179e26f2bcd69f1cd778904e2d7b177f7cb22661f"
FBX_SHA256 = "e28306bd6ffbb1f59b72fe9b1a659f912dfd2ec2ba9c34d36057f1a6d5b046ec"      # BraxObozGymEquipment.SourceSha256
POTRZEBNE = {"OwnerExtras/Gym/gym_environment.fbx": "gym_environment.fbx", "OwnerExtras/Gym/gym_environment.png": "gym_environment.png"}
TARGET = pathlib.Path(__file__).resolve().parents[2] / "unity-city" / "Assets" / "Source" / "Mistrzowie" / "SilowniaWlasciciela"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def aktualne(target=TARGET):
    fbx = target / "gym_environment.fbx"
    return fbx.is_file() and (target / "gym_environment.png").is_file() and sha(fbx.read_bytes()) == FBX_SHA256


def pobierz(repo):
    if not repo or "/" not in repo:
        raise ValueError("brak GITHUB_REPOSITORY (owner/name)")
    wyd = json.loads(subprocess.run(["gh", "api", f"repos/{repo}/releases/{RELEASE_ID}"], text=True, capture_output=True, check=True).stdout)
    if wyd.get("id") != RELEASE_ID or wyd.get("tag_name") != TAG:
        raise ValueError("to nie jest wydanie z modelami właściciela")
    pliki = [a for a in wyd.get("assets", []) if a.get("name") == NAME]
    if len(pliki) != 1 or pliki[0].get("size") != BYTES:
        raise ValueError("w wydaniu brak " + NAME + " o oczekiwanym rozmiarze")
    return subprocess.run(["gh", "api", "-H", "Accept: application/octet-stream", f"repos/{repo}/releases/assets/{pliki[0]['id']}"],
                          capture_output=True, check=True).stdout


def wypakuj(paczka, target=TARGET):
    if len(paczka) != BYTES or sha(paczka) != SHA256:
        raise ValueError("paczka siłowni: zły rozmiar albo SHA-256 — nie importuję")
    with zipfile.ZipFile(io.BytesIO(paczka)) as z:
        manifest = {e["path"]: e for e in json.loads(z.read("MANIFEST.json"))["entries"]}
        dane = {}
        for nazwa, cel in POTRZEBNE.items():
            raw = z.read(nazwa)                                             # sprawdza CRC
            wpis = manifest.get(nazwa)
            if not wpis or len(raw) != wpis["bytes"] or sha(raw) != wpis["sha256"]:
                raise ValueError("plik różni się od oryginału właściciela: " + nazwa)
            dane[cel] = raw
    if sha(dane["gym_environment.fbx"]) != FBX_SHA256:
        raise ValueError("gym_environment.fbx nie jest zmierzonym oryginałem (SHA-256)")
    target.mkdir(parents=True, exist_ok=True)
    for cel, raw in dane.items():
        (target / cel).write_bytes(raw)
    return {cel: len(raw) for cel, raw in dane.items()}


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--local", type=pathlib.Path)
    ap.add_argument("--repo", default=os.environ.get("GITHUB_REPOSITORY", ""))
    args = ap.parse_args()
    try:
        if aktualne():
            print("BRAX_MISTRZOWIE_SILOWNIA aktualna " + str(TARGET))
            return 0
        info = wypakuj(args.local.read_bytes() if args.local else pobierz(args.repo))
        print("BRAX_MISTRZOWIE_SILOWNIA " + json.dumps(info) + " oryginały bez zmian")
        return 0
    except subprocess.CalledProcessError as e:
        err = e.stderr.decode("utf-8", "replace") if isinstance(e.stderr, bytes) else (e.stderr or "")
        print("BRAX_MISTRZOWIE_SILOWNIA BRAK: gh " + str(e.returncode) + " " + err[:300], file=sys.stderr)
    except Exception as e:  # noqa: BLE001
        print("BRAX_MISTRZOWIE_SILOWNIA BRAK: " + repr(e), file=sys.stderr)
    return 1


if __name__ == "__main__":
    sys.exit(main())
