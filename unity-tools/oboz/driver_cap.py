"""Czapka kierowcy autokaru od właściciela (Meshy GLB, 20.12.2026).

Plik GLB jest w repo tylko zaszyfrowany (CMS AES-256-GCM, RSA-OAEP-SHA256) dla istniejącego odbiorcy CI obozu
(ten sam certyfikat co ognisko i menu). CI odszyfrowuje go kluczem odbiorcy i kładzie w prywatnych zasobach
właściciela: Assets/Source/Prywatne/Oboz/OwnerAssets/Kierowca/BRAXHORN_Black_Bull_Cap.glb. Bajty źródła bez zmian.
"""
from __future__ import annotations

import hashlib
import json
import os
import struct
import tempfile
from pathlib import Path

PACK = Path(__file__).with_name("kierowca") / "czapka"
NAME = "BRAXHORN_Black_Bull_Cap.glb"


def sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def verified_pack():
    manifest = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
    if manifest.get("schema") != 1 or manifest["source"]["name"] != NAME:
        raise ValueError("Wrong driver cap manifest")
    cipher = PACK / manifest["cipher"]["name"]
    if cipher.is_symlink() or not cipher.is_file():
        raise ValueError("Missing encrypted driver cap")
    raw = cipher.read_bytes()
    if len(raw) != manifest["cipher"]["bytes"] or sha(raw) != manifest["cipher"]["sha256"]:
        raise ValueError("Encrypted driver cap checksum mismatch")
    return manifest, cipher


def base_colour(data: bytes):
    """Bajty obrazu koloru podstawy z GLB (bez przeliczania)."""
    size = struct.unpack("<I", data[12:16])[0]
    doc = json.loads(data[20:20 + size])
    start = 20 + size + 8
    try:
        texture = doc["materials"][0]["pbrMetallicRoughness"]["baseColorTexture"]["index"]
        image = doc["images"][doc["textures"][texture]["source"]]
        view = doc["bufferViews"][image["bufferView"]]
    except (KeyError, IndexError):
        return None
    raw = data[start + view.get("byteOffset", 0):][:view["byteLength"]]
    return (".jpg" if raw[:2] == b"\xff\xd8" else ".png"), raw


def restore(cert: Path, key: Path, target: Path) -> Path:
    from transfer import decrypt_cms
    manifest, cipher = verified_pack()
    if sha(cert.read_bytes()) != manifest["recipientCertificateSha256"]:
        raise ValueError("Driver cap requires the existing camp recipient")
    target.mkdir(parents=True, exist_ok=True)
    dest = target / NAME
    with tempfile.TemporaryDirectory(dir=target.parent) as tmp:
        plain = Path(tmp) / NAME
        decrypt_cms(cipher, plain, cert, key)
        data = plain.read_bytes()
        if len(data) != manifest["source"]["bytes"] or sha(data) != manifest["source"]["sha256"]:
            raise ValueError("Driver cap source checksum mismatch")
        if data[:4] != b"glTF":
            raise ValueError("Driver cap is not a binary glTF")
        os.replace(plain, dest)
    meta = dest.with_name(NAME + ".meta")
    if not meta.exists():
        meta.write_text("fileFormatVersion: 2\nguid: " + sha(b"camp/driver/cap/" + NAME.encode())[:32] + "\n")
    colour = base_colour(data)
    if colour:
        # Ten sam obraz koloru, tylko osobno: Unity może go wtedy skompresować (ASTC) zamiast trzymać surowy z GLB.
        image = dest.with_name("BRAXHORN_Black_Bull_Cap_kolor" + colour[0])
        image.write_bytes(colour[1])
        image_meta = image.with_name(image.name + ".meta")
        if not image_meta.exists():
            image_meta.write_text("fileFormatVersion: 2\nguid: " + sha(b"camp/driver/cap/kolor")[:32] + "\n")
    print("BRAXHORN_OBOZ_KIEROWCA_CZAPKA restored=OwnerAssets/Kierowca/" + NAME + " bytes=" + str(len(data)) +
          " sha256=" + manifest["source"]["sha256"])
    return dest
