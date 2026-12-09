"""MIASTO MISTRZÓW - the owner's pictures for the quad track's TOP 10 board (9.12.2026 10:51, after "Ale tylko takie zdjęcie?
Myślałem coś lepszego" and "Po co masz nakładać napisy, które są na stałe ... Tablica wyników czy coś, to może jakoś ładnie to
zrobić"): his generated picture of a rider on a quad throwing mud in a pine wood, 1774 x 887 (2 : 1), dark on the left - the
board's background (tlo_tablicy). His whole board picture (its fixed parts: the header, the captions, the empty rows with
their medals) may follow and joins the same pack. Every PNG of the given folder goes 1:1 as grafiki/<name>.png into the
encrypted pack braxhorn-mistrzowie-tablica-top-20261209 (install_owner_media.py -> Assets/Source/Mistrzowie/TablicaWlasciciel/
grafiki/; BraxChampionsTorKladow.TablicaTop). The repository is public: his pictures are never committed in the clear.

    python3 tablica_grafiki_wlasciciela.py FOLDER_WITH_PNG [--pack]

Never starts Unity, a build or a workflow."""
import json
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True
sys.path.insert(0, str(Path(__file__).resolve().parent / "salon"))
from felgi_wlasciciela import ROOT, sha256                       # noqa: E402

PACK = "braxhorn-mistrzowie-tablica-top-20261209"
# the pictures the board asks for; more join as he sends them:
#   tlo_tablicy        10:51  a rider on a quad in a pine wood, mud flying, the low sun through the trees, 1774 x 887 (2 : 1)
#   szablon_wyscig     10:59  his whole board: BRAXHORN · TOR KŁADÓW, TOP 10 – WYŚCIG, the captions bar, ten empty rows with
#                             the medals and the numbers, his rider; 1774 x 887 (the board's picture; the game lays the data)
#   szablon_okrazenie  11:00  the same, TOP 10 – OKRĄŻENIE
#   szablon_skok       11:00  the same, TOP 10 – SKOK, PUNKTY over the values; his picture read "ŚKOK" - the stray accent
#                             over the S wiped (its patch of the plain dark ground just left of it, the same rows; he was
#                             told), his original kept as oryginaly/szablon_skok_oryginal.png
NAMES = ("tlo_tablicy", "szablon_wyscig", "szablon_okrazenie", "szablon_skok")


def spakuj(d):
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
    pack = ROOT / "unity-city/Prywatne" / PACK; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, pack / f)
    skad = {"grafiki/" + f.name: f for f in sorted(Path(d).glob("*.png"))}
    skad.update({"grafiki/oryginaly/" + f.name: f for f in sorted(Path(d).glob("oryginaly/*.png"))})
    brak = [n for n in NAMES if "grafiki/" + n + ".png" not in skad]
    if brak: raise SystemExit("TABLICA_GRAFIKI: missing " + ", ".join(brak))
    with tempfile.TemporaryDirectory() as tmp:
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("TABLICA_GRAFIKI: the encrypted pack is shorter than its tar")
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S = 90 * 1024 * 1024
        for i in range(0, len(data), S):
            name = "part-%03d.cms" % (i // S); (pack / name).write_bytes(data[i:i + S])
            parts.append({"name": name, "bytes": len(data[i:i + S]), "sha256": sha256(pack / name)})
        manifest = {"source": "owner 9.12.2026 10:51 - 11:00: his pictures for the quad track's TOP 10 board (a rider on a quad in a pine wood; his whole board for WYŚCIG, OKRĄŻENIE, SKOK)",
                    "target": "Assets/Source/Mistrzowie/TablicaWlasciciel/grafiki (install_owner_media.py; BraxChampionsTorKladow.TablicaTop)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("TABLICA_GRAFIKI_PACK %s: %d files, %d parts" % (pack.relative_to(ROOT), len(files), len(parts)))


if __name__ == "__main__":
    if len(sys.argv) < 2: raise SystemExit(__doc__)
    if "--pack" in sys.argv[2:]: spakuj(sys.argv[1])
