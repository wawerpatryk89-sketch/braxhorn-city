"""Blender-only minimal retarget: original idle, walk, seated and rise for eight original rigs."""
import argparse
import gzip
import importlib.util
import json
from pathlib import Path
import sys


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--repo", type=Path, required=True)
    parser.add_argument("--project", type=Path, required=True)
    parser.add_argument("--donors", type=Path, required=True)
    args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
    source = args.repo / "unity-tools/oboz/animacje/blender/camp_motion.py"
    spec = importlib.util.spec_from_file_location("arrival_camp_motion", source)
    motion = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(motion)
    models = {}
    for fid in ("BRAX", "NYXA", "VEXA", "KROV", "BEAR", "NINA", "DANNY", "BOSS"):
        with gzip.open(args.project / "Assets/ArrivalSource/League" / fid / "model.bytes", "rt") as f:
            models[fid] = json.load(f)["nodes"]
    clips = {
        "CAMP_REST": motion.IDLE_FILE,
        "CAMP_WALK": motion.WALK_FILE,
        "ARRIVAL_SEATED": "TrainerCamp_SeatedIdle_ca846248da90.fbx",
        "ARRIVAL_RISE": "TrainerCamp_RiseFromSeat_1d337c91ba86.fbx",
    }
    for clip, name in clips.items():
        # Existing retarget preserves each original rig, mesh, bone lengths and proportions.
        # Seated hips are subsequently snapped to actual seat anchors by ArrivalCast.
        take = motion.samples(args.donors / name, clip)
        for fid, rows in models.items():
            out = args.project / "Assets/ArrivalSource/Motion" / fid / (clip + ".bytes")
            out.parent.mkdir(parents=True, exist_ok=True)
            out.write_bytes(motion.retarget(rows, take, clip))
            print("ARRIVAL_MOTION", fid, clip, "frames=" + str(len(take[1])), "bytes=" + str(out.stat().st_size))
    print("ARRIVAL_MOTION_READY original_rigs=8 clips=32 combat_clips=0")


if __name__ == "__main__":
    main()
