"""Owner 5.12: "w morzu rafy koralowe itd, jak zanurkuję, by coś się tam działo, ryby powinny pływać też", "tak, daj rafę
koralową z licencją", "niektórym rybom trzeba dodać ruch, płaszczkę też mam bez ruchu". The reef from the owner's licensed
models (Assets/Source/Mistrzowie/Rafa, rafa.json): built on the sea bed after it, drawn only under the sea, the fish's
motion from the shader (no new skeleton animation), the licence rule the same in the build and in GPT's checker."""
import importlib.util
import json
import re
import struct
import subprocess
import sys
import tempfile
import unittest
import zlib
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
BUILD = (A / "Editor/Mistrzowie/BraxChampionsRafaBuild.cs").read_text(encoding="utf-8")
RAFA = (A / "Mistrzowie/BraxChampionsRafa.cs").read_text(encoding="utf-8")
RYBA = (A / "Mistrzowie/ChampionsRyba.shader").read_text(encoding="utf-8")
POD = (A / "Mistrzowie/BraxChampionsPodWoda.cs").read_text(encoding="utf-8")
FOUND = (A / "Editor/Mistrzowie/BraxChampionsFoundation.cs").read_text(encoding="utf-8")
CHECKER = ROOT / "unity-tools/mistrzowie/rafa_sprawdz.py"

spec = importlib.util.spec_from_file_location("rafa_sprawdz", CHECKER)
rs = importlib.util.module_from_spec(spec)
spec.loader.exec_module(rs)


def png(w, h):
    def chunk(t, d):
        return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    return (b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0))
            + chunk(b"IDAT", zlib.compress(b"\x00" * (1 + 3 * w) * h)) + chunk(b"IEND", b""))


def glb(tex_w, tex_h, tris=1, extensions=()):
    pos = struct.pack("<9f", 0, 0, 0, 1, 0, 0, 0, 1, 0)
    img = png(tex_w, tex_h)
    pad = (4 - len(img) % 4) % 4
    binary = pos + img + b"\x00" * pad
    js = {"asset": {"version": "2.0"}, "extensionsUsed": list(extensions),
          "buffers": [{"byteLength": len(binary)}],
          "bufferViews": [{"buffer": 0, "byteOffset": 0, "byteLength": len(pos)},
                          {"buffer": 0, "byteOffset": len(pos), "byteLength": len(img)}],
          "accessors": [{"bufferView": 0, "componentType": 5126, "count": 3 * tris, "type": "VEC3"}],
          "images": [{"bufferView": 1, "mimeType": "image/png"}],
          "meshes": [{"primitives": [{"attributes": {"POSITION": 0}}]}]}
    j = json.dumps(js).encode("utf-8")
    j += b" " * ((4 - len(j) % 4) % 4)
    body = struct.pack("<II", len(j), 0x4E4F534A) + j + struct.pack("<II", len(binary), 0x004E4942) + binary
    return b"glTF" + struct.pack("<II", 2, 12 + len(body)) + body


MODEL = {"plik": "ryba.glb", "rodzaj": "ryba", "dlugosc_m": .2, "przod": "+z", "tytul": "Fish", "autor": "A",
         "licencja": "CC BY 4.0", "url": "https://example.org/fish"}


class Rafa(unittest.TestCase):
    def test_built_on_the_sea_bed_after_it_and_optional(self):
        bed = FOUND.index("BraxChampionsDnoMorza.Miasto(root,BraxChampionsPlaza.PoleMiasta")
        reef = FOUND.index('Optional("rafa koralowa i ryby (miasto)",()=>BraxChampionsRafaBuild.Miasto(root,BraxChampionsPlaza.PoleMiasta,seaLevel));')
        self.assertLess(bed, reef)

    def test_no_list_or_no_place_is_a_warning_not_a_failed_build(self):
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI RAFA brak " + Manifest', BUILD)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI RAFA nie znaleziono miejsca', BUILD)
        miasto = BUILD[BUILD.index("public static void Miasto("):BUILD.index("static readonly Dictionary<string, Quaternion> Przody")]
        self.assertNotIn("throw", miasto)
        # a species that fails is a warning, the others swim
        self.assertIn('catch (Exception e) { BraxBuildQuality.Warn("DO POPRAWKI RAFA " + m.plik + ": " + e.Message); }', BUILD)

    def test_pieces_stand_on_the_bed_in_their_real_size_under_the_water(self):
        self.assertIn("float sk = wyb.m.wysokosc_m * K / b.size.y * Mathf.Lerp(.75f, 1.25f, R());", BUILD)
        self.assertIn("hit.point.y - .03f * K - b.min.y", BUILD)
        self.assertIn("if (BraxRegion.Bounds(o).max.y > sea - .5f * K) { UnityEngine.Object.DestroyImmediate(o); continue; }", BUILD)
        # only on the sea bed's own mesh (not a quay, a hull, the dredged harbour)
        self.assertIn("static bool NaDnie(float y, float dnoPola) => Mathf.Abs(y - (dnoPola - BraxChampionsDnoMorza.Pod)) < .6f * K;", BUILD)
        self.assertIn("if (!NaDnie(hit.point.y, dnoTu)) continue;", BUILD)
        depth = BUILD.index("float glebokoscTu = (sea - hit.point.y) / K;")
        guard = BUILD.index("if (glebokoscTu < GlebMin || glebokoscTu > GlebMax) continue;", depth)
        self.assertLess(guard, BUILD.index("UnityEngine.Object.Instantiate(wyb.g)"))
        self.assertIn("public const float GlebMin = 4.5f, GlebMax = 12f", BUILD.replace("PlamaR = 10f, ", ""))
        self.assertIn("r.shadowCastingMode = ShadowCastingMode.Off;", BUILD)

    def test_fish_real_length_head_forward_shader_motion(self):
        self.assertIn("float sk2 = m.dlugosc_m * K / b.size.z;", BUILD)
        for k, kat in (('"-z"', "180f"), ('"+x"', "-90f"), ('"-x"', "90f")):
            self.assertRegex(BUILD, r"\{ %s, Quaternion\.Euler\(0, %s, 0\) \}" % (re.escape(k), re.escape(kat)))
        self.assertIn('Shader.Find("Braxhorn/ChampionsRyba")', BUILD)
        self.assertIn("enableInstancing = true", BUILD)
        self.assertIn("#pragma multi_compile_instancing", RYBA)
        # the tail's wave grows to the tail; the ray's wings to their tips
        self.assertIn("float t = saturate(.5 - z);", RYBA)
        self.assertIn("v.vertex.x += fala * _Amp * _Dl * (.12 + .88 * t * t);", RYBA)
        self.assertIn("v.vertex.y += fala * _Amp * _Szer * s * s;", RYBA)
        self.assertIn("OryginalnyRuch(m, g, root)", BUILD)
        self.assertIn('animation.clip = animation.GetClip("ReefSwim")', BUILD)

    def test_drawn_only_under_the_sea_near_a_reef(self):
        self.assertIn("Pod = pod; PodMorzem = pod && morze;", POD)
        self.assertIn("Pokaz(BraxChampionsPodWoda.PodMorzem && blisko);", RAFA)
        self.assertIn("if (!widac) return;", RAFA)
        self.assertIn("Graphics.DrawMeshInstanced(g.siatka, s, g.materialy[s], l.m, n, null, ShadowCastingMode.Off", RAFA)
        self.assertIn("if (c.y > gora) c.y = gora;", RAFA)          # never out of the water
        self.assertIn("new System.Random(4242)", RAFA)              # the same schools every run

    def test_licence_rule(self):
        for lic, ok in (("CC0", True), ("CC BY 4.0", True), ("CC BY-SA 4.0", True), ("CC Attribution", True),
                        ("CC Attribution-ShareAlike", True), ("CC0 Public Domain", True), ("CC BY-NC 4.0", False),
                        ("CC-BY-ND-3.0", False), ("CC Attribution-NonCommercial", False), ("Standard", False), ("", False)):
            self.assertEqual(rs.licencja_ok(lic), ok, lic)
        # the build's rule word for word the same
        for frag in ('slowa.Contains("NC")', 'slowa.Contains("ND")', 'razem.Contains("NONCOMMERCIAL")', 'razem.Contains("NODERIV")',
                     's.StartsWith("CC0")', 's.Contains("PUBLIC DOMAIN")', 's.StartsWith("CC BY")', 's.StartsWith("CC ATTRIBUTION")'):
            self.assertIn(frag, BUILD)
        self.assertIn("if (!Licencja(m.licencja))", BUILD)

    def test_checker_on_a_real_glb(self):
        with tempfile.TemporaryDirectory() as d:
            d = Path(d)
            (d / "ryba.glb").write_bytes(glb(2048, 64))
            (d / "rafa.json").write_text(json.dumps({"modele": [MODEL]}), encoding="utf-8")
            bledy, _, _ = rs.sprawdz(d)
            self.assertTrue(any("2048x64" in b for b in bledy), bledy)
            (d / "ryba.glb").write_bytes(glb(512, 512, tris=6000))
            bledy, _, _ = rs.sprawdz(d)
            self.assertTrue(any("6000 trójkątów" in b for b in bledy), bledy)
            (d / "ryba.glb").write_bytes(glb(512, 512, extensions=["KHR_draco_mesh_compression"]))
            bledy, _, _ = rs.sprawdz(d)
            self.assertTrue(any("Draco" in b for b in bledy), bledy)
            (d / "ryba.glb").write_bytes(glb(1024, 512))
            bledy, uwagi, modele = rs.sprawdz(d)
            self.assertEqual(bledy, [])
            self.assertEqual(modele[0]["_tekstury"], [(1024, 512)])
            out = subprocess.run([sys.executable, str(CHECKER), "--folder", str(d), "--zapisz"], capture_output=True, text=True)
            self.assertEqual(out.returncode, 0, out.stdout + out.stderr)
            meta = (d / "ryba.glb.meta").read_text(encoding="utf-8")
            self.assertIn("guid: " + rs.guid("ryba.glb"), meta)
            self.assertIn('"Fish" - A - CC BY 4.0 - https://example.org/fish', (d / "ATTRIBUTION.txt").read_text(encoding="utf-8"))
            bez = dict(MODEL, licencja="CC BY-NC 4.0", autor="")
            (d / "rafa.json").write_text(json.dumps({"modele": [bez]}), encoding="utf-8")
            out = subprocess.run([sys.executable, str(CHECKER), "--folder", str(d)], capture_output=True, text=True)
            self.assertEqual(out.returncode, 1)

    def test_template_passes_the_rules(self):
        t = json.loads((ROOT / "unity-tools/mistrzowie/rafa_szablon.json").read_text(encoding="utf-8"))
        rodzaje = {m["rodzaj"] for m in t["modele"]}
        self.assertTrue({"koral", "ryba", "plaszczka"} <= rodzaje)
        for m in t["modele"]:
            self.assertTrue(rs.licencja_ok(m["licencja"]), m)
            self.assertGreater(m.get("dlugosc_m" if m["rodzaj"] in rs.PLYWA else "wysokosc_m", 0), 0)

    def test_own_guids(self):
        nowe = {}
        for f in ("Mistrzowie/BraxChampionsRafa.cs.meta", "Mistrzowie/ChampionsRyba.shader.meta",
                  "Editor/Mistrzowie/BraxChampionsRafaBuild.cs.meta", "Source/Mistrzowie/Rafa.meta"):
            nowe[re.search(r"guid: ([0-9a-f]{32})", (A / f).read_text(encoding="utf-8")).group(1)] = f
        self.assertEqual(len(nowe), 4)
        for meta in A.rglob("*.meta"):
            rel = str(meta.relative_to(A)).replace("\\", "/")
            if rel in nowe.values():
                continue
            m = re.search(r"guid: ([0-9a-f]{32})", meta.read_text(encoding="utf-8", errors="ignore"))
            if m:
                self.assertNotIn(m.group(1), nowe, rel)


if __name__ == "__main__":
    unittest.main()
