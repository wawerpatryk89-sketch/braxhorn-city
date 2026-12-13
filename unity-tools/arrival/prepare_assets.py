#!/usr/bin/env python3
"""Stage the original arrival cast only. Read remote assets; never publish or build an APK.

The league archive is monolithic: downloading it is unavoidable, but only the 48
model/material/texture/identity files enter Unity. The original 1,332 combat clips
are neither extracted nor imported. Private bytes remain in ignored source paths.
"""
from __future__ import annotations

import argparse
import gzip
import hashlib
import importlib.util
import json
import os
from pathlib import Path, PurePosixPath
import shutil
import subprocess
import tarfile
import urllib.request
import uuid
from zipfile import ZipFile

TRAINER_SHA = "85a399f9edbec96f03d86973035314522337673b7670259a29133d17dd6bbc87"
ROCKET_COMMIT = "0943055db6ec570bcef9f2c8b41c9e5467c808f9"
TRAINER_CLIPS = {
    "CAMP_REST": "TrainerCamp_Idle_fb2ab37c561a.fbx",
    "CAMP_WALK": "TrainerCamp_Walk_a87c79f90322.fbx",
    "ARRIVAL_SEATED": "TrainerCamp_SeatedIdle_ca846248da90.fbx",
    "ARRIVAL_RISE": "TrainerCamp_RiseFromSeat_1d337c91ba86.fbx",
    "TRAINER_WAVE": "TrainerCamp_Wave_a461701d1ac0.fbx",
}


def sha(path):
    h = hashlib.sha256()
    with Path(path).open("rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def module(path, name):
    spec = importlib.util.spec_from_file_location(name, path)
    result = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(result)
    return result


def verify_models(folder, arena):
    """Use the exact approved source hashes, including Stage UUID exclusion."""
    for fid, expected in arena.MODELS.items():
        raw = gzip.decompress((folder / fid / "model.bytes").read_bytes())
        prefix = b'{"schema":1,"who":"' + fid.encode() + b'","nodes":[{"id":"'
        i = len(prefix)
        if not raw.startswith(prefix) or not raw[i + 36:].startswith(b'","name":"Stage","parent":-1,'):
            raise ValueError(fid + ": invalid original Stage")
        if uuid.UUID(raw[i:i + 36].decode("ascii")).version != 4:
            raise ValueError(fid + ": invalid Stage UUID")
        if hashlib.sha256(raw[:i] + raw[i + 36:]).hexdigest() != expected:
            raise ValueError(fid + ": model differs from approved Liga source")
    for rel, expected in arena.PINNED.items():
        if sha(folder / rel) != expected:
            raise ValueError("Original source hash mismatch: " + rel)
    for fid, count in arena.FIGHTERS.items():
        info = json.loads((folder / fid / "fighter.json").read_text())
        if info.get("id") != fid or not info.get("complete") or len(info["actions"]) != count:
            raise ValueError("Original identity manifest mismatch: " + fid)


def extract_models(archive, folder, arena, prefix=""):
    expected = {f"{fid}/{name}" for fid in arena.FIGHTERS for name in arena.FILES}
    found = set()
    with tarfile.open(archive, "r:gz") as tar:
        for member in tar:
            name = member.name.removeprefix("./")
            if not name.startswith(prefix):
                continue
            rel = name[len(prefix):]
            if rel not in expected:
                continue
            p = PurePosixPath(rel)
            if not member.isfile() or p.is_absolute() or ".." in p.parts or rel in found:
                raise ValueError("Unsafe or duplicate league archive member: " + rel)
            out = folder.joinpath(*p.parts)
            out.parent.mkdir(parents=True, exist_ok=True)
            with tar.extractfile(member) as src, out.open("wb") as dst:
                shutil.copyfileobj(src, dst)
            found.add(rel)
    if found != expected:
        raise ValueError("Missing original cast files: " + ", ".join(sorted(expected - found)))
    verify_models(folder, arena)


def league(repo, project, cache, github_repo):
    arena = module(repo / "unity-tools/oboz/arena_fighters.py", "arrival_original_league")
    destination = project / "Assets/ArrivalSource/League"
    try:
        verify_models(destination, arena)
        return {"source": "verified-existing-original-source", "fighters": list(arena.FIGHTERS), "fight_clips_imported": 0}
    except (OSError, ValueError, KeyError):
        pass
    source = repo / "unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData"
    try:
        verify_models(source, arena)
        for fid in arena.FIGHTERS:
            (destination / fid).mkdir(parents=True, exist_ok=True)
            for name in arena.FILES:
                shutil.copy2(source / fid / name, destination / fid / name)
        return {"source": "verified-local-original-source", "fighters": list(arena.FIGHTERS), "fight_clips_imported": 0}
    except (OSError, ValueError, KeyError):
        pass
    work = cache / "league"
    work.mkdir(parents=True, exist_ok=True)
    restored = False
    if os.environ.get("KLUCZ"):
        encrypted = work / arena.ASSET
        if not encrypted.is_file():
            subprocess.run(["gh", "release", "download", arena.RELEASE_TAG, "--repo", github_repo,
                            "--pattern", arena.ASSET, "--dir", str(work)], check=True)
        plain = work / "original-liga.tar.gz"
        subprocess.run(arena.OPENSSL + ["-d", "-in", str(encrypted), "-out", str(plain),
                                        "-pass", "env:KLUCZ"], check=True)
        extract_models(plain, destination, arena)
        restored = True
        origin = "release:" + arena.RELEASE_TAG + "/" + arena.ASSET
    if not restored:
        artifact = work / "artifact"
        tar = artifact / arena.TARBALL
        if not tar.is_file():
            subprocess.run(["gh", "run", "download", str(arena.RUN_ID), "--repo", github_repo,
                            "--name", arena.ARTIFACT, "--dir", str(artifact)], check=True)
        if sha(tar) != arena.TARBALL_SHA256:
            raise ValueError("Pinned Arena artifact tarball hash mismatch")
        extract_models(tar, destination, arena, "SourceData/")
        origin = "actions:" + str(arena.RUN_ID) + "/" + arena.ARTIFACT
    return {"source": origin, "fighters": list(arena.FIGHTERS), "fight_clips_imported": 0}


def trainer(repo, project, cache):
    package = repo / "unity-tools/oboz/trener/BRAXHORN_CAMP_TRENER_MIMIKA_V4.zip"
    if sha(package) != TRAINER_SHA:
        raise ValueError("Original Trainer V4 package hash mismatch")
    dst = project / "Assets/ArrivalSource/Trainer"
    donors = cache / "motion-donors"
    donors.mkdir(parents=True, exist_ok=True)
    paths = {"Model/trener_mimika_v4.fbx": dst / "Model/trener_mimika_v4.fbx"}
    for kind in ("basecolor", "normal", "roughness", "metallic"):
        name = "trainer_character_3d_model_" + kind + ".png"
        paths["Model/tekstury/" + name] = dst / "Textures" / name
    with ZipFile(package) as z:
        for member, out in paths.items():
            out.parent.mkdir(parents=True, exist_ok=True)
            out.write_bytes(z.read(member))
        for name in TRAINER_CLIPS.values():
            data = z.read("Animacje/" + name)
            (donors / name).write_bytes(data)
            # Unity trainer only needs safe Idle and Wave. League motion is baked outside Unity.
            if name in (TRAINER_CLIPS["CAMP_REST"], TRAINER_CLIPS["TRAINER_WAVE"]):
                out = dst / "Animations" / name
                out.parent.mkdir(parents=True, exist_ok=True)
                out.write_bytes(data)
    return {"source": str(package.relative_to(repo)), "sha256": TRAINER_SHA,
            "trainer_clips": ["CAMP_REST", "TRAINER_WAVE"], "league_donors": list(TRAINER_CLIPS)[:4]}


def download(url, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    if not path.is_file():
        temp = path.with_suffix(path.suffix + ".download")
        with urllib.request.urlopen(url, timeout=120) as src, temp.open("wb") as dst:
            shutil.copyfileobj(src, dst)
        temp.replace(path)


def driver(project, cache):
    raw = "https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/" + ROCKET_COMMIT + "/"
    avatar = "Assets/Avatars/Professions/Business_Male_01/"
    mapping = {
        avatar + "Export/Business_Male_01.fbx": "Model/Business_Male_01.fbx",
        "Assets/Animations/all_animations_max_motextr_static/m_sit_table_breathe_01.max.fbx":
            "Animations/m_sit_table_breathe_01.fbx",
        "LICENSE.md": "LICENSE.md",
    }
    for name in ("m005_body_color", "m005_body_normal", "m005_head_color", "m005_head_normal", "m005_opacity_color"):
        mapping[avatar + "Textures/" + name + ".tga"] = "Textures/" + name + ".tga"
    base = project / "Assets/ArrivalSource/Driver"
    hashes = {}
    for src, dest in mapping.items():
        cached = cache / "rocketbox" / dest
        download(raw + src, cached)
        out = base / dest
        out.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(cached, out)
        hashes[dest] = sha(out)
    return {"source": "microsoft/Microsoft-Rocketbox", "commit": ROCKET_COMMIT,
            "model": "Professions/Business_Male_01", "sha256": hashes,
            "role_source": "unity-city/Assets/Editor/Claude/BraxClaudeOsiedleLudzie.cs:RolaKierowcaAutobusu"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=Path.cwd(), help="Local source repository root")
    parser.add_argument("--github-repo", default=os.environ.get("GITHUB_REPOSITORY", "wawerpatryk89-sketch/braxhorn-city"))
    parser.add_argument("--project", type=Path, default=Path("unity-camp-arrival-preview"))
    parser.add_argument("--cache", type=Path, default=Path("/tmp/brax-arrival-cache"))
    parser.add_argument("--blender", required=True, help="Approved Blender 4.5 executable")
    args = parser.parse_args()
    args.repo = args.repo.resolve()
    args.project = args.project.resolve()
    args.cache = args.cache.resolve()
    args.cache.mkdir(parents=True, exist_ok=True)
    result = {"purpose": "isolated-unity-film-preview-no-apk", "original_cast": 8,
              "league": league(args.repo, args.project, args.cache, args.github_repo),
              "trainer": trainer(args.repo, args.project, args.cache),
              "driver": driver(args.project, args.cache), "appearance_approved": False}
    shaders = args.project / "Assets/ArrivalShaders"
    shaders.mkdir(parents=True, exist_ok=True)
    for source in ("Oboz/Arena/Shaders/SourcePBR.shader", "Oboz/ObozCharacter.shader", "Oboz/ObozPostacAreny.shader"):
        shutil.copy2(args.repo / "unity-city/Assets" / source, shaders / Path(source).name)
    helper = Path(__file__).with_name("bake_arrival_motion.py")
    subprocess.run([args.blender, "--background", "--factory-startup", "--python", str(helper), "--",
                    "--repo", str(args.repo), "--project", str(args.project), "--donors", str(args.cache / "motion-donors")], check=True)
    source = args.project / "Assets/ArrivalSource"
    result["files"] = {str(p.relative_to(source)): {"bytes": p.stat().st_size, "sha256": sha(p)}
                       for p in sorted(source.rglob("*")) if p.is_file() and p.suffix != ".meta"}
    (args.project / "arrival-source-provenance.json").write_text(json.dumps(result, indent=2) + "\n")
    print("ARRIVAL_CAST_ASSETS_READY league=8 trainer=original-V4 driver=original-Business_Male_01 fight_clips=0")


if __name__ == "__main__":
    main()
