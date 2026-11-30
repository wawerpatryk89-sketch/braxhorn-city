#!/usr/bin/env python3
"""MIASTO MISTRZÓW - wyposażenie bunkra klasyków: biuro i warsztat z modeli właściciela (30.11.2026).

Owner 30.11 01:05-01:19: "Tu Ci podsyłam materiały, jakieś obrazy, dywany, biurka stare, różne rzeczy … zrobisz konkretne
biuro … i konkretny bunkier na te auta. Ma być zajebisty." - his two packs bunkier.zip (14 models) and b7nkier2.zip (19),
PRL-era things: a desk, an office chair, a 366 armchair, an oriental carpet, a tiled stove, a Neptun TV, a Dorota radio, a
dial telephone, a tea glass, a Metron clock, the eagle, the PZPR sign, a map of the voivodeships, an ID card, posters
(Cieślewicz, Starowieyski), a Zawisza pennant, Kujawiak beer signs, an FSO plate, Belma badges, a ticket punch board, a
bus stop sign, a militia uniform on its stand, a workshop sign, a compressor, a tyre machine, an engine on its stand, a
CPN jerrycan, an oil dispenser, a stack of tyres.

Each model as the owner gave it (its mesh, its own texture), only:
  - scaled to its real size (the exporters' 2 m cube / Tripo's 1 m) and stood on y = 0, centred in x / z;
  - its images down to the phone's close-up budget (ZASADY 3: 2048 colour, 1024 normal / metal-roughness), JPEG 90 - the
    8K / 4K originals (370 MB) stay with the owner, not in the repository;
  - katalog.json: its name, its real size (x, y, z in metres), where it goes (BraxChampionsBunkier places them).
Then the encrypted pack braxhorn-sklep-bunkier-01 (the format install_sklep_modele.py opens; the repository is public).

    python3 przygotuj_bunkier.py <folder with the owner's .glb> <work folder> [--spakuj]
"""
import io
import json
import shutil
import struct
import sys
from pathlib import Path

import numpy as np
import trimesh
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
TARGET = "wnetrze_bunkier_01"
PACK = ROOT / "unity-city/Prywatne/braxhorn-sklep-bunkier-01"
# source file -> (name in the game, the dimension fixed: "h" height / "d" the largest horizontal / "max", metres)
MODELE = {
    "air compressor 3d model.glb": ("kompresor", "d", 1.05),
    "automotive parts 3d model.glb": ("kanister_cpn", "h", .47),
    "beer label 3d model (1).glb": ("kujawiak_figura", "h", .95),
    "beer label 3d model.glb": ("kujawiak_tabliczka", "max", .45),
    "bus stop sign 3d model.glb": ("tabliczka_przystanek", "d", .60),
    "car engine 3d model.glb": ("silnik_na_stojaku", "h", .95),
    "green armchair 3d model.glb": ("fotel_366", "h", .78),
    "industrial machine 3d model.glb": ("maszyna_do_opon", "h", 1.25),
    "lampa 'bankierka' 3d model.glb": ("plakat_cieslewicz", "h", 1.00),
    "oriental carpet 3d model.glb": ("dywan", "d", 3.00),
    "police uniform 3d model.glb": ("mundur_milicji", "h", 1.78),
    "reklamowa tablica 3d model.glb": ("tablica_rzeczy_niemozliwe", "d", .80),
    "sport club pennant 3d model.glb": ("proporczyk_zawisza", "h", .38),
    "stacked tire 3d model.glb": ("opony_stos", "h", .78),
    "tea glass 3d model.glb": ("szklanka_herbaty", "h", .11),
    "telewizor 'neptun' 3d model.glb": ("telewizor_neptun", "h", .92),
    "ticket validators 3d model.glb": ("tablica_kasowniki", "h", 1.00),
    "tripo_convert_0bd62e9c-98f9-460c-a90e-8feeb1ada417.glb": ("dowod_osobisty", "max", .125),
    "tripo_convert_154fb70d-29b8-4fad-a9aa-f7bbc146c690.glb": ("mapa_wojewodztw", "h", 1.15),
    "tripo_convert_23d96cf6-7b41-4ee6-87de-1deb86f97dc3.glb": ("orzel", "h", .60),
    "tripo_convert_302134fd-5b40-4983-b597-6092364146bb.glb": ("krzeslo_biurowe", "h", .92),
    "tripo_convert_559c61fc-a47c-4cfb-9733-d28a78abe495.glb": ("tablica_pzpr", "d", .85),
    "tripo_convert_7d9c94cd-247c-46f3-a557-7b12f9ab7545.glb": ("telefon", "d", .24),
    "tripo_convert_eacf7c3c-acbd-41d6-bb92-cb3f043d7219.glb": ("piec_kaflowy", "h", 2.30),
    "tripo_convert_ecda0909-e984-47f1-9951-1f01cfe34069.glb": ("emblematy_belma", "d", .30),
    "tripo_convert_ee0bbbf3-10a5-46a6-ad88-a89229437c61.glb": ("biurko", "h", .78),
    "vintage fuel pump 3d model.glb": ("dystrybutor_oleju", "h", 1.10),
    "vintage metal plate 3d model.glb": ("tabliczka_fso", "d", .45),
    "vintage poster 3d model.glb": ("plakat_glosy", "h", 1.00),
    "vintage radio 3d model (1).glb": ("radio_dorota", "d", .34),
    "wall clock 3d model.glb": ("zegar_metron", "max", .42),
    "workshop safety sign 3d model.glb": ("tablica_warsztat", "d", .65),
    # Poly Haven (CC0, polyhaven_meble.py; owner 01:45 "taborety, jakieś sofy, takie te stare … przed nim mały stolik"): their
    # real metres kept ("r"), the round coffee table down to a small one
    "polyhaven_Sofa_01.glb": ("sofa_stara", "r", 1.0),
    "polyhaven_coffee_table_round_01.glb": ("stolik_kawowy", "d", .85),
    "polyhaven_WoodenTable_02.glb": ("stolik_boczny", "r", 1.0),
    "polyhaven_folding_wooden_stool.glb": ("taboret_drewniany", "r", 1.0),
    "polyhaven_metal_stool_01.glb": ("stolek_barowy", "r", 1.0),
    "polyhaven_industrial_storage_cart.glb": ("wozek_warsztatowy", "r", 1.0),
    # the workshop (owner: "żeby nie wyglądały na puste"): a tool chest and a vice on the bench, steel racks, oil drums, a
    # welding cart, a car under its cover
    "polyhaven_metal_tool_chest.glb": ("skrzynka_narzedziowa", "r", 1.0),
    "polyhaven_bench_vice_01.glb": ("imadlo", "r", 1.0),
    "polyhaven_oil_tin.glb": ("puszka_oleju", "r", 1.0),
    "polyhaven_Barrel_01.glb": ("beczka_oleju", "r", 1.0),
    "polyhaven_worn_metal_rack.glb": ("regal_metalowy", "r", 1.0),
    "polyhaven_portable_welding_cart.glb": ("spawarka", "r", 1.0),
    "polyhaven_covered_car.glb": ("auto_pod_plandeka", "r", 1.0),
}
GLB, JSON_, BIN = 0x46546C67, 0x4E4F534A, 0x004E4942


def czytaj(p):
    b = Path(p).read_bytes()
    jl = struct.unpack_from("<I", b, 12)[0]
    js = json.loads(b[20:20 + jl])
    off = 20 + jl
    bl, bt = struct.unpack_from("<II", b, off)
    assert bt == BIN
    return js, b[off + 8: off + 8 + bl]


def zapisz(p, js, bin_):
    raw = json.dumps(js, separators=(",", ":"), ensure_ascii=False).encode()
    raw += b" " * ((4 - len(raw) % 4) % 4)
    bin_ += b"\x00" * ((4 - len(bin_) % 4) % 4)
    body = struct.pack("<II", len(raw), JSON_) + raw + struct.pack("<II", len(bin_), BIN) + bin_
    Path(p).write_bytes(struct.pack("<III", GLB, 2, 12 + len(body)) + body)


def role(js):
    """image -> "kolor" / "dane" (normal, metal-roughness, occlusion)"""
    r = {}
    for m in js.get("materials", []):
        pbr = m.get("pbrMetallicRoughness", {})
        for key, info, kind in (("b", pbr.get("baseColorTexture"), "kolor"), ("e", m.get("emissiveTexture"), "kolor"),
                                ("mr", pbr.get("metallicRoughnessTexture"), "dane"), ("n", m.get("normalTexture"), "dane"),
                                ("o", m.get("occlusionTexture"), "dane")):
            if info is not None:
                src = js["textures"][info["index"]]["source"]
                if r.get(src) != "kolor": r[src] = kind
    return r


def przygotuj(src, dst, wymiar, rozmiar):
    js, bin_ = czytaj(src)
    sc = trimesh.load(str(src), force="scene")
    lo, hi = sc.bounds
    ext = hi - lo
    miara = {"h": ext[1], "d": max(ext[0], ext[2]), "max": ext.max(), "r": 1.0}[wymiar]
    s = rozmiar / miara
    cx, cz, y0 = (lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2, lo[1]
    # one new root over the scene's roots: p' = t + s * p (the base's centre on the origin, real metres)
    scene = js["scenes"][js.get("scene", 0)]
    js["nodes"].append({"name": "skala_realna", "children": scene["nodes"], "scale": [s, s, s],
                        "translation": [-cx * s, -y0 * s, -cz * s]})
    scene["nodes"] = [len(js["nodes"]) - 1]
    # the images to the phone's budget; the buffer rebuilt view by view
    rola = role(js)
    nowe = {}
    for i, im in enumerate(js.get("images", [])):
        v = js["bufferViews"][im["bufferView"]]
        data = bin_[v.get("byteOffset", 0): v.get("byteOffset", 0) + v["byteLength"]]
        img = Image.open(io.BytesIO(data))
        limit = 2048 if rola.get(i, "kolor") == "kolor" else 1024
        if max(img.size) > limit:
            img = img.resize((limit, limit) if img.size[0] == img.size[1] else
                             tuple(int(round(d * limit / max(img.size))) for d in img.size), Image.LANCZOS)
        out = io.BytesIO()
        if img.mode in ("RGBA", "LA") and rola.get(i) == "kolor" and np.asarray(img.getchannel("A")).min() < 250:
            img.save(out, "PNG", optimize=True); im["mimeType"] = "image/png"
        else:
            img.convert("RGB").save(out, "JPEG", quality=90); im["mimeType"] = "image/jpeg"
        nowe[im["bufferView"]] = out.getvalue()
    blob = b""
    for k, v in enumerate(js["bufferViews"]):
        data = nowe.get(k)
        if data is None: data = bin_[v.get("byteOffset", 0): v.get("byteOffset", 0) + v["byteLength"]]
        blob += b"\x00" * ((4 - len(blob) % 4) % 4)
        v["byteOffset"] = len(blob); v["byteLength"] = len(data); v["buffer"] = 0
        blob += data
    js["buffers"] = [{"byteLength": len(blob)}]
    zapisz(dst, js, blob)
    return [round(float(e * s), 3) for e in ext]


def main(a):
    if len(a) < 2: raise SystemExit(__doc__)
    src, work = Path(a[0]), Path(a[1])
    lib = work / TARGET
    if lib.exists(): shutil.rmtree(lib)
    lib.mkdir(parents=True)
    katalog = {"zrodlo": "właściciel 30.11.2026 01:05 (bunkier.zip, b7nkier2.zip), unity-tools/mistrzowie/bunkier/przygotuj_bunkier.py",
               "osie": "Unity: +y w górę, przód modelu +z (glTF); metry rzeczywiste (przed K); podstawa: środek obrysu, y = 0",
               "modele": []}
    for plik, (nazwa, wymiar, rozmiar) in MODELE.items():
        w = przygotuj(src / plik, lib / (nazwa + ".glb"), wymiar, rozmiar)
        katalog["modele"].append({"nazwa": nazwa, "plik": nazwa + ".glb", "wym": w, "zrodlo": plik})
        print("BUNKIER_MODEL %-28s %6.3f x %6.3f x %6.3f m  %5.1f MB" % (nazwa, *w, (lib / (nazwa + ".glb")).stat().st_size / 1e6))
    (lib / "katalog.json").write_text(json.dumps(katalog, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    if "--spakuj" in a:
        spakuj(lib)


def spakuj(lib):
    """the klasyki packer's format (przygotuj_klasyki.spakuj): tar -> CMS to the CI transfer certificate -> 90 MB parts"""
    import hashlib, subprocess, tarfile, tempfile
    def sha(p): return hashlib.sha256(Path(p).read_bytes()).hexdigest()
    wzor = ROOT / "unity-city/Prywatne/braxhorn-sklep-motory-01"
    PACK.mkdir(parents=True, exist_ok=True)
    for f in ("recipient.crt", "recipient.pem.enc"): shutil.copy2(wzor / f, PACK / f)
    with tempfile.TemporaryDirectory(dir=lib.parent) as tmp:
        # (the owner's originals - 370 MB of 8K / 4K maps - stay with him: the pack carries what the game uses)
        skad = {}
        skad.update({"%s/%s" % (TARGET, f.relative_to(lib).as_posix()): f for f in lib.rglob("*") if f.is_file()})
        files = {rel: sha(skad[rel]) for rel in sorted(skad)}
        tar = Path(tmp) / "pack.tar"
        with tarfile.open(tar, "w") as t:
            for rel in files: t.add(skad[rel], arcname=rel)
        cms = Path(tmp) / "pack.cms"
        subprocess.run(["openssl", "cms", "-encrypt", "-binary", "-aes256", "-outform", "DER", "-in", str(tar), "-out", str(cms),
                        str(PACK / "recipient.crt")], check=True)
        if cms.stat().st_size < tar.stat().st_size: raise SystemExit("BUNKIER_PACK: the encrypted pack is shorter than its tar - disk full?")
        tar_sha = sha(tar); tar.unlink()
        for old in PACK.glob("part-*.cms"): old.unlink()
        data = cms.read_bytes(); parts = []; S = 90 * 1024 * 1024
        for i in range(0, len(data), S):
            name = "part-%03d.cms" % (i // S); (PACK / name).write_bytes(data[i:i + S])
            parts.append({"name": name, "bytes": len(data[i:i + S]), "sha256": sha(PACK / name)})
        manifest = {"source": "Właściciel 30.11.2026 01:05-01:19: wyposażenie bunkra klasyków (biuro i warsztat PRL) - bunkier.zip + b7nkier2.zip",
                    "target": TARGET, "staging": "unity-city/Assets/Source/Prywatne/Miasto/" + TARGET + " (BraxMiastoAssety.Model)",
                    "format": "tar -> openssl cms -encrypt -aes256 (DER) to recipient.crt (Braxhorn camp input transfer; its private key recipient.pem.enc is protected by KLUCZ in Actions) -> split 90 MB",
                    "tarSha256": tar_sha, "cmsSha256": sha(cms), "parts": parts, "files": files,
                    "recipientCertificateSha256": sha(PACK / "recipient.crt")}
        (PACK / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n")
    print("BUNKIER_PACK %s: %d files, %d parts" % (PACK, len(files), len(parts)))


if __name__ == "__main__":
    main(sys.argv[1:])
