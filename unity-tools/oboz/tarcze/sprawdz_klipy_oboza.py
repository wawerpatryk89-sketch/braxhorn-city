#!/usr/bin/env python3
"""Check all configured original strike slots against actual restored source files.

The active C# controller is the single source of truth. This is availability
preflight, not a Unity physical contact or visual-quality test.
"""
import json
import re
from pathlib import Path
ROOT = Path(__file__).resolve().parents[3]


def parse_slots(source):
    count = re.search(r"\bconst\s+int\s+LiczbaCiosow\s*=\s*(\d+)\s*;", source)
    block = re.search(r"\bClipCandidates\s*=\s*\{(.*?)\};", source, re.S)
    bone_block = re.search(r"\bStrikeBones\s*=\s*\{(.*?)\};", source, re.S)
    if not count or not block or not bone_block:
        raise ValueError("Brak deklaracji aktywnych slotów tarcz")
    n = int(count.group(1))
    slots = [re.findall(r'"([^"]+)"', row) for row in
             re.findall(r'new\s*\[\s*\]\s*\{([^}]+)\}', block.group(1))]
    bones = re.findall(r'"([^"]+)"', bone_block.group(1))
    if n != 4 or len(slots) != n or len(bones) != n or not all(slots):
        raise ValueError(f"Tarcze: wymagane 4 aktywne sloty, deklaracja={n}, klipy={len(slots)}, kosci={len(bones)}")
    if not all(b.endswith("Hand") for b in bones[:2]) or not all(b.endswith("Foot") for b in bones[2:]):
        raise ValueError("Tarcze: wymagane dwa ciosy rękami i dwa nogami")
    if len({c for row in slots for c in row}) != sum(map(len, slots)):
        raise ValueError("Tarcze: powtórzony klip w slotach")
    return list(zip(bones, slots))


def verify(source, base):
    slots = parse_slots(source)
    base = Path(base)
    doc = json.loads((base / "fighter.json").read_text(encoding="utf-8"))
    ids = {a["id"] for a in doc["actions"] if (base / a["file"]).is_file()
           and (base / a["file"]).stat().st_size > 0}
    missing = []
    for i, (bone, choices) in enumerate(slots):
        present = [c for c in choices if c in ids]
        label = f"slot={i+1} bone={bone}"
        print(label + ": " + (", ".join(present) if present else "BRAK KLIPU"))
        if not present:
            missing.append(label + " candidates=" + ",".join(choices))
    if missing:
        raise ValueError("APK zablokowane: brak oryginalnych klipów: " + "; ".join(missing))
    return len(slots)


def main():
    source = (ROOT / "unity-city/Assets/Oboz/BraxObozTarcze.cs").read_text(encoding="utf-8")
    base = ROOT / "unity-city/Assets/Source/Prywatne/Oboz/Arena/SourceData/BRAX"
    try:
        n = verify(source, base)
    except (ValueError, OSError, KeyError) as e:
        raise SystemExit("BŁĄD: " + str(e))
    from runpy import run_path
    run_path(str(ROOT / "unity-tools/oboz/animacje/sprawdz_ruchy_postaci.py"), run_name="__main__")
    print(f"BRAX_CAMP_PADS_CLIP_PREFLIGHT=PASS slots={n}; Unity contact and gameplay NOT_TESTED")


if __name__ == "__main__":
    main()
