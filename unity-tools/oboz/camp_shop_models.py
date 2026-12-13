"""Restore only the two existing owner shop models used by the camp task yard.

The encrypted packs and their CMS reader come from the pinned R1 checkout.
No decrypted models, textures or keys are committed or published by this tool.
"""
import argparse
import hashlib
import importlib.util
import json
import os
from pathlib import Path, PurePosixPath
import shutil
import struct
import subprocess
import tempfile

SOURCE_COMMIT = "3517bfa41c3519b03c8b1cabd9ae837d3ba0a3c0"
ROOT = Path(__file__).resolve().parents[2]
SELECTION = {
    "braxhorn-sklep-sprzet-01": ("sklep_sprzet_01", "skakanka.glb",
        "3bb9b9a6001ec9bebe21be194853b63126a75f597791a4deb58b199eac11e213"),
    "braxhorn-sklep-boks-02": ("silownia_boks_02", "gruszka_refleks_na_stojaku.glb",
        "5698b4a9a34fb36a8c8bbb54c2016c46d3967b6bd66ac6711c44ecf52508fe2a"),
}


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def safe_relative(name):
    path = PurePosixPath(name)
    if path.is_absolute() or ".." in path.parts or "\\" in name or not path.parts:
        raise ValueError("Unsafe shop asset path: " + name)
    return path


def verify_model_dependencies(path, allowed):
    data = path.read_bytes()
    if len(data) < 20 or struct.unpack_from("<4sII", data) != (b"glTF", 2, len(data)):
        raise ValueError("Invalid owner GLB: " + path.name)
    length, kind = struct.unpack_from("<II", data, 12)
    if kind != 0x4E4F534A or 20 + length > len(data):
        raise ValueError("Missing GLB JSON chunk: " + path.name)
    model = json.loads(data[20:20 + length])
    for resource in model.get("images", []) + model.get("buffers", []):
        uri = resource.get("uri")
        if not uri or uri.startswith("data:"):
            continue
        relative = safe_relative(uri).as_posix()
        if relative not in allowed:
            raise ValueError("Unstaged owner GLB dependency: " + relative)


def ensure_meta(path, identity, folder=False):
    meta = Path(str(path) + ".meta")
    if not meta.exists():
        guid = hashlib.sha256(("camp/shop/" + identity).encode()).hexdigest()[:32]
        meta.write_text("fileFormatVersion: 2\nguid: " + guid + "\n" +
                        ("folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n" if folder else ""))


def install(source, out, opener):
    from PIL import Image
    if not os.environ.get("KLUCZ", "").strip():
        raise ValueError("Missing encrypted shop delivery key")
    pending = []
    dimensions = []
    with tempfile.TemporaryDirectory(prefix="oboz-shop-") as temporary:
        for pack_name, (target, model_name, model_hash) in SELECTION.items():
            pack = source / "unity-city/Prywatne" / pack_name
            manifest = json.loads((pack / "manifest.json").read_text())
            files = manifest["files"]
            if manifest.get("target") != target or files.get(target + "/" + model_name) != model_hash:
                raise ValueError("Unexpected owner shop manifest: " + pack_name)
            names = [target + "/" + model_name] + sorted(
                name for name in files if name.startswith(target + "/_tekstury/"))
            if len(names) != 4:
                raise ValueError("Expected the model and its three original PBR maps: " + pack_name)
            stage = Path(temporary) / pack_name
            stage.mkdir()
            extracted = opener(pack, stage)
            if not extracted:
                raise ValueError("Cannot restore verified shop pack: " + pack_name)
            for name in names:
                relative = safe_relative(name)
                src = extracted.joinpath(*relative.parts)
                dst = out.joinpath(*relative.parts)
                if src.is_symlink() or not src.is_file() or digest(src) != files[name]:
                    raise ValueError("Shop asset checksum mismatch: " + name)
                if dst.is_symlink() or (dst.exists() and digest(dst) != files[name]):
                    raise ValueError("Refusing to replace a different owner source: " + name)
                if src.suffix.lower() in (".png", ".jpg", ".jpeg"):
                    with Image.open(src) as image:
                        width, height = image.size
                        image.verify()
                    dimensions.append({"file": name, "width": width, "height": height})
                pending.append((src, dst, name))
            allowed = {PurePosixPath(name).relative_to(target).as_posix() for name in names}
            verify_model_dependencies(extracted / target / model_name, allowed)
        # Both packs and every dependency passed before any project file changes.
        out.mkdir(parents=True, exist_ok=True)
        ensure_meta(out, "Miasto", folder=True)
        for src, dst, name in pending:
            dst.parent.mkdir(parents=True, exist_ok=True)
            folder = dst.parent
            while folder != out:
                ensure_meta(folder, folder.relative_to(out).as_posix(), folder=True)
                folder = folder.parent
            if not dst.exists():
                shutil.copy2(src, dst)
            ensure_meta(dst, name)
    for item in dimensions:
        print("OBOZ_SHOP_SOURCE_DIMENSIONS " + json.dumps(item, sort_keys=True))
        if max(item["width"], item["height"]) < 2048:
            print("::warning::OBOZ_SHOP_SOURCE_BELOW_2K " + item["file"] +
                  " original=" + str(item["width"]) + "x" + str(item["height"]) +
                  "; original pixels preserved, no upscale")
    print("OBOZ_SHOP_MODELS verified=2 models=2 maps=6 originals=unchanged source=" + SOURCE_COMMIT)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--out", type=Path, default=ROOT / "unity-city/Assets/Source/Prywatne/Miasto")
    args = parser.parse_args()
    source = args.source.resolve()
    commit = subprocess.check_output(["git", "-C", str(source), "rev-parse", "HEAD"], text=True).strip()
    if commit != SOURCE_COMMIT:
        raise ValueError("The shop source checkout is not the pinned reviewed commit")
    reader = source / "unity-tools/wideo/install_braxhorn_wideo.py"
    spec = importlib.util.spec_from_file_location("camp_shop_cms", reader)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    install(source, args.out.resolve(), module.open_pack)


if __name__ == "__main__":
    main()
