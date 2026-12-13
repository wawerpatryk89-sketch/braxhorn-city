"""Isolate the hospital and police station from the owner's pinned original Estate export.
Reuse vertex attributes, materials, door pivots and original collision volumes.
The export (run 40840263799, source 260a5897) merges walls by material across
the entire map in dev/osiedle/world.js. Selecting whole nodes loses walls.
"""
import hashlib
from copy import deepcopy
import shutil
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
RECEIPT_ID = 692239014
RECEIPT_DIGEST = "0ab895038e63c97a9efc86b6a104384a61af6391771a1228f83b857f15aee569"
ARCHIVE_NAME = "braxhorn-original-city-estate-unity6.zip"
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
    return (abs(x - 86) <= 21.0) & (z - cz >= -16.4) & (z - cz <= 18.7)


def accessor(g, read, index):
    a = g["accessors"][index]
    if "sparse" in a:
        raise ValueError("Unexpected sparse Estate geometry")
    view = g["bufferViews"][a["bufferView"]]
    fmt = np.dtype({5120: "i1", 5121: "u1", 5122: "<i2", 5123: "<u2", 5125: "<u4", 5126: "<f4"}[a["componentType"]])
    cols = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[a["type"]]
    return np.ndarray((a["count"], cols), fmt, buffer=read(view), offset=a.get("byteOffset", 0),
                      strides=(view.get("byteStride", fmt.itemsize * cols), fmt.itemsize))


def wall_collisions(boxes, cz):
    # dev/osiedle/civic.js (260a5897). Six distinct wall sections, 35 cm thick.
    # The two front and two rear panels stop 2 m short of the door axis.
    required = [(x, cz, .35, 30) for x in (66, 106)]
    required += [(x, z, 18, .35) for x in (75, 97) for z in (cz-15, cz+15)]

    def matches(b, x, z, w, d):
        return (b["bottom"] <= .05 and b["top"] >= 4.45
                and abs((b["minX"]+b["maxX"])/2-x) <= .2 and abs((b["minZ"]+b["maxZ"])/2-z) <= .2
                and abs(b["maxX"]-b["minX"]-w) <= .25 and abs(b["maxZ"]-b["minZ"]-d) <= .25)
    return all(any(matches(b, *section) for b in boxes) for section in required)


def isolate(g, manifest, cz, target, read):
    out = {"asset": g["asset"], "scene": 0, "scenes": [{"nodes": []}], "nodes": [],
           "accessors": [], "bufferViews": [], "meshes": []}
    for k in ("extensionsUsed", "extensionsRequired"):
        if k in g:
            out[k] = g[k]
    copies, binary = {}, bytearray()
    # R2 replaces the old police office and its steps in PoliceInterior.
    doors = [d for d in manifest["doors"] if inside(d["x"], d["z"], cz) and d["id"] != "police-office"]
    prefix = "hospital" if cz == SITES["szpital"] else "police"
    required = {prefix + "-front", prefix + "-rear"}
    if prefix == "hospital":
        required.update(f"hospital-room-{side}-{z}" for side in (-1, 1) for z in (6.5, 16.5))
    if {d["id"] for d in doors} != required or not all(d["leaves"] for d in doors):
        raise ValueError(f"Missing Estate entrances for {target.stem}")
    leaves = {leaf["name"] for d in doors for leaf in d["leaves"]}
    chosen = set()
    walls = set()
    # The pinned dev/osiedle/level.js places beds, waiting chairs and a
    # wheelchair at these centres, in metres before glTFast mirrors X.
    # Test selected vertices, not names, mesh counts or batch bounds.
    missing = set()
    if prefix == "hospital":
        missing.update((x, z, 1.15) for x in (75, 97) for z in (6, 16))
        missing.update((x, 25, .65) for x in (93, 97, 101))
        missing.add((102, 23, .75))

    def reference(kind, idx):
        key = kind, idx
        if key in copies:
            return copies[key]
        obj = deepcopy(g[kind][idx])
        records = out.setdefault(kind, [])
        copies[key] = len(records)
        records.append(obj)
        if kind == "meshes":
            for part in obj["primitives"]:
                for slot, i in part["attributes"].items():
                    part["attributes"][slot] = reference("accessors", i)
                if "indices" in part:
                    part["indices"] = reference("accessors", part["indices"])
                if "material" in part:
                    part["material"] = reference("materials", part["material"])
        elif kind == "accessors":
            obj["bufferView"] = reference("bufferViews", obj["bufferView"])
        elif kind == "bufferViews":
            binary.extend(bytes(-len(binary) % 4))
            offset = len(binary)
            binary.extend(read(obj))
            obj.update(buffer=0, byteOffset=offset)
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
        return copies[key]

    def store_array(template, values):
        binary.extend(bytes(-len(binary) % 4))
        view = dict(buffer=0, byteOffset=len(binary), byteLength=values.nbytes)
        binary.extend(values.tobytes())
        a = dict(template, bufferView=len(out["bufferViews"]), byteOffset=0, count=len(values),
                 min=values.min(axis=0).tolist(), max=values.max(axis=0).tolist())
        out["bufferViews"].append(view)
        out["accessors"].append(a)
        return len(out["accessors"]) - 1

    def clipped_mesh(index, world, door):
        # Full source triangles only. Long streets, surrounding paving and the
        # estate-wide ground cannot become an invisible second city floor.
        retained = []
        for part in g["meshes"][index]["primitives"]:
            if part.get("mode", 4) != 4:
                raise ValueError("Unexpected non-triangle Estate primitive")
            attrs = part["attributes"]
            positions = accessor(g, read, attrs["POSITION"])
            points = positions @ world[:3, :3].T + world[:3, 3]
            x, y, z = points.T
            keep = inside(x, z, cz) & (y >= -.31) & (y <= 7.01)
            if door:
                keep[:] = True
            elif not np.any(keep):
                continue
            elif np.max(y) > 1 and np.ptp(x) < 4 and np.ptp(z) < 4 and inside(x.mean(), z.mean(), cz):
                # A tree crown can extend beyond the kerb. Keep its leaves intact.
                keep[:] = True
            indices = (accessor(g, read, part["indices"]).ravel() if "indices" in part
                       else np.arange(len(positions))).reshape(-1, 3)
            selected = indices[keep[indices].all(axis=1)]
            if not len(selected):
                continue
            if missing and not door:
                # The slab is 5 cm high. The supplied models start at 8 cm.
                interior = points[selected.ravel()]
                interior = interior[(interior[:, 1] > .075) & (interior[:, 1] < 2)]
                for cx, z0, width in tuple(missing):
                    if np.any((abs(interior[:, 0]-cx) <= width/2+.05) & (abs(interior[:, 2]-z0) <= 1.45)):
                        missing.remove((cx, z0, width))
            # Test actual triangles along each boundary. Endpoints belonging
            # only to the perpendicular wall cannot count as a missing side.
            if len(y) and np.ptp(y) >= 4.45:
                for axis, coord in ((0, 66), (0, 106), (2, cz-15), (2, cz+15)):
                    face = selected[(np.abs(points[:, axis]-coord) <= .19)[selected].all(axis=1)]
                    if not len(face):
                        continue
                    tris = points[face]
                    long = np.ptp(tris[:, :, 2-axis], axis=1) >= (29 if axis == 0 else 17.9)
                    for tri in tris[long & (np.ptp(tris[:, :, 1], axis=1) >= 4.45)]:
                        wing = 0 if axis == 0 else int(tri[:, 0].mean() > 86)
                        walls.add((axis, coord, wing))
            retained.append((part, selected, positions, np.all(keep)))
        if not retained:
            return None
        # Keep unchanged meshes and their shared buffers byte-for-byte. Only
        # rebuild indices for a material batch that crosses the boundary.
        if len(retained) == len(g["meshes"][index]["primitives"]) and all(r[3] for r in retained):
            return reference("meshes", index)
        parts = []
        for part, selected, positions, _ in retained:
            attrs = part["attributes"]
            used, remap = np.unique(selected.ravel(), return_inverse=True)
            p = {"attributes": {}}
            for slot, i in attrs.items():
                values = positions if slot == "POSITION" else accessor(g, read, i)
                p["attributes"][slot] = store_array(g["accessors"][i], values[used])
            p["indices"] = store_array({"componentType": 5125, "type": "SCALAR"}, remap.astype("<u4").reshape(-1, 1))
            if "material" in part:
                p["material"] = reference("materials", part["material"])
            parts.append(p)
        out["meshes"].append(dict(g["meshes"][index], primitives=parts))
        return len(out["meshes"]) - 1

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
            mesh = clipped_mesh(node["mesh"], world, door)
            if mesh is not None:
                result["mesh"] = mesh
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
    if missing:
        raise ValueError(f"Incomplete Estate furnishings for {target.stem} at {sorted(missing)}")
    if (len(walls) != 6 or not wall_collisions(boxes, cz)
            or not leaves.issubset({n.get("name") for n in out["nodes"]})):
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
    with archive.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest() != DIGEST:
            raise ValueError("Estate archive digest mismatch")
    with zipfile.ZipFile(archive) as z, tempfile.TemporaryFile() as raw:
        def member(name):
            path, = (n for n in z.namelist() if n.rsplit("/", 1)[-1] == name)
            return path
        manifest = json.loads(z.read(member("estate-manifest.json")))
        with z.open(member("braxhorn-estate.glb")) as f:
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
        out.mkdir(exist_ok=True, parents=True)
        for name, cz in SITES.items():
            isolate(g, manifest, cz, out / (name + ".gltf"), read)


def download(asset_id, path):
    url = f"repos/{os.environ['GITHUB_REPOSITORY']}/releases/assets/{asset_id}"
    with path.open("wb") as f:
        subprocess.run(["gh", "api", url, "-H", "Accept: application/octet-stream"], stdout=f, check=True)


def build_pair(out=OUT):
    # Work outside Assets. A failed second extraction must not publish the first.
    with tempfile.TemporaryDirectory(dir=out.parents[4]) as tmp:
        folder = Path(tmp)
        receipt_path = folder / "receipt.json"
        download(RECEIPT_ID, receipt_path)
        if hashlib.sha256(receipt_path.read_bytes()).hexdigest() != RECEIPT_DIGEST:
            raise ValueError("Wrong original import receipt digest")
        receipt = json.loads(receipt_path.read_text())
        if receipt.get("engine") != "Unity6" or receipt.get("isDraft") is not True:
            raise ValueError("Unexpected original import receipt")
        source, = (s for s in receipt["sources"] if s["sourceRun"] == 40840263799)
        if source["name"] != ARCHIVE_NAME or source["sha256"] != DIGEST:
            raise ValueError("Wrong original Estate export")
        archive = folder / ARCHIVE_NAME
        download(ARCHIVE_ID, archive)
        prepared = folder / "pair"
        prepare(archive, prepared)
        out.parent.mkdir(parents=True, exist_ok=True)
        if out.exists():
            out.rename(folder / "previous")
        try:
            prepared.rename(out)
        except OSError:
            if (folder / "previous").exists():
                (folder / "previous").rename(out)
            raise


if __name__ == "__main__":
    build_pair()
