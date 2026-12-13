#!/usr/bin/env python3
"""Stage only the original camp entrance inputs in the isolated film project.

Run after assets.py, public_materials.main(), owner_release_assets.py and
shared_bus.py have verified/restored their source packs. Original source bytes
and paths are preserved. No Unity, game-scene generation or Player build runs.
"""
from __future__ import annotations

import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import re
import shutil
import struct
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[2]
BASE_COMMIT = "b9aa8002135c9c5479e181bf0f2bf058ed7df1db"
PRIVATE = "Assets/Source/Prywatne/Oboz/"
PUBLIC = "Assets/Source/Public/Oboz/"
OWNER = PRIVATE + "OwnerAssets/"
BUS = PRIVATE + "environment/vehicles/Braxhorn_Autobus_BX10006.glb"
ORIGINAL_BULL = OWNER + "A_charging_bull_statu_0725030443_refine.glb"
SCALED_BULL = OWNER + "BRAXHORN_BULL_RONDO_4X_ORYGINALNE_TEKSTURY.glb"
SHELTER = "Meshy_AI_The_object_is_a_recta_1104160815_texture"
TREES = tuple(f"{kind}_{letter}" for kind in ("fir_tree_01", "fir_sapling_medium") for letter in "abc")
CODE_INPUTS = {
    "Assets/Oboz/ObozSurface.shader": "7161459e49d636350b8abe149c4f46052df1e4c5121fb47bd0604ac93ff022a5",
    "Assets/CityRebuild/Shaders/CityStaticPBR.shader": "97b819c68ae7d65c2a2671e6ca304ef704fecf8206ea7fb9a5673e76f76caa86",
    "Assets/Editor/Oboz/BraxObozCampusLayout.cs": "a6e5deb9d5dccc6768f59554ecd2238f0e825ec6c06c7b70af41f483d65336b7",
    "Assets/Editor/Oboz/CampusLayout.json": "7f9a4cb9a1f4a99e8d4f4488a71d32061534315fae30ab22642b88db3dd43551",
}
PINNED_MODELS = {
    BUS: (19445724, "38251fe47700bed6bcd0aeafb206e53a45930d60a9428f72353a4d463ae4e544"),
    ORIGINAL_BULL: (2232404, "05667f880b5beaf720dec95ac480ce32c0e91e1e2ab318a28d34f36e475f4cf0"),
    SCALED_BULL: (2232460, "425788876b8fe2dfaba90157d74c6631d231184f96659759cdafade794a5352f"),
}


def digest(path: Path) -> str:
    checksum = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(1024 * 1024), b""):
            checksum.update(block)
    return checksum.hexdigest()


def safe_relative(value: str) -> Path:
    path = PurePosixPath(value)
    if not value or path.is_absolute() or ".." in path.parts or "\\" in value or "\x00" in value:
        raise ValueError("Unsafe relative asset path: " + value)
    return Path(*path.parts)


def checked_file(root: Path, relative: str) -> Path:
    path = root / safe_relative(relative)
    if any(p.is_symlink() for p in (path, *path.parents) if p != root.parent):
        raise ValueError("Symlink is not an original source: " + str(path))
    if not path.is_file() or not path.resolve().is_relative_to(root.resolve()):
        raise ValueError("Missing original input: " + str(path))
    return path


def glb_dependencies(path: Path, source_project: Path) -> list[str]:
    """Read only a GLB JSON chunk; include referenced local image/buffer bytes."""
    with path.open("rb") as stream:
        header = stream.read(20)
        if len(header) != 20:
            raise ValueError("Truncated GLB: " + str(path))
        magic, version, total, count, kind = struct.unpack("<4sIIII", header)
        if (magic, version, kind) != (b"glTF", 2, 0x4E4F534A) or total != path.stat().st_size:
            raise ValueError("Invalid GLB header: " + str(path))
        if count > 32 * 1024 * 1024 or count > total - 20:
            raise ValueError("Invalid GLB JSON size: " + str(path))
        data = json.loads(stream.read(count).decode("utf-8").rstrip(" \x00"))
    result = []
    source_root = (source_project / "Assets/Source").resolve()
    for entry in data.get("images", []) + data.get("buffers", []):
        uri = entry.get("uri")
        if not uri or uri.startswith("data:"):
            continue
        parsed = urlsplit(uri)
        decoded = unquote(parsed.path)
        if parsed.scheme or parsed.netloc or parsed.query or parsed.fragment or "\\" in decoded or "\x00" in decoded:
            raise ValueError("Nonlocal GLB dependency: " + uri)
        relative = Path(decoded)
        if relative.is_absolute():
            raise ValueError("Absolute GLB dependency: " + uri)
        dependency = (path.parent / relative).resolve()
        if not dependency.is_relative_to(source_root):
            raise ValueError("GLB dependency leaves original Source: " + uri)
        result.append(dependency.relative_to(source_project.resolve()).as_posix())
    return sorted(set(result))


def pinned_inputs(repo: Path) -> dict[str, dict]:
    expected = {}
    manifest = json.loads((repo / "unity-tools/oboz/private-inputs.json").read_text())
    for row in manifest["files"]:
        expected[PRIVATE + row["path"]] = dict(row, verification="private-inputs.json")
    manifest = json.loads((repo / "unity-tools/oboz/public-materials.json").read_text())
    for row in manifest["files"] + [r for archive in manifest["archives"] for r in archive["files"]]:
        expected[row["path"].removeprefix("unity-city/")] = dict(row, verification="public-materials.json")
    manifest = json.loads((repo / "unity-tools/oboz/OWNER_ASSETS/HANDOFF_MANIFEST_20261105.json").read_text())
    for row in manifest["contents"]:
        name = PurePosixPath(row["path"]).name
        if name == "montorfano_4k.hdr":
            expected[OWNER + "Panoramy/" + name] = dict(row, verification="owner-handoff-manifest")
        elif name == "44B8F5D6-7F27-4EF3-A804-9BC8C4F462D0.jpeg":
            expected[OWNER + "Murale/" + name] = dict(row, verification="owner-handoff-manifest")
    for path, (size, sha) in PINNED_MODELS.items():
        expected[path] = dict(bytes=size, sha256=sha, verification="pinned-original-model")
    # These files are nested in the owner's pinned ZIP. The restore step checks
    # the archive and each top-level member before extraction; record the exact
    # selected member hashes below, without claiming a separate published pin.
    return expected


def selection(source: Path) -> dict[str, str]:
    paths = {p: "original-code" for p in CODE_INPUTS}
    paths[BUS] = "original-bus"
    bull = ORIGINAL_BULL if (source / ORIGINAL_BULL).is_file() else SCALED_BULL
    paths[bull] = "original-bull"
    for rel in (
        "Panoramy/montorfano_4k.hdr",
        "Murale/44B8F5D6-7F27-4EF3-A804-9BC8C4F462D0.jpeg",
        f"Przystanek/{SHELTER}.fbx", f"Przystanek/{SHELTER}.png",
    ):
        paths[OWNER + rel] = "original-owner-input"
    for channel in ("Color", "NormalGL", "Roughness"):
        paths[PRIVATE + f"environment/materials/wood/Wood049_4K-JPG_{channel}.jpg"] = "original-map"
    for material in ("clean_asphalt", "concrete_pavers", "Grass001"):
        for channel in ("Color", "NormalGL", "Roughness", "AmbientOcclusion"):
            paths[PUBLIC + material + "/" + channel + ".jpg"] = "original-map"
    for tree in TREES:
        for lod in (1, 2):
            paths[PRIVATE + f"environment/vegetation/{tree}_LOD{lod}__unity.glb"] = "original-tree"
    # Recursively resolve dependencies, never copy the entire texture folder.
    queue = list(paths)
    while queue:
        relative = queue.pop()
        original = checked_file(source, relative)
        if original.suffix.lower() == ".glb":
            for dep in glb_dependencies(original, source):
                if dep not in paths:
                    paths[dep] = "referenced-source-dependency"
                    queue.append(dep)
    return paths


def stage(repo: Path, source: Path, project: Path, manifest_path: Path, check_only: bool = False) -> dict:
    if project == source or not project.is_relative_to(repo) or not source.is_relative_to(repo):
        raise ValueError("Film and source must be separate projects inside the repository")
    expected = pinned_inputs(repo)
    selected = selection(source)
    rows = []
    for relative, role in sorted(selected.items()):
        original = checked_file(source, relative)
        checksum, size = digest(original), original.stat().st_size
        pin = expected.get(relative)
        if pin and (pin["sha256"] != checksum or pin["bytes"] != size):
            raise ValueError("Original source SHA/size mismatch: " + relative)
        if role == "original-code" and checksum != CODE_INPUTS[relative]:
            raise ValueError("Original #72 code/layout differs: " + relative)
        if not pin and role not in ("original-code", "original-owner-input"):
            raise ValueError("Selected dependency has no trusted source pin: " + relative)
        verification = pin["verification"] if pin else (
            "git:" + BASE_COMMIT if role == "original-code" else
            "owner-archive-verified-upstream; selected-member-SHA-recorded-at-stage")
        rows.append(dict(path=relative, source=(source / relative).relative_to(repo).as_posix(),
                         bytes=size, sha256=checksum, role=role, verification=verification))
    # Validate metadata before any copy. Keep existing source GUIDs; a missing
    # meta gets an isolated deterministic GUID and Unity's default importer.
    metas = {}
    for relative in selected:
        path = Path(relative)
        assets = [path, *[p for p in path.parents if str(p) not in (".", "Assets")]]
        for asset in assets:
            name = asset.as_posix() + ".meta"
            if name in metas:
                continue
            existing = source / name
            if existing.exists():
                checked_file(source, name)
                content = existing.read_bytes()
                if not re.search(rb"(?m)^guid: [0-9a-f]{32}\s*$", content):
                    raise ValueError("Invalid original Unity GUID: " + name)
            else:
                guid = hashlib.sha256(("brax-arrival:" + asset.as_posix()).encode()).hexdigest()[:32]
                content = ("fileFormatVersion: 2\nguid: " + guid + "\n" +
                           ("folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n" if asset != path else "")).encode()
            metas[name] = content
    # Refuse an unrelated prior file rather than overwrite imported originals.
    for row in rows:
        destination = project / row["path"]
        if any(p.is_symlink() for p in (destination, *destination.parents)):
            raise ValueError("Symlink in film destination: " + row["path"])
        if destination.exists() and digest(destination) != row["sha256"]:
            raise ValueError("Film destination already differs: " + row["path"])
    for name, content in metas.items():
        destination = project / name
        if any(p.is_symlink() for p in (destination, *destination.parents)):
            raise ValueError("Symlink in film metadata: " + name)
        if destination.exists() and destination.read_bytes() != content:
            # Shared parent folders may already have deterministic metadata from
            # cast staging. The isolated project also commits metadata for its
            # path-loaded code/layout copies; no old GUID references are used.
            reusable = (project / name[:-5]).is_dir() or name[:-5] in CODE_INPUTS
            if not reusable or not re.search(rb"(?m)^guid: [0-9a-f]{32}\s*$", destination.read_bytes()):
                raise ValueError("Film metadata already differs: " + name)
    if not check_only:
        for row in rows:
            destination = project / row["path"]
            destination.parent.mkdir(parents=True, exist_ok=True)
            if not destination.exists():
                shutil.copyfile(source / row["path"], destination)
            if digest(destination) != row["sha256"]:
                raise ValueError("Copy verification failed: " + row["path"])
        for name, content in sorted(metas.items()):
            destination = project / name
            if not destination.exists():
                destination.parent.mkdir(parents=True, exist_ok=True)
                destination.write_bytes(content)
    receipt = dict(schema=1, purpose="isolated-unity-film-preview-no-apk",
                   sourceBaseCommit=BASE_COMMIT, sourceProject=source.relative_to(repo).as_posix(),
                   project=project.relative_to(repo).as_posix(), status="verified-only" if check_only else "staged",
                   originalBytesUnchanged=True, files=rows, fileCount=len(rows),
                   totalBytes=sum(r["bytes"] for r in rows),
                   builtinShaders=["Standard", "Unlit/Transparent", "Skybox/Panoramic"],
                   packageShaderDependency="com.unity.cloud.gltfast@6.20.0",
                   appearanceApproved=False, unityExecuted=False)
    if not check_only:
        manifest_path.parent.mkdir(parents=True, exist_ok=True)
        pending = manifest_path.with_suffix(manifest_path.suffix + ".tmp")
        pending.write_text(json.dumps(receipt, indent=2) + "\n", encoding="utf-8")
        pending.replace(manifest_path)
    return receipt


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--repo", type=Path, default=ROOT)
    parser.add_argument("--source-project", default="unity-city")
    parser.add_argument("--project", default="unity-camp-arrival-preview")
    parser.add_argument("--manifest", default="arrival-render/environment-manifest.json")
    parser.add_argument("--check-only", action="store_true")
    args = parser.parse_args()
    repo = args.repo.resolve()
    result = stage(repo, (repo / safe_relative(args.source_project)).resolve(),
                   (repo / safe_relative(args.project)).resolve(),
                   repo / safe_relative(args.manifest), args.check_only)
    print("ARRIVAL_ENVIRONMENT_STAGE " + result["status"] + " files=" + str(result["fileCount"]) +
          " bytes=" + str(result["totalBytes"]) + " unityExecuted=false playerBuild=false")


if __name__ == "__main__":
    main()
