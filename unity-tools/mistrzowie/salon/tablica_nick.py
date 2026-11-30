#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the plate for the player's nick (owner 30.11.2026 17:51 "tablica rejestracyjna z nickiem gracza też będzie
dobra. To akceptuję na pewno").

From our cars' own plate (the white Polish plate with the blue PL band, 512 x 108, in the car pack's textures): the plate
without its characters, and the plate's letters A-Z, 0-9 and the dash in the same bold face (DejaVu Sans Bold, its cap
height the plate's: 54 px) - one small binary that BraxTablica.Zrob reads (the nick set on it in the game):
    "BXTB", u16 W, H, the characters' field x0, x1, y0, y1 (bottom-up), the letters' height, their count;
    per letter u16 code, u16 width; the blank plate RGB bottom-up; each letter's coverage (width x height, bottom-up).
--pack: the encrypted pack braxhorn-sklep-salon-tablica-01 (target pojazdy_salon_tablica: install_sklep_modele.py ->
Assets/Source/Prywatne/Miasto/pojazdy_salon_tablica/tablica.bytes); --podglad PNG: a sample plate as the game makes it.

    python3 tablica_nick.py PLATE.jpg OUT_DIR [--pack] [--podglad sample.png NICK]

Never starts Unity, a build or a workflow."""
import json
import shutil
import struct
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True
from PIL import Image, ImageDraw, ImageFont, ImageOps          # noqa: E402

sys.path.insert(0, str(Path(__file__).resolve().parent))
from felgi_wlasciciela import ROOT, sha256                       # noqa: E402

PACK, TARGET = "braxhorn-sklep-salon-tablica-01", "pojazdy_salon_tablica"
FONT = "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf"
W, H = 512, 108
FIELD = (60, 496, 26, 80)                 # the characters' field in the plate, x0, x1, top, bottom (top-down)
FILL = (52, 500, 12, 96)                  # what is painted over with the plate's white (the old characters)
ZNAKI = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-"


def pusta(plate):
    im = Image.open(plate).convert("RGB")
    if im.size != (W, H):
        raise SystemExit("TABLICA: not the 512 x 108 plate: %s" % (im.size,))
    x0, x1, y0, y1 = FILL
    jasne = [im.getpixel((x, y)) for x in range(x0, x1, 3) for y in range(y0, y1, 3) if sum(im.getpixel((x, y))) > 600]
    jasne.sort(key=sum)
    tlo = jasne[len(jasne) // 2]
    ImageDraw.Draw(im).rectangle((x0, y0, x1 - 1, y1 - 1), fill=tlo)
    return im, tlo


def litery():
    ch = FIELD[3] - FIELD[2]
    f = ImageFont.truetype(FONT, 10)
    l, t, r, b = f.getbbox("H")
    size = int(round(10 * ch / (b - t)))
    f = ImageFont.truetype(FONT, size)
    l, t, r, b = f.getbbox("H")
    out = []
    for c in ZNAKI:
        w = int(round(f.getlength(c)))
        g = Image.new("L", (w, ch), 0)
        ImageDraw.Draw(g).text((0, -t), c, font=f, fill=255)
        out.append((c, w, g))
    return ch, out


def zapisz(plate, out):
    d = Path(out) / TARGET; d.mkdir(parents=True, exist_ok=True)
    im, _ = pusta(plate)
    ch, gl = litery()
    x0, x1, top, bottom = FIELD
    data = bytearray(b"BXTB")
    data += struct.pack("<HHHHHHHH", W, H, x0, x1, H - bottom, H - top, ch, len(gl))
    for c, w, _ in gl:
        data += struct.pack("<HH", ord(c), w)
    data += ImageOps.flip(im).tobytes()
    for _, _, g in gl:
        data += ImageOps.flip(g).tobytes()
    (d / "tablica.bytes").write_bytes(bytes(data))
    print("TABLICA %d letters, %d bytes" % (len(gl), len(data)))
    return d


def podglad(dane, nick, png):
    """the same composition as BraxTablica.Zrob (to look at it without the game)"""
    W_, H_, x0, x1, y0, y1, ch, n = struct.unpack_from("<HHHHHHHH", dane, 4)
    o = 20; kody, szer = [], []
    for i in range(n):
        c, w = struct.unpack_from("<HH", dane, o); kody.append(chr(c)); szer.append(w); o += 4
    tlo = o; o += W_ * H_ * 3; start = []
    for i in range(n):
        start.append(o); o += szer[i] * ch
    px = [list(dane[tlo + 3 * i: tlo + 3 * i + 3]) for i in range(W_ * H_)]
    t = "".join(c for c in nick.upper() if c in ZNAKI or c == " ")[:9]
    odstep, sp = max(2, ch // 14), ch // 3
    idx = [kody.index(c) if c in kody else -1 for c in t]
    suma = sum((szer[i] if i >= 0 else sp) + (odstep if k > 0 else 0) for k, i in enumerate(idx))
    pole, wys = x1 - x0, y1 - y0
    sx = pole / suma if suma > pole else 1.0; sy = wys / ch
    x = x0 + (pole - suma * sx) * .5
    for k, g in enumerate(idx):
        if k > 0: x += odstep * sx
        if g < 0: x += sp * sx; continue
        w = szer[g]; gw = max(1, round(w * sx))
        for yy in range(wys):
            gy = min(ch - 1, int(yy / sy))
            for xx in range(gw):
                gx = min(w - 1, int(xx / sx))
                a = dane[start[g] + gy * w + gx] / 255
                if a <= 0: continue
                p = round(x) + xx; q = y0 + yy
                c = px[q * W_ + p]
                px[q * W_ + p] = [round(c[j] + ((24, 24, 27)[j] - c[j]) * a) for j in range(3)]
        x += w * sx
    im = Image.frombytes("RGB", (W_, H_), bytes(sum(px, [])))
    ImageOps.flip(im).save(png)


def spakuj(d):
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
    pack = ROOT / "unity-city/Prywatne" / PACK; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, pack / f)
    with tempfile.TemporaryDirectory() as tmp:
        skad = {TARGET + "/tablica.bytes": d / "tablica.bytes"}
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes()
        (pack / "part-000.cms").write_bytes(data)
        parts = [{"name": "part-000.cms", "bytes": len(data), "sha256": sha256(pack / "part-000.cms")}]
        manifest = {"source": "Właściciel 30.11.2026 17:51: \"tablica rejestracyjna z nickiem gracza\" - nasza tablica (z paczki aut "
                              "salonu) bez znaków i litery tablicy; nick gracza nakłada BraxTablica w grze",
                    "target": TARGET,
                    "staging": "unity-city/Assets/Source/Prywatne/Miasto/" + TARGET + " (BraxChampionsSalonAuto -> BraxChampionsKonfigurator.tablica)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions)",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("TABLICA_PACK %s" % pack.relative_to(ROOT))


if __name__ == "__main__":
    if len(sys.argv) < 3: raise SystemExit(__doc__)
    d = zapisz(sys.argv[1], sys.argv[2])
    if "--pack" in sys.argv: spakuj(d)
    if "--podglad" in sys.argv:
        i = sys.argv.index("--podglad"); podglad((d / "tablica.bytes").read_bytes(), sys.argv[i + 2], sys.argv[i + 1])
