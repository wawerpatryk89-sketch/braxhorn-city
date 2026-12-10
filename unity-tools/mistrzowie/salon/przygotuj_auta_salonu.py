#!/usr/bin/env python3
"""MIASTO MISTRZÓW - the BRAXHORN cars' pack for the salon (owner 30.11.2026 17:37 "w tym salonie mają być wszystkie
Braxhorn, nasze samochody"; 17:50 "Tylko te sportowe samochody wszystkie").

After auta_salonu.mjs (the cars turned front +z, at their real length, on y = 0, nothing glowing, simplified, LOD1):
  - every image out of the .glb into _tekstury/<car>/, named by its content (LOD0 and LOD1 share one file: no copy in the
    game), "__lin" for data (normal, metal/roughness, occlusion - glTFast reads them linear; BraxMiastoAssetyTekstury
    imports them without sRGB), the sampler's clamp / mirror kept in the name; a PNG without real alpha becomes a JPEG
    (q 92) - Unity compresses it again at import, the pack is a third;
  - the .glb keeps a relative link (uri) and its BIN loses the images (the buffer views renumbered);
  - --pack: tar -> openssl cms -encrypt -aes256 (DER) to the CI transfer certificate -> parts + manifest.json, the pack
    braxhorn-sklep-salon-auta-01 (target pojazdy_salon_01: install_sklep_modele.py stages it to
    Assets/Source/Prywatne/Miasto/pojazdy_salon_01/, BraxMiastoAssety.Model loads it). The repository is public: the
    owner's cars only encrypted.

    node auta_salonu.mjs SRC_DIR OUT_DIR
    python3 przygotuj_auta_salonu.py OUT_DIR [--pack]

Never starts Unity, a build or a workflow."""
import hashlib
import io
import json
import shutil
import struct
import subprocess
import sys
import tarfile
import tempfile
from pathlib import Path

sys.dont_write_bytecode = True
from PIL import Image                                            # noqa: E402

ROOT = Path(__file__).resolve().parents[3]
TARGET = "pojazdy_salon_01"
PACK = "braxhorn-sklep-salon-auta-01"
# (30.11 23:06, his new bodies for the gallery - auta_tripo.py: another pack by --target / --pack / --source / --oryginaly)
ZRODLO_TXT = ("Draft release \"Postacie\" of the repository, asset Osiedle_14_pojazdow_z_tablicami.zip (the owner's models): the eight "
              "sports cars BX 10007-10014. Prepared by unity-tools/mistrzowie/salon/auta_salonu.mjs and przygotuj_auta_salonu.py.\n")
ZRODLO = ("Właściciel 30.11.2026 17:37: \"w tym salonie mają być wszystkie Braxhorn, nasze samochody, które mamy "
          "stworzone\"; 17:50 \"nasze samochody to nie są te karetki … Tylko te sportowe\" - osiem aut sportowych "
          "z wydania \"Postacie\" (Osiedle_14_pojazdow_z_tablicami.zip): BX 10007-10014, przód +z, prawdziwe "
          "metry, opony na y = 0, bez świecenia, LOD0 + LOD1, tekstury wspólne w _tekstury/<auto>/")
ORYGINALY = None       # a folder of his files as he sent them: kept in the pack under oryginal/ (he deletes his own copies)
GLB_MAGIC, CH_JSON, CH_BIN = 0x46546C67, 0x4E4F534A, 0x004E4942
CLAMP, MIRROR = 33071, 33648


def sha256(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for b in iter(lambda: f.read(1 << 20), b""):
            h.update(b)
    return h.hexdigest()


def czytaj(path):
    data = path.read_bytes()
    magic, _v, _l = struct.unpack_from("<III", data, 0)
    if magic != GLB_MAGIC:
        raise SystemExit("AUTA_SALONU: not a .glb: %s" % path)
    off, chunks = 12, []
    while off + 8 <= len(data):
        clen, ctype = struct.unpack_from("<II", data, off)
        chunks.append([ctype, data[off + 8: off + 8 + clen]])
        off += 8 + clen
    return json.loads(chunks[0][1].decode("utf-8").rstrip(" \x00")), chunks


def zapisz(path, js, bin_):
    raw = json.dumps(js, separators=(",", ":"), ensure_ascii=False).encode("utf-8")
    raw += b" " * ((4 - len(raw) % 4) % 4)
    bin_ += b"\x00" * ((4 - len(bin_) % 4) % 4)
    body = struct.pack("<II", len(raw), CH_JSON) + raw + struct.pack("<II", len(bin_), CH_BIN) + bin_
    path.write_bytes(struct.pack("<III", GLB_MAGIC, 2, 12 + len(body)) + body)


def role(js):
    """image -> (linear, wrap suffix): linear only when every use is data"""
    tex, samplers = js.get("textures") or [], js.get("samplers") or []
    kolor, dane, wrap = set(), set(), {}

    def zrodlo(info):
        if not isinstance(info, dict) or not isinstance(info.get("index"), int):
            return None
        t = tex[info["index"]]
        s = t.get("source")
        if s is not None and s not in wrap:
            sm = t.get("sampler")
            w = samplers[sm].get("wrapS", 10497) if isinstance(sm, int) else 10497
            wrap[s] = "__clamp" if w == CLAMP else "__mirror" if w == MIRROR else ""
        return s

    for m in js.get("materials") or []:
        pbr = m.get("pbrMetallicRoughness") or {}
        for info in (pbr.get("baseColorTexture"), m.get("emissiveTexture")):
            s = zrodlo(info)
            if s is not None:
                kolor.add(s)
        for info in (pbr.get("metallicRoughnessTexture"), m.get("normalTexture"), m.get("occlusionTexture")):
            s = zrodlo(info)
            if s is not None:
                dane.add(s)
        for ext in (m.get("extensions") or {}).values():
            for key, info in (ext.items() if isinstance(ext, dict) else []):
                if key.endswith("Texture"):
                    s = zrodlo(info)
                    if s is not None:
                        (kolor if key in ("sheenColorTexture", "specularColorTexture") else dane).add(s)
    return {i: (i in dane and i not in kolor, wrap.get(i, "")) for i in range(len(js.get("images") or []))}


def obraz(b):
    """the image bytes as they go into the pack: a PNG without real alpha -> JPEG q 92"""
    if b[:8] != b"\x89PNG\r\n\x1a\n":
        return b, "jpg"
    im = Image.open(io.BytesIO(b))
    if im.mode in ("RGBA", "LA", "P"):
        a = im.convert("RGBA").getchannel("A")
        if a.getextrema()[0] < 250:
            return b, "png"                                      # a real mask: stays a PNG
    out = io.BytesIO()
    im.convert("RGB").save(out, "JPEG", quality=92, optimize=True)
    return out.getvalue(), "jpg"


def osobno(glb, tekstury, key):
    """the images out into tekstury/ (named by content), the .glb linked to them and its BIN without them"""
    js, chunks = czytaj(glb)
    binc = next(c for t, c in chunks if t == CH_BIN)
    views = js.get("bufferViews") or []
    rola = role(js)
    obrazowe = set()
    n = 0
    for i, img in enumerate(js.get("images") or []):
        bv = img.get("bufferView")
        if not isinstance(bv, int):
            continue
        v = views[bv]
        b = binc[v.get("byteOffset", 0): v.get("byteOffset", 0) + v["byteLength"]]
        b2, ext = obraz(b)
        lin, wrap = rola.get(i, (False, ""))
        name = "%s_%s%s%s.%s" % (key, hashlib.sha256(b).hexdigest()[:10], "__lin" if lin else "", wrap, ext)
        tekstury.mkdir(parents=True, exist_ok=True)
        if not (tekstury / name).exists():
            (tekstury / name).write_bytes(b2)
        img.pop("bufferView")
        img["uri"] = "_tekstury/%s/%s" % (key, name)
        img["mimeType"] = "image/png" if ext == "png" else "image/jpeg"
        obrazowe.add(bv)
        n += 1
    # the BIN without the images: the other views packed again, renumbered
    nowe, mapa, bin_ = [], {}, bytearray()
    for i, v in enumerate(views):
        if i in obrazowe:
            continue
        a = v.get("byteOffset", 0)
        dane = binc[a: a + v["byteLength"]]
        bin_ += b"\x00" * ((4 - len(bin_) % 4) % 4)
        v = dict(v); v["byteOffset"] = len(bin_)
        bin_ += dane
        mapa[i] = len(nowe); nowe.append(v)
    js["bufferViews"] = nowe
    for acc in js.get("accessors") or []:
        if "bufferView" in acc:
            acc["bufferView"] = mapa[acc["bufferView"]]
        sp = acc.get("sparse")
        if sp:
            sp["indices"]["bufferView"] = mapa[sp["indices"]["bufferView"]]
            sp["values"]["bufferView"] = mapa[sp["values"]["bufferView"]]
    js["buffers"][0]["byteLength"] = len(bin_)
    zapisz(glb, js, bytes(bin_))
    return n


def przygotuj(out):
    d = Path(out) / TARGET
    kat = json.loads((d / "katalog.json").read_text(encoding="utf-8"))
    for key in kat["auta"]:
        for f in [d / (key + ".glb"), d / (key + "_lod1.glb")] + ([d / (key + "_lod2.glb")] if (d / (key + "_lod2.glb")).exists() else []):
            n = osobno(f, d / "_tekstury" / key, key)
            print("AUTA_SALONU %-24s images %d -> %.1f MB" % (f.name, n, f.stat().st_size / 1e6))
        kat["auta"][key]["tekstury"] = sorted(p.name for p in (d / "_tekstury" / key).iterdir())
    (d / "katalog.json").write_text(json.dumps(kat, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    razem = sum(p.stat().st_size for p in d.rglob("*") if p.is_file())
    print("AUTA_SALONU %d cars, %.1f MB" % (len(kat["auta"]), razem / 1e6))
    return d


def spakuj(d):
    wzor = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-lototo-20261116"
    pack = ROOT / "unity-city/Prywatne" / PACK
    pack.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"):
        shutil.copy2(wzor / f, pack / f)
    zrodlo = d.parent / "oryginal"
    zrodlo.mkdir(exist_ok=True)
    (zrodlo / "zrodlo.txt").write_text(ZRODLO_TXT, encoding="utf-8")
    with tempfile.TemporaryDirectory() as tmp:
        skad = {}
        for p in sorted(d.rglob("*")):
            if p.is_file():
                skad[TARGET + "/" + p.relative_to(d).as_posix()] = p
        skad["oryginal/zrodlo.txt"] = zrodlo / "zrodlo.txt"
        if ORYGINALY:
            for p in sorted(Path(ORYGINALY).rglob("*")):
                if p.is_file():
                    skad["oryginal/" + p.relative_to(ORYGINALY).as_posix()] = p
        files = {rel: sha256(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files:
                t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(pack / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size:
            raise SystemExit("AUTA_SALONU_PACK: the encrypted pack is shorter than its tar")
        for old in pack.glob("part-*.cms"):
            old.unlink()
        data = cms.read_bytes(); parts = []; S = 90 * 1024 * 1024
        for i in range(0, len(data), S):
            name = "part-%03d.cms" % (i // S)
            (pack / name).write_bytes(data[i:i + S])
            parts.append({"name": name, "bytes": len(data[i:i + S]), "sha256": sha256(pack / name)})
        manifest = {
            "source": ZRODLO,
            "target": TARGET,
            "staging": "unity-city/Assets/Source/Prywatne/Miasto/" + TARGET + " (BraxMiastoAssety.Model; BraxChampionsSalonAuto)",
            "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key "
                      "recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
            "tarSha256": sha256(tar), "cmsSha256": sha256(cms), "parts": parts, "files": files,
            "recipientCertificateSha256": sha256(pack / "recipient.crt")}
        (pack / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("AUTA_SALONU_PACK %s: %d files, %d parts" % (pack.relative_to(ROOT), len(files), len(parts)))


if __name__ == "__main__":
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    arg = sys.argv[2:]

    def opcja(nazwa):
        return arg[arg.index(nazwa) + 1] if nazwa in arg and arg.index(nazwa) + 1 < len(arg) else None
    TARGET = opcja("--target") or TARGET
    PACK = opcja("--pack-name") or PACK
    ZRODLO = opcja("--source") or ZRODLO
    ZRODLO_TXT = (opcja("--source") + "\n") if opcja("--source") else ZRODLO_TXT
    ORYGINALY = opcja("--oryginaly")
    d = przygotuj(sys.argv[1])
    if "--pack" in arg:
        spakuj(d)
