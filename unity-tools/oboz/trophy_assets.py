"""Restore the exact owner-delivered CAMP trophy; no Unity or publication."""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import stat
import subprocess
import tempfile
import zipfile

ARCHIVE_NAME = "BRAXHORN_CAMP_Puchar_3D.zip"
ARCHIVE_SIZE = 11672140
ARCHIVE_SHA256 = "1f79b3ec87d640dca5f3d491ad4119bdf5e0e159c5e29a6abdbd80b89cc9b5dc"
RELEASE_ID = 435486352
TAG = "oboz-owner-remodel-20261105"
LIBRARY_FILE_ID = "libfile_802acafe100c8191a52d9d4418431382"
PREFIX = "BRAXHORN_CAMP_Puchar_3D/"
FILES = {
    "BRAXHORN_CAMP_Trophy.glb": "227e9d85b11c5ae6e57cabfdfd40affcaa4720b7a286fc1ace0c4c405e10d973",
    "BRAXHORN_CAMP_Trophy_Preview.png": "dabf14848a167b496e8d13d58f583d169793f86218e6af3e3ef66ebdfc75760a",
}
TARGET = Path(__file__).resolve().parents[2] / "unity-city/Assets/Source/Prywatne/Oboz/OwnerAssets/Trophy"


def restore(archive, target=TARGET):
    archive, target = Path(archive), Path(target)
    if archive.stat().st_size != ARCHIVE_SIZE:
        raise ValueError("Trophy archive has a different byte count")
    raw = archive.read_bytes()
    if hashlib.sha256(raw).hexdigest() != ARCHIVE_SHA256:
        raise ValueError("Trophy archive differs from the owner's supplied ZIP")
    verified = {}
    with zipfile.ZipFile(archive) as source:
        entries = source.infolist()
        if len(entries) != 9 or len({e.filename for e in entries}) != 9:
            raise ValueError("Unexpected trophy archive inventory")
        for item in entries:
            path = PurePosixPath(item.filename)
            if path.is_absolute() or ".." in path.parts or "\\" in item.filename or stat.S_ISLNK(item.external_attr >> 16):
                raise ValueError("Unsafe trophy archive entry")
            if item.file_size > 16 * 1024**2:
                raise ValueError("Oversize trophy archive entry")
        for name, digest in FILES.items():
            content = source.read(PREFIX + name)
            if hashlib.sha256(content).hexdigest() != digest:
                raise ValueError("Trophy source hash mismatch: " + name)
            verified[name] = content
    target.mkdir(parents=True, exist_ok=True)
    # Validate all existing files before writing either one.
    for name, content in verified.items():
        destination = target / name
        if destination.exists() and destination.read_bytes() != content:
            raise ValueError("Refusing to overwrite a different trophy source: " + name)
    for name, content in verified.items():
        destination = target / name
        destination.write_bytes(content)
        meta = destination.with_name(destination.name + ".meta")
        guid = hashlib.sha256(("braxhorn-camp-owner-trophy:" + name).encode()).hexdigest()[:32]
        if not meta.exists():
            meta.write_text("fileFormatVersion: 2\nguid: " + guid + "\n")
    print("CAMP_TROPHY_SOURCE verified=2 geometryUnchanged=true materialsUnchanged=true")


def _verified_local(target):
    return all((target / name).is_file() and
               hashlib.sha256((target / name).read_bytes()).hexdigest() == digest
               for name, digest in FILES.items())


def _source_asset(release):
    if release.get("id") != RELEASE_ID or release.get("tag_name") != TAG or release.get("draft") is not True:
        raise ValueError("Trophy source must remain on the existing private draft release")
    assets = [a for a in release.get("assets", []) if a.get("name") == ARCHIVE_NAME]
    if len(assets) != 1 or assets[0].get("size") != ARCHIVE_SIZE:
        raise ValueError("Original trophy ZIP is absent or has a different size in the private draft; "
                         "recover the owner attachment, verify SHA256 " + ARCHIVE_SHA256 +
                         "; verified Library file " + LIBRARY_FILE_ID +
                         ". See trophy-source.json. No substitute trophy is created")
    digest = assets[0].get("digest")
    if digest and digest != "sha256:" + ARCHIVE_SHA256:
        raise ValueError("Private draft trophy digest differs from the owner's attachment")
    return assets[0]


def restore_from_draft(repo, target=TARGET):
    """Use the existing authenticated private source channel, never publish."""
    target = Path(target)
    if _verified_local(target):
        print("CAMP_TROPHY_SOURCE verified=2 source=local geometryUnchanged=true materialsUnchanged=true")
        return
    if not repo or "/" not in repo:
        raise ValueError("Trophy restore requires GITHUB_REPOSITORY=owner/repo")
    response = subprocess.run(["gh", "api", f"repos/{repo}/releases/{RELEASE_ID}"],
                              check=True, capture_output=True, text=True)
    _source_asset(json.loads(response.stdout))
    with tempfile.TemporaryDirectory(prefix="braxhorn-camp-trophy-") as temporary:
        subprocess.run(["gh", "release", "download", TAG, "--repo", repo,
                        "--pattern", ARCHIVE_NAME, "--dir", temporary], check=True)
        restore(Path(temporary) / ARCHIVE_NAME, target)


def restore_optional(repo, target=TARGET):
    """Missing decoration is reported, not substituted and not an APK blocker."""
    try:
        restore_from_draft(repo, target)
        return True
    except (OSError, ValueError, subprocess.CalledProcessError, zipfile.BadZipFile, KeyError) as exc:
        print("::warning::CAMP_TROPHY_UNFINISHED " + str(exc))
        return False


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", type=Path)
    parser.add_argument("--target", type=Path, default=TARGET)
    args = parser.parse_args()
    restore(args.archive, args.target)
