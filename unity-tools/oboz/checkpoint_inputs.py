"""Camp build-state integrity on a clean runner, before the APK editor starts."""
import argparse
import hashlib
import json
import mmap
from pathlib import Path, PurePosixPath
import re
import shutil
import tempfile

from assets import safe, digest

STATE = "Assets/PlayableGenerated/Oboz/build-state.json"
LOCK = "Packages/packages-lock.json"
PACKAGES = "Packages/manifest.json"
SOURCE = ("Assets/Source/Prywatne/Oboz/", "Assets/Source/Public/Oboz/")
EXTRA_ROOTS = ("Assets/Editor/Oboz/", "Assets/Oboz/Tablica3D/", "Assets/Resources/Oboz/TablicaPlansze/")
CODE = {".cs", ".shader", ".cginc", ".hlsl", ".asmdef", ".asmref", ".rsp"}
IMAGE = {".png", ".jpg", ".jpeg", ".tga", ".bmp", ".tiff", ".tif", ".exr", ".dds", ".psd", ".webp"}
MAGIC = {".png": b"\x89PNG\r\n\x1a\n", ".jpg": b"\xff\xd8\xff", ".jpeg": b"\xff\xd8\xff",
         ".bmp": b"BM", ".dds": b"DDS ", ".exr": b"\x76\x2f\x31\x01", ".psd": b"8BPS"}
SCENES = ("BraxhornObozReview.unity", "BraxhornObozStart.unity")
GEN = "unity-tools/oboz/nowe/gen/"


def is_sidecar(name):
    path = PurePosixPath(name)
    return (name.startswith(SOURCE) and path.parent.suffix.lower() == ".fbm"
            and path.suffix.lower() in IMAGE and ".." not in path.parts
            and "\\" not in name and path.as_posix() == name)


def path_for(project, name):
    # Inputs() also records two package manifests and an external mesh directory.
    root = project
    if name.startswith("../" + GEN):
        root, name = project.parent, name[3:]
    elif not (name.startswith(("Assets/", GEN)) or name in ("Packages/manifest.json", "Packages/packages-lock.json")):
        raise ValueError("Invalid camp input root")
    target = safe(root, name)
    if target.resolve() != root / name or target.is_symlink():
        raise ValueError("Linked camp input")
    return target


def same(path, item):
    return (path.is_file() and not path.is_symlink() and path.stat().st_size == item["bytes"]
            and digest(path) == item["sha256"])


def records_for(data):
    all_files = {}
    for group in ("inputFiles", "files"):
        if not isinstance(data.get(group), list) or not data[group]:
            raise ValueError("Incomplete checkpoint: " + group)
        seen = set()
        for rec in data[group]:
            name = rec["path"]
            if (not isinstance(name, str) or name in seen or type(rec["bytes"]) is not int
                    or rec["bytes"] < 0 or not re.fullmatch("[0-9a-f]{64}", rec["sha256"])):
                raise ValueError("Invalid checkpoint record")
            if name in all_files and any(all_files[name][k] != rec[k] for k in ("sha256", "bytes")):
                raise ValueError("Conflicting input and dependency: " + name)
            seen.add(name)
            all_files[name] = rec
    for scene in SCENES:
        for ext in ("", ".meta"):
            if "Assets/PlayableGenerated/Oboz/" + scene + ext not in seen:
                raise ValueError("Missing scene dependency: " + scene + ext)
    return all_files


def embedded(model, item, extension):
    # Old snapshots kept only the .meta. Unity exports unchanged binary image payloads.
    # Match a full SHA-256 and the recorded byte count, never an approximate filename.
    magic = MAGIC.get(extension)
    size = item["bytes"]
    if not magic or not (0 < size <= 256 * 1024**2) or model.stat().st_size < size:
        return
    with model.open("rb") as stream, mmap.mmap(stream.fileno(), 0, access=mmap.ACCESS_READ) as buf:
        pos = buf.find(magic)
        while 0 <= pos <= len(buf) - size:
            payload = buf[pos:pos+size]
            if hashlib.sha256(payload).hexdigest() == item["sha256"]:
                return payload
            pos = buf.find(magic, pos + 1)


def recover(project, name, items, dest):
    target = path_for(project, name)
    folder = target.parent.parent
    if not folder.is_dir():
        return False
    # The source stager often writes these under canonical PBR names as well.
    files = [p for p in folder.iterdir() if not p.is_symlink() and p.is_file()]
    for candidate in files:
        if candidate.suffix.lower() in IMAGE and same(candidate, items[name]):
            shutil.copyfile(candidate, dest)
            return True
    for model in files:
        if model.suffix.lower() != ".fbx" or model.stem != target.parent.stem:
            continue
        key = model.relative_to(project).as_posix()
        if key in items and same(model, items[key]):
            raw = embedded(model, items[name], target.suffix.lower())
            if raw is not None:
                dest.write_bytes(raw)
                return True
    return False


def current_inputs(project):
    # Mirror BraxObozBuild.Inputs so added inputs are visible as well as lost ones.
    for path in (project / "Assets").rglob("*"):
        if not path.is_file():
            continue
        name = path.relative_to(project).as_posix()
        if not name.startswith("Assets/PlayableGenerated/") and (
                name.startswith(SOURCE + EXTRA_ROOTS) or path.suffix in CODE):
            yield name
    for prefix in ("../" + GEN, GEN):
        root = project / prefix
        if root.is_dir():
            for path in root.rglob("*"):
                if path.is_file():
                    yield prefix + path.relative_to(root).as_posix()
            break


def check(project, report=None, bootstrap_80=False):
    project = project.resolve()
    data = json.loads(path_for(project, STATE).read_text(encoding="utf-8-sig"))
    items = records_for(data)
    paths = {name: path_for(project, name) for name in items}
    restored, issues = [], []
    names = {r["path"] for r in data["inputFiles"]}
    pending = None
    if bootstrap_80 and (not {LOCK, PACKAGES} <= names or not items[LOCK]["bytes"] or not report):
        raise ValueError("Cannot verify Unity package bootstrap")
    with tempfile.TemporaryDirectory(dir=project.parent) as tmp:
        for name, path in sorted(paths.items()):
            if same(path, items[name]):
                continue
            # A clean #80 runner has no lock before Package Manager runs. An
            # existing different lock always blocks. TryReuse hashes the lock
            # as part of the original scene fingerprint before Android export.
            if (bootstrap_80 and name == LOCK and not path.exists()
                    and same(paths[PACKAGES], items[PACKAGES])):
                pending = items[LOCK]
                continue
            if is_sidecar(name) and not path.exists():
                dest = Path(tmp) / str(len(restored))
                if recover(project, name, items, dest) and same(dest, items[name]):
                    restored.append(name)
                    continue
            # Prepared builds do not rerun the authoring steps that set importers.
            # A different .meta or package lock invalidates the scene as well.
            issues.append(("changed " if path.exists() else "missing ") + name)
        for name in sorted(set(current_inputs(project)) - names):
            issues.append("extra " + name)
        result = dict(inputCount=len(names), dependencyCount=len(data["files"]),
                      checked=len(items), sidecars=sum(is_sidecar(k) for k in items),
                      recoverable=len(restored), unresolved=len(issues), pendingUPM=int(pending is not None),
                      importerChecks=sum(issue.endswith(".meta") for issue in issues))
        if report:
            report.parent.mkdir(parents=True, exist_ok=True)
            report.write_text(json.dumps(dict(result, differences=issues, lockRecord=items.get(LOCK)), indent=2) + "\n")
        print("BRAX_OBOZ_INPUT_AUDIT " + json.dumps(result, sort_keys=True), flush=True)
        for issue in issues:
            print("BRAX_OBOZ_REVIEW " + json.dumps(issue, ensure_ascii=True))
        if issues:
            raise ValueError("Incomplete camp checkpoint. See BRAX_OBOZ_INPUT_AUDIT before Unity")
        for index, name in enumerate(restored):
            target = paths[name]
            target.parent.mkdir(parents=True, exist_ok=True)
            source = Path(tmp) / str(index)
            with target.open("xb") as out, source.open("rb") as inp:
                shutil.copyfileobj(inp, out)
            if not same(target, items[name]):
                raise ValueError("Restored FBX texture failed read-back")
        print(f"BRAX_OBOZ_RECOVERY hash_verified={len(restored)}; final check in Unity", flush=True)
    return result


def verify_lock(project, report):
    # Use the input captured BEFORE opening Unity, not a rewritten build-state.
    rec = json.loads(report.read_text())["lockRecord"]
    if not rec or rec["path"] != LOCK or not same(path_for(project.resolve(), LOCK), rec):
        raise ValueError("Unity package lock differs from the original scene")
    print("BRAX_OBOZ_UPM_LOCK verified_sha256=" + rec["sha256"])


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--project", type=Path, default=Path("unity-city"))
    parser.add_argument("--report", type=Path)
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--bootstrap-80", action="store_true")
    group.add_argument("--verify-lock", action="store_true")
    args = parser.parse_args()
    if args.verify_lock:
        verify_lock(args.project, args.report)
    else:
        check(args.project, args.report, args.bootstrap_80)
