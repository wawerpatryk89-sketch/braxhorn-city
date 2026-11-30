#!/usr/bin/env python3
"""Poly Haven (CC0) furniture for the bunker's office and workshop, as one .glb each beside the owner's models.

Owner 30.11 01:45: "dwa te fotele … taborety, jakieś sofy, takie te stare. Tam przed nim jakiś mały stolik daje ładny … z
Polyheaven ściągnij". The 2K glTF of each (its .bin, its maps) packed into a .glb (the buffers and images embedded as they are)
so przygotuj_bunkier.py takes it like the owner's own. Poly Haven models are in real metres.

    python3 polyhaven_meble.py <folder>
"""
import json, struct, sys, urllib.request
from pathlib import Path
UA = {"User-Agent": "BRAXHORN-CITY-Unity6-PolyHaven-CC0-Staging/1.0"}
MEBLE = ("Sofa_01", "coffee_table_round_01", "WoodenTable_02", "folding_wooden_stool", "metal_stool_01", "industrial_storage_cart",
         "metal_tool_chest", "bench_vice_01", "Barrel_01", "worn_metal_rack", "portable_welding_cart", "covered_car", "oil_tin")


def get(u): return urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=120).read()


def glb(slug, out):
    f = json.loads(get("https://api.polyhaven.com/files/" + slug))["gltf"]["2k"]["gltf"]
    js = json.loads(get(f["url"]))
    pliki = {k: get(v["url"]) for k, v in f["include"].items()}
    blob, widoki = b"", []
    def dodaj(data):
        nonlocal blob
        blob += b"\x00" * ((4 - len(blob) % 4) % 4); off = len(blob); blob += data; return off
    # the buffers one after another in the BIN chunk; their views moved by each buffer's offset
    przes = []
    for b in js["buffers"]: przes.append(dodaj(pliki[b["uri"]]))
    for v in js["bufferViews"]: v["byteOffset"] = v.get("byteOffset", 0) + przes[v.get("buffer", 0)]; v["buffer"] = 0
    for im in js.get("images", []):
        data = pliki[im.pop("uri")]
        js["bufferViews"].append({"buffer": 0, "byteOffset": dodaj(data), "byteLength": len(data)})
        im["bufferView"] = len(js["bufferViews"]) - 1; im["mimeType"] = "image/png" if data[:4] == b"\x89PNG" else "image/jpeg"
    js["buffers"] = [{"byteLength": len(blob)}]
    raw = json.dumps(js, separators=(",", ":")).encode(); raw += b" " * ((4 - len(raw) % 4) % 4); blob += b"\x00" * ((4 - len(blob) % 4) % 4)
    body = struct.pack("<II", len(raw), 0x4E4F534A) + raw + struct.pack("<II", len(blob), 0x004E4942) + blob
    out.write_bytes(struct.pack("<III", 0x46546C67, 2, 12 + len(body)) + body)


if __name__ == "__main__":
    d = Path(sys.argv[1]); d.mkdir(parents=True, exist_ok=True)
    for s in MEBLE:
        p = d / ("polyhaven_%s.glb" % s)
        if not p.exists(): glb(s, p)
        print("PH", s, p.stat().st_size)
