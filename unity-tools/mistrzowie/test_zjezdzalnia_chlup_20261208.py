"""Właściciel 8.12.2026 02:14: "jak się zjeżdża ze zjeżdżalni do wody, to musi być chlup" - rozbryzg wody i jego dźwięk
tam, gdzie zjeżdżający wpada do laguny."""
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
A = ROOT / "unity-city/Assets"
KL = (A / "Mistrzowie/BraxChampionsFontannaKlatka.cs").read_text(encoding="utf-8")
PL = (A / "Mistrzowie/BraxChampionsPlusk.cs").read_text(encoding="utf-8")
ZJ = (A / "Mistrzowie/BraxChampionsZjezdzalnia.cs").read_text(encoding="utf-8")
ED = (A / "Editor/Mistrzowie/BraxChampionsAquaparkZjezdzalnie.cs").read_text(encoding="utf-8")
FO = (A / "Mistrzowie/BraxChampionsFontanna.cs").read_text(encoding="utf-8")
STUB = (ROOT / "unity-tools/mistrzowie/aquapark_preview/AquaStubs.cs").read_text(encoding="utf-8")
K = 2.33 / 1.80


def const(src, name):
    m = re.search(r"\b" + name + r" = (-?[\d.]+)f?", src)
    assert m, name
    return float(m.group(1))


class Chlup(unittest.TestCase):
    def test_zjazd_konczy_sie_chlupem_na_tafli(self):
        self.assertIn("public BraxChampionsPlusk chlup;", ZJ)
        self.assertIn("if (chlup) chlup.Chlup(new Vector3(wyjscie.x, tafla, wyjscie.z), Vector3.ProjectOnPlane(trasa[trasa.Length - 1] - trasa[trasa.Length - 2], Vector3.up));", ZJ)
        m = re.search(r"void Koniec\(bool dojechal\)\s*\{(.*?)\n    \}", ZJ, re.S).group(1)
        i, j = m.index("if (dojechal && gracz)"), m.index("chlup.Chlup(")
        self.assertLess(i, j)                                        # only when he rode to the end, not when he got off on the way

    def test_kazda_zjezdzalnia_ma_swoj_chlup(self):
        m = re.search(r"static void Ride\(.*?\n    \}", ED, re.S).group(0)
        self.assertIn("var ch = pl.AddComponent<BraxChampionsPlusk>(); ch.woda = splash; ch.unit = K; ch.sila = SplashSila;", m)
        self.assertIn("z.chlup = ch; z.tafla = lagoon.water * K;", m)
        self.assertIn("z.wyjscie = exit * K;", m)                    # the same measure as the surface's level
        self.assertEqual(ED.count("Ride(\""), 3)                     # red, yellow, the racer's lanes (in a loop)
        self.assertIn("public BraxChampionsPlusk chlup; public float tafla;", STUB)
        self.assertIn("public sealed class BraxChampionsPlusk : MonoBehaviour", STUB)

    def test_rozbryzg_slup_korona_kregi(self):
        czas, smuga = const(KL, "ChlupCzas"), const(KL, "ChlupSmuga")
        krople, slup = int(const(KL, "ChlupKrople")), int(const(KL, "ChlupSlup"))
        sila = const(ED, "SplashSila")
        self.assertGreaterEqual(krople - slup, 20)
        g = 9.81
        # heights (metres) and the time back to the surface, from the code's own ranges
        m = re.search(r"float wgore = \(slup \? ([\d.]+)f \+ ([\d.]+)f \* R\(k \+ z, 74\) : ([\d.]+)f \+ ([\d.]+)f \* R\(k \+ z, 75\)\) \* sila \* unit;", KL)
        self.assertTrue(m)
        s0, s1, k0, k1 = (float(v) for v in m.groups())
        h = lambda v: (v * sila) ** 2 / (2 * g)
        lot = lambda v: 2 * v * sila / g
        self.assertTrue(1.2 <= h(s0) and h(s0 + s1) <= 2.6)          # the column: over a man's waist, under the tube's mouth and a half
        self.assertTrue(.3 <= h(k0) and h(k0 + k1) <= 1.6)           # the crown
        self.assertLess(lot(s0 + s1) + .05, czas)                    # all of it is back in the water before it is put away
        self.assertIn("if (tt <= 0f || tt >= lot) continue;", KL)
        self.assertIn("float lot = 2f * wgore / g;", KL)
        self.assertLess(smuga * (s0 + s1) * sila, .5)                # a streak, not a rod
        self.assertIn("Kolo(V, N, U, C, T0, Vector3.up * lift, (.35f + 2.1f * s) * sila * unit, .7f * (1f - s));", KL)
        self.assertIn("kier * (.9f * sila * unit)", KL)              # carried on the way the body travels
        self.assertIn("if (t < 0f || t > ChlupCzas) return false;", KL)

    def test_rysuje_sie_tylko_gdy_chlupie(self):
        self.assertIn("rend = GetComponent<MeshRenderer>(); rend.enabled = false;", PL)
        self.assertIn("mesh.Clear(false); rend.enabled = false; enabled = false; return;", PL)
        self.assertIn("BraxChampionsFontannaKlatka.Chlup(kier, sila, unit, 9.81f * unit, .026f * unit, t, ziarno, V, N, U, C, T0)", PL)
        self.assertIn("mw = BraxChampionsFontanna.Kopia(woda, atlas, new Color(.92f, .96f, 1f, 1f));", PL)   # the fountains' water
        self.assertIn("internal static Material Kopia(Material src, Texture2D tex, Color c)", FO)
        self.assertIn("transform.SetPositionAndRotation(naTafli, Quaternion.identity);", PL)
        self.assertNotIn("ParticleSystem", PL)
        self.assertNotIn("TextMesh", PL)

    def test_slychac(self):
        self.assertIn("glos.PlayOneShot(Klip(), glosnosc);", PL)
        self.assertIn('klip = AudioClip.Create("chlup", n, 1, SR, false); klip.SetData(x, 0);', PL)
        for zle in ("Resources.Load", ".ogg", ".wav", ".mp3"):
            self.assertNotIn(zle, PL)                                # made by the game itself
        self.assertTrue(.8 <= const(PL, "KlipCzas") <= 1.6)
        self.assertGreaterEqual(const(PL, "glosnosc"), .6)
        self.assertGreaterEqual(const(PL, "slychac"), 25)


if __name__ == "__main__":
    unittest.main()
