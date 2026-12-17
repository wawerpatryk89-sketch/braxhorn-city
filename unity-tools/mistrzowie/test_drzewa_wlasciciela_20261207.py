"""Właściciel 7.12 22:36: „Wysyłam ci drzewa, tylko akceptujemy modele, które są dobrej jakości”; 18:49 „R1 dostał drzewa ...
będziesz też powstawiasz”.

Przyjęte iglaki (Forst - Conifers [BOTD]) w zaszyfrowanej paczce, odtwarzane w buildzie na swoje ścieżki, las iglasty za
płotami obu przeniesionych osiedli. Testy czytają źródła i manifest — bez Unity, bez klucza.
"""
import hashlib
import json
import pathlib
import re
import unittest

import drzewa_wlasciciela as dw

ROOT = pathlib.Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city" / "Assets" / "Editor" / "Mistrzowie"
PACZKA = "braxhorn-mistrzowie-drzewa-iglaki-20261207"


def text(p):
    return pathlib.Path(p).read_text(encoding="utf-8")


def const(src, name):
    m = re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)f\b", src)
    assert m, name
    return float(m.group(1))


class Drzewa(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.kod = text(ED / "BraxChampionsDrzewaWlasciciela.cs")
        cls.osiedla = text(ED / "BraxChampionsZOsiedla.cs")
        cls.manifest = json.loads(text(ROOT / "unity-city" / "Prywatne" / PACZKA / "manifest.json"))

    def test_the_pack_holds_the_trees_and_nothing_that_could_break_the_build(self):
        pliki = self.manifest["files"]
        self.assertTrue(all(p.startswith("Assets/Forst/") or p == "Assets/Forst.meta" for p in pliki))
        katalog = re.search(r'Katalog = "([^"]+)"', self.kod).group(1)
        for nazwa in re.search(r"Iglaki = \{ ([^}]+) \}", self.kod).group(1).replace('"', "").split(", "):
            self.assertIn(katalog + nazwa + ".prefab", pliki); self.assertIn(katalog + nazwa + ".prefab.meta", pliki)
        for shader in ("CTI_LOD_Leaves_301.shader", "CTI_LOD_Bark_301.shader", "CTI_LOD_Bark_Array_301.shader", "CTI_LOD_Billboard_301.shader"):
            self.assertTrue(any(p.endswith("/" + shader) for p in pliki), shader)
        self.assertEqual(sum(p.endswith(" LOD0.asset") for p in pliki), 4); self.assertEqual(sum(p.endswith(" LOD1.asset") for p in pliki), 4)
        # no package scripts (a third party's compile error would stop the whole build), no installer, no nested packages
        for zle in (".cs", ".cs.meta", ".unitypackage", ".pdf", ".unity"):
            self.assertFalse(any(p.endswith(zle) for p in pliki), zle)
        self.assertFalse(any("/Installer/" in p or "R3DWorks" in p or "Deferred" in p for p in pliki))
        # the encrypted parts as GitHub takes them, the owner's transfer certificate as in his other packs
        self.assertTrue(all(c["bytes"] < 100 * 1024 * 1024 for c in self.manifest["parts"]))
        wzor = json.loads(text(ROOT / "unity-city" / "Prywatne" / "braxhorn-mistrzowie-plywanie-20261205" / "manifest.json"))
        self.assertEqual(self.manifest["recipientCertificateSha256"], wzor["recipientCertificateSha256"])
        for c in self.manifest["parts"]:
            p = ROOT / "unity-city" / "Prywatne" / PACZKA / c["name"]
            if p.exists():                                                 # not in every sparse checkout
                self.assertEqual(hashlib.sha256(p.read_bytes()).hexdigest(), c["sha256"])

    def test_the_build_restores_them_to_their_own_paths_and_never_commits_them(self):
        self.assertEqual(list(dw.PACZKI), [PACZKA, "braxhorn-mistrzowie-drzewa-brzozy-zrodla-20261207"])
        self.assertEqual(dw.PACZKI[PACZKA], ("Assets/Forst/", "Assets/Forst.meta"))
        self.assertIn("unity-city/Assets/R3DWorks/\n", text(ROOT / ".gitignore"))
        self.assertFalse((ROOT / "unity-city" / "Assets" / "R3DWorks").exists())
        ignore = text(ROOT / ".gitignore")
        self.assertIn("unity-city/Assets/Forst/\n", ignore); self.assertIn("unity-city/Assets/Forst.meta\n", ignore)
        self.assertFalse((ROOT / "unity-city" / "Assets" / "Forst").exists())
        wf = text(ROOT / ".github" / "workflows" / "mistrzowie-apk.yml")
        line = next(l for l in wf.splitlines() if "drzewa_wlasciciela.py" in l)
        self.assertIn('python3 unity-tools/mistrzowie/drzewa_wlasciciela.py || echo "::warning::', line)
        self.assertIn("unity-city/Prywatne/braxhorn-*/", wf)                 # the pack is in the build's checkout
        self.assertIn("KLUCZ: ${{ secrets.BRAXHORN_KEYSTORE_PASS }}", wf[wf.index("name: Geometry and source preparation"):wf.index(line)])
        self.assertIn("out = iom.open_pack(nazwa, Path(tmp))", text(ROOT / "unity-tools" / "mistrzowie" / "drzewa_wlasciciela.py"))
        self.assertIn(PACZKA, self.kod)

    def test_the_birches_get_this_game_s_own_materials_and_phone_sized_detail(self):
        zrodla = "braxhorn-mistrzowie-drzewa-brzozy-zrodla-20261207"
        m = json.loads(text(ROOT / "unity-city" / "Prywatne" / zrodla / "manifest.json"))
        self.assertTrue(all(p.startswith("Assets/R3DWorks/") or p == "Assets/R3DWorks.meta" for p in m["files"]))
        for fbx in ("birch_big_002.fbx", "birch_medium_001.fbx", "birch_small_001.fbx", "CommonReed.fbx", "DandelionOnlyLeaves.fbx"):
            self.assertTrue(any(p.endswith("/" + fbx) for p in m["files"]), fbx)
        self.assertFalse(any(p.endswith(".cs") for p in m["files"]))
        self.assertTrue(all(c["bytes"] < 100 * 1024 * 1024 for c in m["parts"]))
        self.assertIn("URP", m["source"])
        self.assertIn("byłyby różowe", self.kod)
        # only the models and their textures come back in the build (the pack's own materials and shaders are for URP)
        self.assertEqual(dw.PACZKI[zrodla], ("Assets/R3DWorks/Free/URP_RiversidePlants/Trees/fbx/",))
        katalog = re.search(r'BrzozyKatalog = "([^"]+)"', self.kod).group(1)
        self.assertEqual(katalog, dw.PACZKI[zrodla][0])
        nazwy = re.search(r"Brzozy = \{ ([^}]+) \}", self.kod).group(1).replace('"', "").split(", ")
        self.assertEqual(nazwy, ["birch_big_002", "birch_medium_001", "birch_small_001"])
        for n in nazwy:
            for plik in (n + "/" + n + ".fbx", n + "/" + n + ".fbm/" + n + "_Color.png", n + "/" + n + ".fbm/" + n + "_Normal.png",
                         n + "/" + n + ".fbm/" + n + "_Billboard_Color.png"):
                self.assertIn(katalog + plik, m["files"], plik)
        self.assertIn('static string Fbx(string n) => BrzozyKatalog + n + "/" + n + ".fbx";', self.kod)
        self.assertIn('static string Tekstura(string n, string co) => BrzozyKatalog + n + "/" + n + ".fbm/" + n + co + ".png";', self.kod)
        # the game's own two-sided cut-out material; the big birch (67 and 45 thousand triangles first) starts lower on the phone
        shader = text(ROOT / "unity-city" / "Assets" / "Mistrzowie" / "ChampionsDrzewo.shader")
        self.assertIn('Shader "Braxhorn/ChampionsDrzewo"', shader); self.assertIn('public const string ShaderDrzewa = "Braxhorn/ChampionsDrzewo";', self.kod)
        for line in ("Cull Off", "#pragma surface surf Standard fullforwardshadows alphatest:_Cutoff addshadow", "n.z *= IN.facing > 0 ? 1 : -1;"):
            self.assertIn(line, shader)
        uzyte = set(re.findall(r'm\.Set(?:Float|Texture)\("(_\w+)"', self.kod)) - {"_Mode"}
        self.assertTrue(uzyte <= set(re.findall(r"^\s*(?:\[[^\]]+\]\s*)*(_\w+)\s*\(", shader, re.M)), uzyte)
        self.assertRegex(text(ROOT / "unity-city" / "Assets" / "Mistrzowie" / "ChampionsDrzewo.shader.meta"), r"guid: [0-9a-f]{32}\n")
        self.assertIn("public static readonly int[] BrzozaOdPoziomu = { 2, 0, 0 };", self.kod)
        self.assertIn("public const int TeksturaMaks = 2048, KartaTrojkatow = 100;", self.kod)
        self.assertIn("imp.mipMapsPreserveCoverage = true; imp.alphaTestReferenceValue = ProgAlfy;", self.kod)
        self.assertEqual(const(self.kod, "ProgAlfy"), .17)                    # the pack's own cut-off
        # a missing or broken shader never leaves pink trees: Standard with cut-out and one line in the log
        self.assertIn('shader = Shader.Find("Standard");', self.kod)

    def test_the_wood_stands_on_the_estates_lawn_outside_their_fences(self):
        c = lambda n: const(self.kod, n)
        self.assertIn("public const float OsiedleAxisX = AxisX, OsiedleParkZ0 = ParkZ0, OsiedleSouthZ = SouthZ, OsiedlePolX = X1, OsiedleJezdnia = Carriage;", self.osiedla)
        # Pod basenem wycinany jest otwór, zewnętrzne pasy trawnika muszą nadal sięgać za płoty.
        ogrod = (ED / "BraxChampionsBasenyOsiedla.cs").read_text(encoding="utf-8")
        self.assertIn("TerenOsiedla(domy, polTerenu, zapasTerenu, przesuniecie.y, Podloga);", self.osiedla)
        self.assertIn("for (float z = SouthZ - zapas; z < LaczeOsiedla - .01f; z += 34f)", ogrod)
        self.assertIn("Fragment(-pol, pol, z, Mathf.Min(z + 34f, LaczeOsiedla), 0);", ogrod)
        self.assertIn("Top(Grass, a, b, c, d, -.02f);", ogrod)
        self.assertIn('podloga("podłoga osiedla", a, b, c, d);', ogrod)
        self.assertEqual(c("Trawnik"), -.02)
        pol, tyl, brama = 114.0, -236.0, -150.0 + 2.0                         # the estate's fences x +-114, z -236; the lawn ends at z -148
        for pol_terenu, zapas in ((174.0, 60.0),):  # pozostało tylko osiedle północne
            self.assertIn("public const float PolTerenu = %df, ZapasTerenu = %df" % (pol_terenu, zapas), self.osiedla)
            pasy = [(-pol_terenu + c("OdBrzegu"), pol_terenu - c("OdBrzegu"), tyl - zapas + c("OdBrzegu"), tyl - c("OdPlotu")),
                    (-pol_terenu + c("OdBrzegu"), -pol - c("OdPlotu"), tyl - c("OdPlotu"), brama - 10),
                    (pol + c("OdPlotu"), pol_terenu - c("OdBrzegu"), tyl - c("OdPlotu"), brama - 10)]
            miejsc = 0
            for x0, x1, z0, z1 in pasy:
                self.assertTrue(x1 - x0 > c("Rozstaw") and z1 - z0 > c("Rozstaw"))
                self.assertTrue(-pol_terenu < x0 and x1 < pol_terenu and tyl - zapas < z0 and z1 < brama)        # on the lawn
                self.assertTrue(z1 <= tyl - c("OdPlotu") or x1 <= -pol - c("OdPlotu") or x0 >= pol + c("OdPlotu"))  # outside the fences
                nx = len([1 for i in range(100) if x0 + c("Rozstaw") * (.5 + i) < x1]); nz = len([1 for i in range(100) if z0 + c("Rozstaw") * (.5 + i) < z1])
                miejsc += nx * nz
            self.assertTrue(40 <= miejsc * (1 - c("Puste")) <= 110, miejsc)       # a wood, not a wall and not three trees
        for line in ("yield return new Vector4(-polTerenu + OdBrzegu, polTerenu - OdBrzegu, tyl - zapasTerenu + OdBrzegu, tyl - OdPlotu);",
                     "yield return new Vector4(-polTerenu + OdBrzegu, -pol - OdPlotu, tyl - OdPlotu, brama - 10f);",
                     "yield return new Vector4(pol + OdPlotu, polTerenu - OdBrzegu, tyl - OdPlotu, brama - 10f);",
                     "var w = BraxClaudeOsiedle.NaSwiat(px, pz, obrot, przesuniecie);", "var los = new System.Random(ziarno);",
                     "var pien = d.AddComponent<CapsuleCollider>();"):
            self.assertIn(line, self.kod)
        self.assertGreater(c("Rozstaw") - 2 * c("Rozrzut"), 6.5)                 # the crowns (to 7.4 m wide) never grow into each other's trunks
        self.assertAlmostEqual(sum(float(v) for v in re.search(r"Udzial = \{ ([^}]+) \}", self.kod).group(1).replace("f", "").split(", ")), 1.0)
        self.assertIn("BraxChampionsDrzewaWlasciciela.LasOsiedla(g, d, 180f, PolTerenu, ZapasTerenu, 20261207, Nazwa);", self.osiedla)
        self.assertEqual(self.osiedla.count("BraxChampionsDrzewaWlasciciela.LasOsiedla("), 1)
        import json
        from collections import Counter
        plants = json.loads(text(ED.parents[1] / "Braxhorn/Flora32/Wille.json"))["plants"]
        self.assertEqual(len(plants),108)
        self.assertEqual(sorted(Counter(q["group"] for q in plants).values()),[13]*6+[30])
        # no substitutes without the pack
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI DRZEWA_WLASCICIELA brak "', self.kod)
        self.assertIn("if (!iglaki && !brzozy) return 0;", self.kod)
        # mostly conifers behind the houses, mostly birches at the sides
        self.assertLess(const(self.kod, "BrzozyZaDomami"), .5); self.assertGreater(const(self.kod, "BrzozyPoBokach"), .5)
        self.assertNotIn("CreatePrimitive", self.kod)
        self.assertRegex(text(ED / "BraxChampionsDrzewaWlasciciela.cs.meta"), r"guid: [0-9a-f]{32}\n")


if __name__ == "__main__":
    unittest.main()
