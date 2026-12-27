"""Reassemble VYRE sources without overwriting local edits. Python 3.9+."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parent

def digest(data):
    return hashlib.sha256(data).hexdigest()

def validate(data, spec, path):
    if len(data) != spec["bytes"] or digest(data) != spec["sha256"]:
        raise ValueError(f"{path} failed SHA-256 or size check. Check the git checkout.")

def restore(directory, scene):
    target = directory / scene["file"]
    chunks = []
    for part in scene["parts"]:
        f = directory / part["file"]
        data = f.read_bytes()
        validate(data, part, f)
        chunks.append(data)
    combined = b"".join(chunks)
    validate(combined, scene, target)
    if target.exists():
        validate(target.read_bytes(), scene, target)
    else:
        with target.open('xb') as out:
            out.write(combined)
        validate(target.read_bytes(), scene, target)
    print("SHA256 OK", target.name, digest(combined), flush=True)
    return target

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("models", nargs="*", help="g30 n34 m20 n32 (default: approved models only)")
    parser.add_argument("--blender", help="Path to Blender 4.3.2 for optional scene verification")
    args = parser.parse_args()
    manifest = json.loads((ROOT / "vyre.json").read_text(encoding="utf-8"))
    approved = manifest["approved"]
    models = {**approved, **manifest.get("work_in_progress", {})}
    for key in args.models or list(approved):
        if key not in models:
            parser.error("Unknown model " + key)
        car = models[key]
        directory = ROOT / car["directory"]
        print("VYRE", key.upper(), car["revision"], flush=True)
        for scene in car["scenes"]:
            target = restore(directory, scene)
            if args.blender:
                subprocess.run([args.blender, '--background', '--factory-startup', '-t', '2',
                                str(target), '-noaudio', '--python-exit-code', '8', '-P',
                                str(ROOT / 'inspect_vyre.py'), '--', 'check',
                                str(target.with_suffix('.json'))],check=True)
    return 0

if __name__ == "__main__":
    try:
        sys.exit(main())
    except (OSError, ValueError, subprocess.CalledProcessError) as e:
        print("VYRE ERROR", e, file=sys.stderr)
        sys.exit(1)
