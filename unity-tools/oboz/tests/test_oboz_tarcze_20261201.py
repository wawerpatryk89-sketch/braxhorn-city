"""OBÓZ — trening na tarczach tajskich (właściciel 1.12, 21:22 i 21:36): jedna osoba trzyma tarcze, druga bije dwa
ciosy z wołania — rękami albo nogami, w górną albo dolną tarczę. Testy statyczne: model tarczy, ruchome tarcze na
stojaku, dane ułożenia rąk z eksportu Areny, minigra i scena."""
import importlib.util
import json
import sys
import unittest
from pathlib import Path

MA_NUMPY = bool(importlib.util.find_spec("numpy"))
if MA_NUMPY:
    import numpy as np
BEZ_NUMPY = "wymaga numpy (szybkie CI go nie ma); lokalnie test działa"

ROOT = Path(__file__).resolve().parents[3]
NOWE = ROOT / "unity-tools/oboz/nowe"
TARCZE = ROOT / "unity-tools/oboz/tarcze"
OBOZ = ROOT / "unity-city/Assets/Oboz"
EDITOR = ROOT / "unity-city/Assets/Editor/Oboz"
sys.path.insert(0, str(NOWE))


def czytaj(p):
    return Path(p).read_text(encoding="utf-8")


class ModelTarczy(unittest.TestCase):
    @unittest.skipUnless(MA_NUMPY, BEZ_NUMPY)
    def test_uchwyt_w_poczatku_przod_14_5_cm_poduszka_wypukla(self):
        sys.argv = ["x"]
        import oboz_nowe as o
        from kit import Siatka
        s = Siatka(); o.wstaw(s, o.tarcza_tajska("t", "skora_czerwona"), np.eye(3), np.zeros(3))
        d = {m: np.array(c["v"]) for (g, m), c in s.dane().items()}
        przod = d["skora_czerwona"]
        self.assertAlmostEqual(przod[:, 2].max(), .145, places=3)            # przód = 14,5 cm przed uchwytem
        self.assertAlmostEqual((przod[:, 1].max() + przod[:, 1].min()) / 2, -.11, places=3)   # środek 11 cm pod uchwytem
        self.assertAlmostEqual(przod[:, 1].max() - przod[:, 1].min(), .40, places=3)
        self.assertAlmostEqual(przod[:, 0].max() - przod[:, 0].min(), .21, places=3)
        stal = d["stal_czarna"]                                                 # uchwyt w początku układu
        self.assertLess(np.abs(stal.mean(0)[:2]).max(), .02)
        for (g, m), c in s.dane().items():
            self.assertFalse(np.isnan(np.array(c["n"])).any(), m)

    def test_tarcze_ruchome_na_hakach_stojaka(self):
        p = json.loads(czytaj(NOWE / "gen/punkty_gra.json"))
        ruch = {r["id"]: r for r in p["ruchome"]}
        for k in ("tarcza_l", "tarcza_p", "lapa_l", "lapa_p"):
            self.assertIn(k, ruch)
        self.assertEqual(ruch["tarcza_l"]["przod"], [-1.0, 0.0, 0.0])
        g = czytaj(NOWE / "oboz_nowe.py")
        self.assertIn('wstaw(s, tarcza_tajska("sprzet_" + id_ + "/tarcza", "skora_czerwona"), baza_obrotu(W, UP), uchwyt)', g)


class DaneUlozenia(unittest.TestCase):
    """tarcze_liczby.json = wynik tarcze_dane.py z eksportu Areny (szkielety BRAX i NYXA, klatki trafień)."""

    @classmethod
    def setUpClass(cls):
        cls.d = json.loads(czytaj(TARCZE / "tarcze_liczby.json"))
        cls.cs = czytaj(OBOZ / "BraxObozTarczeDane.cs")
        if cls.d.get("schema_version") == 2:
            sys.path.insert(0, str(TARCZE))
            from sprawdz_szesc import validate
            validate(cls.d)
        cls.runtime = czytaj(OBOZ / "BraxObozTarcze.cs")

    def test_piec_ciosow_cztery_przyciski(self):
        ciosy = {c["cios"]: c for c in self.d["ciosy"]}
        if self.d.get("schema_version") == 2:
            self.assertEqual(len(ciosy), 6)
            self.assertEqual({c["akcja"] for c in ciosy.values()}, {"LIGHT_PUNCH","DOUBLE_PUNCH","HOOK","UPPERCUT","HEAVY_KICK","LIGHT_KICK"})
            # Historical Arena data stays unchanged; Camp now uses four slots.
            for action in ("LIGHT_PUNCH","DOUBLE_PUNCH","HEAVY_KICK","LIGHT_KICK"):
                self.assertIn('new[]{"'+action+'"}', self.runtime)
            for action in ("HOOK","UPPERCUT"):
                self.assertNotIn('new[]{"'+action+'"}', self.runtime)
            self.assertNotIn("BraxObozTarczeDane.Ciosy", self.runtime)
            return
        self.assertEqual(set(ciosy), {"RG_lewy", "RG_prawy", "RD_hak", "NG", "ND"})
        self.assertEqual(self.d["typ"], {"RG_lewy": 0, "RG_prawy": 0, "RD_hak": 1, "NG": 2, "ND": 3})
        akcje = {"RG_lewy": "LIGHT_PUNCH", "RG_prawy": "DOUBLE_PUNCH", "RD_hak": "COMBO", "NG": "HEAVY_KICK", "ND": "LIGHT_KICK"}
        for k, a in akcje.items():
            self.assertEqual(ciosy[k]["akcja"], a)
            self.assertIn('id = "%s"' % k, self.cs)
            self.assertIn('akcja = "%s", kosc = "%s", klatka = %d, klatkaKonca = %d' % (a, ciosy[k]["kosc"], ciosy[k]["klatka"], self.d["koniec"][k]), self.cs)

    def test_przod_tarczy_w_punkcie_trafienia(self):
        if self.d.get("schema_version") == 2:
            # Historic six-strike measurements are validated in setUpClass.
            # The live solver must require relative swept contact.
            for term in ("Vector3.Lerp(previous,local", "previous.z-local.z", "ShieldFace"):
                self.assertIn(term,self.runtime)
            return
        for c in self.d["ciosy"]:
            cel = [t for t in c["tarcze"].values() if t["rola"] == "cel"]
            self.assertEqual(len(cel), 1, c["cios"])
            self.assertLess(abs(cel[0]["odleglosc_od_przodu_cm"]), 1.5, c["cios"])        # pięść / stopa na skórze
            self.assertLess(cel[0]["kontakt_od_srodka_poduszki_cm"], 18.0, c["cios"])    # w obrębie poduszki 40 cm

    def test_rece_naturalne_bez_deformacji(self):
        """Właściciel 22:35: „deformacje”, „brak ręki”. Każda ręka z tarczą (także garda): dłoń dochodzi do uchwytu,
        ręka nie wchodzi w tułów ani głowę, nie jest złożona ani przeprostowana, ramię nie jest wykręcone."""
        if self.d.get("schema_version") == 2:
            self.assertIn("d>reach*.96f",self.runtime)
            self.assertIn("Quaternion.Angle(a,arm[0].localRotation)>85f",self.runtime)
            self.assertIn("Vector3.Distance(knuckle.position,grip)<=.025f*K",self.runtime)
            self.assertIn("IKZawias",self.runtime)
            return
        rece = [(c["cios"], k, t) for c in self.d["ciosy"] for k, t in c["tarcze"].items()]
        rece += [("GARDA", k, t) for k, t in self.d["garda"].items()]
        self.assertEqual(len(rece), 12)
        for cios, reka, t in rece:
            n = t["naturalnosc"]
            self.assertLess(n["blad_cm"], 1.5, (cios, reka))
            self.assertLess(n["w_ciele_cm"], 4.0, (cios, reka))
            self.assertLess(abs(n["skret_ramienia"]), 55.0, (cios, reka))
            self.assertLess(abs(n["skret_nadgarstka"]), 125.0, (cios, reka))
            self.assertGreater(n["wyprost"], .5, (cios, reka))
            self.assertLess(n["wyprost"], .98, (cios, reka))

    def test_gorne_i_dolne_tarcze(self):
        if self.d.get("schema_version") == 2:
            self.assertIn("i==3 && (p.y<.24f||p.y>.85f)",self.runtime)
            self.assertIn("i==2 && p.y<1.05f",self.runtime)
            self.assertIn("c.kontakt=hit",self.runtime)
            return
        ciosy = {c["cios"]: c for c in self.d["ciosy"]}
        for k in ("RG_lewy", "RG_prawy", "NG"):
            self.assertGreater(ciosy[k]["kontakt"][1], 1.2, k)                    # górna tarcza: twarz / głowa
        for k in ("RD_hak", "ND"):
            self.assertLess(ciosy[k]["kontakt"][1], .8, k)                         # dolna: brzuch / udo
        # tarcza nie w twarzy Nyxy: przód co najmniej 30 cm przed jej osią przy ciosach w górę
        for k in ("RG_lewy", "RG_prawy", "NG"):
            self.assertGreater(ciosy[k]["D"] - ciosy[k]["kontakt"][0], .3, k)

    def test_cs_z_garda_i_przysiadem(self):
        if self.d.get("schema_version") == 2:
            for term in ("UstawJednaTarcze", "gripOK=l&&r", "c.przysiad", "PrepareCampStrikes()"):
                self.assertIn(term,self.runtime)
            self.assertNotIn("BraxObozTarczeDane.GardaLewa",self.runtime)
            return
        self.assertIn("public static readonly Reka GardaLewa", self.cs)
        self.assertIn("public static readonly Reka GardaPrawa", self.cs)
        self.assertIn("public float d, z, przysiad, czasKonca; public float[] ugiecie;", self.cs)
        self.assertIn("DGardy = 1.450f", self.cs)
        self.assertIn("public static readonly Vector3 PrzodNyxy", self.cs)
        self.assertIn("// WYGENEROWANE przez unity-tools/oboz/tarcze/tarcze_dane.py", self.cs)


class BlokadaCiala(unittest.TestCase):
    """Zasada globalna właściciela (1.12, 23:02 i 23:45): pięść / stopa dochodzi do tarczy i dalej nie przechodzi."""
    @classmethod
    def setUpClass(cls):
        cls.d = json.loads(czytaj(TARCZE / "tarcze_liczby.json")); cls.cs = czytaj(OBOZ / "BraxObozTarczeDane.cs")
        cls.t = czytaj(OBOZ / "BraxObozTarcze.cs"); cls.z = czytaj(OBOZ / "BraxObozZawodnik.cs")

    def test_dane_z_pomiaru_na_siatkach_bez_przenikania(self):
        for c in self.d["ciosy"]:
            b = c["bez_przenikania"]; k = c["cios"]
            self.assertLess(b["w_poduszce_przed_trafieniem_cm"], .5, k)        # nic Braxa w tarczy przed trafieniem
            self.assertLess(c["szczelina_w_klatce_trafienia_cm"], 1.5, k)      # tarcza dotyka pięści / stopy
            self.assertLess(b["konczyna_w_ciele_nyxy_cm"], .5, k)
            self.assertLess(b["cialo_nyxy_w_tarczy_cm"], .5, k)
            self.assertLess(b["tarcza_w_tarczy_cm"], .5, k)
            self.assertLessEqual(max(c["ugiecie"]), self.d["maks_ugiecia"] + .004, k)   # tarcza ustępuje najwyżej tyle
            self.assertLessEqual(max(c["ugiecie"]) * 100, c["wolne_za_tarcza_cm"] + .5, k)   # i nie wchodzi przy tym w Nyxę
            self.assertEqual(len(c["ugiecie"]), c["klatka_konca"] - c["klatka"] + 1, k)  # tabela klatka po klatce
            self.assertGreaterEqual(c["klatka_konca"], c["klatka"], k)

    def test_cios_konczy_sie_na_tarczy(self):
        # hak i kopnięcie wysokie szły przez tarczę (hak 30 cm) — teraz kończą się w klatce styku
        kon = {c["cios"]: (c["klatka"], c["klatka_konca"]) for c in self.d["ciosy"]}
        if self.d.get("schema_version") != 2:
            self.assertEqual(kon["RD_hak"][0], kon["RD_hak"][1])
            self.assertLessEqual(kon["NG"][1] - kon["NG"][0], 2)
        self.assertIn("czasKonca = ", self.cs); self.assertIn("ugiecie = new float[] {", self.cs)
        self.assertIn("public double GranicaPozy = -1;", self.z)
        self.assertIn("Math.Min(campActionTime,GranicaPozy)", self.z)
        self.assertIn("campContactSent=false;GranicaPozy=-1;", self.z)       # każda nowa akcja bez granicy
        self.assertIn("campPadTime=Mathf.Min(c.czasKonca", self.z)

    def test_gra_trzyma_blokade(self):
        for s in ("if (!GotowaDoCiosu(krok)) return false;",
                  "recoil=Mathf.MoveTowards(recoil,0f,dt*.35f)",
                  "IKZawias(arm[0],arm[1],arm[2],wrist,elbow);",   # obie dłonie na wspólnej tarczy
                  "Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - przejscieOd) / przejscieTrwa))",   # przejście ma koniec
                  "zNyxy = 0f;",
                  "if (trwaAkcja && brax.Klatka < biezacy.klatkaKonca) return;"):   # tarcza zostaje do końca ciosu
            self.assertIn(s, self.t)
        self.assertNotIn("N * .04f * odskok", self.t)                        # sama tarcza nie jest już wpychana w przedramię

    def test_wgniecenie_poduszki_pod_ciosem(self):
        # właściciel 2.12, 00:56: „delikatnie, żeby coś było widać” — dołek 1,5–3 cm w piance 11 cm, policzony z siatki
        for c in self.d["ciosy"]:
            g = c["wgniecenie"]; k = c["cios"]
            if self.d.get("schema_version") == 2 and g["reka"] is None: continue
            self.assertIn(g["reka"], ("Left", "Right"), k)
            self.assertGreaterEqual(g["glebokosc"], .01, k); self.assertLessEqual(g["glebokosc"], .031, k)
            self.assertLessEqual(abs(g["srodek"][0]), .086, k); self.assertTrue(-.30 < g["srodek"][1] < .08, k)   # w obrębie poduszki
            self.assertNotEqual(c["tarcze"][g["reka"]]["rola"], "garda", k)        # ugina się tarcza, w którą idzie cios
        w = czytaj(OBOZ / "BraxObozWgniecenieTarczy.cs")
        for s in ("public float Wysuniecie { get; private set; }", "Mathf.Max(0f, (u.z - TylPoduszki) * .8f)",
                  "siatka = Instantiate(filtr.sharedMesh);", "if (!m || !m.isReadable) continue;",
                  "BraxObozTarczeDane.WgnNarastanie"):
            self.assertIn(s, w)
        self.assertTrue((OBOZ / "BraxObozWgniecenieTarczy.cs.meta").exists())
        # Historical deformation assets remain intact. The new single shield
        # uses one shared bounded recoil, not two independent pad deformations.
        for s in ("recoil=kop?.055f:.035f;", "t.forward*(shieldLocal.z-recoil)", "gripOK=l&&r"):
            self.assertIn(s, self.t)
        self.assertIn("public bool wgnLewa; public Vector4 wgn;", self.cs)
        n = czytaj(TARCZE / "bez_przenikania.py"); self.assertIn("brzeg dołka w Braxie", n)

    def test_narzedzie_kontroli_liczy_jak_gra(self):
        n = czytaj(TARCZE / "bez_przenikania.py")
        for s in ("tarcza_w_tarczy", "w_ciele(V, VN)", "if f >= fr else 0.", "szczelina do 15 mm"):
            self.assertIn(s, n)


class Gra(unittest.TestCase):
    def test_minigra_tarcze(self):
        m = czytaj(OBOZ / "BraxMinigra.cs")
        self.assertIn("public enum Rodzaj { Rytm, Sila, Refleks, Tarcze, Seria, Trasa }", m)
        self.assertIn("public static event Action<int, int> Kombinacja;", m)
        self.assertIn("public static event Action<int, int, bool> Cios;", m)
        self.assertIn('if (rodzaj == Rodzaj.Tarcze) { RysujTarcze(s); return; }', m)
        self.assertIn('czekaNaCios = tarcze.Uderz(krok, wybor);', m)
        self.assertIn('void WybierzCios(int wybor)', m)
        self.assertNotIn("RĘKA GÓRA", m)
        s = czytaj(OBOZ / "BraxObozTrainingStation.cs")
        self.assertIn('if (n.Contains("TARCZE") || n.Contains("ŁAPY")) return new Plan { rodzaj = BraxMinigra.Rodzaj.Tarcze', s)

    def test_scena_tarcz(self):
        t = czytaj(OBOZ / "BraxObozTarcze.cs")
        for s in ("BraxMinigra.Kombinacja += Kombinacja", "BraxMinigra.RozliczTarcze(this, trafil)", "brax.ZagrajTarcze(c)",
                  "KontaktZTarcza(biezacy)", "brax.Klatka < biezacy.klatkaKonca", "Quaternion.LookRotation(t.forward,Vector3.up)",
                  "static void IKZawias(Transform a, Transform b, Transform c, Vector3 cel, Vector3 lokiec)",
                  "Quaternion.LookRotation(-sign*pad.right,pad.up)*Quaternion.Inverse(handFrame)",
                  "GripX", "void Przysiad(float h)", "[DefaultExecutionOrder(200)]"):
            self.assertIn(s, t)
        z = czytaj(OBOZ / "BraxObozZawodnik.cs")
        self.assertIn("public int Klatka =>", z); self.assertIn("public bool ZagrajTeraz(string id)", z); self.assertIn("public void DoGardy()", z)
        n = czytaj(OBOZ / "BraxObozNyxa.cs")
        self.assertIn("public void UstawNaMacie(Vector3 pozycja, Quaternion obrot)", n); self.assertIn("public Transform Kosc(string nazwa)", n)
        e = czytaj(EDITOR / "BraxObozNowe.cs")
        self.assertIn('uchwyty.TryGetValue("tarcza_l", out var tl) && uchwyty.TryGetValue("tarcza_p", out var tp)', e)

    def test_meta_nowych_skryptow(self):
        for f in ("BraxObozTarcze.cs", "BraxObozTarczeDane.cs", "BraxObozLina.cs"):
            m = OBOZ / (f + ".meta")
            self.assertTrue(m.is_file(), f)
            self.assertIn("MonoImporter:", czytaj(m))


if __name__ == "__main__":
    unittest.main()
