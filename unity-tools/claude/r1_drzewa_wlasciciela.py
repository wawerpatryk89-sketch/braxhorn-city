#!/usr/bin/env python3
"""MIASTO R1 — drzewa właściciela z paczki Asset Store → pliki Unity przed buildem.

8.12.2026, 22:50–23:01 właściciel: „te twoje drzewa to są do wywalenia… Daj tam jakieś inne drzewa, normalne, prawdziwe” /
„Chodziło o drzewa koło tego urzędu”. Park przed Urzędem Miasta (Stary Rynek) dostaje modele 3D z jego paczki z 7.12:
iglaki Forst Conifers [BOTD] i brzozy R3DWorks (BraxR1DrzewaWlasciciela.cs).

Paczka unity-city/Prywatne/braxhorn-assetstore-roslinnosc-01 (licencja Asset Store — w publicznym repo tylko zaszyfrowana):
części part-NNN.cms → openssl cms -decrypt (klucz recipient.pem.enc otwierany sekretem KLUCZ) → tar z dwiema paczkami
.unitypackage. Każda .unitypackage to tar.gz z folderami <guid>/{pathname, asset, asset.meta}; pliki wracają na swoje
ścieżki Assets/… razem z .meta (te same identyfikatory, więc prefaby iglaków trafiają w swoje siatki, materiały i shadery).

Wypakowywane jest tylko to, czego gra potrzebuje (lista jak w Mieście Mistrzów): bez skryptów paczki (drzewa ich nie
potrzebują), bez instalatora, dokumentów, scen pokazowych, zagnieżdżonych paczek URP/HDRP i bez shaderów CTI, które
podmieniają shadery wbudowane Unity. Z paczki R3DWorks tylko drzewa i trzcina (siatki FBX i tekstury) — jej materiały,
shadery i ustawienia są dla URP.

Bez KLUCZA / bez paczki / przy błędzie: build idzie dalej, a w miejscu tych drzew stają modele 3D z biblioteki.
Nie uruchamia Unity, buildu ani workflow. Zależności: Python 3 i openssl.
"""
from fnmatch import fnmatchcase
from pathlib import Path, PurePosixPath
import hashlib
import json
import os
import shutil
import subprocess
import sys
import tarfile
import tempfile

ROOT = Path(__file__).resolve().parents[2]
PACZKA = ROOT / "unity-city" / "Prywatne" / "braxhorn-assetstore-roslinnosc-01"
UNITY = ROOT / "unity-city"
IGLAKI = "drzewa_Forst_Conifers_BOTD.unitypackage"
R3D = "r3d_R3DWorks_Free_Riverside_Plants.unitypackage"

# czego NIE wypakowujemy (wzorce na całą ścieżkę Assets/…)
POMIN_IGLAKI = ("*.cs", "*/Installer/*", "*/Installer", "*.unitypackage", "*.pdf", "*/Demo/*", "*/Demo", "Assets/R3DWorks/*", "Assets/R3DWorks",
                "Assets/TutorialInfo/*", "Assets/TutorialInfo", "*/CTI_Internal-Deferred*", "*/CTI_Camera-DepthNormalTexture*", "*/CTI_Debug.shader",
                "*/Scripts", "*.unity", "*.lighting")
# z R3DWorks bierzemy tylko to (reszta jest dla URP): drzewa i trzcina — FBX, tekstury i ich .meta + foldery nadrzędne
BIERZ_R3D = ("Assets/R3DWorks", "Assets/R3DWorks/Free", "Assets/R3DWorks/Free/URP_RiversidePlants",
             "Assets/R3DWorks/Free/URP_RiversidePlants/Trees", "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx",
             "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/*",
             "Assets/R3DWorks/Free/URP_RiversidePlants/Plants", "Assets/R3DWorks/Free/URP_RiversidePlants/Plants/fbx",
             "Assets/R3DWorks/Free/URP_RiversidePlants/Plants/fbx/CommonReed*")
POMIN_R3D = ("*.cs", "*.mat", "*.stgmat")
# po rozpakowaniu muszą istnieć (BraxR1DrzewaWlasciciela.Katalog / BrzozyKatalog)
WYMAGANE = (
    "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer Tall BOTD.prefab",
    "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer Medium BOTD.prefab",
    "Assets/Forst/Conifers [BOTD]/Render Pipeline Support/BIRP/Prefabs/PF Conifer Small BOTD.prefab",
    "Assets/Forst/CTI Runtime Components/CTI Runtime Components BIRP/Shaders/CTI_LOD_Leaves_301.shader",
    "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/birch_medium_001/birch_medium_001.fbx",
    "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/birch_medium_001/birch_medium_001.fbm/birch_medium_001_Color.png",
    "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/birch_big_002/birch_big_002.fbx",
    "Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/birch_big_002/birch_big_002.fbm/birch_big_002_Color.png",
)
OPENSSL_WARIANTY = [
    ["openssl", "enc", "-d", "-aes-256-cbc", "-pbkdf2", "-iter", "200000", "-md", "sha256"],
    ["openssl", "enc", "-d", "-aes-256-cbc", "-pbkdf2", "-iter", "100000", "-md", "sha256"],
    ["openssl", "enc", "-d", "-aes-256-cbc", "-pbkdf2", "-md", "sha256"],
    ["openssl", "enc", "-d", "-aes-256-cbc", "-md", "sha256"],
]
LOG = "BRAXHORN_R1_DRZEWA"


def sha256(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for blok in iter(lambda: f.read(1 << 20), b""):
            h.update(blok)
    return h.hexdigest()


def pasuje(sciezka, wzorce):
    return any(fnmatchcase(sciezka, w) for w in wzorce)


def bierz(sciezka, pomin=(), tylko=None):
    """Czy plik / folder o ścieżce Assets/… ma trafić do projektu. .meta idzie razem ze swoim plikiem."""
    if tylko is not None and not pasuje(sciezka, tylko):
        return False
    return not pasuje(sciezka, pomin)


def bezpieczna(sciezka):
    """Tylko ścieżki względne pod Assets/, bez '..' i bez znaków sterujących (paczka to dane z zewnątrz)."""
    if not sciezka or sciezka.startswith(("/", "\\")) or "\\" in sciezka or any(ord(c) < 32 for c in sciezka):
        return False
    cz = sciezka.split("/")
    return len(cz) >= 2 and cz[0] == "Assets" and all(c not in ("", ".", "..") for c in cz)


def wypakuj_unitypackage(paczka, cel, pomin=(), tylko=None):
    """Rozpakowuje .unitypackage do cel/Assets/… z plikami .meta. Zwraca (pliki, foldery, pominięte)."""
    cel = Path(cel)
    with tempfile.TemporaryDirectory(dir=os.environ.get("RUNNER_TEMP") or None) as tmp:
        tmp = Path(tmp)
        with tarfile.open(paczka, "r:gz") as t:
            for m in t:
                cz = PurePosixPath(m.name).parts
                cz = [c for c in cz if c != "."]
                # <guid>/pathname | asset | asset.meta — nic innego (podglądy, ścieżki z '..', dowiązania) nie wychodzi z archiwum
                if len(cz) != 2 or not m.isfile() or cz[1] not in ("pathname", "asset", "asset.meta"):
                    continue
                if not all(c in "0123456789abcdef" for c in cz[0]) or len(cz[0]) != 32:
                    continue
                src = t.extractfile(m)
                d = tmp / cz[0]; d.mkdir(exist_ok=True)
                with open(d / cz[1], "wb") as f:
                    shutil.copyfileobj(src, f)
        pliki = foldery = pominiete = 0
        for d in sorted(tmp.iterdir()):
            pn = d / "pathname"
            if not pn.exists():
                continue
            sciezka = pn.read_text(encoding="utf-8", errors="replace").splitlines()[0].strip()
            if not bezpieczna(sciezka) or not bierz(sciezka, pomin, tylko):
                pominiete += 1
                continue
            dst = cel / sciezka
            if (d / "asset").exists():
                dst.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(d / "asset", dst); pliki += 1
            else:
                dst.mkdir(parents=True, exist_ok=True); foldery += 1
            if (d / "asset.meta").exists():
                dst.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(d / "asset.meta", str(dst) + ".meta")
        return pliki, foldery, pominiete


def otworz_paczke(paczka, tmp):
    """Odszyfrowuje i sprawdza paczkę; zwraca folder z plikami .unitypackage albo None."""
    man = json.loads((paczka / "manifest.json").read_text(encoding="utf-8"))
    pem = Path(tmp) / "recipient.pem"
    for wariant in OPENSSL_WARIANTY:
        r = subprocess.run(wariant + ["-in", str(paczka / "recipient.pem.enc"), "-out", str(pem), "-pass", "env:KLUCZ"], capture_output=True)
        if r.returncode == 0 and pem.exists() and b"PRIVATE KEY" in pem.read_bytes()[:64]:
            break
    else:
        print(LOG + " DO POPRAWKI: recipient.pem.enc nie otwiera się KLUCZEM — bez drzew właściciela (zamienniki 3D z biblioteki)")
        return None
    cms = Path(tmp) / "paczka.cms"
    with open(cms, "wb") as out:
        for cz in man["czesci"]:
            p = paczka / cz["name"]
            if not p.exists() or sha256(p) != cz["sha256"]:
                print(LOG + " DO POPRAWKI: zła część " + cz["name"])
                return None
            with open(p, "rb") as f:
                shutil.copyfileobj(f, out)
    tar = Path(tmp) / "paczka.tar"
    r = subprocess.run(["openssl", "cms", "-decrypt", "-binary", "-inform", "DER", "-in", str(cms), "-out", str(tar),
                        "-inkey", str(pem), "-recip", str(paczka / "recipient.crt")], capture_output=True)
    cms.unlink(); pem.unlink()
    if r.returncode != 0:
        print(LOG + " DO POPRAWKI: odszyfrowanie: " + r.stderr.decode(errors="replace")[:200])
        return None
    if sha256(tar) != man["tar_sha256"]:
        print(LOG + " DO POPRAWKI: suma tar nie zgadza się z manifestem")
        return None
    out = Path(tmp) / "zrodla"
    with tarfile.open(tar) as t:
        t.extractall(out, filter="data")
    tar.unlink()
    for nazwa in (IGLAKI, R3D):
        f = out / nazwa
        if not f.exists() or sha256(f) != man["pliki"].get(nazwa):
            print(LOG + " DO POPRAWKI: zły plik " + nazwa)
            return None
    return out


def zainstaluj(zrodla, cel=UNITY):
    """zrodla — folder z dwiema paczkami .unitypackage; cel — folder projektu Unity (ten z Assets/)."""
    a = wypakuj_unitypackage(Path(zrodla) / IGLAKI, cel, pomin=POMIN_IGLAKI)
    b = wypakuj_unitypackage(Path(zrodla) / R3D, cel, pomin=POMIN_R3D, tylko=BIERZ_R3D)
    brak = [w for w in WYMAGANE if not (Path(cel) / w).exists()]
    mb = sum(p.stat().st_size for d in ("Assets/Forst", "Assets/R3DWorks") for p in (Path(cel) / d).rglob("*") if p.is_file()) / 1048576
    print(f"{LOG} iglaki: {a[0]} plików, {a[1]} folderów (pominięte {a[2]}); brzozy i trzcina: {b[0]} plików, {b[1]} folderów (pominięte {b[2]}); razem {mb:.0f} MB"
          + (" DO POPRAWKI: brak " + "; ".join(brak) if brak else " — komplet"))
    return not brak


def main():
    if not os.environ.get("KLUCZ", "").strip():
        print(LOG + " brak KLUCZA — bez drzew właściciela (w ich miejscu modele 3D z biblioteki)")
        return 0
    if not (PACZKA / "manifest.json").exists() or not (PACZKA / "recipient.pem.enc").exists():
        print(LOG + " brak paczki " + PACZKA.name + " — bez drzew właściciela")
        return 0
    try:
        with tempfile.TemporaryDirectory(dir=os.environ.get("RUNNER_TEMP") or None) as tmp:
            zrodla = otworz_paczke(PACZKA, tmp)
            if zrodla is None:
                return 0
            if not zainstaluj(zrodla):
                print(LOG + " DO POPRAWKI: paczka niepełna — drzewa, których brakuje, zastąpi model 3D z biblioteki")
    except Exception as e:   # build idzie dalej bez tych drzew
        print(f"{LOG} DO POPRAWKI: {type(e).__name__}: {e}")
        for d in ("Assets/Forst", "Assets/R3DWorks"):
            shutil.rmtree(UNITY / d, ignore_errors=True)
            try: (UNITY / (d + ".meta")).unlink()
            except OSError: pass
    return 0


if __name__ == "__main__":
    sys.exit(main())
