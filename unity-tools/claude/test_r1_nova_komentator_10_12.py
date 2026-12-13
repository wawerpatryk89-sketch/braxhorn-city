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


class Kask(unittest.TestCase):
    def test_kask_zaklada_sie_przy_wsiadaniu(self):
        b = cs("Claude/Runtime/BraxZuzelBieg.cs")
        self.assertIn("if (kaskNa != m) ZalozKask(m);", b)
        self.assertIn("public const bool KaskNaGlowie = true;", b)
        # 10.12 09:10 / 09:12 właściciel: Brax bez kasku, kask tylko i wyłącznie dla ludzi
        self.assertIn('public static readonly string[] BezKasku = { "BraxOriginal" };', b)
        self.assertIn("if (!Czlowiek(g.visual))", b)
        gb = cs("Editor/BraxGymBuild.cs")
        self.assertIn('ImportModel("Assets/Source/BraxOriginal.glb")', gb, "nazwa modelu Braxa w grze = BraxOriginal")
        self.assertIn("instance.name=Path.GetFileNameWithoutExtension(path)", gb)
        self.assertIn("if (kask || kaskNa) ZdejmijKask();", b)
        self.assertIn('t.name.EndsWith("Head", System.StringComparison.OrdinalIgnoreCase)', b)
        self.assertIn("kask.transform.SetParent(glowa, true);", b)
        st = cs("Claude/Runtime/BraxZuzelStart.cs")
        self.assertIn("public GameObject[] kaski", st); self.assertIn("public string[] kaskiKolory", st)
        z = cs("Editor/Claude/Region/BraxR1Zuzel.cs")
        self.assertIn("s.kaski = szablony.ToArray(); s.kaskiKolory = szKolory.ToArray();", z)
        self.assertIn("sz.SetActive(false);", z)
        self.assertIn("var miejsce = s.srodek + Vector3.down * (4f * K);", z)

    def test_kask_na_ludzkiej_glowie(self):
        b = cs("Claude/Runtime/BraxZuzelBieg.cs")
        self.assertIn('t.name.EndsWith("HeadTop_End", System.StringComparison.OrdinalIgnoreCase)', b)
        self.assertIn("kask.transform.SetPositionAndRotation(czubek + u * (.03f * skala - h * .5f) + f * (.015f * skala), Quaternion.LookRotation(f, u));", b)

    def test_zolty_motor_ma_pomaranczowy_kask(self):
        z = cs("Editor/Claude/Region/BraxR1Zuzel.cs")
        self.assertIn('public static string KaskDruzyny(string kolorMotoru) => kolorMotoru == "zolty" ? "pomaranczowy" : kolorMotoru;', z)
        self.assertIn('BraxMiastoAssety.Model(Paczka, "kask_" + KaskDruzyny(kolor))', z)
        self.assertIn("if (BraxZuzelBieg.KaskNaGlowie && BraxMiastoAssety.Jest(Paczka))", z)

    def test_spiker_mowi_kolor_motoru(self):
        # Brax bez kasku (10.12 09:10) — kwestie z kolorem mówią o motocyklu, nie o kasku
        t = (R / "unity-tools/claude/zuzel/komentator.txt").read_text(encoding="utf-8")
        self.assertNotIn("kask", t.lower())
        for kol, miejsc in (("czerwony", "czerwonym"), ("niebieski", "niebieskim"), ("zielony", "zielonym"), ("zolty", "żółtym")):
            for k in ("start", "prowadzi", "meta"):
                linia = next(l for l in t.splitlines() if l.startswith(k + "_" + kol + "|"))
                self.assertIn("na " + miejsc + " motocyklu", linia)


class SilnikZuzel(unittest.TestCase):
    def test_syntezator_podpiety(self):
        syn = cs("Claude/Runtime/BraxSilnikZuzelSynth.cs")
        self.assertNotIn("using UnityEngine", syn, "rdzeń bez Unity — ta sama synteza renderuje próbkę (zuzel/silnik_probka)")
        self.assertIn("float fz = rpm / 120f;", syn, "czterosuw jednocylindrowy: zapłon co 2 obroty")
        k = cs("Claude/Runtime/BraxSilnikZuzel.cs")
        self.assertIn("void OnAudioFilterRead(float[] data, int kanaly)", k)
        self.assertIn("s.Generuj(data, kanaly, true);", k)
        self.assertIn("bieg.Motor == v", k)
        v = cs("Claude/BraxVessel.cs")
        self.assertIn("if (zuzel && silnikZuzel) return;", v)
        self.assertIn("gazZ = Mathf.Clamp01(move.y); Gaz = gazZ;", v)
        z = cs("Editor/Claude/Region/BraxR1Zuzel.cs")
        self.assertIn("v.silnikZuzel = vg.AddComponent<BraxSilnikZuzel>();", z)
        self.assertTrue((R / "unity-tools/claude/zuzel/silnik_probka/Program.cs").is_file())


class Spiker(unittest.TestCase):
    def test_kwestie_i_pliki(self):
        teksty = dict(l.split("|", 1) for l in (R / "unity-tools/claude/zuzel/komentator.txt").read_text(encoding="utf-8").splitlines() if l)
        pliki = {p.stem[len("komentator_"):] for p in (A / "Claude/Audio/Zuzel").glob("komentator_*.ogg")}
        self.assertEqual(set(teksty), pliki)
        b = cs("Claude/Runtime/BraxZuzelBieg.cs")
        uzyte = set(re.findall(r'Mow\("([a-z_0-9]+)"\)', b)) | set(re.findall(r'(?:mowa|Przerwij\([^;]*?, t, |Wyklucz\([^;]*?, t, )"([a-z_0-9]+)"', b))
        uzyte |= {"okr2", "okr3"}   # Mow("okr" + Okrazenie) dla okrążeń 2 i 3 z 4
        uzyte |= set(re.findall(r'"(meta_rekord|meta_najlepszy|meta)"', b))
        uzyte |= set(re.findall(r'Mow\("([a-z_0-9]+)", false\)', b))
        kolorowe = set(re.findall(r'MowKolor\("([a-z_0-9]+)"\)', b))
        uzyte |= kolorowe
        klucze = {k.split("__")[0] for k in pliki}   # warianty komentator_<klucz>__<n>.ogg
        z = cs("Editor/Claude/Region/BraxR1Zuzel.cs")
        kolory = re.search(r'Kolory = \{ ([^}]+) \}', z).group(1).replace('"', '').replace(' ', '').split(',')
        for k in kolorowe:
            for kol in kolory:
                self.assertIn(k + "_" + kol, klucze, "kwestia z kolorem kasku: " + k + "_" + kol)
        self.assertEqual(kolorowe, {"wsiada", "start", "prowadzi", "meta"})
        brak = uzyte - klucze
        self.assertFalse(brak, brak)
        for k in ("powitanie", "pod_tasme", "zielone", "start", "ostatnie", "upadek", "wykluczenie_kraweznik", "ostrzezenie", "zszedl", "limit",
                  "wsiada", "trening", "cofnij", "tempo_rekord", "prowadzi"):
            self.assertIn(k, uzyte)
        self.assertIn("spatialBlend = 0f", b)
        self.assertIn('mb.grupa == "tor"', b)
        self.assertIn('const string Komentator = "Assets/Claude/Audio/Zuzel";', z)
        # wymowa: espeak czyta „dg” jak „dż” i przyimek „w” jak [w] — fonemy wprost w tekstach
        teksty_wszystkie = "\n".join(teksty.values())
        self.assertNotIn("Bydgoszcz", teksty_wszystkie)
        self.assertIsNone(re.search(r"(?<![\w\[])w (?=[^cćfhkpsśt])", teksty_wszystkie), "przyimek „w” przed dźwięczną — [[v]]")
        self.assertIn("s.komentarz = klipy.ToArray(); s.komentarzKlucze = klucze.ToArray();", z)
        g = cs("Editor/Claude/Region/BraxR1Glosniki.cs")
        self.assertIn("mb.grupa = grupa;", g)
        self.assertTrue((A / "Claude/Audio/Zuzel/CREDITS.md").is_file())

    def test_stanowisko_w_pawilonie(self):
        import ast
        import json
        import numpy as np
        from test_r1_stadion_szczyty_12_12 import BDG, stadion_po_zmianach

        generator = ast.parse((BDG / "stadion.py").read_text(encoding="utf-8"))
        funkcje = {f.name: f for f in generator.body if isinstance(f, ast.FunctionDef)}
        self.assertIn("stanowisko_komentatora", funkcje)
        self.assertEqual(sum(isinstance(n, ast.Call) and isinstance(n.func, ast.Name)
                             and n.func.id == "stanowisko_komentatora"
                             for n in ast.walk(funkcje["trybuna_glowna"])), 1)

        # Wierzchołki BYD2 w osiach trybuny. W rośnie w stronę toru.
        siatki = stadion_po_zmianach()
        cx, cz, ax, az = json.loads((BDG / "gen/osiedle_punkty.json").read_bytes())["zuzel_tor"][0][:4]

        def lokalne(m):
            buf, _ = siatki["stadion#0", m]
            p = np.frombuffer(buf, "<f4").reshape(-1, 14)
            vw = (p[:, [0, 2]] - np.array([cx, cz])) @ np.array([[ax, -az], [az, ax]])
            return np.column_stack((vw, p[:, 1]))

        szklo = lokalne("st_szklo")
        szyld_v = lokalne("st_szyld_klub")[:, 0].min()
        witryna = szklo[(szklo[:, 2] > 10) & (szklo[:, 0] < szyld_v)]
        self.assertEqual(len(witryna), 14 * 4)
        self.assertLess(np.ptp(witryna[:, 1]), .001)
        pulpit = lokalne("dj_czarny")
        blat = pulpit[np.abs(pulpit[:, 2] - 11.07) < .001]
        self.assertGreater(len(blat), 0)
        np.testing.assert_allclose(np.ptp(blat[:, :2], axis=0), [4., .7], atol=.001)
        self.assertAlmostEqual(pulpit[:, 2].min(), 10.30, delta=.001)
        # 20 cm do ramy oraz 7 cm osadzenia szyby.
        self.assertAlmostEqual(witryna[:, 1].min() - blat[:, 1].max(), .27, delta=.001)
        self.assertGreater(blat[:, 0].min(), witryna[:, 0].min())
        self.assertLess(blat[:, 0].max(), witryna[:, 0].max())
        srodek = (blat[:, 0].min() + blat[:, 0].max()) / 2
        okna = witryna[:, 0].reshape(-1, 4)
        for v in (srodek - 1., srodek + 1.):
            ekran = pulpit[(np.abs(pulpit[:, 0] - v) < .31) & (pulpit[:, 2] > 11.27)]
            self.assertGreater(len(ekran), 0)
            np.testing.assert_allclose(np.ptp(ekran, axis=0), [.6, .03, .36], atol=.001)
            # Cały ekran mieści się w świetle jednej szyby, między słupkami.
            self.assertTrue(np.any((okna.min(1) < ekran[:, 0].min()) &
                                   (ekran[:, 0].max() < okna.max(1))))


if __name__ == "__main__":
    unittest.main()
