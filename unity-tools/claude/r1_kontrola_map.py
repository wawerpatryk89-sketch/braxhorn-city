"""R1. Pomiar źródeł przed Unity. Niczego nie zapisuje w modelach.

python3 unity-tools/claude/r1_kontrola_map.py
Kod 1 oznacza niepełne dane albo obraz poniżej 2K. Raport dotyczy plików w
aktualnym katalogu projektu, bez założenia, że wszystkie wejdą do sceny.
"""
from collections import Counter
from io import BytesIO
from pathlib import Path
import json
import sys
from urllib.parse import unquote

from PIL import Image
from odchudzanie_modeli import ASSETS, CH_BIN, GLB_DIRS, GLB_FILES, GLTF_DIRS, read_glb


def _size(source):
    with Image.open(source) as img:
        img.load()
        return img.size


def _embedded(path, assets):
    doc, chunks = read_glb(path)
    data = next((buf for tag, buf in chunks if tag == CH_BIN), b"")
    for i, item in enumerate(doc.get("images", [])):
        key = f"{path.relative_to(assets)}#{i}"
        try:
            if "bufferView" in item:
                view = doc["bufferViews"][item["bufferView"]]
                start = view.get("byteOffset", 0)
                end = start + view["byteLength"]
                if view.get("buffer", 0) != 0 or not 0 <= start < end <= len(data):
                    raise ValueError("bufferView")
                size = _size(BytesIO(data[start:end]))
            else:
                uri = unquote(item["uri"])
                if ":" in uri or "\\" in uri or Path(uri).is_absolute():
                    raise ValueError("URI")
                source = (path.parent / uri).resolve()
                if not source.is_relative_to(assets):
                    raise ValueError("URI")
                key = str(source.relative_to(assets))
                size = _size(source)
        except (IndexError, KeyError, OSError, ValueError, TypeError):
            size = None
        yield key, size


def inspect_sources(assets=ASSETS):
    assets = assets.resolve()
    models = {p for d in GLB_DIRS for p in (assets / d).rglob("*.glb")}
    models.update(assets / f for f in GLB_FILES if (assets / f).is_file())
    maps = {}
    for model in sorted(models):
        try:
            maps.update(_embedded(model, assets))
        except Exception as exc:
            maps[str(model.relative_to(assets)) + "#" + type(exc).__name__] = None
    dirs = [*GLTF_DIRS, "Source/Claude/PolyHaven/textures", "Source/City/Images",
            "Source/CityRebuild/models", "Source/CityRebuild/textures", "Source/Rocketbox/Avatars",
            "Source/HarborBeach/Textures", "Source/Claude/Osiedle/textures"]
    for directory in (*GLB_DIRS, *dirs):
        for p in sorted((assets / directory).rglob("*")):
            if p.suffix.lower() not in (".png", ".jpg", ".jpeg", ".webp", ".tga", ".tif", ".tiff", ".exr"):
                continue
            if directory not in dirs and not {"_tekstury", "_tekstury_glb"}.intersection(p.parts):
                continue
            key = str(p.relative_to(assets))
            if key not in maps and p.is_file():
                try:
                    maps[key] = _size(p)
                except (OSError, ValueError):
                    maps[key] = None
    below = {key: size for key, size in maps.items() if size and max(size) < 2048}
    unknown = [key for key, size in maps.items() if not size]
    counts = Counter(max(size) for size in maps.values() if size)
    return {"models": len(models), "images": len(maps), "longEdge": dict(sorted(counts.items())),
            "below2K": below, "unreadable": unknown, "ok": bool(maps) and not (below or unknown)}


def summary(report):
    return ("BRAX_R1_MAPY " + ("OK" if report["ok"] else "NIE POTWIERDZONO MINIMUM 2K") +
            f" GLB={report['models']} mapy={report['images']} poniżej_2K={len(report['below2K'])}"
            f" nieodczytane={len(report['unreadable'])}")


if __name__ == "__main__":
    result = inspect_sources()
    print(summary(result), file=sys.stderr)
    print(json.dumps(result, indent=2, ensure_ascii=False))
    sys.exit(0 if result["ok"] else 1)
