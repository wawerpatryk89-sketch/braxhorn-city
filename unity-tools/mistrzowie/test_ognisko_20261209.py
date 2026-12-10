"""MIASTO MISTRZÓW — ognisko na zachodnim końcu plaży (właściciel 9.12.2026: z listy dla zachodniej plaży wybrał tylko
„Ognisko z kłodami”; karta: „Krąg z kamieni, kłody do siedzenia, ogień wieczorem”). Bez siatkówki, bez lamp. 17:26 ogień z jego
GIFa (zaszyfrowana paczka), na próbę pali się też w dzień (17:36)."""
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
RT = ROOT / "unity-city/Assets/Mistrzowie"
OG = (ED / "BraxChampionsOgnisko.cs").read_text(encoding="utf-8")
PLAZA = (ED / "BraxChampionsBeachFurnishings.cs").read_text(encoding="utf-8")
SHADER = (RT / "ChampionsOgnisko.shader").read_text(encoding="utf-8")
MIG = (RT / "BraxChampionsOgniskoMigotanie.cs").read_text(encoding="utf-8")
PB = ROOT / "unity-tools/mistrzowie/podglad_budynek"


def stala(nazwa):
    return float(re.search(r"\b" + nazwa + r" = (-?[\d.]+)f", OG).group(1))


def brzeg(x):
    s = lambda t: (lambda u: u * u * (3 - 2 * u))(min(1, max(0, t)))
    blend = s((x - 50) / 37) * s((700 - x) / 49)
    glebiej = -231 + 5 * math.sin(x * .013 + .4) + 2.4 * math.sin(x * .034 + 1.1)
    return -163 + (glebiej + 163) * blend


class Miejsce(unittest.TestCase):
    def test_zachodni_koniec_plazy(self):
        x, z = stala("X"), stala("Z")
        self.assertLess(x, 121 - 25)                                    # well before the first public loungers (x 121)
        self.assertGreater(x, 60)
        self.assertLess(z, -161 - 20)                                   # 20 m and more past the promenade's edge
        self.assertGreater(z, brzeg(x) + 25)                            # 25 m and more from the water
        # (10.12 audit: on its own Optional - a failure of the fire never takes the beach club with it)
        self.assertIn('BraxChampionsFoundation.Optional("plaża: ognisko",()=>BraxChampionsOgnisko.Zbuduj(root));', PLAZA)
        self.assertLess(PLAZA.index("SwimBuoys(root);"), PLAZA.index("BraxChampionsOgnisko.Zbuduj(root)"))
        self.assertIn("static float Y(float x, float z) => BraxChampionsBeachFurnishings.SandY(x, z);", OG)

    def test_tylko_ognisko(self):
        self.assertNotRegex(OG, r"static void (Siatk|Boisk|Lamp)")                   # no court, no lamp posts (his pick)
        self.assertEqual(OG.count("BraxChampionsLatarnieBudowa.Swiatlo("), 1)             # only the fire's own light


class Czesci(unittest.TestCase):
    def test_prawdziwe_drewno_i_kamienie(self):
        # owner 16:35 "ma być drewnem, powiedziałem": the scans themselves (simplified for a phone), their own 4K maps
        self.assertIn("public const int Kamieni = 15, Klod = 4;", OG)
        for slug in ("namaqualand_stones_01", "dead_tree_trunk", "dry_branches_medium_01"):
            self.assertIn('"' + slug + '", 1f, Color.white)', OG)
            self.assertIn("'" + slug + "'", (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8"))
            self.assertIn("https://polyhaven.com/a/" + slug, (ROOT / "unity-city/Assets/Source/Mistrzowie/Ognisko/CREDITS.md").read_text(encoding="utf-8"))
        self.assertNotIn("Ikosfera", OG); self.assertNotIn("pine_bark", OG); self.assertNotIn("m.Tube(", OG)   # no wood or stone made in code
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI PLAZA_OGNISKO: brak " + Drewno', OG)
        import struct
        b = (ROOT / "unity-city/Assets/Source/Mistrzowie/Ognisko/drewno.bytes").read_bytes()
        self.assertEqual(b[:4], b"DRW1")
        n, = struct.unpack_from("<i", b, 4); i = 8; nazwy = []
        for _ in range(n):
            ln, = struct.unpack_from("<i", b, i); i += 4; nazwy.append(b[i:i + ln].decode()); i += ln
            nv, ni = struct.unpack_from("<ii", b, i); i += 8 + nv * 32 + ni * 2
            self.assertLess(ni // 3, 6500)                                                     # simplified for a phone
        self.assertEqual(i, len(b))
        self.assertEqual(nazwy[0], "kloda")
        for k in "abc": self.assertIn("dry_branches_medium_01_" + k, nazwy)
        for k in "abcde": self.assertIn("namaqualand_stones_01_" + k, nazwy)
        tool = (ROOT / "unity-tools/mistrzowie/ognisko/drewno_lod.py").read_text(encoding="utf-8")
        self.assertIn('f.write(b"DRW1")', tool); self.assertIn("1.0 - t[1]", tool)

    def test_klody_do_siedzenia(self):
        self.assertIn('var st = go.AddComponent<BraxSeat>(); st.label = "KŁODA"; st.surfaceY = p.y * K;', OG)
        self.assertIn("Quaternion.LookRotation(doOgnia, Vector3.up)", OG)                   # facing the fire
        self.assertIn('BraxChampionsMeshBatch.Collider(kolizje, "kłoda przy ognisku " + k, c, new Vector3(L, 2f * r, kl.szer * s), yaw);', OG)
        self.assertIn("foreach (float u in new[] { -.55f, .55f })", OG)                   # two to a log

    def test_ogien_wlasciciela(self):
        # 17:26 "Zobacz, mam gifa, ogniska. Ognia się, coś z tego zrobisz?" - his flames, a flipbook, only from his encrypted pack
        self.assertIn('public const string PaczkaOgnia = "braxhorn-mistrzowie-ognisko-20261209";', OG)
        self.assertIn('public const string Klatki = BraxChampionsOgniskoTextureImport.Folder + "ogien/ogien_klatki.png";', OG)
        self.assertIn('plomien.SetTexture("_Klatki", klatki);', OG)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI PLAZA_OGNISKO_OGIEN: brak klatek ognia właściciela "', OG)   # no drawn fire instead
        imp = (ED / "BraxChampionsOgniskoTextureImport.cs").read_text(encoding="utf-8")
        self.assertIn('public const string Folder = "Assets/Source/Mistrzowie/OgniskoWlasciciel/";', imp)
        self.assertIn("android.format = TextureImporterFormat.ASTC_5x5;", imp)
        self.assertIn("t.wrapMode = UnityEngine.TextureWrapMode.Clamp;", imp)
        self.assertRegex((ED / "BraxChampionsOgniskoTextureImport.cs.meta").read_text(), r"guid: [0-9a-f]{32}\nMonoImporter:")
        inst = (ROOT / "unity-tools/mistrzowie/install_owner_media.py").read_text(encoding="utf-8")
        self.assertIn('("braxhorn-mistrzowie-ognisko-20261209", "OgniskoWlasciciel",', inst)
        self.assertIn("unity-city/Assets/Source/Mistrzowie/OgniskoWlasciciel/\n", (ROOT / ".gitignore").read_text(encoding="utf-8"))
        import json
        pack = ROOT / "unity-city/Prywatne/braxhorn-mistrzowie-ognisko-20261209"
        man = json.loads((pack / "manifest.json").read_text())
        self.assertEqual(sorted(man["files"]), ["ogien/ogien_klatki.png", "zrodlo/ognisko_animowane_do_gry.gif"])
        for part in man["parts"]:
            self.assertTrue((pack / part["name"]).exists())
            self.assertNotEqual((pack / part["name"]).read_bytes()[:8], b"\x89PNG\r\n\x1a\n")        # encrypted, never in the clear
        tool = (ROOT / "unity-tools/mistrzowie/ognisko/ogien_wlasciciela.py").read_text(encoding="utf-8")
        self.assertIn("KOLUMNY, WIERSZE, KLATEK, FPS = 4, 3, 12, 10", tool)
        self.assertIn("KADR = (68, 293, 0, 290)", tool)
        self.assertIn("public const float OgienW = 1.52f, OgienH = 1.96f;", OG)          # 225 / 148, 290 / 148

    def test_proba_w_dzien(self):
        # 17:35-17:36 "później będzie się palił tylko w nocy ... dla próby teraz normalnie niech się pali też w dzień"
        self.assertIn("public const bool TylkoNoca = false;", OG)
        self.assertIn("if (TylkoNoca) { pt.gameObject.SetActive(false); nocne.Add(pt.gameObject); }", OG)
        self.assertIn("Poloz(zar, TylkoNoca ? zarDzien : zarNoc, kam,", OG)
        self.assertIn("if (grupa && TylkoNoca) { grupa.dzien = zarDzien; grupa.noc = zarNoc;", OG)
        self.assertIn("nocne.Add(swiatlo);", OG)                                          # the light: at night
        self.assertIn("swiatlo.AddComponent<BraxChampionsOgniskoMigotanie>()", OG)
        self.assertIn('public const string ShaderOgnia = "Braxhorn/Ognisko";', OG)

    def test_shader_ognia(self):
        self.assertIn('Shader "Braxhorn/Ognisko"', SHADER)
        for s in ("Blend One OneMinusSrcAlpha", "ZWrite Off", "Cull Off", '"Queue"="Transparent"', "_Time.y", "sampler2D _Klatki;",
                  "float3 prawo = float3(d.y, 0, -d.x);", "lerp(tex2D(_Klatki, Komorka(k0, uv)), tex2D(_Klatki, Komorka(k1, uv)), w)"):
            self.assertIn(s, SHADER)
        self.assertRegex((RT / "ChampionsOgnisko.shader.meta").read_text(), r"guid: [0-9a-f]{32}\nShaderImporter:")

    def test_migotanie(self):
        self.assertIn("public sealed class BraxChampionsOgniskoMigotanie : MonoBehaviour", MIG)
        self.assertIn("swiatlo.intensity = moc * (.72f + .5f * n);", MIG)
        for f in (RT / "BraxChampionsOgniskoMigotanie.cs.meta", ED / "BraxChampionsOgnisko.cs.meta"):
            self.assertRegex(f.read_text(), r"guid: [0-9a-f]{32}\nMonoImporter:")


class Podglad(unittest.TestCase):
    def test_ten_sam_kod(self):
        proj = (PB / "budynek.csproj").read_text()
        self.assertIn("BraxChampionsOgnisko.cs", proj); self.assertIn("KontekstPlazy.cs", proj)
        self.assertIn('scena == "ognisko"', (PB / "Program.cs").read_text())
        ctx = (PB / "KontekstPlazy.cs").read_text()
        for linia in ("float blend=S((x-50f)/37f)*S((700f-x)/49f);", "float t=Mathf.Clamp01((-161f-z)/(-161f-s));",
                      "return .16f-2.26f*Mathf.Pow(t,1.32f)"):
            self.assertIn(linia, PLAZA); self.assertIn(linia, ctx)                          # copied line for line
        rb = (PB / "render_blender.py").read_text()
        self.assertIn("if slug == '@shader:Braxhorn/Ognisko':", rb)
        self.assertIn("PODGLAD_OGIEN", rb)


if __name__ == "__main__":
    unittest.main()
