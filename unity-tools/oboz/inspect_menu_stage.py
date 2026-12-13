#!/usr/bin/env python3
"""Read the existing restored menu; never modify assets or installation manifests.

The JSON distinguishes byte integrity, source lineage and image dimensions.
It does not claim that Unity imported those dimensions or that a phone rendered
the menu correctly. No private model/image bytes are written to the report.
"""
import argparse
import hashlib
import io
import json
from pathlib import Path
import struct
import sys
import zlib

REPO = Path(__file__).resolve().parents[2]
IDS = ("schabowy", "stek", "kurczak", "losos", "spaghetti", "woda", "sok", "kawa", "koktajl")
COMPONENTS = {5120: 1, 5121: 1, 5122: 2, 5123: 2, 5125: 4, 5126: 4}
WIDTHS = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}


def sha(data):
    return hashlib.sha256(data).hexdigest()


def require(condition, message):
    if not condition:
        raise ValueError(message)


def integer(value, label, minimum=0):
    require(type(value) is int and value >= minimum, "Invalid " + label)
    return value


def json_bytes(data):
    def reject(value):
        raise ValueError("Non-finite JSON number: " + value)
    return json.loads(data, parse_constant=reject)


def image_header(data):
    """Validate PNG chunks or JPEG headers/SOF/EOI; do not decode pixel arrays."""
    if data.startswith(b"\x89PNG\r\n\x1a\n"):
        pos, dimensions, image_data, ended = 8, None, False, False
        while pos < len(data):
            require(pos + 12 <= len(data), "Truncated PNG chunk")
            size = struct.unpack_from(">I", data, pos)[0]
            kind = data[pos+4:pos+8]
            end = pos + 12 + size
            require(end <= len(data), "PNG chunk outside image")
            raw = data[pos+8:pos+8+size]
            expected = struct.unpack_from(">I", data, pos+8+size)[0]
            require(zlib.crc32(kind + raw) & 0xffffffff == expected, "PNG CRC mismatch")
            if dimensions is None:
                require(kind == b"IHDR" and size == 13, "PNG must start with IHDR")
                width, height, depth, colour, compression, filtering, interlace = struct.unpack(">IIBBBBB", raw)
                allowed = {0: (1, 2, 4, 8, 16), 2: (8, 16), 3: (1, 2, 4, 8), 4: (8, 16), 6: (8, 16)}
                require(width > 0 and height > 0 and depth in allowed.get(colour, ()), "Invalid PNG dimensions/type")
                require(compression == filtering == 0 and interlace in (0, 1), "Unsupported PNG header")
                dimensions = (width, height)
            elif kind == b"IHDR":
                raise ValueError("Duplicate PNG IHDR")
            if kind == b"IDAT":
                image_data = True
            if kind == b"IEND":
                require(size == 0 and end == len(data), "Invalid PNG end")
                ended = True
                break
            pos = end
        require(ended and image_data, "Incomplete PNG")
        return {"format": "PNG", "size": list(dimensions), "pixel_decode_verified": False}
    require(data.startswith(b"\xff\xd8") and data.endswith(b"\xff\xd9"), "Unsupported/truncated JPEG or PNG")
    pos, dimensions = 2, None
    sof = {0xc0, 0xc1, 0xc2, 0xc3, 0xc5, 0xc6, 0xc7, 0xc9, 0xca, 0xcb, 0xcd, 0xce, 0xcf}
    while pos < len(data)-2:
        require(data[pos] == 0xff, "Invalid JPEG marker")
        while pos < len(data) and data[pos] == 0xff:
            pos += 1
        require(pos < len(data), "Truncated JPEG marker")
        marker = data[pos]
        pos += 1
        require(marker not in (0, 0xd8, 0xd9), "Unexpected JPEG marker")
        if marker == 1 or 0xd0 <= marker <= 0xd7:
            continue
        require(pos+2 <= len(data), "Truncated JPEG segment")
        size = struct.unpack_from(">H", data, pos)[0]
        require(size >= 2 and pos+size <= len(data)-2, "JPEG segment outside image")
        if marker in sof:
            require(size >= 8, "Truncated JPEG SOF")
            depth, height, width, channels = struct.unpack_from(">BHHB", data, pos+2)
            require(0 < depth <= 16 and width > 0 and height > 0 and channels > 0, "Invalid JPEG SOF")
            require(size == 8+3*channels, "Invalid JPEG component table")
            require(dimensions in (None, (width, height)), "Conflicting JPEG SOF")
            dimensions = (width, height)
        if marker == 0xda:
            require(dimensions is not None, "JPEG scan before SOF")
            require(size >= 6 and size == 6+2*data[pos+2], "Invalid JPEG scan header")
            return {"format": "JPEG", "size": list(dimensions), "pixel_decode_verified": False}
        pos += size
    raise ValueError("JPEG has no scan")


def inspect_image(data):
    # Pillow is already pinned in the camp source preparation workflow. It
    # validates the compressed pixel stream too; dimensions never come from a
    # filename or an assumed 1K/4K tier. Only the pixel digest is reported.
    from PIL import Image, __version__ as pillow_version
    result = image_header(data)
    with Image.open(io.BytesIO(data)) as picture:
        picture.load()
        require(list(picture.size) == result["size"], "Image decoder/header dimensions differ")
        rgba = picture.convert("RGBA")
        result.update(pixel_decode_verified=True, decoded_rgba_sha256=sha(rgba.tobytes()),
                      decoded_pixel_mode="RGBA", decoder="Pillow " + pillow_version)
    return result


def glb(data):
    require(len(data) >= 20, "Truncated GLB header")
    magic, version, length = struct.unpack_from("<4sII", data)
    require(magic == b"glTF" and version == 2 and length == len(data), "Invalid GLB header/length")
    pos, chunks = 12, []
    while pos < len(data):
        require(pos+8 <= len(data), "Truncated GLB chunk header")
        size, kind = struct.unpack_from("<II", data, pos)
        require(size % 4 == 0 and pos+8+size <= len(data), "GLB chunk outside file/alignment")
        chunks.append((kind, memoryview(data)[pos+8:pos+8+size]))
        pos += 8+size
    require(chunks and chunks[0][0] == 0x4e4f534a, "GLB first chunk must be JSON")
    require(sum(k == 0x4e4f534a for k, _ in chunks) == 1, "Duplicate GLB JSON")
    require(sum(k == 0x004e4942 for k, _ in chunks) == 1, "GLB requires one BIN chunk")
    doc = json_bytes(bytes(chunks[0][1]))
    require(doc.get("asset", {}).get("version") == "2.0", "Invalid glTF version")
    binary = next(b for k, b in chunks if k == 0x004e4942)
    buffers = doc.get("buffers", [])
    require(len(buffers) == 1 and "uri" not in buffers[0], "Only the embedded GLB buffer is inspected")
    declared = integer(buffers[0].get("byteLength"), "buffer length")
    require(declared <= len(binary) <= declared+3, "GLB BIN length differs from declared buffer")
    for view in doc.get("bufferViews", []):
        require(view.get("buffer", 0) == 0 and not view.get("extensions"), "Unsupported/compressed bufferView")
        offset = integer(view.get("byteOffset", 0), "bufferView offset")
        size = integer(view.get("byteLength"), "bufferView length", 1)
        require(offset+size <= declared, "bufferView outside declared buffer")
        if "byteStride" in view:
            stride = integer(view["byteStride"], "byteStride", 4)
            require(stride <= 252 and stride % 4 == 0, "Invalid glTF byteStride")
    return doc, binary


def accessor(doc, binary, index):
    all_accessors = doc.get("accessors", [])
    index = integer(index, "accessor index")
    require(index < len(all_accessors), "Missing accessor")
    item = all_accessors[index]
    require("sparse" not in item and "bufferView" in item, "Sparse/implicit accessor is not verified")
    component = item.get("componentType")
    require(component in COMPONENTS, "Unknown accessor component type")
    kind, count = item.get("type"), integer(item.get("count"), "accessor count", 1)
    if kind in WIDTHS:
        element = WIDTHS[kind]*COMPONENTS[component]
    else:
        require(kind in ("MAT2", "MAT3", "MAT4"), "Unknown accessor type")
        columns = int(kind[-1])
        element = columns*((columns*COMPONENTS[component]+3)//4*4)
    require(type(item.get("normalized", False)) is bool, "Invalid normalized flag")
    view_index = integer(item["bufferView"], "accessor bufferView")
    require(view_index < len(doc.get("bufferViews", [])), "Missing accessor bufferView")
    view = doc["bufferViews"][view_index]
    offset = integer(item.get("byteOffset", 0), "accessor offset")
    stride = view.get("byteStride", element)
    require(stride >= element and stride % COMPONENTS[component] == 0, "Invalid accessor stride")
    start = view.get("byteOffset", 0)+offset
    require(start % COMPONENTS[component] == 0, "Misaligned accessor")
    require(offset+(count-1)*stride+element <= view["byteLength"], "Accessor outside bufferView")
    digest = hashlib.sha256()
    if stride == element:
        digest.update(binary[start:start+count*element])
    else:
        for i in range(count):
            at = start+i*stride
            digest.update(binary[at:at+element])
    result = {"accessor_index": index, "componentType": component, "type": kind,
              "count": count, "normalized": item.get("normalized", False),
              "min": item.get("min"), "max": item.get("max"), "status": "verified",
              "element_bytes": element, "byte_stride": stride,
              "packed_bytes": count*element, "packed_sha256": digest.hexdigest()}
    return result


def describe_glb(data):
    doc, binary = glb(data)
    # Check every accessor, including any not referenced by a mesh primitive.
    parsed = [accessor(doc, binary, i) for i in range(len(doc.get("accessors", [])))]
    geometries, bindings, vertices, triangles = [], [], 0, 0
    for mi, mesh in enumerate(doc.get("meshes", [])):
        for pi, primitive in enumerate(mesh.get("primitives", [])):
            require(not primitive.get("extensions"), "Compressed primitive is not verified")
            attrs = primitive.get("attributes", {})
            require("POSITION" in attrs, "Mesh has no POSITION")
            refs = dict(attrs)
            if "indices" in primitive:
                refs["indices"] = primitive["indices"]
            rows = {}
            for semantic, idx in sorted(refs.items()):
                idx = integer(idx, "primitive accessor")
                require(idx < len(parsed), "Primitive accessor missing")
                row = dict(parsed[idx], mesh=mi, primitive=pi, semantic=semantic)
                geometries.append(row)
                rows[semantic] = row
            vertex_count = rows["POSITION"]["count"]
            require(rows["POSITION"]["type"] == "VEC3", "Invalid POSITION shape")
            require(all(r["count"] == vertex_count for s, r in rows.items() if s != "indices"), "Attribute counts differ")
            if "indices" in rows:
                require(rows["indices"]["type"] == "SCALAR" and rows["indices"]["componentType"] in (5121, 5123, 5125), "Invalid index accessor")
                idx = doc["accessors"][primitive["indices"]]
                view = doc["bufferViews"][idx["bufferView"]]
                start = view.get("byteOffset", 0)+idx.get("byteOffset", 0)
                size = COMPONENTS[idx["componentType"]]
                stride = view.get("byteStride", size)
                fmt = {5121: "<B", 5123: "<H", 5125: "<I"}[idx["componentType"]]
                require(all(struct.unpack_from(fmt, binary, start+i*stride)[0] < vertex_count
                            for i in range(idx["count"])), "Mesh index exceeds vertex count")
            material = primitive.get("material")
            require(material is None or (type(material) is int and 0 <= material < len(doc.get("materials", []))), "Invalid primitive material")
            mode = primitive.get("mode", 4)
            require(type(mode) is int and 0 <= mode <= 6, "Invalid primitive mode")
            vertices += vertex_count
            if mode == 4:
                indices = rows.get("indices", rows["POSITION"])["count"]
                require(indices % 3 == 0, "Incomplete triangle indices")
                triangles += indices//3
            bindings.append({"mesh": mi, "primitive": pi, "material": material, "mode": mode,
                             "attributes": attrs, "indices": primitive.get("indices"), "extensions": {}})
    require(geometries, "GLB has no inspected mesh")
    roles = {}
    def walk(value, key=""):
        if isinstance(value, dict):
            if key.endswith("Texture") and "index" in value:
                idx = integer(value["index"], "material texture index")
                require(idx < len(doc.get("textures", [])), "Missing material texture")
                texture = doc["textures"][idx]
                require("source" in texture and not texture.get("extensions"), "Texture extension is not verified")
                source = integer(texture["source"], "texture image index")
                require(source < len(doc.get("images", [])), "Missing texture image")
                roles.setdefault(source, set()).add(key)
            for name, child in value.items():
                walk(child, name)
        elif isinstance(value, list):
            for child in value:
                walk(child, key)
    walk(doc.get("materials", []))
    images = []
    for i, image in enumerate(doc.get("images", [])):
        require("uri" not in image and "bufferView" in image, "External image is not inspected")
        idx = integer(image["bufferView"], "image bufferView")
        require(idx < len(doc.get("bufferViews", [])), "Missing image bufferView")
        view = doc["bufferViews"][idx]
        start = view.get("byteOffset", 0)
        raw = bytes(binary[start:start+view["byteLength"]])
        header = inspect_image(raw)
        mime = {"PNG": "image/png", "JPEG": "image/jpeg"}[header["format"]]
        require(image.get("mimeType") == mime, "Image MIME/header mismatch")
        images.append(dict(header, image_index=i, name=image.get("name"), mime=mime,
                           bytes=len(raw), sha256=sha(raw), roles=sorted(roles.get(i, set()))))
    return {"generator": doc.get("asset"), "vertices": vertices, "triangles": triangles,
            "meshes": len(doc.get("meshes", [])), "materials": len(doc.get("materials", [])),
            "extensions": doc.get("extensionsUsed", []), "images": images,
            "geometry_accessors": geometries, "mesh_primitive_bindings": bindings,
            "material_descriptions": doc.get("materials", []),
            "texture_descriptions": doc.get("textures", []), "sampler_descriptions": doc.get("samplers", [])}


def semantic_accessors(rows, uv):
    fields = ("mesh", "primitive", "semantic", "componentType", "type", "count", "normalized", "packed_sha256")
    return sorted((tuple(row.get(k) for k in fields) for row in rows
                   if row["semantic"].startswith("TEXCOORD") == uv), key=repr)


def without_names(value):
    if isinstance(value, dict):
        return {k: without_names(v) for k, v in value.items() if k != "name"}
    if isinstance(value, list):
        return [without_names(v) for v in value]
    return value


def compare_source(stage, owner):
    geometry = semantic_accessors(stage["geometry_accessors"], False) == semantic_accessors(owner["geometry_accessors"], False)
    a, b = semantic_accessors(stage["geometry_accessors"], True), semantic_accessors(owner["geometry_accessors"], True)
    uv = bool(a) and bool(b) and a == b
    bindings = all(without_names(stage[key]) == without_names(owner[key]) for key in
                   ("material_descriptions", "texture_descriptions", "sampler_descriptions"))
    def primitives(value):
        return [(p["mesh"], p["primitive"], p.get("material"), p["mode"], sorted(p["attributes"]))
                for p in value["mesh_primitive_bindings"]]
    bindings = bindings and primitives(stage) == primitives(owner)
    return {"owner_name": owner["name"], "owner_sha256": owner["sha256"],
            "geometry_accessors_byte_exact": geometry, "uv_accessors_byte_exact": uv,
            "material_texture_bindings_equal": bindings,
            "image_slot_lineage_candidate": geometry and uv and bindings,
            "texture_replacement_authorized": False}


def compare_images(stage_images, candidates):
    for image in stage_images:
        matches = []
        for owner in candidates:
            for index, source in enumerate(owner.get("images", [])):
                methods = []
                if image["sha256"] == source["sha256"]:
                    methods.append("encoded_image_sha256")
                pixels = source.get("pixel_fingerprints", {})
                if (image["size"] == source["size"] and
                        image["decoded_rgba_sha256"] == pixels.get("original_rgba_sha256")):
                    methods.append("original_decoded_RGBA")
                for resized in pixels.get("resized_1024", []):
                    if image["size"] == resized["size"] and image["decoded_rgba_sha256"] == resized["rgba_sha256"]:
                        methods.append("resize_RGBA_1024_"+resized["filter"])
                if methods:
                    matches.append({"owner_name": owner["name"], "owner_sha256": owner["sha256"],
                                    "owner_image_index": index, "owner_image_sha256": source["sha256"],
                                    "exact_match_methods": methods})
        image["exact_source_image_matches"] = matches
        image["no_match_does_not_disprove_lossy_derivation"] = not bool(matches)


def inspect(menu_dir, manifest_path, owner_path, minimum):
    report = {"schema": 1, "zone": "oboz", "status": "partial_failed", "files": [], "errors": [],
              "assets_modified": False, "manifest_modified": False, "unity_import_verified": False,
              "phone_tested": False, "secret_values_read": False,
              "quality": {"status": "unverified", "minimum_source_map_dimension": minimum,
                          "below_target": [], "imported_gpu_dimensions_verified": False}}
    try:
        manifest = json_bytes(manifest_path.read_bytes())
        expected = manifest["files"]
        require(set(expected) == {i+s for i in IDS for s in (".glb", ".png")}, "Menu manifest must contain exactly 18 known files")
        require(all(isinstance(h, str) and len(h) == 64 and all(c in "0123456789abcdef" for c in h) for h in expected.values()), "Invalid expected SHA-256")
        owner = json_bytes(owner_path.read_bytes())
        require(isinstance(owner.get("files"), list), "Missing owner inventory")
        import PIL  # fail explicitly if the image validation dependency is absent
        report["image_decoder"] = "Pillow " + PIL.__version__
        report["stage_manifest"] = {"sha256": sha(manifest_path.read_bytes()), "archive_sha256": manifest["archiveSha256"], "cms_sha256": manifest["cmsSha256"]}
        report["owner_archive"] = owner["archive"]
    except Exception as exc:
        report["errors"].append({"scope": "input_metadata", "error": str(exc)})
        return report
    for name, expected_sha in sorted(expected.items()):
        row = {"name": name, "expected_sha256": expected_sha, "status": "failed", "hash_match": False}
        report["files"].append(row)
        try:
            path = menu_dir/name
            require(path.is_file() and not path.is_symlink(), "Missing/invalid regular menu file")
            raw = path.read_bytes()
            row.update(bytes=len(raw), sha256=sha(raw))
            row["hash_match"] = row["sha256"] == expected_sha
            # Inspect mismatching bytes too, but never turn a mismatch into success.
            if name.endswith(".glb"):
                row.update(describe_glb(raw))
                candidates = [r for r in owner["files"] if r.get("menu_id_by_filename") == Path(name).stem]
                require(candidates, "No original source candidates for menu ID")
                row["source_geometry_comparisons"] = [compare_source(row, r) for r in candidates]
                compare_images(row["images"], candidates)
                for image in row["images"]:
                    if image["roles"] and min(image["size"]) < minimum:
                        report["quality"]["below_target"].append({"file": name, "image_index": image["image_index"], "size": image["size"], "roles": image["roles"]})
            else:
                row["image"] = inspect_image(raw)
            require(row["hash_match"], "SHA-256 differs from existing karta.json")
            row["status"] = "passed"
        except Exception as exc:
            row["error"] = str(exc)
            report["errors"].append({"scope": name, "error": str(exc)})
    report["hashes_matched"] = sum(r["hash_match"] for r in report["files"])
    report["files_inspected"] = sum(r["status"] == "passed" for r in report["files"])
    if not report["errors"] and report["files_inspected"] == 18:
        report["status"] = "passed"
        report["quality"]["status"] = "below_target" if report["quality"]["below_target"] else "source_dimensions_meet_target"
    report["quality"]["visual_acceptance"] = False
    report["source_lineage_confirmed_for_all_menu_items"] = all(
        r.get("source_geometry_comparisons") and any(c["image_slot_lineage_candidate"] for c in r["source_geometry_comparisons"])
        for r in report["files"] if r["name"].endswith(".glb"))
    return report


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--menu-dir", type=Path, default=REPO/"unity-city/Assets/Source/Prywatne/Oboz/Menu")
    parser.add_argument("--manifest", type=Path, default=Path(__file__).with_name("stolowka")/"karta.json")
    parser.add_argument("--owner-inventory", type=Path, default=Path(__file__).with_name("verification")/"20261213/owner-menu-source-inventory.json")
    parser.add_argument("--out", type=Path, default=REPO/"build/CampDayReview/menu-stage-inventory.json")
    parser.add_argument("--minimum-map-dimension", type=int, default=2048)
    args = parser.parse_args(argv)
    require(args.minimum_map_dimension > 0, "Minimum map dimension must be positive")
    output = args.out.resolve()
    require(output not in (args.manifest.resolve(), args.owner_inventory.resolve()) and
            not output.is_relative_to(args.menu_dir.resolve()), "Report cannot overwrite inputs")
    report = inspect(args.menu_dir, args.manifest, args.owner_inventory, args.minimum_map_dimension)
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(json.dumps(report, ensure_ascii=False, indent=2)+"\n")
    print(json.dumps({"status": report["status"], "hashes_matched": report.get("hashes_matched", 0),
                      "files_inspected": report.get("files_inspected", 0), "quality": report["quality"]["status"],
                      "report": str(output), "assets_modified": False}))
    return 0 if report["status"] == "passed" else 1


if __name__ == "__main__":
    sys.exit(main())
