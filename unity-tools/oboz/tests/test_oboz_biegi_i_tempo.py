"""Source-level contracts. RaceRegression.cs drives the real simulator offline."""
import math
from pathlib import Path
import unittest

ASSETS = Path(__file__).resolve().parents[3] / "unity-city" / "Assets"
def src(name):
    return (ASSETS / (name + ".cs")).read_text(encoding="utf8")


class TrackAndRhythm(unittest.TestCase):
    def test_single_oval_equal_distances_at_common_finish(self):
        geometry = src("Editor/Oboz/BraxObozTrackGeometry")
        self.assertIn("TrackSegments=128", geometry)
        self.assertIn("laneWidth=1.2f", geometry)
        self.assertIn("actualLengthMetres=100f", geometry)
        self.assertIn("actualLaneWidthMetres=1.5f", geometry)
        lengths = []
        for lane in range(4):
            x = 81.2 + (lane + .5) * 1.2
            points = [(x * math.cos(i * math.pi / 64),
                       (x + 13) * math.sin(i * math.pi / 64)) for i in range(129)]
            lengths.append(sum(math.dist(a, b) for a, b in zip(points, points[1:])))
        self.assertAlmostEqual(lengths[0], 555.50134, places=4)
        self.assertAlmostEqual(lengths[1] - lengths[0], 7.53, places=2)
        self.assertIn("Wyrownanie(pas)+", src("Oboz/BraxObozTorBiegu"))
        self.assertIn("przebieg.Pozycja(pas,0)", geometry)

    def test_input_and_partner_ownership(self):
        race = src("Oboz/BraxObozWyscig")
        self.assertIn("Mathf.Clamp01(ruch.y)", race)
        self.assertNotIn("ruch.x", race)
        self.assertIn("followHeading:true", race)
        # Ownership contract only; projection and bounded angle transitions
        # execute the production helper in test_oboz_camera_math.py.
        self.assertIn("followHeading?Turn(direction,desired,dt)", src("Oboz/BraxObozKadr"))
        self.assertNotIn("gracz.TravelTo(",race)
        self.assertEqual(race.count("if(zbieranie){ZbierzStarterow(dt);return;}"),2)
        self.assertLess(race.index("proba.NaLinii(naMiejscu,dt)"),race.index("zbieranie=false;SygnalStartu()"))
        for token in ["nyxa.ZajmijBieg()", "nyxa.OddajBieg(false)",
                      "UstawStartera(i,dt)", "proba.FazaStartu", "syrena.Pause()", "if(gracz.Paused)return;"]:
            self.assertIn(token, race)
        for method in ["Steruj", "Pauza", "Przerwij"]:
            self.assertIn("BraxObozWyscig." + method, src("BraxGymPlayer"))

    def test_oval_owns_four_native_starters_and_uses_input_edges(self):
        race=src("Oboz/BraxObozWyscig")
        for token in ("Liga.Startujacy(this,BraxObozTorBiegu.Pasy)",
                      "Liga.ZajmijDoBiegu", "Liga.DrogaDoBiegu", "Liga.PodejdzDoBiegu",
                      "Liga.OddajPoBiegu", "proba.Starterzy", 'motion.Odtworz("OBOZ_START_BIEGU"',
                      "Input.GetKeyDown(KeyCode.A)", "Input.GetKeyDown(KeyCode.D)",
                      "BraxDotyk.Klik(button))Impuls(strona)", "proba.WyzerujRytm()"):
            self.assertIn(token,race)
        tick=race.split("void Krok(Vector2",1)[1].split("void LateUpdate",1)[0]
        oval=tick.split("if(!sprint)",1)[1].split("else",1)[0]
        self.assertIn("proba.Aktualizuj(dt,0)",oval)
        self.assertIn("if(zbieranie){ZbierzStarterow(dt);return;}",oval)
        self.assertNotIn("ruch.",oval)
        self.assertIn("OwalAktywny",src("Oboz/BraxObozPrzyciski"))
        self.assertIn("OwalAktywny=>aktywny&&!aktywny.sprint;",race)
        self.assertIn("NaprzemienneSterowanie=>OwalAktywny&&aktywny.proba!=null&&aktywny.proba.MaGracza",race)

    def test_climb_is_driven_by_accepted_hands(self):
        rope = src("Oboz/BraxObozCwiczenie")
        self.assertIn("!OstatniChwyt", rope)
        self.assertIn("klip.length*.5f/odstepChwytow", rope)
        self.assertIn("dt-=krok;", rope)
        self.assertIn("KrokChwytu(przed,granica,krok)", rope)
        self.assertIn('ZapiszCzasObozu("LINA"', rope)

    def test_each_solo_program_has_a_hint(self):
        game = src("Oboz/BraxMinigra")
        for name in ("OPONA SANIE BALE PORECZE FALE STOPIEN ROZGRZEWKA ROWER "
                     "WYCISKANIE BRZUSZKI HANTLE KETTLEBELL").split():
            self.assertIn('case "' + name + '"', game)
        self.assertIn("!lina && fazaRuszyla && proby+1<cel", game)
