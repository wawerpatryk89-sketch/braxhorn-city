"""Install only the verified beach flame sheet with the existing Obóz recipient.

Source: Miasto Mistrzów 8cbdff56df18caaeb9342f9400d23c645f81ba0a,
unity-city/Prywatne/braxhorn-mistrzowie-ognisko-20261209. Both the GIF
and the premultiplied sheet stay encrypted in the public tree.
"""
import hashlib
import json
import os
from pathlib import Path
import struct
import tarfile
import tempfile

PACK = Path(__file__).with_name("ognisko")
MANIFEST_SHA = "1b400418d1c667c5e464bc2bc8adace898b0c9cfa6fee9bd5cb0b6fba0cd8883"
SHEET = "ogien/ogien_klatki.png"
SOURCE = "zrodlo/ognisko_animowane_do_gry.gif"


def sha(data):
    return hashlib.sha256(data).hexdigest()


def verified_pack():
    raw = (PACK / "manifest.json").read_bytes()
    if sha(raw) != MANIFEST_SHA:
        raise ValueError("Campfire manifest differs from the approved beach pack")
    manifest = json.loads(raw)
    part, = manifest["parts"]
    cipher = PACK / part["name"]
    if (cipher.is_symlink() or cipher.stat().st_size != part["bytes"] or
            sha(cipher.read_bytes()) != part["sha256"] or part["sha256"] != manifest["cmsSha256"]):
        raise ValueError("Damaged encrypted campfire pack")
    return manifest, cipher


def install(archive, index, target):
    if sha(archive.read_bytes()) != index["tarSha256"]:
        raise ValueError("Wrong campfire archive")
    with tarfile.open(archive, "r:") as stream:
        entries = stream.getmembers()
        if len(entries) != 2 or {m.name for m in entries} != {SHEET, SOURCE}:
            raise ValueError("Unexpected campfire archive contents")
        for m in entries:
            if not m.isfile() or not 0 < m.size <= 2 * 1024 * 1024:
                raise ValueError("Invalid campfire archive member")
            data = stream.extractfile(m).read()
            if sha(data) != index["files"][m.name]:
                raise ValueError("Campfire source checksum mismatch")
            if m.name == SHEET:
                sheet = data
    # 4 x 3 cells, 240 x 320 each. Preserve the original premultiplied RGBA.
    if (sheet[:16] != b"\x89PNG\r\n\x1a\n\0\0\0\rIHDR" or
            struct.unpack(">IIBB", sheet[16:26]) != (960, 960, 8, 6)):
        raise ValueError("Expected the 960 x 960 RGBA flame atlas")
    target.mkdir(exist_ok=True, parents=True)
    dest = target / "ogien_klatki.png"
    with tempfile.TemporaryDirectory(dir=target.parent) as tmp:
        pending = Path(tmp) / dest.name
        pending.write_bytes(sheet)
        os.replace(pending, dest)
    meta = dest.with_suffix(".png.meta")
    if not meta.exists():
        meta.write_text("fileFormatVersion: 2\nguid: " + sha(b"campfire/"+SHEET.encode())[:32] + "\n")


def restore(cert, key, target):
    from transfer import decrypt_cms
    manifest, cipher = verified_pack()
    if sha(cert.read_bytes()) != manifest["recipientCertificateSha256"]:
        raise ValueError("Campfire pack requires the existing camp recipient")
    with tempfile.TemporaryDirectory(prefix="campfire-") as tmp:
        archive = Path(tmp) / "fire.tar"
        decrypt_cms(cipher, archive, cert, key)
        install(archive, manifest, target)
    print("BRAXHORN_OBOZ_FIRE sheet=960x960 frames=12 fps=10 sha256=" + manifest["files"][SHEET])
