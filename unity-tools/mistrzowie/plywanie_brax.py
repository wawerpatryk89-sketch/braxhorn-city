"""Restore the owner's water sources and attach the curves baked on Brax's original GLB."""
from pathlib import Path
import sys
import tempfile

CLIPS = {
    "WaterSwim": "Swimming", "WaterTread": "Treading Water", "WaterEdge": "Swimming To Edge",
    "WaterLadder": "Climbing Ladder", "WaterPull": "Climbing", "WaterDive": "Run To Dive",
}


def restore(root):
    sys.path.insert(0, str(root / "unity-tools/wideo"))
    from install_braxhorn_wideo import open_pack
    pack = root / "unity-city/Prywatne/braxhorn-mistrzowie-plywanie-20261205"
    with tempfile.TemporaryDirectory() as tmp:
        extracted = open_pack(pack, tmp)
        if not extracted:
            raise RuntimeError("Brak zweryfikowanej paczki animacji wodnych")
        return (extracted / "BraxWater.tracks").read_bytes()


def attach(hero, buffer, tracks, source_hash):
    from prepare_brax import read_glb
    data, payload = read_glb(tracks)
    if data["extras"]["braxSource"] != source_hash:
        raise ValueError("Kości ruchów wodnych należą do innej wersji Braxa")
    if [a["name"] for a in data["animations"]] != list(CLIPS):
        raise ValueError("Niepełny zestaw animacji wodnych")
    buffer.extend(b"\0" * (-len(buffer) % 4))
    offset = len(buffer)
    start_view = len(hero["bufferViews"])
    start_accessor = len(hero["accessors"])
    buffer.extend(payload)
    for v in data["bufferViews"]:
        hero["bufferViews"].append(dict(v, byteOffset=offset + v.get("byteOffset", 0)))
    for a in data["accessors"]:
        hero["accessors"].append(dict(a, bufferView=a["bufferView"] + start_view))
    for animation in data["animations"]:
        for sampler in animation["samplers"]:
            sampler["input"] += start_accessor
            sampler["output"] += start_accessor
        hero["animations"].append(animation)
