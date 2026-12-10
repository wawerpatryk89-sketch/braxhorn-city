"""MIASTO R1 10.12: kolumny BRAXHORN AUDIO w NOVA, muzyka przy DJ-u, spiker zawodów na torze żużlowym."""
from pathlib import Path
import re
import unittest

R = Path(__file__).resolve().parents[2]
A = R / "unity-city/Assets"


def cs(rel):
    return (A / rel).read_text(encoding="utf-8")


class Nova(unittest.TestCase):
    def test_kolumny_w_nova(self):
        s = cs("Editor/Claude/Region/BraxMiastoNova.cs")
        self.assertIn("if (KolumnyAudio()) return;", s)
        k = s[s.index("static bool KolumnyAudio()"):]
        k = k[:k.index("\n    }\n")]
        for plik in ("stage_1800", "thunder_xl", "pulse_1200"):
            self.assertIn('"' + plik + '"', k)
        self.assertIn("BraxMiastoAssety.Jest(BraxR1Glosniki.Paczka)", k)
        self.assertIn('mb.grupa = "nova"', k)
        self.assertIn("SetStaticEditorFlags(t.gameObject, 0)", k, "membrany ruchome (bez static)")

    def test_stosy_nie_blokuja_podestu_i_schodkow(self):
        s = cs("Editor/Claude/Region/BraxMiastoNova.cs")
        stale = {k: float(v) for k, v in re.findall(r"(RX0|RX1|RZ0|RZ1|BX0|ZX0|HX0|HX1) = ([0-9.]+)f", s)}
        lewy, prawy = stale["RX0"] - 1.0, stale["RX1"] + 1.5
        self.assertIn("new[] { RX0 - 1.0f, RX1 + 1.5f }", s)
        # przejście ≥ 1,1 m między podestem a stosem (stos ok. 0,7 m szeroki), przed barem / zapleczem
        self.assertGreaterEqual(stale["RX0"] - (lewy + .35), .6)
        self.assertGreaterEqual((prawy - .35) - stale["RX1"], 1.1)
        self.assertLess(prawy + .35, stale["ZX0"])
        self.assertGreater(lewy - .35, stale["HX0"] + 2.45, "loże przy zachodniej ścianie")

    def test_muzyka_slychac_przy_dj(self):
        s = cs("Editor/BraxNovaMusicBuild.cs")
        m = re.search(r"music\.hall = new Bounds\(new Vector3\(([-0-9.]+)f, ([-0-9.]+)f, ([-0-9.]+)f\), new Vector3\(([-0-9.]+)f, ([-0-9.]+)f, ([-0-9.]+)f\)\)", s)
        self.assertIsNotNone(m)
        c = [float(m.group(i)) for i in (1, 2, 3)]; d = [float(m.group(i)) for i in (4, 5, 6)]
        n = cs("Editor/Claude/Region/BraxMiastoNova.cs")
        st = {k: float(v) for k, v in re.findall(r"(RX0|RX1|RZ0|RZ1|HX0|HX1|HZ0|HZ1) = ([0-9.]+)f", n)}
        for x in (st["RX0"], st["RX1"], st["HX0"] + .1, st["HX1"] - .1):
            self.assertLessEqual(abs(x - c[0]), d[0] / 2 + 1e-3)
        for z in (st["RZ0"], st["RZ1"], st["HZ1"] - .1):
            self.assertLessEqual(abs(z - c[2]), d[2] / 2 + 1e-3, "podest DJ i tył sali w strefie muzyki")
        self.assertLessEqual(c[1] - d[1] / 2, 0.0); self.assertGreaterEqual(c[1] + d[1] / 2, 4.55)
        self.assertIn('mb.grupa == "nova"', s); self.assertIn("mb.zrodlo = source", s)
        self.assertGreater(float(re.search(r"music\.volume = ([0-9.]+)f", s).group(1)), .55)
        rt = cs("Claude/Runtime/BraxMembrany.cs")
        self.assertIn("public AudioSource zrodlo;", rt); self.assertIn("if (!src && zrodlo) src = zrodlo;", rt)


class Spiker(unittest.TestCase):
    def test_kwestie_i_pliki(self):
        teksty = dict(l.split("|", 1) for l in (R / "unity-tools/claude/zuzel/komentator.txt").read_text(encoding="utf-8").splitlines() if l)
        pliki = {p.stem[len("komentator_"):] for p in (A / "Claude/Audio/Zuzel").glob("komentator_*.ogg")}
        self.assertEqual(set(teksty), pliki)
        b = cs("Claude/Runtime/BraxZuzelBieg.cs")
        uzyte = set(re.findall(r'Mow\("([a-z_0-9]+)"\)', b)) | set(re.findall(r'(?:mowa|Przerwij\([^;]*?, t, |Wyklucz\([^;]*?, t, )"([a-z_0-9]+)"', b))
        uzyte |= {"okr2", "okr3"}   # Mow("okr" + Okrazenie) dla okrążeń 2 i 3 z 4
        uzyte |= set(re.findall(r'"(meta_rekord|meta_najlepszy|meta)"', b))
        brak = uzyte - pliki
        self.assertFalse(brak, brak)
        for k in ("powitanie", "pod_tasme", "zielone", "start", "ostatnie", "upadek", "wykluczenie_kraweznik", "ostrzezenie", "zszedl", "limit"):
            self.assertIn(k, uzyte)
        self.assertIn("spatialBlend = 0f", b)
        self.assertIn('mb.grupa == "tor"', b)
        z = cs("Editor/Claude/Region/BraxR1Zuzel.cs")
        self.assertIn('const string Komentator = "Assets/Claude/Audio/Zuzel";', z)
        self.assertIn("s.komentarz = klipy.ToArray(); s.komentarzKlucze = klucze.ToArray();", z)
        g = cs("Editor/Claude/Region/BraxR1Glosniki.cs")
        self.assertIn("mb.grupa = grupa;", g)
        self.assertTrue((A / "Claude/Audio/Zuzel/CREDITS.md").is_file())

    def test_stanowisko_w_pawilonie(self):
        s = (R / "unity-tools/claude/osiedle_bdg/stadion.py").read_text(encoding="utf-8")
        self.assertIn("def stanowisko_komentatora(", s)
        self.assertIn("stanowisko_komentatora(S, gp, P3, ea, eb, (pv0 + blok + pv1) / 2, wp1 - .2, yp)", s)


if __name__ == "__main__":
    unittest.main()
