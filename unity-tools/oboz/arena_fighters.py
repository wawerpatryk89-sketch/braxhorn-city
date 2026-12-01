#!/usr/bin/env python3
"""OBÓZ — Brax i Nyxa z gry Arena (eksport v271) dla sceny obozu (właściciel 1.12.2026: „Brax z areny a jego
ciosami wszystkimi”, przeciwniczka do treningu i sparingów: Nyxa).

Źródło: artefakt CI Areny `arena-native-assets-46546478265` (ten sam eksport, z którego buduje się APK Areny;
kod braxhorn-arena bb39e2e9). Z niego bierzemy TYLKO katalogi BRAX i NYXA (model, PBR, konfiguracja walki, akcje).
Artefakt Actions wygasa (31.12.2026), więc przy pierwszym przywróceniu w CI zapisujemy zaszyfrowaną kopię
(KLUCZ, ten sam co inne prywatne zasoby obozu) w istniejącym DRAFT wydaniu obozu; kolejne buildy biorą ją stamtąd.
Nic nie trafia do gita ani publicznie. Każdy plik sprawdzany sumą SHA-256 (przypięte niżej + sumy akcji z fighter.json).

  python3 unity-tools/oboz/arena_fighters.py preflight   # czy paczka jest dostępna (bez pobierania)
  python3 unity-tools/oboz/arena_fighters.py restore     # → unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData
"""
from __future__ import annotations

import argparse
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import shutil
import subprocess
import sys
import tarfile
import tempfile

ROOT = Path(__file__).resolve().parents[2]
TARGET = ROOT / "unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData"
RUN_ID = 46546478265
ARTIFACT = "arena-native-assets-46546478265"
TARBALL = "arena-native-assets.tar.gz"
TARBALL_SHA256 = "dbd956f4e4de9d5b50980c2e0988f80e0fe8157da2f041f000ae1608f61b629c"
RELEASE_TAG = "oboz-review-latest"
ASSET = "oboz-arena-postacie-v271.tar.gz.enc"
OPENSSL = ["openssl", "enc", "-aes-256-cbc", "-pbkdf2", "-iter", "200000", "-md", "sha256"]
FIGHTERS = {"BRAX": 194, "NYXA": 171}
FILES = ["fighter.json", "model.bytes", "config.bytes", "gait-layers.json", "material.json",
         "color.png", "normal.png", "metallicSmoothness.png"]
PINNED = {
    "BRAX/fighter.json": "b5195e1bc263f1d32978be0d050cf43d4b86bf56473bac9314dfa378b4e40bde",
    "BRAX/model.bytes": "ab1ceb48d7a07b6b8d650e7e84a0d49c968eb3c653d147d5a8e389ecf7524b53",
    "BRAX/config.bytes": "e29e7a14a6ece982eb2a6b6ddb576176df9e6654602c65b82429218c42ad403a",
    "BRAX/gait-layers.json": "446ec361ec1ce34943b42b9cd8b7d86d183f9788f18a476d88166303e77b4959",
    "BRAX/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
    "BRAX/color.png": "7f1d2022105179478aa21fda8559c72cda7211927fb978a31dcd60b954ff412c",
    "BRAX/normal.png": "5f6fc8e86806b80a70f0ae4176432305cd632cda39c482a45df9d46ddeada052",
    "BRAX/metallicSmoothness.png": "e09b3fe7a07d49f8053b049d16c1d505be7187d10f3674e8955f43b867776cbe",
    "NYXA/fighter.json": "173aceee69ae3a34753ea2fa6493e12fb4892c591525ac893914b920a501c142",
    "NYXA/model.bytes": "7444361df644ad62fb6df8c7736bc802cf77aac15af5292f683fd3dc1f2f402a",
    "NYXA/config.bytes": "0451387c9b1995076e1b1762741929a51a38c386ba4f55b95e745a7add94a0ea",
    "NYXA/gait-layers.json": "b0b9d9252c628cb7da5337c4785a20d85ba14910f1bc59d68cc84a2ed2ccc12d",
    "NYXA/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
    "NYXA/color.png": "af07926459186a7961e44496e3378a1fdb795de37c9933a7704b89f3d232e512",
    "NYXA/normal.png": "441edd2538270a134a4bc739c9874ae7fb3be82b80c20af8dc183120ecafe8d3",
    "NYXA/metallicSmoothness.png": "d9dd9c0a3031a4092f27c22599daf0bd09e28dea1384c34cff3ccc41aa885e36",
}


def sha(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def wanted(folder: Path) -> list[str]:
    """Ścieżki względne (FIGHTER/plik) wymagane w paczce: stałe pliki + akcje z fighter.json."""
    names = []
    for fid, count in FIGHTERS.items():
        names += [f"{fid}/{n}" for n in FILES]
        info = json.loads((folder / fid / "fighter.json").read_text(encoding="utf-8"))
        if info.get("id") != fid or info.get("complete") is not True or len(info.get("actions", [])) != count:
            raise ValueError(f"{fid}: niepełna paczka akcji")
        for a in info["actions"]:
            rel = PurePosixPath(a["file"])
            if rel.is_absolute() or ".." in rel.parts or rel.parts[0] != "actions":
                raise ValueError(f"{fid}: niebezpieczna ścieżka akcji {a['file']}")
            names.append(f"{fid}/{rel}")
    return names


def verify(folder: Path) -> int:
    for rel, expected in PINNED.items():
        p = folder / rel
        if not p.is_file() or sha(p) != expected:
            raise ValueError(f"Suma SHA-256 nie zgadza się: {rel}")
    n = 0
    for fid in FIGHTERS:
        info = json.loads((folder / fid / "fighter.json").read_text(encoding="utf-8"))
        for a in info["actions"]:
            p = folder / fid / a["file"]
            if not p.is_file() or sha(p) != a["sha256"]:
                raise ValueError(f"{fid}/{a['id']}: suma akcji nie zgadza się")
            n += 1
    return n


def extract(tar_path: Path, stage: Path, prefix: str) -> None:
    """Rozpakuj tylko zwykłe pliki BRAX/ i NYXA/ (z przedrostkiem `prefix` w archiwum), bez dowiązań i '..'."""
    stage.mkdir(parents=True, exist_ok=True)
    with tarfile.open(tar_path, "r:gz") as tar:
        for m in tar:
            name = m.name[2:] if m.name.startswith("./") else m.name
            if not name.startswith(prefix):
                continue
            rel = PurePosixPath(name[len(prefix):])
            if not rel.parts or rel.parts[0] not in FIGHTERS or ".." in rel.parts or rel.is_absolute():
                continue
            if m.isdir():
                continue
            if not m.isfile():
                raise ValueError("Nieoczekiwany typ wpisu w archiwum: " + name)
            dest = stage.joinpath(*rel.parts)
            dest.parent.mkdir(parents=True, exist_ok=True)
            with tar.extractfile(m) as src, dest.open("wb") as out:
                shutil.copyfileobj(src, out)


def prune(stage: Path) -> None:
    """Zostaw w etapie tylko pliki potrzebne obozowi (bez metalness/roughness — importer ich nie używa)."""
    keep = {stage.joinpath(*PurePosixPath(r).parts) for r in wanted(stage)}
    for p in sorted(stage.rglob("*"), reverse=True):
        if p.is_file() and p not in keep:
            p.unlink()
        elif p.is_dir() and not any(p.iterdir()):
            p.rmdir()


def from_release(repo: str, tmp: Path, stage: Path) -> bool:
    if not os.environ.get("KLUCZ"):
        return False
    r = subprocess.run(["gh", "release", "download", RELEASE_TAG, "--repo", repo, "--pattern", ASSET, "--dir", str(tmp)],
                       capture_output=True, text=True)
    if r.returncode != 0 or not (tmp / ASSET).is_file():
        print("BRAXHORN_OBOZ_ARENA kopia w wydaniu: brak (" + (r.stderr.strip().splitlines() or ["-"])[-1] + ")")
        return False
    try:
        plain = tmp / "arena-postacie.tar.gz"
        subprocess.run(OPENSSL + ["-d", "-in", str(tmp / ASSET), "-out", str(plain), "-pass", "env:KLUCZ"], check=True)
        extract(plain, stage, "")
        verify(stage)
    except Exception as e:  # noqa: BLE001 — uszkodzona kopia: wracamy do artefaktu Areny
        print("::warning::BRAXHORN_OBOZ_ARENA kopia w wydaniu nieczytelna: " + str(e))
        return False
    print("BRAXHORN_OBOZ_ARENA źródło: zaszyfrowana kopia z wydania " + RELEASE_TAG)
    return True


def from_artifact(repo: str, tmp: Path, stage: Path) -> None:
    art = tmp / "artifact"
    subprocess.run(["gh", "run", "download", str(RUN_ID), "--repo", repo, "--name", ARTIFACT, "--dir", str(art)], check=True)
    tarball = art / TARBALL
    if not tarball.is_file() or sha(tarball) != TARBALL_SHA256:
        raise ValueError("Artefakt Areny ma inną sumę niż zatwierdzony eksport v271")
    extract(tarball, stage, "SourceData/")
    print("BRAXHORN_OBOZ_ARENA źródło: artefakt Areny " + ARTIFACT)


def publish(repo: str, tmp: Path, stage: Path) -> None:
    """Zaszyfrowana kopia do DRAFT wydania obozu (artefakt Actions wygasa). Błąd = ostrzeżenie, nie przerywa buildu."""
    if not os.environ.get("KLUCZ"):
        print("::warning::BRAXHORN_OBOZ_ARENA brak KLUCZ — kopia postaci nie zapisana w wydaniu")
        return
    try:
        view = json.loads(subprocess.run(["gh", "release", "view", RELEASE_TAG, "--repo", repo, "--json", "isDraft,assets"],
                                         check=True, capture_output=True, text=True).stdout)
        if not view.get("isDraft") or any(a.get("name") == ASSET for a in view.get("assets", [])):
            return
        plain = tmp / "pack.tar.gz"
        with tarfile.open(plain, "w:gz", compresslevel=6) as tar:
            for rel in sorted(wanted(stage)):
                tar.add(stage / rel, arcname=rel, recursive=False)
        enc = tmp / ASSET
        subprocess.run(OPENSSL + ["-salt", "-in", str(plain), "-out", str(enc), "-pass", "env:KLUCZ"], check=True)
        subprocess.run(["gh", "release", "upload", RELEASE_TAG, str(enc), "--repo", repo], check=True)
        print("BRAXHORN_OBOZ_ARENA zapisano zaszyfrowaną kopię postaci w " + RELEASE_TAG)
    except Exception as e:  # noqa: BLE001 — kopia zapasowa nie może zatrzymać buildu
        print("::warning::BRAXHORN_OBOZ_ARENA kopia w wydaniu nieudana: " + str(e))


def restore(repo: str) -> None:
    if TARGET.is_dir():
        try:
            n = verify(TARGET)
            print(f"BRAXHORN_OBOZ_ARENA już przywrócone: BRAX + NYXA, {n} akcji, sumy OK")
            return
        except Exception:
            shutil.rmtree(TARGET)
    with tempfile.TemporaryDirectory(prefix="brx-arena-") as t:
        tmp = Path(t); stage = tmp / "stage"
        fresh = not from_release(repo, tmp, stage)
        if fresh:
            if stage.exists():
                shutil.rmtree(stage)
            from_artifact(repo, tmp, stage)
        prune(stage)
        n = verify(stage)
        TARGET.parent.mkdir(parents=True, exist_ok=True)
        shutil.copytree(stage, TARGET)
        if fresh:
            publish(repo, tmp, stage)
    print(f"BRAXHORN_OBOZ_ARENA przywrócono BRAX ({FIGHTERS['BRAX']}) i NYXA ({FIGHTERS['NYXA']}): {n} akcji, sumy SHA-256 OK")


def preflight(repo: str) -> None:
    view = subprocess.run(["gh", "release", "view", RELEASE_TAG, "--repo", repo, "--json", "assets"], capture_output=True, text=True)
    if view.returncode == 0 and any(a.get("name") == ASSET for a in json.loads(view.stdout).get("assets", [])):
        print("BRAXHORN_OBOZ_ARENA preflight: zaszyfrowana kopia w wydaniu — OK")
        return
    art = subprocess.run(["gh", "api", f"repos/{repo}/actions/runs/{RUN_ID}/artifacts", "--jq",
                          f'.artifacts[] | select(.name=="{ARTIFACT}") | .expired'], capture_output=True, text=True)
    if art.returncode == 0 and art.stdout.strip() == "false":
        print("BRAXHORN_OBOZ_ARENA preflight: artefakt Areny dostępny — OK (kopia zapisze się przy restore)")
        return
    print("::error::BRAXHORN_OBOZ_ARENA brak paczki Braxa i Nyxy: ani kopii w " + RELEASE_TAG + ", ani artefaktu " + ARTIFACT)
    sys.exit(1)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=["preflight", "restore", "verify"])
    parser.add_argument("--repo", default=os.environ.get("GITHUB_REPOSITORY", "wawerpatryk89-sketch/braxhorn-city"))
    parser.add_argument("--folder", type=Path, default=TARGET)
    a = parser.parse_args()
    if a.mode == "preflight":
        preflight(a.repo)
    elif a.mode == "restore":
        restore(a.repo)
    else:
        print("BRAXHORN_OBOZ_ARENA weryfikacja lokalna:", verify(a.folder), "akcji")


if __name__ == "__main__":
    main()
