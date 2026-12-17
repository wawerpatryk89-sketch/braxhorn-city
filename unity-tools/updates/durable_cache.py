#!/usr/bin/env python3
"""Private, encrypted fallback when Actions evicts a large Unity cache.

Only a dedicated draft release is used. Upload all uniquely named encrypted
parts before replacing its JSON index. Keep the previous snapshot for recovery.
This is CI storage; it is deliberately NOT a game-content download server.
"""
import argparse
from concurrent.futures import ThreadPoolExecutor
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import time
from unity_cache import compatible, digest, output, profile

PART_BYTES = 1536 * 1024 * 1024
PART_NAME = re.compile(r"cache-[0-9]+-[0-9]+-[0-9a-f]{12}-[0-9]{4}\.enc\Z")


def gh(*args):
    result = subprocess.run(["gh", *args], check=True, text=True, capture_output=True)
    return result.stdout


def release_tag(expected, ref, from_key=None):
    # from_key: snapshot of an explicitly named earlier profile (package manifest changed), same branch.
    key = from_key or expected["key"]
    return "unity-ci-cache-" + key.removeprefix("library-android-v2-") + "-" + hashlib.sha256(ref.encode()).hexdigest()[:12]


def view(repo, tag):
    data = json.loads(gh("release", "view", tag, "--repo", repo,
                         "--json", "isDraft,body,assets"))
    if data.get("isDraft") is not True:
        raise ValueError("Refusing a non-draft cache release")
    return data


def read_index(data, expected, from_key=None):
    body = json.loads(data.get("body") or "{}")
    if body.get("schema") != 1 or not compatible(body.get("profile"), expected, from_key):
        raise ValueError("Durable cache profile mismatch")
    if from_key and body["profile"].get("key") != from_key:
        raise ValueError("Durable cache is not the requested earlier profile")
    return body


def validate_snapshot(snapshot):
    if not isinstance(snapshot, dict) or not re.fullmatch(r"[0-9a-f]{64}", snapshot.get("sha256", "")):
        raise ValueError("Invalid cache snapshot")
    parts = snapshot.get("parts")
    if not isinstance(parts, list) or not 1 <= len(parts) <= 64:
        raise ValueError("Invalid part count")
    seen = set()
    for part in parts:
        name = part.get("name", "")
        if not PART_NAME.fullmatch(name) or name in seen:
            raise ValueError("Invalid/duplicate cache part")
        seen.add(name)
        if not isinstance(part.get("bytes"), int) or not 0 < part["bytes"] <= PART_BYTES:
            raise ValueError("Invalid part size")
        if not re.fullmatch(r"[0-9a-f]{64}", part.get("sha256", "")):
            raise ValueError("Invalid part checksum")
    if sum(p["bytes"] for p in parts) != snapshot.get("bytes"):
        raise ValueError("Invalid total size")


def download(repo, tag, archive, expected, from_key=None):
    data = view(repo, tag)
    index = read_index(data, expected, from_key)
    archive = Path(archive)
    archive.parent.mkdir(parents=True, exist_ok=True)
    last_error = None
    for snapshot in (index.get("current"), index.get("previous")):
        if not snapshot:
            continue
        try:
            validate_snapshot(snapshot)
            if shutil.disk_usage(archive.parent).free < snapshot["bytes"] + max(p["bytes"] for p in snapshot["parts"]):
                raise ValueError("Insufficient disk space for durable cache download")
            temp = archive.with_name(archive.name + ".partial")
            with tempfile.TemporaryDirectory(dir=archive.parent) as directory, temp.open("wb") as dst:
                for part in snapshot["parts"]:
                    gh("release", "download", tag, "--repo", repo, "--pattern", part["name"], "--dir", directory)
                    path = Path(directory) / part["name"]
                    if path.stat().st_size != part["bytes"] or digest(path) != part["sha256"]:
                        raise ValueError("Downloaded cache part failed verification")
                    with path.open("rb") as src:
                        shutil.copyfileobj(src, dst, 1024 * 1024)
                    path.unlink()
            if temp.stat().st_size != snapshot["bytes"] or digest(temp) != snapshot["sha256"]:
                raise ValueError("Downloaded archive failed verification")
            temp.replace(archive)
            print("BRAXHORN_CACHE_DURABLE restored=true snapshot=" + snapshot["sha256"]
                  + (" earlier_profile=" + from_key if from_key else ""))
            output("downloaded", "true")
            return
        except (ValueError, OSError, subprocess.CalledProcessError) as exc:
            last_error = exc
            archive.with_name(archive.name + ".partial").unlink(missing_ok=True)
    raise ValueError("No valid durable snapshot") from last_error


def upload(repo, tag, archive, expected):
    archive = Path(archive)
    # Receipt is produced only by the full encrypted cache writer.
    receipt = json.loads(archive.with_name(archive.name + ".json").read_text())
    if receipt["profile"] != expected or receipt["sha256"] != digest(archive):
        raise ValueError("Archive receipt mismatch")
    run = os.environ.get("GITHUB_RUN_ID", "")
    attempt = os.environ.get("GITHUB_RUN_ATTEMPT", "")
    if not run.isdecimal() or not attempt.isdecimal():
        raise ValueError("This operation requires a CI run identity")
    try:
        data = view(repo, tag)
    except subprocess.CalledProcessError:
        # A permission/network error still cannot overwrite another release: the
        # create command must succeed and view must then verify it is a draft.
        gh("release", "create", tag, "--repo", repo, "--draft", "--target", os.environ["GITHUB_SHA"],
           "--title", "Unity CI encrypted cache (not a game release)", "--notes",
           json.dumps(dict(schema=1, profile=expected, current=None, previous=None)))
        data = view(repo, tag)
    index = read_index(data, expected)
    old = index.get("current")
    if old and old.get("sha256") == receipt["sha256"]:
        return
    identity = f"cache-{run}-{attempt}-{receipt['sha256'][:12]}"
    snapshot = dict(sha256=receipt["sha256"], bytes=receipt["bytes"], parts=[])
    started = time.monotonic()
    with tempfile.TemporaryDirectory(dir=archive.parent) as tmp:
        # #238: the 22 GB archive exceeded the remaining time when sent serially.
        # Bound both temporary disk usage and concurrent requests to this R1 branch.
        r1 = (repo == "wawerpatryk89-sketch/braxhorn-city" and expected.get("zone") == "miasto"
              and os.environ.get("GITHUB_REF") == "refs/heads/claude/miasto-opus-20261031")
        workers = 1
        if r1:
            workers = max(1, min(3, (shutil.disk_usage(tmp).free - (1 << 30)) // PART_BYTES))
        count = (snapshot["bytes"] + PART_BYTES - 1) // PART_BYTES
        if not 1 <= count <= 64 or archive.stat().st_size != snapshot["bytes"]:
            raise ValueError("Invalid archive length")

        def send(number):
            part = Path(tmp) / f"{identity}-{number:04d}.enc"
            with archive.open("rb") as stream, part.open("wb") as dst:
                stream.seek(number * PART_BYTES)
                remaining = min(PART_BYTES, snapshot["bytes"] - stream.tell())
                while remaining:
                    block = stream.read(min(1024 * 1024, remaining))
                    if not block:
                        raise ValueError("Truncated archive")
                    dst.write(block)
                    remaining -= len(block)
            entry = dict(name=part.name, bytes=part.stat().st_size, sha256=digest(part))
            gh("release", "upload", tag, str(part), "--repo", repo, *(() if r1 else ("--clobber",)))
            part.unlink()
            if r1:
                print(f"BRAX_R1_LIBRARY uploaded={number+1}/{count} bytes={entry['bytes']}", flush=True)
            return entry

        with ThreadPoolExecutor(max_workers=workers) as pool:
            snapshot["parts"] = list(pool.map(send, range(count)))
        validate_snapshot(snapshot)
        uploaded = view(repo, tag)
        available = {a["name"]: a for a in uploaded["assets"]}
        for part in snapshot["parts"]:
            if part["name"] not in available or available[part["name"]].get("size") != part["bytes"]:
                raise ValueError("Incomplete remote snapshot; index is unchanged")
            checksum = available[part["name"]].get("digest")
            if r1 and checksum and checksum != "sha256:" + part["sha256"]:
                raise ValueError("Remote checksum mismatch; index is unchanged")
        if r1 and read_index(uploaded, expected) != index:
            raise ValueError("Concurrent change to R1 snapshot index")
        new_index = dict(schema=1, profile=expected, current=snapshot, previous=old)
        notes = Path(tmp) / "index.json"
        notes.write_text(json.dumps(new_index, indent=2))
        gh("release", "edit", tag, "--repo", repo, "--notes-file", str(notes))
        # Confirm the index before pruning only this tool's older cache parts.
        verified = read_index(view(repo, tag), expected)
        if verified.get("current") != snapshot:
            raise ValueError("Snapshot index verification failed")
        keep = {p["name"] for s in (snapshot, old) if s for p in s["parts"]}
        for name in (() if r1 else available):
            if PART_NAME.fullmatch(name) and name not in keep:
                gh("release", "delete-asset", tag, name, "--repo", repo, "--yes")
    print(f"BRAXHORN_CACHE_DURABLE saved=true bytes={receipt['bytes']} seconds={time.monotonic()-started:.1f}")
    output("saved", "true")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("command", choices=("download", "upload"))
    parser.add_argument("--project", type=Path, default=Path("unity-city"))
    parser.add_argument("--zone", required=True)
    parser.add_argument("--archive", type=Path, required=True)
    parser.add_argument("--from-key", help="download only: snapshot of this earlier profile key (only package inputs differ)")
    args = parser.parse_args()
    expected = profile(args.project, args.zone, "6000.0.58f2")
    repo = os.environ["GITHUB_REPOSITORY"]
    if args.from_key and args.command != "download":
        parser.error("--from-key is valid only with download")
    tag = release_tag(expected, os.environ["GITHUB_REF"], args.from_key)
    if args.command == "download":
        download(repo, tag, args.archive, expected, args.from_key)
    else:
        upload(repo, tag, args.archive, expected)


if __name__ == "__main__":
    main()
