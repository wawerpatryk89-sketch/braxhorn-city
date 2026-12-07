"""Właściciel 7.12.2026 23:39: "w kasynie nie ma dźwięków żadnych, nie ma dźwięków, w lotto nie ma dźwięków".
Kasyno ma dźwięk sali i wołające automaty, dźwięki gier są głośne i przy uchu siedzącego gracza, kolektura LOTOTO
brzmi przy każdej czynności (kupon, kasa, sprawdzenie, losowanie), przyciski paneli klikają."""
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
M = ROOT / "unity-city/Assets/Mistrzowie"
K = 2.33 / 1.80


def text(n):
    return (M / n).read_text(encoding="utf-8")


def const(src, name):
    m = re.search(r"\b" + name + r" = (-?[\d.]+)f", src)
    assert m, name
    return float(m.group(1))


class KasynoDzwiekiSala(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.dz = text("BraxChampionsKasynoDzwieki.cs")
        cls.gwar = text("BraxChampionsKasynoGwar.cs")
        cls.st = text("BraxChampionsStanowisko.cs")
        cls.lot = text("BraxChampionsLototo.cs")
        cls.kupon = text("BraxChampionsLototoKupon.cs")
        cls.zdr = text("BraxChampionsZdrapka.cs")

    def test_slychac_z_kamery_idacego_gracza(self):
        dz = self.dz
        zasieg, pelna = const(dz, "Zasieg"), const(dz, "Pelna")
        g = lambda d: min(1.0, pelna / max(d, pelna)) * (1 - (d / zasieg) ** 2)
        stare = lambda d: min(1.0, 1.2 / max(d, 1.2)) * (1 - (d / 18.0) ** 2)
        # the walking camera stands 4-6 m from Brax; a table is a step or two further
        self.assertGreaterEqual(g(5.0), .55)
        self.assertGreaterEqual(g(7.0), .35)
        self.assertLess(stare(7.0), .16)                         # what it was
        self.assertEqual(g(zasieg), 0.0)
        self.assertIn("s.spatialBlend = 1f; s.minDistance = Pelna; s.maxDistance = Zasieg; s.rolloffMode = AudioRolloffMode.Custom;", dz)
        self.assertIn("float k0 = Pelna / Zasieg;", dz)

    def test_wlasna_gra_przy_uchu(self):
        dz = self.dz
        self.assertLessEqual(const(dz, "BlendSwojej"), .4)
        self.assertGreaterEqual(const(dz, "PrzyUchu"), 5.0)
        self.assertIn("odl2 < PrzyUchu * PrzyUchu && BraxChampionsStanowisko.Aktywne ? BlendSwojej : 1f", dz)
        self.assertIn("s.spatialBlend = ucho && (ucho.position - host.position).sqrMagnitude < PrzyUchu * PrzyUchu ? BlendSwojej : 1f;", dz)

    def test_ucho_to_sluchacz_sceny(self):
        dz = self.dz
        self.assertIn("sluch = UnityEngine.Object.FindAnyObjectByType<AudioListener>();", dz)
        self.assertIn("return sluch.transform;", dz)
        m = re.search(r"public static void Graj\(D d, Vector3 pos, float vol = 1f, float ton = 1f\)\s*\{(.*?)\n    \}", dz, re.S).group(1)
        self.assertIn("var ucho = Ucho; if (!ucho) return;", m)
        self.assertNotIn("Camera.main", m)
        self.assertIn('Debug.Log("KASYNO_DZWIEK pierwszy="', dz)   # the phone's log says the casino played, and at what volume

    def test_sala_kasyna_brzmi_gdy_gracz_jest_miedzy_grami(self):
        g, st, dz = self.gwar, self.st, self.dz
        self.assertIn("g.AddComponent<BraxChampionsKasynoGwar>();", st)
        self.assertIn("public static void MiejscaGier(Vector3 p, float r, List<Vector3> automaty, List<Vector3> stoly)", st)
        m = re.search(r"public static void MiejscaGier\(.*?\n    \}", st, re.S).group(0)
        self.assertIn("w.gra is IBraxStanowiskoBezKredytu || w.gra is IBraxStanowiskoGotowka", m)   # not the bowling, not the showroom
        self.assertIn("d.y >= PietroNad || d.y <= -PietroPod", m)                                   # only on the casino's floor
        self.assertIn("BraxChampionsStanowisko.MiejscaGier(p, Zasieg, automaty, stoly);", g)
        self.assertIn("BraxChampionsKasynoDzwieki.Tlo(transform, BraxChampionsKasynoDzwieki.P.Sala, poziom > .004f ? poziom : 0f);", g)
        self.assertIn("BraxChampionsKasynoDzwieki.Graj(BraxChampionsKasynoDzwieki.D.Atrakcja, skad,", g)
        self.assertGreater(const(g, "Zasieg"), const(g, "Pelny"))
        self.assertTrue(.15 <= const(g, "Glosnosc") <= .5)          # a hall, not a wall of sound
        self.assertLess(const(g, "PrzyGrze"), 1.0)                  # quieter under the player's own game
        self.assertIn("case P.Sala:", dz)
        self.assertIn("case D.Atrakcja:", dz)
        m = re.search(r"public static void Tlo\(Transform host, P p, float vol\)\s*\{(.*?)\n    \}", dz, re.S).group(1)
        self.assertIn("s.spatialBlend = 0f;", m)
        self.assertIn("if (z && z.isPlaying) z.Stop();", m)
        self.assertIn("void OnDisable() { poziom = 0f; BraxChampionsKasynoDzwieki.Tlo(transform, BraxChampionsKasynoDzwieki.P.Sala, 0f); }", g)

    def test_przyciski_gier_kasyna_klikaja(self):
        st = self.st
        self.assertIn("ui.klika = !(g is IBraxStanowiskoBezKredytu) && !(g is IBraxStanowiskoGotowka);", st)
        self.assertIn("if (klika) BraxChampionsKasynoDzwieki.Ekran(BraxChampionsKasynoDzwieki.D.Klik, .7f);", st)

    def test_kolektura_brzmi_przy_kazdej_czynnosci(self):
        lot, kupon, zdr = self.lot, self.kupon, self.zdr
        E = "BraxChampionsKasynoDzwieki.Ekran(BraxChampionsKasynoDzwieki.D."
        self.assertEqual(kupon.count(E + "Skresl"), 2)               # a cross put, a cross taken back
        self.assertIn(E + "Blad, .7f); }", kupon)                    # more numbers than the game takes
        self.assertIn(E + "Klik, .7f);", kupon)
        self.assertIn(E + "Kasa);", lot)                             # the till and its printer
        self.assertIn(E + "Blad, .7f); return false; }", lot)        # no money
        self.assertIn("Ekran(suma <= 0 ? BraxChampionsKasynoDzwieki.D.Przegrana : kumulacja ? BraxChampionsKasynoDzwieki.D.WygranaDuza : BraxChampionsKasynoDzwieki.D.Wygrana", lot)
        self.assertIn("if (od < 1f && Blisko(Slychac)) " + E + "Fanfara, .8f);", lot)
        self.assertIn("BraxChampionsKasynoDzwieki.Graj(BraxChampionsKasynoDzwieki.D.Ryzyko, kule[i].position, .8f, 1f + .03f * k);", lot)
        self.assertIn(E + "Kasa, .8f);", zdr)
        self.assertIn(E + "Klik, .7f);", zdr)
        self.assertIn(E + "Przegrana, .5f);", zdr)
        self.assertNotIn("BraxChampionsKasynoDzwieki.Graj(wygrana >= r.cena * 20", zdr)   # the card is on the screen: its win at the ear

    def test_dzwieki_ekranu_sa_przy_uchu(self):
        m = re.search(r"public static void Ekran\(D d, float vol = 1f, float ton = 1f\)\s*\{(.*?)\n    \}", self.dz, re.S).group(1)
        self.assertIn("Zagraj(d, ucho.position, vol, ton, 0f, 0f);", m)

    def test_bez_nagran(self):
        # made by the game itself: no audio file, no clip loaded from anywhere
        for src in (self.dz, self.gwar):
            for zle in ("Resources.Load", "AssetDatabase", ".ogg", ".wav", ".mp3", "UnityWebRequest"):
                self.assertNotIn(zle, src)


if __name__ == "__main__":
    unittest.main()
