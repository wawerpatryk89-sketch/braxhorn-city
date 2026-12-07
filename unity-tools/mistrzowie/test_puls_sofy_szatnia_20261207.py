"""Właściciel 7.12 23:02: „To teraz poprawam puls. Te sofy, bo one mają prześwitne, są źle zbudowane. Sofy i tam jakieś
ścianki ... są przejścia i szatnia jest otwarta dla każdego.”

PULS: sofy zamknięte dookoła, naroża lóż zamknięte, przejścia ze schodów do szatni i ochrony zamknięte drzwiami PERSONEL,
lady szatni nie da się przeskoczyć. Testy czytają źródło — bez Unity.
"""
import pathlib
import re
import unittest

ROOT = pathlib.Path(__file__).resolve().parents[2]
SRC = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsPuls.cs").read_text(encoding="utf-8")
BATCH = (ROOT / "unity-city/Assets/Editor/Mistrzowie/BraxChampionsMeshBatch.cs").read_text(encoding="utf-8")
GRACZ = (ROOT / "unity-city/Assets/BraxGymPlayer.cs").read_text(encoding="utf-8")


class PulsSofySzatnia(unittest.TestCase):
    def test_no_cushion_of_a_sofa_is_open_at_the_back(self):
        self.assertIn("public void Cushion(Material m, Vector3 c, Vector3 size, float r, float puf, Quaternion rot, int seg = 2, int mid = 2, bool bottom = false, bool back = true)", BATCH)
        sofa = SRC[SRC.index("static void SofaWelur("):SRC.index("W.Siedzisko(L(0f, .45f, .1f) * K, rot * Vector3.forward, \"PULS | sofa\"); Sof++;")]
        wywolania = re.findall(r"\bCu\(([^;]+)\);", sofa)
        self.assertGreaterEqual(len(wywolania), 5)
        for w in wywolania:
            if w.startswith("float x0"): continue                          # the helper's own declaration
            arg = [a.strip() for a in w.split(",")]
            if len(arg) >= 11:
                self.assertEqual(arg[10], "true", w)                       # the back face is built
        # the seat cushions run back into the frame (its face z -.30), the padding starts behind them, under their top
        self.assertIn(".30f, .45f, -.305f, .445f, .05f, .022f, 2, 1, true);", sofa)
        self.assertIn("const float yb0 = .41f, yb1 = .88f, zb = -.292f;", sofa)
        self.assertLess(.41, .45)

    def test_the_booth_is_a_closed_u(self):
        loza = SRC[SRC.index("static void Loza("):SRC.index("public const float StolA")]
        self.assertIn("foreach (float sx in new[] { -1f, 1f })", loza)
        self.assertIn("b.Cushion(welurC, c + rot * new Vector3(sx * (W2 - .073f), .50f, (-D2 + zs0) * .5f), new Vector3(.154f, .80f, zs0 + D2 + .008f), .05f, .006f, rot, 2, 1, false, true);", loza)
        # the corner piece: the backs' height (0.10..0.90), from the back sofa's back plane to the side sofa's end, its outer
        # face 4 mm outside the back sofa's end (no two faces in one plane)
        self.assertAlmostEqual(.50 - .80 / 2, .10); self.assertAlmostEqual(.50 + .80 / 2, .90)
        self.assertAlmostEqual(.073 + .154 / 2 - .15, 0.0, places=6)          # inner face on the frame's 15 cm
        self.assertAlmostEqual(.154 / 2 - .073, .004, places=6)               # outer face 4 mm proud

    def test_no_open_way_from_the_stairs_into_the_cloakroom_or_the_guards_room(self):
        i = SRC.index("Mur(b, sciana, false, c, .2f, Wall, 7f, y0, y1, (3f, 4.6f, 2.3f));")
        self.assertIn('if (p == 0) Drzwi(b, false, c, .2f, 3f, 4.6f, y0, 2.3f, prawa ? 1 : -1, "PERSONEL", true, false, false, czern, false);', SRC[i:i + 900])
        self.assertIn('(otwierane ? " (otwierane przy podejściu)" : " (zamknięte na stałe)")', SRC)
        # the upper floors' doorways stay: the way from the stairs to the galleries
        self.assertNotIn("if (p >= 0) Drzwi(b, false, c,", SRC)

    def test_the_cloakroom_s_counter_cannot_be_jumped(self):
        # the player's jump: 6.2 m/s up against 18 m/s2 = 1.07 m - over a counter 1.05 m
        self.assertIn("if(odbicie){jumpPending=false;if(body.isGrounded)vertical=6.2f;}", GRACZ); self.assertIn("vertical-=18f*dt;", GRACZ)
        self.assertGreater(6.2 ** 2 / (2 * 18), 1.05)
        sz = SRC[SRC.index("static void Szatnia("):][:2600]
        self.assertIn("KB(b, czern, x, x + .2f, 0f, 1.05f, 1.6f, 5.4f);", sz)
        self.assertIn("W.KolizjaMM(PX(x + .05f) * K, PX(x + .15f) * K, (FFL0 + 1.05f) * K, (FFL0 + 2.55f) * K, PZ(1.6f) * K, PZ(5.4f) * K);", sz)
        self.assertIn("Mur(b, sciana, false, 13f, .2f, Wall, 7f, 0f, h, (1.6f, 5.4f, 2.5f));", SRC)       # the opening it shuts: z 1.6..5.4, to 2.5


if __name__ == "__main__":
    unittest.main()
