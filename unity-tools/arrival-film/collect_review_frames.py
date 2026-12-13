#!/usr/bin/env python3
"""Copy a bounded selection of complete Unity PNGs, including after interruption.

No rendering, resampling or encoding is performed. Missing/incomplete frames
are reported, not presented as completed shots. Only Python's standard library
is needed, so this cleanup can also run when dependency preparation failed.
"""
from __future__ import annotations

import argparse
import csv
from datetime import datetime, timezone
import hashlib
import json
import math
from pathlib import Path
import re
import struct
import zlib

ROOT = Path(__file__).resolve().parents[2]
KEYFRAME_TIMES = (0, 1 / 24, 10, 29, 56)
REVIEW_TIMES = (0, 10, 29, 56)
MAX_FRAMES = 6
MAX_FRAME_BYTES = 8 * 1024 * 1024
FRAME_NAME = re.compile(r"^[0-9]{5}\.png$")


def complete_png(path: Path) -> bytes:
    """Reject a partially written PNG without importing an image library."""
    if path.is_symlink() or not path.is_file() or not 45 <= path.stat().st_size <= MAX_FRAME_BYTES:
        raise ValueError("missing, symlinked or invalid-size PNG")
    raw = path.read_bytes()
    if raw[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError("invalid PNG signature")
    position, image_data, header = 8, False, False
    while position + 12 <= len(raw):
        size, kind = struct.unpack_from(">I4s", raw, position)
        end = position + 12 + size
        if end > len(raw):
            raise ValueError("incomplete PNG chunk")
        payload = raw[position + 8:position + 8 + size]
        crc = struct.unpack_from(">I", raw, position + 8 + size)[0]
        if zlib.crc32(kind + payload) & 0xFFFFFFFF != crc:
            raise ValueError("invalid PNG checksum")
        if kind == b"IHDR":
            if position != 8 or size != 13 or struct.unpack_from(">II", payload) != (1280, 720):
                raise ValueError("unexpected PNG dimensions/header")
            header = True
        elif kind == b"IDAT":
            image_data = True
        elif kind == b"IEND":
            if size != 0 or end != len(raw) or not header or not image_data:
                raise ValueError("invalid PNG end")
            return raw
        position = end
    raise ValueError("PNG has no complete IEND")


def source_times(output: Path, mode: str, warnings: list[str]) -> tuple[dict[str, float], str]:
    times = {}
    path = output / "frame-times.csv"
    if path.is_file() and not path.is_symlink():
        try:
            with path.open(newline="", encoding="utf-8") as stream:
                for row in csv.DictReader(stream):
                    name = row.get("file", "")
                    try:
                        seconds = float(row.get("timeSeconds", ""))
                    except (TypeError, ValueError):
                        warnings.append("Ignored incomplete frame-times.csv row")
                        continue
                    if FRAME_NAME.fullmatch(name) and math.isfinite(seconds) and 0 <= seconds < 60:
                        times[name] = seconds
            if times:
                return times, "frame-times.csv"
        except (OSError, csv.Error, UnicodeError) as error:
            warnings.append("Could not finish reading frame-times.csv: " + str(error))
    # Capture uses sequential names in both modes. An interrupted file write
    # may precede its CSV append, so retain a truthful planned-time fallback.
    count = 5 if mode == "keyframes" else 1440
    return {f"{i:05d}.png": KEYFRAME_TIMES[i] if mode == "keyframes" else i / 24 for i in range(count)}, "capture-mode schedule (CSV unavailable)"


def collect(output: Path, mode: str) -> dict:
    if output.is_symlink():
        raise ValueError("Render output may not be a symlink")
    frames, review = output / "frames", output / "review-frames"
    if frames.is_symlink() or review.is_symlink():
        raise ValueError("Frame directories may not be symlinks")
    review.mkdir(parents=True, exist_ok=True)
    warnings = []
    names = sorted(p.name for p in frames.glob("*.png") if FRAME_NAME.fullmatch(p.name))
    times, time_source = source_times(output, mode, warnings)
    # Prefer an exact requested time. Never label the final available early
    # frame as a later scene that has not actually been rendered.
    selected = {}
    invalid = {}

    def add(name: str, reason: str) -> bool:
        if name in selected:
            if reason not in selected[name]["reasons"]:
                selected[name]["reasons"].append(reason)
            return True
        if name in invalid or len(selected) >= MAX_FRAMES:
            return False
        try:
            raw = complete_png(frames / name)
        except (OSError, ValueError) as error:
            invalid[name] = str(error)
            return False
        selected[name] = dict(file=name, timeSeconds=times.get(name), timeSource=time_source,
                              bytes=len(raw), sha256=hashlib.sha256(raw).hexdigest(), reasons=[reason])
        pending = review / (name + ".tmp")
        pending.write_bytes(raw)
        pending.replace(review / name)
        return True

    for name in names:
        if add(name, "first complete available frame"):
            break
    for name in reversed(names):
        if add(name, "last complete available frame"):
            break
    for seconds in REVIEW_TIMES:
        for name in names:
            if name in times and abs(times[name] - seconds) < 1 / 48:
                add(name, "requested scene time " + str(seconds) + " s")
                break
    if mode == "keyframes":
        # Five diagnostic frames include the adjacent 1/24 s frame used to
        # measure steady rendering cost separately from first-use setup.
        for name in names[:5]:
            add(name, "bounded diagnostic keyframe")
    # Remove only older PNG copies created by this helper in its dedicated
    # directory. Source frames and all other run outputs remain untouched.
    for previous in review.glob("*.png"):
        if FRAME_NAME.fullmatch(previous.name) and previous.name not in selected and not previous.is_symlink():
            previous.unlink()
    completion = output / ("keyframes-complete.json" if mode == "keyframes" else "render-complete.json")
    report = dict(schema=1, checkedUtc=datetime.now(timezone.utc).isoformat(), captureMode=mode,
                  status="review-frames-collected" if selected else "no-complete-frames-available",
                  availableFrameFiles=len(names), collectedFrames=len(selected), maxCollectedFrames=MAX_FRAMES,
                  requestedTimes=list(REVIEW_TIMES), completionReceiptPresent=completion.is_file(),
                  frames=[selected[name] for name in sorted(selected)], rejectedFrames=invalid,
                  warnings=warnings, appearanceApproved=False,
                  note="PNG bytes copied unchanged. Collection is not proof of a complete film or appearance approval.")
    (review / "review-frames.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    return report


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=ROOT / "arrival-render")
    parser.add_argument("--capture-mode", choices=("keyframes", "movie"), default="keyframes")
    args = parser.parse_args()
    report = collect(args.output, args.capture_mode)
    print("ARRIVAL_REVIEW_FRAMES mode=" + args.capture_mode + " available=" + str(report["availableFrameFiles"]) +
          " copied=" + str(report["collectedFrames"]) + " status=" + report["status"])


if __name__ == "__main__":
    main()
