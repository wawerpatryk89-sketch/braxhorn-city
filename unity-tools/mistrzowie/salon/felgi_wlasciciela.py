#!/usr/bin/env python3
"""The showroom's rims, his two pictures (owner 30.11.2026): 17:38 the photo of alloy rims on black marble blocks - "tam, gdzie
masz te felgi na tą ścianę, wstaw to zdjęcie, bo tam jest tak goło" (the STREFA TUNINGU wall's mural, 1:1) - and 17:43 the
BRAXHORN centre cap (the bull, BRAXHORN, the steel ring with red) - "to będzie nasz kapsel … dawaj na kapsel na nasze felgi"
(every rim made in code, BraxChampionsFelgiKod, carries it).

    python3 felgi_wlasciciela.py PHOTO.png CAP.png OUT_DIR [--pack]

OUT_DIR/felgi/plakat_felgi.png = the photo, his pixels; OUT_DIR/felgi/kapsel_braxhorn.png = the cap cut to its circle
(the box below: the coin's edge in his 1254 x 1254 picture, the reflection under it left out), 512 x 512.
--pack writes the encrypted owner pack unity-city/Prywatne/braxhorn-mistrzowie-salon-felgi-20261130 (the repository is
public: his pictures live only encrypted; install_owner_media.py stages felgi/*.png into Assets/Source/Mistrzowie/
SalonWlasciciel/felgi/). Never starts Unity, a build or a workflow."""
import hashlib
import json
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
PACK = "braxhorn-mistrzowie-salon-felgi-20261130"
CAP_BOX = (93, 43, 1157, 1107)           # the coin in his 1254 x 1254 cap picture (x0, y0, x1, y1)
CAP_SIZE = 512


def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""): h.update(b)
    return h.hexdigest()


def obrazy(photo, cap, out):
    d = Path(out) / "felgi"; d.mkdir(parents=True, exist_ok=True)
    im = Image.open(photo).convert("RGB"); im.save(d / "plakat_felgi.png", optimize=True)
    c = Image.open(cap).convert("RGB")
    if c.size != (1254, 1254): raise SystemExit("FELGI_WLASCICIELA: the cap picture is not his 1254 x 1254 one: %s" % (c.size,))
    c.crop(CAP_BOX).resize((CAP_SIZE, CAP_SIZE), Image.LANCZOS).save(d / "kapsel_braxhorn.png", optimize=True)
    print("FELGI_WLASCICIELA photo %dx%d cap %d" % (im.size[0], im.size[1], CAP_SIZE))
    return d


def spakuj(d):
    """tar -> openssl cms -encrypt -aes256 (DER) to the CI transfer certificate -> parts + manifest.json (the format
    install_owner_media.open_pack opens)"""
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
    pack = ROOT / "unity-city/Prywatne" / PACK; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, pack / f)
    with tempfile.TemporaryDirectory() as tmp:
        skad = {"felgi/" + f.name: f for f in sorted(Path(d).glob("*.png"))}
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("FELGI_PACK: the encrypted pack is shorter than its tar")
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S = 90 * 1024 * 1024
        for i in range(0, len(data), S):
            name = "part-%03d.cms" % (i // S); (pack / name).write_bytes(data[i:i + S])
            parts.append({"name": name, "bytes": len(data[i:i + S]), "sha256": sha256(pack / name)})
        manifest = {"source": "owner 30.11.2026 17:38: his photo of alloy rims on black marble blocks - \"tam, gdzie masz te felgi na "
                              "tą ścianę, wstaw to zdjęcie, bo tam jest tak goło\" (the STREFA TUNINGU mural, 1:1); 17:43: the "
                              "BRAXHORN centre cap - \"to będzie nasz kapsel … dawaj na kapsel na nasze felgi\" (cut to its circle "
                              "by unity-tools/mistrzowie/salon/felgi_wlasciciela.py, the cap of every rim made in code)",
                    "target": "Assets/Source/Mistrzowie/SalonWlasciciel/felgi (install_owner_media.py; BraxChampionsSalonAuto, BraxChampionsFelgiKod)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("FELGI_PACK %s: %d files, %d parts" % (pack.relative_to(ROOT), len(files), len(parts)))


if __name__ == "__main__":
    a = sys.argv[1:]
    if len(a) < 3: raise SystemExit(__doc__)
    d = obrazy(a[0], a[1], a[2])
    if "--pack" in a: spakuj(d)
