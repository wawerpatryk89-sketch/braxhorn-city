"""Obrazy nowego wyglądu obozu z godłem właściciela (mata, ring, chorągwie, szyldy) — zaszyfrowane jak czapka kierowcy.

W publicznym repo leży tylko zaszyfrowana paczka (CMS AES-256-GCM, RSA-OAEP-SHA256) dla istniejącego odbiorcy CI obozu.
CI rozpakowuje ją do Assets/Source/Prywatne/Oboz/OwnerAssets/Premium/.
Pakowanie (lokalnie): python3 unity-tools/oboz/premium_obrazy.py pakuj <katalog obrazów> <recipient.crt>
"""
from __future__ import annotations

import hashlib
import io
import json
import re
import sys
import tarfile
import tempfile
from pathlib import Path

PACK = Path(__file__).with_name("premium_obrazy")
CIPHER = "obrazy.tar.cms.enc"
NAME = re.compile(r"[a-z0-9_]+\.(png|jpg)")


def sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def pakuj(source: Path, cert: Path) -> None:
    from transfer import encrypt_cms
    files = sorted(p for p in source.iterdir() if NAME.fullmatch(p.name))
    with tempfile.TemporaryDirectory() as tmp:
        plain = Path(tmp) / "obrazy.tar"
        with tarfile.open(plain, "w") as tar:
            for p in files:
                data = p.read_bytes()
                info = tarfile.TarInfo(p.name)
                info.size = len(data)
                tar.addfile(info, io.BytesIO(data))
        encrypt_cms(plain, PACK / CIPHER, cert)
        manifest = {"schema": 1, "opis": "Obrazy nowego wyglądu obozu z godłem właściciela; jawne nie trafiają do publicznego repo.",
                    "recipientCertificateSha256": sha(cert.read_bytes()),
                    "cipher": {"name": CIPHER, "bytes": (PACK / CIPHER).stat().st_size, "sha256": sha((PACK / CIPHER).read_bytes())},
                    "files": [{"name": p.name, "bytes": p.stat().st_size, "sha256": sha(p.read_bytes())} for p in files]}
    (PACK / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print("spakowano", len(files), "obrazów", manifest["cipher"]["bytes"], "bajtów")


def verified_pack():
    manifest = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
    cipher = PACK / CIPHER
    if manifest.get("schema") != 1 or manifest["cipher"]["name"] != CIPHER or cipher.is_symlink() or not cipher.is_file():
        raise ValueError("Wrong premium image pack")
    raw = cipher.read_bytes()
    if len(raw) != manifest["cipher"]["bytes"] or sha(raw) != manifest["cipher"]["sha256"]:
        raise ValueError("Encrypted premium images checksum mismatch")
    if not manifest["files"] or any(not NAME.fullmatch(f["name"]) for f in manifest["files"]):
        raise ValueError("Unexpected premium image name")
    return manifest, cipher


def restore(cert: Path, key: Path, target: Path) -> int:
    from transfer import decrypt_cms
    manifest, cipher = verified_pack()
    if sha(cert.read_bytes()) != manifest["recipientCertificateSha256"]:
        raise ValueError("Premium images require the existing camp recipient")
    expected = {f["name"]: f for f in manifest["files"]}
    target.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=target.parent) as tmp:
        plain = Path(tmp) / "obrazy.tar"
        decrypt_cms(cipher, plain, cert, key)
        found = {}
        with tarfile.open(plain, "r:") as tar:
            for member in tar:
                if not member.isfile() or member.name not in expected or member.size != expected[member.name]["bytes"]:
                    raise ValueError("Unexpected premium image " + member.name)
                data = tar.extractfile(member).read()
                if sha(data) != expected[member.name]["sha256"]:
                    raise ValueError("Premium image checksum mismatch " + member.name)
                found[member.name] = data
        if set(found) != set(expected):
            raise ValueError("Incomplete premium images")
        for name, data in found.items():
            (target / name).write_bytes(data)
            meta = target / (name + ".meta")
            if not meta.exists():
                meta.write_text("fileFormatVersion: 2\nguid: " + sha(b"camp/premium/obrazy/" + name.encode())[:32] + "\n")
    print("BRAXHORN_OBOZ_PREMIUM_OBRAZY restored=" + str(len(found)))
    return len(found)


if __name__ == "__main__" and len(sys.argv) == 4 and sys.argv[1] == "pakuj":
    pakuj(Path(sys.argv[2]), Path(sys.argv[3]))
