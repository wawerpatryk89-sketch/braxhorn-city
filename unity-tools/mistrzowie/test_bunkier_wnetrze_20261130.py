"""30.11.2026 (owner 01:03-01:19): the classics' bunker premium - the asphalt road in with kerbs, every wall a real texture
(glazed tiles under whitewashed brick, board-marked concrete, a stone-clad portal), and the PRL office, workshop and the Kujawiak display (no bar, owner 01:57) from
the owner's two packs (bunkier.zip, b7nkier2.zip)."""
import json
import re
import sys
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ED = ROOT / "unity-city/Assets/Editor/Mistrzowie"
BU = (ED / "BraxChampionsBunkier.cs").read_text(encoding="utf-8")
WN = (ED / "BraxChampionsBunkierWnetrze.cs").read_text(encoding="utf-8")
PACK = ROOT / "unity-city/Prywatne/braxhorn-sklep-bunkier-01"
sys.path.insert(0, str(ROOT / "unity-tools/mistrzowie/bunkier"))
import przygotuj_bunkier as P  # noqa: E402

POLYHAVEN = re.findall(r"'([a-z0-9_]+)'", (ROOT / "unity-tools/mistrzowie/prepare_assets.py").read_text(encoding="utf-8")
                       .split("POLYHAVEN_SLUGS=(", 1)[1].split("POLYHAVEN_MAPS", 1)[0])


class Paczka(unittest.TestCase):
    def test_encrypted_and_complete(self):
        m = json.loads((PACK / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(m["target"], P.TARGET)
        self.assertEqual(m["target"], "wnetrze_bunkier_01")
        nazwy = {v[0] for v in P.MODELE.values()}
        self.assertEqual(len(nazwy), 45)          # the owner's 32 + Poly Haven's 13 (01:45: sofa, tables, stools; the workshop's)
        for n in nazwy:
            self.assertIn("wnetrze_bunkier_01/%s.glb" % n, m["files"])
        self.assertIn("wnetrze_bunkier_01/katalog.json", m["files"])
        # the repository is public: nothing readable in the pack's folder
        self.assertFalse(any(p.suffix in (".glb", ".png", ".jpg", ".json") and p.name != "manifest.json" for p in PACK.iterdir()))
        for part in m["parts"]:
            self.assertTrue((PACK / part["name"]).exists())

    def test_every_model_the_code_places_is_in_the_pack(self):
        nazwy = {v[0] for v in P.MODELE.values()}
        uzyte = set(re.findall(r'(?:Postaw|NaScianie)\("([a-z0-9_]+)"', WN))
        self.assertTrue(uzyte)
        self.assertEqual(uzyte - nazwy, set())
        # every one of the owner's things is used (the duplicate tyre stack once, three times over)
        self.assertEqual(nazwy - uzyte, set())

    def test_real_sizes(self):
        # the owner's exporters give a 2 m cube / Tripo 1 m: each scaled to a real thing's size
        self.assertEqual(P.MODELE["tripo_convert_eacf7c3c-acbd-41d6-bb92-cb3f043d7219.glb"], ("piec_kaflowy", "h", 2.30))
        self.assertEqual(P.MODELE["tea glass 3d model.glb"], ("szklanka_herbaty", "h", .11))
        self.assertEqual(P.MODELE["tripo_convert_ee0bbbf3-10a5-46a6-ad88-a89229437c61.glb"], ("biurko", "h", .78))
        # Poly Haven's in their own real metres
        self.assertEqual(P.MODELE["polyhaven_Sofa_01.glb"], ("sofa_stara", "r", 1.0))

    def test_sitting_corner(self):
        # owner 01:45: an old sofa, stools, a small table before the armchairs
        for n in ("sofa_stara", "stolik_kawowy", "taboret_drewniany", "stolek_barowy"):
            self.assertIn('Postaw("%s"' % n, WN)
        # owner 01:57: "żadnego baru nie kazałem robić … to miało być na wystawkę" - the figure and its sign on show, no counter
        self.assertNotIn("static void Bar(", WN)
        self.assertIn("static void Wystawka()", WN)
        # 02:30 (owner: "wybrał miejsce naprawdę najgorsze"): at the end of the aisle on the hall's axis, facing the tunnel
        self.assertIn('Postaw("kujawiak_figura", xc, h, B.OsZ, -90f, false, 0f, .006f);', WN)
        self.assertIn("float x1 = B.HallX1 - .25f", WN)


class Wykonczenie(unittest.TestCase):
    def test_every_surface_a_real_texture(self):
        kod = BU + WN
        slugi = re.findall(r'SourceMaterial\("[^"]+", "([a-z0-9_]+)"', kod)
        self.assertGreaterEqual(len(slugi), 18)
        for s in slugi:
            self.assertIn(s, POLYHAVEN, s)                   # downloaded by prepare_assets.py before Unity
        # owner 30.11 15:07 ("jak ta droga wygląda … premium"): the road and the cut's floor Asphalt Pit Lane (was Clean Asphalt)
        for s in ("asphalt_pit_lane", "granite_tile_03", "concrete_wall_009", "rustic_stone_wall", "large_floor_tiles_02", "long_white_tiles",
                  "whitewashed_brick", "herringbone_parquet", "wooden_panels", "beige_wall_001", "lacquered_cherry_wood",
                  "anti_slip_concrete", "blue_metal_plate", "wood_table"):
            self.assertIn(s, slugi)
        # no plain-coloured wall, floor or ceiling left: the old tinted floor scan on the walls and the plain steel are gone
        self.assertNotIn("betonWnetrze", BU)
        # (T.stal - the Quad Park's road lamps' steel, used by the bunker road's lamps since 30.11 16:11 - is the scanned metal)
        self.assertIn('stal = BraxChampionsFoundation.LibraryMetal("tor_kladow_stal"', (ED / "BraxChampionsTorKladow.cs").read_text(encoding="utf-8"))
        self.assertNotIn("T.szuter", BU)
        self.assertIn('stal = BraxChampionsFoundation.LibraryMetal("bunkier_stal"', BU)

    def test_walls_tiled_under_brick(self):
        mur = BU[BU.index("static void Mur("):BU.index("// the tunnel and the hall")]
        self.assertLess(mur.index("W.MM(glazura"), mur.index("W.MM(cegla"))
        self.assertIn("public const float Glazura = 1.4f;", BU)
        self.assertGreaterEqual(BU.count("Mur(Hall"), 5)

    def test_asphalt_road_with_kerbs(self):
        d = BU[BU.index("static void Droga("):BU.index("static void Wykop(")]
        self.assertIn('"bunkier_droga", v.ToArray(), n.ToArray(), uv.ToArray(), t, asfalt, true);', d)
        self.assertIn('"bunkier_krawezniki", kv.ToArray(), kn.ToArray(), ku.ToArray(), kt, kraweznik, false);', d)
        # the banks 0.12 m under the asphalt (it stood 0.3 m proud like a slab)
        self.assertIn("Mathf.Lerp(Mathf.Min(yd - .36f, h), h,", BU)
        self.assertIn("Quad(asfalt, a - la * WykopPol", BU)

    def test_layout(self):
        self.assertIn("CarX1 = -395f", BU)
        self.assertIn("float dl = CarX1 - HallX0 - 4f", BU)
        self.assertIn("BraxChampionsBunkierWnetrze.Zbuduj(grupa);", BU)
        self.assertLess(BU.index("Klasyki(grupa);"), BU.index("BraxChampionsBunkierWnetrze.Zbuduj(grupa);"))
        # the office: a door in its glazed partition, the owner's models through the region's helper (keeps a root scale)
        self.assertIn("Przegroda(new Vector2(x0, z0), new Vector2(B.HallX1, z0), DrzwiX0, DrzwiX1);", WN)
        # the office's walls in front of the hall's columns
        self.assertIn("x1 = B.HallX1 - Odsuniecie", WN)
        self.assertIn("BraxChampionsModel.Postaw(", WN)
        self.assertNotIn("BraxMiastoAssety.Postaw(", WN)
        self.assertIn('B.Gdzie.TryGetValue("milicja", out var mo)', WN)
        # the tyres side by side, one stack on another as the model is (owner 01:19)
        self.assertIn('for (int i = 0; i < 3; i++) Postaw("opony_stos"', WN)
        self.assertIn("for (int r = 0; r < 2; r++)", WN)


if __name__ == "__main__":
    unittest.main()
