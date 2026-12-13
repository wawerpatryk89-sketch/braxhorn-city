#!/usr/bin/env python3
"""Prefer the exact successful isolated pull-up export while its CI artifact exists.

All other exercises still use the normal exporter. The private clip never enters
Git. If the artifact has expired or the generator is revised, retain the newly
baked clip, not an old animation. No network upload, no APK start.
"""
import gzip
import hashlib
import json
import os
from pathlib import Path
import struct
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[3]
SOURCE = ROOT / "unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData/BRAX/model.bytes"
TARGET = ROOT / "unity-city/Assets/Source/Prywatne/Oboz/ExercisePoses/OBOZ_DRAZEK.bytes"
GEN = ROOT / "unity-tools/oboz/animacje/blender"
RUN = "47463086217"
REVISION = "7b105070566ef21f63bbeaebc465487ac49b672f"
ARTIFACT = "oboz-drazek-animacja-" + REVISION
SOURCE_SHA = "ab1ceb48d7a07b6b8d650e7e84a0d49c968eb3c653d147d5a8e389ecf7524b53"
CLIP_SHA = "ee0232a773cfc4a1ac306a13a5a8de3091ed6af25701afc9c18969863d264234"
GENERATOR_BLOBS = {"drazek_i_lina.py": "3905525166b5348c8d8d68011df9499153f536f8",
                   "eksport_oboz.py": "f332e04bd56b87eff85787d6ed6b91ef7fab2157"}


def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()


def validate(p):
    raw = gzip.decompress(p.read_bytes())
    magic, bones, frames = struct.unpack_from("<4sii", raw)
    if magic != b"BAP1" or bones <= 20 or frames < 2:
        raise ValueError("Invalid pull-up BAP")
    offset = 12
    for _ in range(bones):
        size, = struct.unpack_from("<i", raw, offset)
        if size <= 0:
            raise ValueError("Invalid bone path")
        offset += 4 + size
    times = struct.unpack_from(f"<{frames}f", raw, offset)
    if times[0] != 0 or any(b <= a for a, b in zip(times, times[1:])):
        raise ValueError("Invalid pull-up time samples")
    if len(raw) != offset + frames * 4 + frames * bones * 40:
        raise ValueError("Invalid pull-up channel size")
    return bones, frames, times[-1]


def main():
    # Normal exporter has just succeeded using the original Brax source.
    validate(TARGET)
    unchanged = sha(SOURCE) == SOURCE_SHA and all(
        subprocess.check_output(["git", "hash-object", str(GEN / name)], text=True).strip() == digest
        for name, digest in GENERATOR_BLOBS.items())
    if not unchanged:
        print("BRAX_PULLUP newly baked clip retained (source or generator changed)")
        return
    if not os.environ.get("KLUCZ"):
        raise ValueError("Missing private asset decryption key")
    with tempfile.TemporaryDirectory(prefix="brax-verified-pullup-") as work:
        tmp = Path(work)
        result = subprocess.run(["gh", "run", "download", RUN, "--repo",
            os.environ["GITHUB_REPOSITORY"], "--name", ARTIFACT, "--dir", str(tmp)],
            capture_output=True, text=True)
        if result.returncode:
            print("::warning::Verified pull-up artifact unavailable; newly baked validated BAP retained")
            return
        report = json.loads((tmp / "pullup-report.json").read_text())
        if (report["commit"] != REVISION or report["source_sha256"] != SOURCE_SHA
            or report["clip_sha256"] != CLIP_SHA or report["frame_count"] != 61
            or report["bone_count"] != 65 or report["hang_elbow_deg"] < 150
            or report["chin_above_wrist_mm"] <= 0):
            raise ValueError("Verified pull-up report mismatch")
        plain = tmp / "verified.bytes"
        subprocess.run(["openssl", "enc", "-d", "-aes-256-cbc", "-pbkdf2", "-iter",
                        "200000", "-md", "sha256", "-pass", "env:KLUCZ", "-in",
                        str(tmp / "OBOZ_DRAZEK.bytes.enc"), "-out", str(plain)], check=True)
        if sha(plain) != CLIP_SHA or validate(plain) != (65, 61, 2.0):
            raise ValueError("Verified pull-up animation mismatch")
        TARGET.write_bytes(plain.read_bytes())
        # All league recipients must use this exact approved source too. The
        # ordinary exporter has already written CampMotion before this step.
        subprocess.run(['blender','--background','--factory-startup','--disable-autoexec',
            '--python-exit-code','1','--python',str(GEN/'camp_motion.py'),'--',
            '--refresh-exercise','OBOZ_DRAZEK','--models',str(SOURCE.parent.parent),
            '--output',str(TARGET.parent.parent/'CampMotion')],check=True)
        print("BRAX_PULLUP VERIFIED_ARTIFACT=PASS run=" + RUN + " sha256=" + CLIP_SHA)


if __name__ == "__main__":
    main()
