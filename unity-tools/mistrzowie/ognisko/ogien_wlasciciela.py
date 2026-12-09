"""MIASTO MISTRZÓW - the beach fire's flames from the owner's own fire (9.12.2026 17:26: "Zobacz, mam gifa, ogniska. Ognia się,
coś z tego zrobisz?", after 16:35 "A ogień ma być prawdziwym ogniem"). His animated GIF ognisko_animowane_do_gry.gif: 12 frames,
362 x 362, 10 frames a second (1.2 s, looping), a campfire - a stone ring, a teepee of logs and its flames - on a white ground.
The game's fire has its own real stones and wood (Poly Haven's scans, BraxChampionsOgnisko), so only HIS FLAMES are taken:

  - the white ground keyed out: every pixel's least opacity over the white ("colour to alpha": a = max over R, G, B of
    (W - C) / W) gives the flames' thin hazy edges their own colour (premultiplied: C - (1 - a) W);
  - the flame's yellow-white core, which against white keys out almost clear, made whole: the flame's outline (a > .22),
    closed (3 px) and its holes filled, opaque where it is bright - there the colour is the frame's own;
  - his stones and logs left out: what is dark (brightest channel under .42 .. .62) or grey (red barely over blue: the
    stones' rims against the white) is not flame; the bottom of the frame - his logs and stones - faded out from the logs'
    middle (y 240) to the crop's foot (y 290) above which the flames stand on the game's own teepee;
  - the GIF's dithering softened (0.5 px), each frame cropped round the teepee's middle (x 180 of 362: 225 x 290 px,
    148 px a metre - his stone ring is the game's 1.95 m ring), set 240 x 320 in a 4 x 3 sheet (960 x 960; the resampling's ringing clamped under the cover), RGB the flame's
    light premultiplied by A (Braxhorn/Ognisko: Blend One OneMinusSrcAlpha - it glows at night and covers the sand by day).

The repository is public: his GIF and the sheet made from it go only into the encrypted pack braxhorn-mistrzowie-ognisko-20261209
(install_owner_media.py PLAKATY -> Assets/Source/Mistrzowie/OgniskoWlasciciel/ogien/ogien_klatki.png; his GIF stays in the pack
as zrodlo/). Never starts Unity, a build or a workflow.

    python3 ogien_wlasciciela.py HIS.gif OUT_DIR [--pack]
"""
import json
import shutil
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True
ROOT = Path(__file__).resolve().parents[3]
PACK = "braxhorn-mistrzowie-ognisko-20261209"
KOLUMNY, WIERSZE, KLATEK, FPS = 4, 3, 12, 10
KADR = (68, 293, 0, 290)                 # x0, x1, y0, y1 in his 362 x 362 frame: round the teepee's middle (x 180.5)
KLATKA = (240, 320)                      # a cell of the sheet (w, h)
PIKSELI_NA_METR = 148.0                  # his stone ring (290 px) = the game's ring (1.95 m)
OGIEN_W = (KADR[1] - KADR[0]) / PIKSELI_NA_METR   # 1.52 m: the flame's quad, its foot on the teepee's middle
OGIEN_H = (KADR[3] - KADR[2]) / PIKSELI_NA_METR   # 2.03 m


def sha256(p):
    import hashlib
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def klatki(gif):
    """his GIF -> the 4 x 3 sheet (uint8 RGBA, premultiplied) and the per-frame alpha coverage"""
    import numpy as np
    from PIL import Image
    from scipy import ndimage as nd
    im = Image.open(gif)
    if getattr(im, "n_frames", 1) != KLATEK:
        raise SystemExit("OGIEN: expected %d frames, got %d" % (KLATEK, getattr(im, "n_frames", 1)))
    fr = []
    for i in range(KLATEK):
        im.seek(i)
        fr.append(np.asarray(im.convert("RGB")).astype(np.float32) / 255)
    A = np.stack(fr)
    W = np.median(A[:, :10, :10].reshape(-1, 3), 0)                       # his white ground (~.98, .97, .97)
    x0, x1, y0, y1 = KADR
    cw, ch = KLATKA
    sheet = np.zeros((ch * WIERSZE, cw * KOLUMNY, 4), np.float32)
    pokrycie = []
    yy = np.arange(A.shape[1], dtype=np.float32)[:, None]
    stopa = np.clip((290.0 - yy) / 50.0, 0, 1)                            # his logs' and stones' band faded out
    stopa = stopa * stopa * (3 - 2 * stopa)
    for k in range(KLATEK):
        c = nd.gaussian_filter(A[k], (.5, .5, 0))
        a = np.clip(((W - c) / W).max(-1), 0, 1)
        jasn = c.max(-1)
        sil = nd.binary_fill_holes(nd.binary_closing(a > .22, iterations=3))
        rdzen = nd.gaussian_filter(sil.astype(np.float32), 1.2) * (jasn > .55)
        al = np.maximum(a, rdzen)
        ciemne = np.clip((jasn - .42) / .2, 0, 1)
        cieplo = np.clip((c[..., 0] - c[..., 2] - .05) / .2, 0, 1)
        al = al * ciemne * np.maximum(cieplo, (rdzen > .5) * (jasn > .8)) * stopa
        pre = np.clip(c - (1 - al[..., None]) * W, 0, 1) * (al[..., None] > 0)
        pre = np.minimum(pre, al[..., None])                               # premultiplied: never brighter than its cover
        rgba = np.concatenate([pre, al[..., None]], -1)[y0:y1, x0:x1]
        cell = np.asarray(Image.fromarray((rgba * 255 + .5).astype(np.uint8), "RGBA").resize((cw, ch), Image.LANCZOS)).astype(np.float32) / 255
        cell[..., :3] = np.minimum(cell[..., :3], cell[..., 3:])           # the resampling's ringing: no light past its cover
        r, q = divmod(k, KOLUMNY)
        sheet[r * ch:(r + 1) * ch, q * cw:(q + 1) * cw] = cell
        pokrycie.append(float(cell[..., 3].mean()))
    return (np.clip(sheet, 0, 1) * 255 + .5).astype(np.uint8), pokrycie


def spakuj(gif, sheet_png):
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-tablica-top-20261209"
    pack = ROOT / "unity-city/Prywatne" / PACK
    pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"):
        shutil.copy2(wzor / f, pack / f)
    skad = {"ogien/ogien_klatki.png": Path(sheet_png), "zrodlo/" + Path(gif).name: Path(gif)}
    with tempfile.TemporaryDirectory() as tmp:
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files:
                t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size:
            raise SystemExit("OGIEN: the encrypted pack is shorter than its tar")
        for old in pack.glob("part-*.cms"):
            old.unlink()
        data = cms.read_bytes(); parts = []; S = 90 * 1024 * 1024
        for i in range(0, len(data), S):
            name = "part-%03d.cms" % (i // S); (pack / name).write_bytes(data[i:i + S])
            parts.append({"name": name, "bytes": len(data[i:i + S]), "sha256": sha256(pack / name)})
        manifest = {"source": "owner 9.12.2026 17:26: his animated campfire (ognisko_animowane_do_gry.gif, 12 frames, 10 fps) - the beach fire's flames",
                    "target": "Assets/Source/Mistrzowie/OgniskoWlasciciel/ogien (install_owner_media.py; BraxChampionsOgnisko)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("OGIEN_PACK %s: %d files, %d parts" % (pack.relative_to(ROOT), len(files), len(parts)))


def main(argv):
    if len(argv) < 2:
        raise SystemExit(__doc__)
    from PIL import Image
    gif, out = Path(argv[0]), Path(argv[1])
    (out / "ogien").mkdir(parents=True, exist_ok=True)
    sheet, pokrycie = klatki(gif)
    png = out / "ogien" / "ogien_klatki.png"
    Image.fromarray(sheet, "RGBA").save(png, optimize=True)
    print("OGIEN_KLATKI %s %dx%d frames=%d fps=%d quad %.2f x %.2f m cover=%s" % (png, sheet.shape[1], sheet.shape[0], KLATEK, FPS,
          OGIEN_W, OGIEN_H, ",".join("%.3f" % p for p in pokrycie)))
    if "--pack" in argv[2:]:
        spakuj(gif, png)


if __name__ == "__main__":
    main(sys.argv[1:])
