"""Preflight for the estate assets that Miasto Mistrzów actually imports."""
import argparse
import json
import struct
import sys
from pathlib import Path
from urllib.parse import unquote


ROOT = Path(__file__).resolve().parents[2]
ESTATE = Path("unity-city/Assets/Source/Claude/Osiedle")
SCRIPTS = ("fetch_osiedle.py", "tekstury_b5.py", "tekstury_uslugi.py", "panorama_osiedla.py")
MAPS = ("albedo.jpg", "normal.jpg", "mg.png", "ao.jpg")
SIGNS = (
    "szpital_h", "policja_odznaka", "us_rejestracja", "us_dyzurny", "us_ekg", "us_cctv",
    "hala_walk", "oktagon_mata", "oktagon_fartuch", "siatka_oktagonu", "sala_bokserska",
    "rodzina_wawer", "sprzedaz", "znak_parking",
)


def required(path):
    if not path.is_file() or not path.stat().st_size:
        raise ValueError(f"Brak lub pusty plik: {path}")
    return path


def checkout(root):
    # Run before pip, downloading owner assets and starting Unity. The tree is a
    # tracked input to fetch_osiedle, which extracts its embedded textures.
    for name in SCRIPTS:
        path = required(root / "unity-tools/claude" / name)
        compile(path.read_bytes(), str(path), "exec")
    tree = required(root / ESTATE / "models/drzewo_verdant/drzewo_verdant.glb")
    with tree.open("rb") as stream:
        if stream.read(12) != struct.pack("<4sII", b"glTF", 2, tree.stat().st_size):
            raise ValueError(f"Uszkodzony GLB lub wskaźnik LFS: {tree}")


def image(path):
    from PIL import Image
    with Image.open(required(path)) as decoded:
        decoded.load()
        return decoded.size


def check_model(path, warnings):
    data = json.loads(required(path).read_text(encoding="utf-8-sig"))
    if not data.get("meshes") or not data.get("buffers"):
        raise ValueError(f"Brak geometrii glTF: {path}")
    for item in data["buffers"] + data.get("images", []):
        uri = item.get("uri")
        if not uri or uri.startswith("data:"):
            continue  # embedded image or buffer
        file = (path.parent / unquote(uri)).resolve()
        if not file.is_relative_to(path.parent.resolve()):
            raise ValueError(f"Zewnętrzne odwołanie glTF: {path} -> {uri}")
        if "byteLength" not in item:
            if not file.is_file() or not file.stat().st_size:
                warnings.append(f"{path.stem}: brak tekstury {uri}")
        elif required(file).stat().st_size < item["byteLength"]:
            raise ValueError(f"Niepełny bufor glTF: {file}")


def verify(folder, textures, models):
    manifest = json.loads(required(folder / "osiedle-sources.json").read_text(encoding="utf-8"))
    # fetch_osiedle can finish successfully with "BRAK" in the manifest.
    # The optional Osiedle panorama is separate from the Champions skyline.
    # Only the inputs gating ZrodlaOsiedla can disable the entire district.
    # Keep individual missing maps, props and signs in the quality report.
    failures, warnings = [], []

    def inspect(label, check, value, *, critical=False):
        try:
            check(value)
        except (OSError, ValueError, KeyError, TypeError, AttributeError) as exc:
            (failures if critical else warnings).append(f"{label}: {exc}")

    def texture(name):
        role = manifest["textures"].get(name)
        if not isinstance(role, str) or not role.strip() or role.lstrip().startswith("BRAK"):
            raise ValueError("brak w osiedle-sources.json")
        if name == "kepy_atlas":
            image(folder / "detail/kepy_atlas.png")
            if not json.loads(required(folder / "detail/kepy_atlas.json").read_text()).get("komorki"):
                raise ValueError("Pusty atlas trawy")
            return
        sizes = {image(folder / "textures" / name / filename) for filename in MAPS}
        if len(sizes) != 1:
            raise ValueError("Niezgodne rozmiary map")

    def model(name):
        count = manifest["models"].get(name)
        if type(count) is not int or count < 1:
            raise ValueError("brak w osiedle-sources.json")
        check_model(folder / "models" / name / (name + ".gltf"), warnings)

    if not isinstance(manifest, dict) or not all(isinstance(manifest.get(key), dict) for key in ("textures", "models")):
        raise ValueError("Niepełny osiedle-sources.json")
    for key in ("white_stucco_02", "large_grey_tiles"):
        inspect(key, image, folder / "textures" / key / "albedo.jpg", critical=True)
    for name in (*textures, "grass004", "kepy_atlas"):
        inspect(name, texture, name)
    for name in models:
        inspect(name, model, name, critical=name == "metal_office_desk")
    for name in SIGNS:
        inspect(name, image, folder / "signs" / (name + ".png"))
    for name in ("liscie.png", "kora.png"):
        inspect(name, image, folder / "models/drzewo_verdant" / name)
    for warning in warnings:
        print("::warning title=Jakość źródeł Osiedla::" + warning)
    if failures:
        raise ValueError("Brak źródeł wymaganych przez ZrodlaOsiedla: " + " | ".join(failures))
    print(f"BRAX_OSIEDLE_SOURCES checked_pbr={len(textures)+1} checked_gltf={len(models)} warnings={len(warnings)}")
    return warnings


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--checkout", action="store_true")
    args = parser.parse_args()
    checkout(ROOT)
    if args.checkout:
        print("BRAX_OSIEDLE_CHECKOUT_OK")
    else:
        sys.path.insert(0, str(ROOT / "unity-tools/claude"))
        import fetch_osiedle
        verify(ROOT / ESTATE, fetch_osiedle.TEXTURES, fetch_osiedle.MODELS)
