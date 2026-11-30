#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the owner's salon posters (30.11.2026 18:12, his picture "BRAXHORN SALON SAMOCHODOWY - SPORT CARS" with
our cars: "Do salonu napewno znajdziesz gdzieś miejsce na to i bilbord na mieście"): his picture 1:1 (1672 x 941) as
plakaty/plakat_sport_cars.png in the encrypted pack braxhorn-mistrzowie-salon-plakaty-20261130 (install_owner_media.py ->
Assets/Source/Mistrzowie/SalonWlasciciel/plakaty/; BraxChampionsSalonAuto: the print in the hall, the street billboard).

    python3 plakaty_wlasciciela.py POSTER.png OUT_DIR [--pack]

Never starts Unity, a build or a workflow."""
import json
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True
from PIL import Image                                            # noqa: E402

sys.path.insert(0, str(Path(__file__).resolve().parent))
from felgi_wlasciciela import ROOT, sha256                       # noqa: E402

PACK = "braxhorn-mistrzowie-salon-plakaty-20261130"
SIZE = (1672, 941)


def obraz(poster, out):
    d = Path(out) / "plakaty"; d.mkdir(parents=True, exist_ok=True)
    im = Image.open(poster).convert("RGB")
    if im.size != SIZE:
        raise SystemExit("PLAKATY_WLASCICIELA: not his 1672 x 941 poster: %s" % (im.size,))
    im.save(d / "plakat_sport_cars.png", optimize=True)
    return d


def spakuj(d):
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
    pack = ROOT / "unity-city/Prywatne" / PACK; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, pack / f)
    with tempfile.TemporaryDirectory() as tmp:
        skad = {"plakaty/" + f.name: f for f in sorted(Path(d).glob("*.png"))}
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("PLAKATY_PACK: the encrypted pack is shorter than its tar")
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S = 90 * 1024 * 1024
        for i in range(0, len(data), S):
            name = "part-%03d.cms" % (i // S); (pack / name).write_bytes(data[i:i + S])
            parts.append({"name": name, "bytes": len(data[i:i + S]), "sha256": sha256(pack / name)})
        manifest = {"source": "owner 30.11.2026 18:12: his poster \"BRAXHORN SALON SAMOCHODOWY - SPORT CARS\" (our cars) - \"Do salonu "
                              "napewno znajdziesz gdzieś miejsce na to i bilbord na mieście\" (the print in the hall, the street billboard)",
                    "target": "Assets/Source/Mistrzowie/SalonWlasciciel/plakaty (install_owner_media.py; BraxChampionsSalonAuto)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("PLAKATY_PACK %s: %d files, %d parts" % (pack.relative_to(ROOT), len(files), len(parts)))


if __name__ == "__main__":
    if len(sys.argv) < 3: raise SystemExit(__doc__)
    d = obraz(sys.argv[1], sys.argv[2])
    if "--pack" in sys.argv[3:]: spakuj(d)
