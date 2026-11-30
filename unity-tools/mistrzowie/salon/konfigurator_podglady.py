#!/usr/bin/env python3
"""The showroom's CONFIGURATOR screen (owner 30.11.2026 11:01: "Ten obraz na ścianę konfiguratora i ma on być funkcjonalny
że zmieniasz kolor itd"): his 1916 x 821 picture goes on the wall 1:1 (konfigurator.png, his bytes) and its PODGLĄD car is
cut out and repainted in the picture's own eight swatch colours (podglad_<k>_<kolor>.png) - the hue, saturation and tone
of the red paint change; his shading, highlights, lights, wheels, red calipers and glass stay his, pixel for pixel. The
game swaps the cut-out's picture when a swatch is touched (BraxChampionsKonfigurator) and repaints the real car beside it.

    python3 konfigurator_podglady.py HIS_PICTURE.png OUT_DIR [--pack [CONCEPT.png]]

--pack writes the encrypted owner pack unity-city/Prywatne/braxhorn-mistrzowie-salon-konfigurator-20261130 (the repository
is public: his pictures live only encrypted; install_owner_media.py stages konfigurator/*.png into Assets/Source/
Mistrzowie/SalonWlasciciel/). CONCEPT.png = his picture of the whole zone, kept in the pack as zrodlo/ (a JPEG, not
staged). Never starts Unity, a build or a workflow."""
import hashlib
import json
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
PACK = "braxhorn-mistrzowie-salon-konfigurator-20261130"
SIZE = (1916, 821)
HOLE = (1210, 226, 1872, 565)            # the cut-out (x0, y0, x1, y1) in his 1916 x 821 picture: its edges lie on black
PAINT = (1222, 232, 1862, 562)           # only inside this the red is repainted
RIMS = ((304, 207, 40), (583, 190, 30))  # the two rims in the cut-out (centre x, y, radius): the red calipers stay his
FLOOR = 262                              # the cut-out's row where the tyres stand: under it lie the floor's reflections
FLOOR_TONE = (None, 1.0, 0.55, 0.8, 1.0, 1.0, 1.0, 1.0)
# name, hue (0..1), saturation scale, tone curve (lo, hi, gamma) applied to the paint's own value
COLOURS = (
    ("czerwony", None, 1.0, None),
    ("bialy", 0.60, 0.035, (0.42, 1.00, 0.62)),
    ("czarny", 0.62, 0.10, (0.012, 0.20, 1.5)),
    ("srebrny", 0.60, 0.04, (0.16, 0.86, 0.85)),
    ("niebieski", 0.605, 1.0, (0.0, 1.0, 1.0)),
    ("zielony", 0.335, 0.95, (0.0, 0.85, 1.0)),
    ("pomaranczowy", 0.062, 1.0, (0.0, 1.12, 0.85)),
    ("zolty", 0.128, 0.97, (0.0, 1.18, 0.72)),
)


def hsv(a):
    mx = a.max(2); mn = a.min(2); d = mx - mn
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0.0)
    h = np.zeros_like(mx); m = d > 1e-6
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    i = m & (mx == r); h[i] = ((g - b)[i] / d[i]) % 6
    i = m & (mx == g) & (mx != r); h[i] = (b - r)[i] / d[i] + 2
    i = m & (mx == b) & (mx != r) & (mx != g); h[i] = (r - g)[i] / d[i] + 4
    return h / 6.0, s, mx


def rgb(h, s, v):
    h6 = (h % 1.0) * 6.0; i = np.floor(h6).astype(int) % 6; f = h6 - np.floor(h6)
    p = v * (1 - s); q = v * (1 - s * f); t = v * (1 - s * (1 - f))
    out = np.zeros(h.shape + (3,))
    for k, (r, g, b) in enumerate(((v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q))):
        m = i == k; out[m, 0] = r[m]; out[m, 1] = g[m]; out[m, 2] = b[m]
    return out


def warianty(src, out):
    im = Image.open(src).convert("RGB")
    if im.size != SIZE: raise SystemExit("not the owner's 1916 x 821 picture: %s" % (im.size,))
    a = np.asarray(im).astype(np.float64) / 255.0
    x0, y0, x1, y1 = HOLE
    crop = a[y0:y1, x0:x1]
    h, s, v = hsv(crop)
    # red hue (within ~25 degrees) is the car's paint, its reflections and its pink highlights: all of it takes the new hue
    # and saturation; the tone changes only on the body itself (saturated paint above the floor line) - the floor keeps
    # his reflection's strength; the brake calipers behind the two rims stay red
    dh = np.minimum(np.abs(h - 0.0), np.abs(h - 1.0))
    hue = np.clip(1.0 - (dh - 0.045) / 0.03, 0.0, 1.0)
    inside = np.zeros_like(hue); inside[PAINT[1] - y0:PAINT[3] - y0, PAINT[0] - x0:PAINT[2] - x0] = 1.0
    yy, xx = np.mgrid[0:crop.shape[0], 0:crop.shape[1]]
    for cx, cy, r in RIMS:
        inside *= np.clip((np.hypot(xx - cx, yy - cy) - r) / 3.0, 0.0, 1.0)
    mask = hue * np.clip((v - 0.03) / 0.04, 0.0, 1.0) * np.clip((s - 0.06) / 0.10, 0.0, 1.0) * inside
    body = np.clip((s - 0.30) / 0.35, 0.0, 1.0) * np.clip((FLOOR + 6 - yy) / 12.0, 0.0, 1.0)
    out = Path(out); out.mkdir(parents=True, exist_ok=True)
    for k, (name, hue_t, sat_k, tone) in enumerate(COLOURS):
        if hue_t is None: res = crop
        else:
            lo, hi, gamma = tone
            vv = np.clip(lo + (hi - lo) * np.power(v, gamma), 0.0, 1.0) * body + v * (FLOOR_TONE[k] if FLOOR_TONE[k] else 1.0) * (1 - body)
            ss = np.clip(s * sat_k, 0.0, 1.0)
            res = crop * (1 - mask[..., None]) + rgb(np.full_like(h, hue_t), ss, vv) * mask[..., None]
        Image.fromarray((np.clip(res, 0, 1) * 255 + .5).astype(np.uint8)).save(out / ("podglad_%d_%s.png" % (k, name)), optimize=True)
    shutil.copyfile(src, out / "konfigurator.png")                          # his file, byte for byte
    print("variants", len(COLOURS), "hole", HOLE, "size", (x1 - x0, y1 - y0), "painted px", int((mask > .5).sum()))


def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""): h.update(b)
    return h.hexdigest()


def spakuj(out, koncepcja):
    """tar -> openssl cms -encrypt -aes256 (DER) to the CI transfer certificate -> parts + manifest.json (the format
    install_owner_media.open_pack opens)"""
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
    pack = ROOT / "unity-city/Prywatne" / PACK; pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, pack / f)
    with tempfile.TemporaryDirectory() as tmp:
        skad = {"konfigurator/" + f.name: f for f in sorted(Path(out).glob("*.png"))}
        if koncepcja:
            jpg = Path(tmp) / "koncepcja_strefy.jpg"; Image.open(koncepcja).convert("RGB").save(jpg, quality=95)
            skad["zrodlo/koncepcja_strefy.jpg"] = jpg
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("KONFIGURATOR_PACK: the encrypted pack is shorter than its tar")
        for old in pack.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S = 90 * 1024 * 1024
        for i in range(0, len(data), S):
            name = "part-%03d.cms" % (i // S); (pack / name).write_bytes(data[i:i + S])
            parts.append({"name": name, "bytes": len(data[i:i + S]), "sha256": sha256(pack / name)})
        manifest = {"source": "owner 30.11.2026 11:01: his KONFIGURATOR picture (1916 x 821: KOLOR NADWOZIA, FELGI, PODGLĄD, OPCJE) "
                              "- \"Ten obraz na ścianę konfiguratora i ma on być funkcjonalny że zmieniasz kolor itd\"; used 1:1 "
                              "as the showroom's configurator screen; podglad_*.png = its PODGLĄD car cut out (x 1210-1872, "
                              "y 226-565) and repainted in its own eight swatch colours by unity-tools/mistrzowie/salon/"
                              "konfigurator_podglady.py; zrodlo/ = his picture of the whole zone (reference, not staged)",
                    "target": "Assets/Source/Mistrzowie/SalonWlasciciel/konfigurator (install_owner_media.py; BraxChampionsSalonAuto)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("KONFIGURATOR_PACK %s: %d files, %d parts" % (pack.relative_to(ROOT), len(files), len(parts)))


if __name__ == "__main__":
    a = sys.argv[1:]
    if len(a) < 2: raise SystemExit(__doc__)
    warianty(a[0], a[1])
    if "--pack" in a:
        i = a.index("--pack"); spakuj(a[1], a[i + 1] if i + 1 < len(a) else None)
