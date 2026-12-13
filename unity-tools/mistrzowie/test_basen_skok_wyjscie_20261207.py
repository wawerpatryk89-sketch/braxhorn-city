"""Właściciel 7.12.2026 23:31 "wody na główkę i wychodzenie z wody", 23:34 "O właśnie, w basenie tak samo":
skok na główkę z brzegu basenu i wyjście z wody przez brzeg - tym samym kodem i tymi samymi klipami co przy łodziach."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "unity-city/Assets"
K = 2.33 / 1.80


def text(rel):
    return (ASSETS / rel).read_text(encoding="utf-8")


def const(src, name):
    m = re.search(r"\b" + name + r"\s*=\s*(-?[\d.]+)f", src)
    assert m, name
    return float(m.group(1))


class BasenSkokWyjscie(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.woda = text("Mistrzowie/BraxChampionsWater.cs")
        cls.brzeg = text("Mistrzowie/BraxChampionsBrzegBasenu.cs")
        cls.pass_ = text("Editor/Mistrzowie/BraxChampionsBrzegiBasenow.cs")
        cls.explorer = text("Editor/Mistrzowie/BraxChampionsExplorer.cs")

    def test_lodzie_bez_zmian_basen_dopiero_gdy_nie_ma_lodzi(self):
        w = self.woda
        self.assertIn("if (!Find(out var picked, out var lip, out bool atLadder, out bool deck)) return AkcjaBasenu(key);", w)
        self.assertIn("boat = picked; rama = picked.transform; brzeg = null; edge = lip; ladder = atLadder; skok = 1f;", w)
        self.assertIn('return deck ? "SKOCZ NA GŁÓWKĘ" : atLadder ? "WEJDŹ PO DRABINCE" : "PODCIĄGNIJ SIĘ NA POKŁAD";', w)
        # steering may face the bow, the dive must still face open water
        self.assertIn("if (deck && !DoSteru(v) && !Pomost(v, out _) && !OtwartaWoda(v, anchor, transform.position)) continue;", w)
        self.assertIn("if (!StrefaMorza(first) || !StrefaMorza(end)) return false;", w)

    def test_basen_te_same_klipy_i_fazy(self):
        w = self.woda
        self.assertIn('Begin(deck ? "WaterDive" : "WaterEdge");', w)
        self.assertEqual(w.count('Begin(deck ? "WaterDive" : "WaterEdge");'), 2)       # boat and pool
        self.assertIn('return naBrzegu ? "SKOCZ DO WODY" : brzegBasenu.drabinka ? "WEJDŹ PO DRABINCE" : "WYJDŹ Z WODY";', w)
        self.assertIn("var ship = rama;", w)
        self.assertNotIn("var ship = boat.transform;", w)
        self.assertIn("rama.TransformPoint(landingOnBoat)", w)
        self.assertIn("phase = null; boat = null; rama = null; brzeg = null;", w)
        # the dive ends in THIS pool's water, the sea is asked only at a boat
        self.assertIn("var zone = basen ? basen : StrefaMorza(transform.position);", w)
        i, j = w.index("var basen = brzeg ?"), w.index("var zone = basen ?")
        self.assertIn("Cancel();", w[i:j])                                               # read before Cancel clears the edge

    def test_skok_tylko_z_brzegu_twarza_do_wody_wyjscie_tylko_z_wody(self):
        w = self.woda
        m = re.search(r"bool FindBasen\(out BraxChampionsBrzegBasenu wybrany, out Vector3 lip, out bool naBrzegu, out float skala\)\s*\{(.*?)\n    \}", w, re.S)
        self.assertTrue(m)
        f = m.group(1)
        self.assertIn("player.body.isGrounded && !player.Swimming", f)
        self.assertIn("Vector3.Dot(transform.forward, s.transform.forward) < -.6f", f)
        self.assertIn("if (!deck && (!player.Swimming || d.y >= 0f || d.y < -3.2f || d.z > .15f)) continue;", f)
        self.assertIn("player.vessel || player.seat || player.championsCar", f)
        self.assertLessEqual(const(w, "BrzegOd"), 1.0)          # the deck's other things keep their button a step from the edge
        a = re.search(r"bool AkcjaBasenu\(string key\)\s*\{(.*?)\n    \}", w, re.S).group(1)
        self.assertIn('(key == "jump" && !deck)) return false;', a)
        self.assertIn("if (!deck && !s.Lad(lip, out landingOnBoat)) return false;", a)

    def test_skok_miesci_sie_w_basenie(self):
        b, w = self.brzeg, self.woda
        self.assertIn("var target = diveStart - f * (path.x * skok) + Vector3.up * path.y;", w)
        mins, ods, zap = const(b, "MinSkok"), const(b, "OdSciany"), const(b, "Zapas")
        droga = float(re.findall(r"new Vector2\(([\d.]+)f, -?[\d.]+f\)", w)[-1])
        self.assertAlmostEqual(droga, 6.1261, places=3)

        def skala(woda_od_krawedzi, za_krawedzia):
            # MiejsceNaSkok: the zone box is 35 cm inside the walls, the search allows Zapas round it
            wolne = za_krawedzia + .65
            koniec = za_krawedzia + woda_od_krawedzi - .35 * 1 + zap - (.35 - zap if zap < .35 else 0)
            while wolne < droga + ods and wolne + .25 <= koniec:
                wolne += .25
            s = min(1.0, (wolne - ods) / droga)
            return s if s >= mins else 0.0

        self.assertEqual(skala(16.0, .3), 1.0)                  # the villa's pool along its length: the whole dive
        self.assertGreaterEqual(skala(5.0, .3), mins)           # across its 5 m: a shorter dive
        self.assertLess(skala(5.0, .3), 1.0)
        self.assertEqual(skala(2.4, .3), 0.0)                   # a jacuzzi: no dive
        # the dive never ends closer than OdSciany - Zapas to the far wall's line
        self.assertGreaterEqual(ods - zap, .45)
        self.assertIn("z.basinId != strefa.basinId", b)         # the aquapark's strips of one pool count as one water
        self.assertIn("Physics.CheckBox(", b)

    def test_build_stawia_brzegi_po_zbudowaniu_miasta(self):
        e, p = self.explorer, self.pass_
        i = e.index("FloorsSolid(scene);\n")
        j = e.index("BraxChampionsBrzegiBasenow.Uzbroj(scene)")
        k = e.index("EditorSceneManager.SaveScene(scene, ScenePath)")
        self.assertTrue(i < j < k)
        line = e[e.rfind("\n", 0, j):e.index("\n", j)]
        self.assertIn("BraxChampionsFoundation.Optional(", line)        # a pool without an edge never stops the build
        self.assertIn('z.basinId == "morze"', p)
        self.assertIn("!z.allowsSwimming", p)
        self.assertIn('BraxBuildQuality.Warn("DO POPRAWKI BRZEGI_BASENOW', p)
        self.assertNotIn("throw ", p)
        self.assertIn("g.transform.SetParent(z.transform, true);", p)   # goes with its pool into the pool's streamed area
        self.assertIn("Quaternion.LookRotation(n)", p)                  # +z from the water to the deck, as a boat's stern

    def test_brzeg_szukany_poza_strefa_cofnieta_od_scian(self):
        p = self.pass_
        szukaj, stoi = const(p, "Szukaj"), const(p, "Stoi")
        # the zones stay 35 cm (plan units; x K in the aquapark) inside the walls - in every pool builder
        for rel, n in (("Editor/Mistrzowie/BraxChampionsWille.cs", 1), ("Editor/Mistrzowie/BraxChampionsWillaNabrzeze.cs", 1),
                       ("Editor/Mistrzowie/BraxChampionsWilleKit.cs", 1)):
            self.assertGreaterEqual(len(re.findall(r"zone\.size = new Vector3\([^;]*- \.7f,", text(rel))), n, rel)
        aq = text("Editor/Mistrzowie/BraxChampionsAquaparkTeren.cs")
        self.assertIn("float xa = x + .35f, xb = Mathf.Min(x + strip, maxx) - .35f;", aq)
        self.assertIn("z0 += .35f; z1 -= .35f;", aq)
        self.assertGreater(szukaj, .35 * K + .5)                # reaches the wall from the zone's face
        self.assertGreater(szukaj, .7 * K)                      # ... and sees that the next strip is water, not an edge
        self.assertGreaterEqual(const(p, "PozaPudlo"), .7 * K)  # neighbouring strips' edges meet along the pool's side
        self.assertGreaterEqual(stoi, .4)
        self.assertLessEqual(const(p, "DeckDo"), .8)            # a deck one can pull up on, not a wall
        self.assertIn("if (h.normal.y < .68f || h.point.y < tafla + DeckOd || h.point.y > tafla + DeckDo) return false;", p)
        self.assertIn("Mathf.Abs(d - d0) > Linia || Mathf.Abs(y - y0) > Rowno", p)

    def test_gracz_wola_wode_tak_jak_dotad(self):
        player = text("BraxGymPlayer.cs")
        self.assertIn("if(waterMotion && waterMotion.TryAction(key))return;", player)
        self.assertIn("string waterPrompt=waterMotion ? waterMotion.Prompt() : null;", player)


if __name__ == "__main__":
    unittest.main()
