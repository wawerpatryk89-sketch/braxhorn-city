"""OBÓZ — co obóz daje (1.12.2026, właściciel 30.11: „ten obóz nic nie daje”): testy statyczne bez Unity.

Pilnują: każde stanowisko (9 pierwotnych + 9 z placu zadań) ma minigrę i właściwą statystykę, trening kosztuje energię,
sen w pięciu domkach ją odnawia, sparing i worek podnoszą statystyki, drzewko 9 ciosów, egzamin ≥ 60, walidacja sceny
liczy plac zadań osobno, nowe skrypty mają stałe GUID i nie rzucają wyjątków.
"""
import hashlib
import json
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
A = ROOT / "unity-city/Assets"
OBOZ = A / "Oboz"
EDITOR = A / "Editor/Oboz"
NOWE_SKRYPTY = ("BraxStatystyki.cs", "BraxMinigra.cs", "BraxStatystykiHud.cs", "BraxObozSen.cs")


def czytaj(p):
    return Path(p).read_text("utf8")


def plany():
    """Kolejne reguły Zaplanuj(): (słowa, rodzaj, stat, drugi) — w kolejności z kodu."""
    src = czytaj(OBOZ / "BraxObozTrainingStation.cs")
    ciało = src[src.index("static Plan Zaplanuj"):src.index("static string Krotko")]
    reguly = []
    for m in re.finditer(r"if \((.*?)\)\s*\n?\s*return new Plan \{ rodzaj = (\w), stat = (\w+), drugi = (\w+)", ciało, re.S):
        slowa = re.findall(r'n\.Contains\("([^"]+)"\)', m.group(1))
        reguly.append((slowa, m.group(2), m.group(3), m.group(4)))
    dom = re.search(r"\n\s*return new Plan \{ rodzaj = (\w), stat = (\w+), drugi = (\w+)[^\n]*\n\s*\}", ciało)
    return reguly, (dom.group(1), dom.group(2), dom.group(3))


def zaplanuj(nazwa):
    reguly, dom = plany()
    n = nazwa.upper()
    for slowa, r, s, d in reguly:
        if any(w in n for w in slowa):
            return r, s, d
    return dom


class StatystykiObozu(unittest.TestCase):
    def test_stanowiska_placu_zadan_maja_wlasciwa_minigre_i_statystyke(self):
        akcje = json.loads(czytaj(ROOT / "unity-tools/oboz/nowe/gen/punkty_gra.json"))["akcje"]
        # stanowiska = akcje „stanowisko” (napis na tablicy premium to osobna akcja „tylko”)
        napisy = [a["napis"] for a in akcje if a["czesc"] == "zadania" and a.get("stanowisko")]
        self.assertEqual(len(napisy), 9)
        # F = refleks, R = rytm, S = siła (minigra); si/ko/te/od = siła, kondycja, technika, odporność
        oczekiwane = {
            "SKOKI NA SKRZYNIE": ("R", "ko"), "DRABINKA I PŁOTKI": ("R", "ko"), "SKAKANKA": ("R", "ko"),
            "WAHADŁO UNIKÓW": ("F", "te"), "GRUSZKI": ("F", "te"), "TARCZE I ŁAPY Z TRENEREM": ("F", "te"),
            "WSPINACZKA PO LINIE": ("S", "si"), "NOSZENIE BALI I WORKÓW": ("S", "si"), "PRZECIĄGANIE LINY": ("S", "si"),
        }
        self.assertEqual(sorted(napisy), sorted(oczekiwane))
        for n in napisy:
            r, s, _ = zaplanuj(n)
            self.assertEqual((r, s), oczekiwane[n], n)

    def test_pierwotne_stanowiska_tez_daja_statystyki(self):
        src = czytaj(EDITOR / "BraxObozTrainingStations.cs")
        etykiety = re.findall(r'Station\("([^"]+)"', src)
        self.assertGreaterEqual(len(etykiety), 7)
        oczekiwane = {"Drążki": "si", "Poręcze": "si", "Pchanie sań — dwa tory": "si",
                      "Opony do przewracania — ORYGINALNY MODEL 3D": "si", "Liny treningowe": "ko",
                      "Stopnie treningowe": "ko", "Rozgrzewka i mobilność": "ko"}
        for e in etykiety:
            self.assertEqual(zaplanuj(e)[1], oczekiwane[e], e)

    def test_trening_kosztuje_energie_a_sen_ja_odnawia(self):
        st = czytaj(OBOZ / "BraxObozTrainingStation.cs")
        self.assertIn("BraxStatystyki.MaEnergie(opcja.Koszt)", st)
        self.assertIn("BraxStatystyki.ZuzyjEnergie(Wybor.Koszt)", st)
        self.assertIn("BraxMinigra.Rozpocznij(", st)
        sen = czytaj(OBOZ / "BraxObozSen.cs")
        self.assertIn("IBraxInterakcja", sen)
        self.assertIn("BraxStatystyki.Sen()", sen)
        nowe = czytaj(EDITOR / "BraxObozNowe.cs")
        env = czytaj(EDITOR / "BraxObozEnvironment.cs")
        layout=czytaj(EDITOR / "BraxObozCampusLayout.cs")
        cabins=re.findall(r'\("(Domek \d)",(-?\d+),(-?\d+),(-?\d+)\)',layout)
        self.assertEqual([c[0] for c in cabins],["Domek "+str(i) for i in range(1,6)])
        self.assertEqual(len({(c[1],c[2]) for c in cabins}),5)
        self.assertIn("BraxObozCampusLayout.Domki[i]",env)
        self.assertIn("Cabin(d.nazwa,d.x,d.z,d.yaw,cabinId)",env)
        self.assertIn("foreach (var d in BraxObozCampusLayout.Domki)",nowe)
        self.assertIn("new Vector3(d.x, 0f, d.z) * K",nowe)
        self.assertIn("AddComponent<BraxObozSen>()", nowe)
        self.assertIn("AddComponent<BraxStatystykiHud>()", nowe)

    def test_drzewko_ciosow_i_egzamin(self):
        s = czytaj(OBOZ / "BraxStatystyki.cs")
        self.assertIn("enum Stat { Sila, Kondycja, Technika, Odpornosc }", s)
        ciosy = re.findall(r'new Cios \{ id = "(\w+)".*?prog = (\d+) \}', s)
        self.assertEqual(len(ciosy), 9)
        progi = [int(p) for _, p in ciosy]
        self.assertEqual(progi, sorted(progi), "drzewko rośnie od łatwych do trudnych")
        self.assertIn("ProgEgzaminu = 60f", s)
        self.assertIn("EnergiaMax = 100f", s)
        # przyrost maleje z poziomem i nie przekracza 100
        self.assertIn("1f - v / 115f", s)
        self.assertIn("Mathf.Min(100f", s)

    def test_sparing_i_worek_podnosza_statystyki(self):
        fight = czytaj(OBOZ / "BraxObozWalka.cs")
        fin = fight[fight.index("void Wynik()"):fight.index("void Status(")]
        self.assertIn("if (rodzaj == Rodzaj.Sparing)",fin)
        self.assertIn('if (!remis) tekst += "\\n" + BraxStatystyki.Sparing(wygrana);',fin)
        self.assertEqual(fight.count("BraxStatystyki.Sparing("),1)
        self.assertNotIn("BraxStatystyki.Sparing(",czytaj(OBOZ / "BraxObozArena.cs"))
        worek = czytaj(A / "Claude/Runtime/BraxWorek.cs")
        self.assertIn("if (TryStrike(kto, kierunek, kop)) TrafionyPrzezGracza?.Invoke(this, kop);", worek)
        self.assertNotIn("TrafionyPrzezGracza", worek[worek.index("public bool StrikeFromNpc"):worek.index("bool TryStrike")],
                         "ciosy NPC w worek nie liczą się graczowi")
        hud = czytaj(OBOZ / "BraxObozPlanHud.cs")
        self.assertIn("BraxWorek.TrafionyPrzezGracza += Worek", hud)
        self.assertIn("BraxWorek.TrafionyPrzezGracza -= Worek", hud)
        self.assertNotIn("BraxWorek.TrafionyPrzezGracza +=", czytaj(OBOZ / "BraxStatystykiHud.cs"))
        self.assertEqual(hud.count("BraxStatystyki.Worek(kop)"), 1)
        self.assertLess(hud.index("!BraxStatystyki.Worek(kop)) return;"), hud.index("BraxObozPlan.Worek(kop,"))
        s = czytaj(OBOZ / "BraxStatystyki.cs")
        w = s[s.index("public static bool Worek(bool kop)"):s.index("static int trafieniaWorka")]
        self.assertLess(w.index("BraxObozPlan.MoznaZapisacProbe"), w.index("D.energia -= koszt"))
        self.assertLess(w.index("D.energia < koszt"), w.index("D.energia -= koszt"))
        self.assertEqual(w.count("return false;"), 2)
        self.assertIn("D.energia < koszt", w, "bez energii worek nie podnosi statystyk")
        self.assertIn("% 10 == 0", w, "zapis co 10 trafień, nie przy każdym ciosie")

    def test_walidacja_liczy_plac_zadan_osobno(self):
        v = czytaj(EDITOR / "BraxObozValidation.cs")
        # Each outdoor mat owns a station. The box course is independent,
        # and the treadmill has its own interaction outside the series.
        src = czytaj(EDITOR / "BraxObozTrainingStations.cs")
        maty = len(re.findall(r'^        Station\("', src, re.M))
        self.assertEqual(maty, 7)
        self.assertIn("BraxObozSkrzynie.Place(", src)
        self.assertIn("AddComponent<BraxObozTrainingStation>", czytaj(EDITOR / "BraxObozSkrzynie.cs"))
        for item in ("bench_press","abdominal_bench","exercise_bike","kettlebell_1","dumbbell_1"):
            self.assertIn('"'+item+'"',src)
        self.assertIn(f"stations.Count(s=>!s.placZadan)!={maty+1+5}", v)
        self.assertIn("stations.Any(s=>!s.player)", v)
        self.assertIn("s.placZadan = true", czytaj(EDITOR / "BraxObozNowe.cs"))

    def test_nowe_skrypty_stale_guid_bez_wyjatkow(self):
        wszystkie = {}
        for meta in A.rglob("*.meta"):
            m = re.search(r"^guid: ([0-9a-f]{32})", meta.read_text("utf8", errors="ignore"), re.M)
            if m:
                wszystkie.setdefault(m.group(1), []).append(meta)
        for n in NOWE_SKRYPTY:
            g = hashlib.sha256(("braxhorn-oboz-nowe:" + n).encode()).hexdigest()[:32]
            meta = czytaj(OBOZ / (n + ".meta"))
            self.assertIn("guid: " + g, meta, n)
            self.assertIn("MonoImporter:", meta)
            self.assertEqual(len(wszystkie[g]), 1, n + ": GUID powtórzony")
            src = czytaj(OBOZ / n)
            self.assertNotRegex(src, r"\bthrow\b", n + ": bez wyjątków w grze")
            self.assertNotIn("GUI.skin.button", src, n + ": przyciski w stylu gry (BraxGui)")

    def test_zapis_gracza_odporny(self):
        s = czytaj(OBOZ / "BraxStatystyki.cs")
        self.assertIn('Klucz = "braxhorn_statystyki_v1"', s)
        self.assertIn("z.wersja == 1 && z.stat != null && z.stat.Length == 4", s, "zepsuty zapis = start od nowa")
        self.assertIn("public static void ZapiszTeraz()", s)
        hud = czytaj(OBOZ / "BraxStatystykiHud.cs")
        self.assertIn("OnApplicationPause", hud)


if __name__ == "__main__":
    unittest.main()
