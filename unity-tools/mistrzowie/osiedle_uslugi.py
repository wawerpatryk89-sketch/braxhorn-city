"""Isolate the hospital and police station from the owner's pinned original Estate export.
Keep the original buffers, materials, door pivots and coordinates. No whole estate in Unity.
"""
import hashlib
import itertools
import json
import os
from pathlib import Path
import struct
import subprocess
import tempfile
import zipfile

import numpy as np

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "unity-city/Assets/Source/Claude/Osiedle/Uslugi"
ARCHIVE_ID = 692239011
DIGEST = "0bdd6b1bea919e44e10157493e40de567bb64e538328146d36da0636ab23f814"
SITES = {"szpital": 14, "komisariat": -42}


def matrix(node):
    if "matrix" in node:
        return np.array(node["matrix"], dtype=float).reshape(4, 4).T
    x, y, z, w = node.get("rotation", [0, 0, 0, 1])
    m = np.eye(4)
    m[:3, :3] = np.array([
        [1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
        [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
        [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]]) * node.get("scale", [1, 1, 1])
    m[:3, 3] = node.get("translation", [0, 0, 0])
    return m


def inside(x, z, cz):
    # glTFast mirrors source X at import. The original Unity centres are (-86,14), (-86,-42).
    return abs(x - 86) <= 21.0 and -16.4 <= z - cz <= 18.7


def isolate(g, manifest, cz, target, read):
    from copy import deepcopy
    out = {"asset": g["asset"], "scene": 0, "scenes": [{"nodes": []}], "nodes": []}
    for k in ("extensionsUsed", "extensionsRequired"):
        if k in g:
            out[k] = g[k]
    copies, binary = {}, bytearray()
    doors = [d for d in manifest["doors"] if inside(d["x"], d["z"], cz)]
    leaves = {leaf["name"] for d in doors for leaf in d["leaves"]}
    chosen = set()

    def reference(kind, idx):
        key = kind, idx
        if key in copies:
            return copies[key]
        obj = deepcopy(g[kind][idx])
        records = out.setdefault(kind, [])
        copies[key] = len(records)
        records.append(obj)
        if kind == "meshes":
            for p in obj["primitives"]:
                for slot, access in p["attributes"].items():
                    p["attributes"][slot] = reference("accessors", access)
                if "indices" in p:
                    p["indices"] = reference("accessors", p["indices"])
                if "material" in p:
                    p["material"] = reference("materials", p["material"])
        elif kind == "materials":
            def textures(d):
                for name, v in d.items():
                    if isinstance(v, dict):
                        if name.endswith("Texture") and "index" in v:
                            v["index"] = reference("textures", v["index"])
                        else:
                            textures(v)
            textures(obj)
        elif kind == "textures":
            obj["source"] = reference("images", obj["source"])
            if "sampler" in obj:
                obj["sampler"] = reference("samplers", obj["sampler"])
        elif kind == "images":
            view = g["bufferViews"][obj.pop("bufferView")]
            data = read(view)
            suffix = ".png" if obj.get("mimeType") == "image/png" else ".jpg"
            name = hashlib.sha256(data).hexdigest() + suffix
            (target.parent / name).write_bytes(data)
            obj["uri"] = name
            obj.pop("mimeType", None)
        elif kind == "accessors":
            if "sparse" in obj:
                raise ValueError("Unexpected sparse Estate geometry")
            if "bufferView" in obj:
                obj["bufferView"] = reference("bufferViews", obj["bufferView"])
        elif kind == "bufferViews":
            binary.extend(bytes(-len(binary) % 4))
            offset = len(binary)
            binary.extend(read(obj))
            obj.update(buffer=0, byteOffset=offset)
        return copies[key]

    def visit(index, parent, door=False):
        node = g["nodes"][index]
        name = node.get("name", "")
        if name.startswith("DoorLeaf_"):
            if name not in leaves:
                return None
            door = True
        world = parent @ matrix(node)
        children = [i for c in node.get("children", []) if (i := visit(c, world, door)) is not None]
        result = {k: v for k, v in node.items() if k not in ("mesh", "children")}
        if children:
            result["children"] = children
        if "mesh" in node:
            corners = []
            for p in g["meshes"][node["mesh"]]["primitives"]:
                a = g["accessors"][p["attributes"]["POSITION"]]
                corners.extend(itertools.product(*zip(a["min"], a["max"]), [1]))
            pts = (world @ np.array(corners).T).T
            lo, hi = pts.min(axis=0), pts.max(axis=0)
            x, y, z, _ = (lo + hi) / 2
            if door or (inside(x, z, cz) and -.3 <= y <= 7 and hi[0]-lo[0] <= 44 and hi[2]-lo[2] <= 36):
                result["mesh"] = reference("meshes", node["mesh"])
                chosen.add(name)
        if not children and "mesh" not in result:
            return None
        out["nodes"].append(result)
        return len(out["nodes"])-1

    for i in g["scenes"][g.get("scene", 0)]["nodes"]:
        root = visit(i, np.eye(4))
        if root is not None:
            out["scenes"][0]["nodes"].append(root)
    boxes = [b for b in manifest["collision"]["boxes"]
             if inside((b["minX"]+b["maxX"])/2, (b["minZ"]+b["maxZ"])/2, cz)
             and b["maxX"]-b["minX"] <= 44 and b["maxZ"]-b["minZ"] <= 36]
    if not binary or len(chosen) < 5 or not boxes or not leaves or not leaves.issubset({n.get("name") for n in out["nodes"]}):
        raise ValueError(f"Incomplete Estate source for {target.stem}: {len(chosen)} meshes, {len(boxes)} boxes, {len(leaves)} door leaves")
    data = {"doors": doors, "boxes": boxes,
            "collisionMeshes": [m["name"] for m in manifest["meshes"]
                                if m["name"] in chosen and m["collider"] and not m["dynamicDoor"]]}
    out["buffers"] = [{"byteLength": len(binary), "uri": target.stem + ".bin"}]
    target.with_suffix(".bin").write_bytes(binary)
    target.with_suffix(".json").write_text(json.dumps(data))
    target.write_text(json.dumps(out))
    print("OSIEDLE_USLUGI", target.stem, "meshes", len(chosen), "boxes", len(boxes), "doors", len(doors))


def prepare(archive, out=OUT):
    out.mkdir(exist_ok=True, parents=True)
    with archive.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest() != DIGEST:
            raise ValueError("Estate archive digest mismatch")
    with zipfile.ZipFile(archive) as z, tempfile.TemporaryFile() as raw:
        import shutil
        manifest = json.loads(z.read("estate-manifest.json"))
        with z.open("braxhorn-estate.glb") as f:
            shutil.copyfileobj(f, raw, 2**20)
        raw.seek(0)
        magic, version, _, size, kind = struct.unpack("<4sIII4s", raw.read(20))
        if (magic, version, kind) != (b"glTF", 2, b"JSON"):
            raise ValueError("Invalid Estate GLB header")
        g = json.loads(raw.read(size))
        length, kind = struct.unpack("<I4s", raw.read(8))
        if kind != b"BIN\x00":
            raise ValueError("Missing Estate GLB data")
        def read(view):
            offset, n = view.get("byteOffset", 0), view["byteLength"]
            if view["buffer"] != 0 or offset < 0 or offset+n > length:
                raise ValueError("Invalid Estate buffer range")
            raw.seek(28+size+offset)
            data = raw.read(n)
            if len(data) != n:
                raise ValueError("Short read")
            return data
        for name, cz in SITES.items():
            isolate(g, manifest, cz, out / (name + ".gltf"), read)


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as tmp:
        path = Path(tmp) / "source.zip"
        with path.open("wb") as f:
            subprocess.run(["gh", "api", f"repos/{os.environ['GITHUB_REPOSITORY']}/releases/assets/{ARCHIVE_ID}",
                            "-H", "Accept: application/octet-stream"], stdout=f, check=True)
        prepare(path)
