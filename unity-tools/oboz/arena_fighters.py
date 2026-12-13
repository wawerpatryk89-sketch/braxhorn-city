#!/usr/bin/env python3
"""OBÓZ — źródła zawodników z katalogu Postacie/liga/BraxhornArena.
Oryginalny eksport v271. Oddzielna nazwa zaszyfrowanej kopii chroni
wcześniejszą paczkę dwóch zawodników. Źródła pozostają prywatne.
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
ASSET = "oboz-arena-liga-v271.tar.gz.enc"
OPENSSL = ["openssl", "enc", "-aes-256-cbc", "-pbkdf2", "-iter", "200000", "-md", "sha256"]
ARENA_FIGHTERS = {"BRAX": 194, "NYXA": 171, "VEXA": 161, "KROV": 161, "BEAR": 203, "NINA": 160, "DANNY": 161, "DEMON": 160}
# Ten real league participants. BOSS and ZOMBIE are Arena staff, never camp fighters.
FIGHTERS = {**{key:value for key,value in ARENA_FIGHTERS.items() if key != "DEMON"},
            "BOKSER": 57, "PITBULL": 47, "DEMON": 160}
FILES = ["fighter.json", "model.bytes", "material.json",
         "color.png", "normal.png", "metallicSmoothness.png"]
PINNED = {
    "DEMON/fighter.json": "2d0f313529a287d600454772215dfd1fc715fe98991fd15a97727773b71ed903",
    "DEMON/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
    "DEMON/color.png": "7e99cdb7e7226c07b1a0bc1ecbde71702ba2c2bd493eaed6cfaa702fea55914f",
    "DEMON/normal.png": "68fb792236b5f26733925d17fd397b3c6e780df68ae0e7f6c25df249ce650a31",
    "DEMON/metallicSmoothness.png": "16799dc2be6e19d8a720eb1f89aba1cea63732daa93d3c1f5aab1eba00ddc16b",
    "BRAX/fighter.json": "b5195e1bc263f1d32978be0d050cf43d4b86bf56473bac9314dfa378b4e40bde",
    "BRAX/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
    "BRAX/color.png": "7f1d2022105179478aa21fda8559c72cda7211927fb978a31dcd60b954ff412c",
    "BRAX/normal.png": "5f6fc8e86806b80a70f0ae4176432305cd632cda39c482a45df9d46ddeada052",
    "BRAX/metallicSmoothness.png": "e09b3fe7a07d49f8053b049d16c1d505be7187d10f3674e8955f43b867776cbe",
    "NYXA/fighter.json": "173aceee69ae3a34753ea2fa6493e12fb4892c591525ac893914b920a501c142",
    "NYXA/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
    "NYXA/color.png": "af07926459186a7961e44496e3378a1fdb795de37c9933a7704b89f3d232e512",
    "NYXA/normal.png": "441edd2538270a134a4bc739c9874ae7fb3be82b80c20af8dc183120ecafe8d3",
    "NYXA/metallicSmoothness.png": "d9dd9c0a3031a4092f27c22599daf0bd09e28dea1384c34cff3ccc41aa885e36",
    "VEXA/fighter.json": "04176edc6562e1682d04f72efd87958ae11390cca875eb83112e6dfd0249c814",
    "VEXA/color.png": "d6bf46449525785f92bf60e63c220ebc6b1bd95b22282c8b19b73d36a2fd1ef1",
    "VEXA/normal.png": "d9aa789a97c65db046253bc8540a44d81d5a9d5e17c917bf0be7f83db0d0cc1b",
    "VEXA/metallicSmoothness.png": "49e5038cd63345f28d7aacb20ed2fd1c66d023d2fb927ffda14fc02cb1326900",
    "VEXA/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
    "KROV/fighter.json": "69b8e0e8046882ce71e07c4ed8840de639e2679caf7357609a978f2a1a007509",
    "KROV/color.png": "bf2a4460c2ea479e0dd41b50c993ddbf6334c7302bc12149383c6ed9dde77e55",
    "KROV/normal.png": "05d969944bfc881a5454bef7466cc1ef90f453d3df992b630532abe8ab899992",
    "KROV/metallicSmoothness.png": "5cecf018c10c6811b418566d9b1e2d81cfe6b71ce3560738698f64a6d9b90baf",
    "KROV/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
    "NINA/fighter.json": "e5424bc8b25661cc6a64950a053e465b0317136304db070dcef9d82ff23242a3",
    "NINA/color.png": "e751eaf6c3c4cfbd20f9695e1ae8736cfa552127141ee176fcbd2cdb6dd9a885",
    "NINA/normal.png": "425491df352916861f88a9304c032f9db54c629b2026334b397afdb6f77d7d1f",
    "NINA/metallicSmoothness.png": "63c12de1a302ef9fd79ad202f95f993760857f0aca7daafbac1a0d292558b7f4",
    "NINA/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
    "DANNY/fighter.json": "c658e662595f58ddadbb7f5a642cb0915f5cbe09e2580311bdbc5c20dc17fe56",
    "DANNY/color.png": "d252d45a877e88bcd33ef7e3aec2a697a2c5b5914c0e61562ab05ead1e1389f2",
    "DANNY/normal.png": "fdfd43b540b7947107217e77890c9f3de53e07fe4accdc2d6ca78c3b50a034d0",
    "DANNY/metallicSmoothness.png": "1114885ae6cdb3e8a9c6ad18e20ce7149a66c2df0ac48d808b7260b9493b331d",
    "DANNY/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
    "BEAR/fighter.json": "eea1ab99b49e80cbc408173909b65946bef1b3ffeec99e38637a4891fb8c20ae",
    "BEAR/color.png": "fc472991325e7b65e1a3474132c634c0b48dff8606427cd289f03bc7a4a4e0a1",
    "BEAR/normal.png": "20994540e96a56d87e1c27cb86965e41b09418b7915b58142ea221c7c093b692",
    "BEAR/metallicSmoothness.png": "1c364b378429bddd76d339340e3f1f66a2f41e679c238068c18852df29578f70",
    "BEAR/material.json": "7c910efb8664fbda82333263dd0cd911c665ef0fc0d33c7130b987de1c8f2cbb",
}
MODELS = {
    "DEMON": "f97d23fcae8c8f1c0b05e1488dcbad96c07b64d4679346020b1e83c9e9df2ba1",
    "NYXA": "674d89454da316a86c1bc3ceb9f41a911ad6186c407cd95a4a8f43f6b169eb19",
    "BRAX": "0af6b8ac36321d2130ae0dd1649b335ed2e20e68ce4c4d15387a88c10ae5896a",
    "VEXA": "034a81b496936ffe3a2edf1d52e4a8f36dd4d6cdebae427ea7313ff03798bc24",
    "KROV": "17bf86ca0c4ed6dc7c3f304043b52f3578da55dd3a6103e94822a846e8001bf4",
    "NINA": "b09c5ece33ef985cb927b13d78015ffc390f1b93f76083dac1a3d618eb247301",
    "DANNY": "0a8f03e04aaf06014e846afcce470777b726e7013f533b674c0f3cf0c022a2b5",
    "BEAR": "144653aa7232741464373fc21a75808c075a493b1b23baf36c4f96b2dd1f2cdb",
}


def sha(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        for block in iter(lambda: f.read(1 << 20), b""):
            h.update(block)
    return h.hexdigest()


def wanted(folder: Path, include_boxer: bool = True) -> list[str]:
    """Ścieżki względne (FIGHTER/plik) wymagane w paczce: stałe pliki + akcje z fighter.json."""
    names = []
    for fid, count in (FIGHTERS if include_boxer else ARENA_FIGHTERS).items():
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


def verify(folder: Path, include_boxer: bool = True) -> int:
    import gzip
    import uuid
    # Reproduced original exporter @176c6ed1b215a7994c6e67f6572fc5c87a8c5b74,
    # v271 source-lock SHA3dfb80308061ef7f5cdf63b7bd77abcb9c0ae951539162845751ec09c7c91c98.
    # The exporter generates a new UUID for the empty Stage on every export.
    # Hash every other byte, including all mesh buffers and all bone IDs.
    for fid, expected in MODELS.items():
        raw = gzip.decompress((folder/fid/"model.bytes").read_bytes())
        prefix = b'{"schema":1,"who":"' + fid.encode() + b'","nodes":[{"id":"'
        i = len(prefix)
        if not raw.startswith(prefix) or not raw[i+36:].startswith(b'","name":"Stage","parent":-1,'):
            raise ValueError(fid + ": invalid Stage")
        if uuid.UUID(raw[i:i+36].decode("ascii")).version != 4 or hashlib.sha256(raw[:i]+raw[i+36:]).hexdigest() != expected:
            raise ValueError(fid + ": model differs from Liga source")
    for rel, expected in PINNED.items():
        p = folder / rel
        if not p.is_file() or sha(p) != expected:
            raise ValueError(f"Suma SHA-256 nie zgadza się: {rel}")
    wanted(folder, include_boxer)
    n = 0
    for fid in (FIGHTERS if include_boxer else ARENA_FIGHTERS):
        info = json.loads((folder / fid / "fighter.json").read_text(encoding="utf-8"))
        for a in info["actions"]:
            p = folder / fid / a["file"]
            if not p.is_file() or sha(p) != a["sha256"]:
                raise ValueError(f"{fid}/{a['id']}: suma akcji nie zgadza się")
            n += 1
    if include_boxer:
        import bokser_fighter, pitbull_fighter
        bokser_fighter.verify(folder/"BOKSER")
        pitbull_fighter.verify(folder/"PITBULL")
    return n


def extract(tar_path: Path, stage: Path, prefix: str) -> None:
    """Rozpakuj tylko zwykłe pliki zawodników z listy (z przedrostkiem `prefix` w archiwum), bez dowiązań i '..'."""
    stage.mkdir(parents=True, exist_ok=True)
    with tarfile.open(tar_path, "r:gz") as tar:
        for m in tar:
            name = m.name[2:] if m.name.startswith("./") else m.name
            if not name.startswith(prefix):
                continue
            rel = PurePosixPath(name[len(prefix):])
            if not rel.parts or rel.parts[0] not in ARENA_FIGHTERS or ".." in rel.parts or rel.is_absolute():
                continue
            # Ignore simulation data even in older encrypted backups.
            if len(rel.parts) < 2 or (rel.parts[1] not in FILES and rel.parts[1] != "actions"):
                continue
            if m.isdir():
                continue
            if not m.isfile():
                raise ValueError("Nieoczekiwany typ wpisu w archiwum: " + name)
            dest = stage.joinpath(*rel.parts)
            dest.parent.mkdir(parents=True, exist_ok=True)
            with tar.extractfile(m) as src, dest.open("wb") as out:
                shutil.copyfileobj(src, out)


def prune(stage: Path, include_boxer: bool = True) -> None:
    """Zostaw w etapie tylko pliki potrzebne obozowi (bez metalness/roughness — importer ich nie używa)."""
    keep = {stage.joinpath(*PurePosixPath(r).parts) for r in wanted(stage, include_boxer)}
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
        verify(stage, include_boxer=False)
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
            for rel in sorted(wanted(stage, include_boxer=False)):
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
            for fid in FIGHTERS:
                for legacy in ("config.bytes", "gait-layers.json"):
                    (TARGET / fid / legacy).unlink(missing_ok=True)
            print(f"BRAXHORN_OBOZ_ARENA już przywrócone: {len(FIGHTERS)} zawodników, {n} akcji, sumy OK")
            return
        except Exception:
            # Keep the existing source cache intact until the complete replacement passes.
            pass
    with tempfile.TemporaryDirectory(prefix="brx-arena-") as t:
        tmp = Path(t); stage = tmp / "stage"
        fresh = not from_release(repo, tmp, stage)
        if fresh:
            if stage.exists():
                shutil.rmtree(stage)
            from_artifact(repo, tmp, stage)
        prune(stage, include_boxer=False)
        import bokser_fighter, pitbull_fighter
        bokser_fighter.restore(stage/"BOKSER",repo)
        pitbull_fighter.restore(stage/"PITBULL",repo)
        n = verify(stage)
        TARGET.parent.mkdir(parents=True, exist_ok=True)
        if TARGET.exists():
            shutil.rmtree(TARGET)
        shutil.copytree(stage, TARGET)
        if fresh:
            publish(repo, tmp, stage)
    print(f"BRAXHORN_OBOZ_ARENA przywrócono ligę ({len(FIGHTERS)} zawodników): {n} akcji, sumy SHA-256 OK")


def preflight(repo: str) -> None:
    import bokser_fighter, pitbull_fighter
    bokser_fighter.preflight(repo)
    pitbull_fighter.preflight(repo)
    view = subprocess.run(["gh", "release", "view", RELEASE_TAG, "--repo", repo, "--json", "assets"], capture_output=True, text=True)
    if view.returncode == 0 and any(a.get("name") == ASSET for a in json.loads(view.stdout).get("assets", [])):
        print("BRAXHORN_OBOZ_ARENA preflight: zaszyfrowana kopia w wydaniu — OK")
        return
    art = subprocess.run(["gh", "api", f"repos/{repo}/actions/runs/{RUN_ID}/artifacts", "--jq",
                          f'.artifacts[] | select(.name=="{ARTIFACT}") | .expired'], capture_output=True, text=True)
    if art.returncode == 0 and art.stdout.strip() == "false":
        print("BRAXHORN_OBOZ_ARENA preflight: artefakt Areny dostępny — OK (kopia zapisze się przy restore)")
        return
    print("::error::BRAXHORN_OBOZ_ARENA brak paczki Ligi: ani kopii w " + RELEASE_TAG + ", ani artefaktu " + ARTIFACT)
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
        import camp_security
        camp_security.restore(a.repo)
    else:
        print("BRAXHORN_OBOZ_ARENA weryfikacja lokalna:", verify(a.folder), "akcji")


if __name__ == "__main__":
    main()
