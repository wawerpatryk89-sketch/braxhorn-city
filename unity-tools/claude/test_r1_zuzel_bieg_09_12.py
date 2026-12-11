"""MIASTO R1 — żużel: jazda bez hamulca, taśma startowa i przebieg biegu jak w prawdziwym żużlu.

8.12.2026, 23:49 właściciel: „musisz zaprogramować potem taśmę do startu, prawdziwą i cały przebieg”; 9.12, 00:03: „Wiadomo,
w żużlu bez hamulca jeżdżą, nie? Taśma musi być startowa dobrze. Prędkość odpowiednia, taka jaka powinna być. Wszystko jak
w prawdziwym żużlu proszę zrobić, nie? Całą konfigurację gry, mechanizm.”
Liczby z internetu (9.12): FIM Standards for Track Racing Circuits 2022 (79.3, 79.7), FIM Track Racing Appendices 2025
(art. 10), tor w Bydgoszczy 348 m i rekord 59,64 s, motocykl do ok. 70 mil/h i 0–60 mil/h w ok. 3 s.
"""
import gzip
import json
import math
import re
import struct
import sys
import unittest
from pathlib import Path

import numpy as np

R = Path(__file__).resolve().parents[2]
T = R / "unity-tools/claude"
sys.path.insert(0, str(T / "zuzel")); sys.path.insert(0, str(T / "osiedle_bdg"))
REKORD_TORU = 59.64


def siatki_bin():
    d = gzip.decompress((T / "osiedle_bdg/gen/osiedle.bin").read_bytes()); hl = struct.unpack_from("<i", d, 4)[0]
    naglowek = json.loads(d[8:8 + hl]); off = 8 + hl; ns = struct.unpack_from("<i", d, off)[0]; off += 4; out = {}
    for _ in range(ns):
        l = struct.unpack_from("<i", d, off)[0]; g = d[off + 4:off + 4 + l].decode(); off += 4 + l
        l = struct.unpack_from("<i", d, off)[0]; m = d[off + 4:off + 4 + l].decode(); off += 4 + l
        nv, ni = struct.unpack_from("<ii", d, off); off += 8
        if g.split("#")[0] in ("stadion_tasma", "stadion_sygnaly") or m == "st_linia_startu":
            out[(g.split("#")[0], m)] = np.frombuffer(d, "<f4", nv * 14, off).reshape(-1, 14)[:, :3].astype(float)
        off += nv * 56 + ni * 4
    return naglowek, out


class Jazda(unittest.TestCase):
    def test_czas_i_predkosc_jak_na_torze(self):
        import jazda
        w = jazda.bieg()
        # dobra jazda: blisko rekordu prawdziwego toru, ale nie szybciej niż o sekundę
        self.assertIsNotNone(w["czas"]); self.assertTrue(REKORD_TORU - 1.0 < w["czas"] < REKORD_TORU + 3.0, w)
        self.assertTrue(105 < w["v_max_kmh"] < 114, w)                               # do ok. 70 mil/h (113 km/h) na prostej
        self.assertTrue(85 < w["v_luk_kmh"] < 100, w)
        self.assertTrue(10 < w["slizg_sr"] < 25 and w["slizg_max"] <= 40, w)          # łuki ślizgiem
        self.assertGreater(w["do_kraweznika_m"], .5); self.assertGreater(w["do_bandy_m"], 1.0)
        self.assertLess(w["okrazenia"][1], w["okrazenia"][0])                         # pierwsze okrążenie ze startu zatrzymanego
        # bez zamykania gazu przed łukiem motor wynosi na bandę — trzeba jechać głową
        self.assertLess(jazda.bieg(v_wej=99)["do_bandy_m"], .5)
        # 0–60 mil/h na prostej w ok. 3 s
        P = jazda.PARAMETRY; v = t = 0.0
        while v < 26.82: v += P["acc"] * (1 - P["spadek"] * (v / P["vmax"]) ** 2) / 1000; t += .001
        self.assertTrue(2.7 < t < 3.4, t)

    def test_gra_liczy_tym_samym_wzorem(self):
        import jazda
        P = jazda.PARAMETRY
        v = (R / "unity-city/Assets/Claude/BraxVessel.cs").read_text(encoding="utf-8")
        z = (R / "unity-city/Assets/Editor/Claude/Region/BraxR1Zuzel.cs").read_text(encoding="utf-8")
        st = dict(re.findall(r"(\w+) = ([\d.]+)f", re.search(r"public const float PredkoscMax[^;]*;", z).group(0)))
        self.assertEqual({k: float(x) for k, x in st.items()},
                         {"PredkoscMax": P["vmax"], "Przyspieszenie": P["acc"], "Skret": P["turn"], "Bok0": P["bok0"], "Bok1": P["bok1"], "Tarcie": P["tarcie"],
                          "SlizgMax": P["slizg"], "Przechyl": 48.0})
        self.assertIn("v.maxSpeed = PredkoscMax * K; v.accel = Przyspieszenie * K; v.turnRate = Skret; v.maxPrzechyl = Przechyl;", z)
        self.assertIn("v.zuzelBok0 = Bok0 * K; v.zuzelBok1 = Bok1 * K; v.zuzelTarcie = Tarcie; v.zuzelSlizgMax = SlizgMax;", z)
        self.assertIn("public const float RekordToru = 59.64f;", z)
        # wzory: przyspieszenie maleje z prędkością, zamknięty gaz = hamowanie silnikiem, kurs goni przód motoru, ślizg zjada prędkość
        self.assertIn("if (gazZ > .05f) { target = gazZ * maxSpeed; a = target > speed ? accel * (1f - %sf * vz * vz) : accel * %sf; }" % (("%g" % P["spadek"]).lstrip("0"), ("%g" % P["silnik"]).lstrip("0")), v)
        self.assertIn("float wmax = Mathf.Min(140f, (zuzelBok0 + zuzelBok1 * gazZ) / Mathf.Max(1f, Mathf.Abs(speed)) * Mathf.Rad2Deg);", v)
        self.assertIn("kurs = Mathf.MoveTowardsAngle(kurs, yaw, Mathf.Min(wmax, Mathf.Abs(dz) * (%gf - %gf * gazZ)) * dt);" % (P["k0"], P["k1"]), v)
        self.assertIn("if (speed > 0f) speed -= speed * Mathf.Abs(Mathf.Sin(dz * Mathf.Deg2Rad)) * zuzelTarcie * dt;", v)
        self.assertIn("var next = pos + kier * speed * dt;", v)

    def test_bez_hamulca(self):
        v = (R / "unity-city/Assets/Claude/BraxVessel.cs").read_text(encoding="utf-8")
        od = v.index("if (zuzel)\n        {   // jeden bieg, bez hamulca"); blok = v[od:v.index("float before = speed;", od)]
        # w trybie żużlowym każda gałąź ustawia własne przyspieszenie — hamulec zwykłych jednośladów (accel * 2.4f) nie działa
        self.assertEqual(blok.count("a = "), 3); self.assertNotIn("2.4f", blok)
        self.assertIn("else { target = 0f; a = accel * .35f; }", blok)
        # do tyłu tylko z miejsca, 4 % prędkości (odpychanie nogami przy ustawianiu pod taśmą)
        self.assertIn("else if (move.y < -.05f && speed < .6f) { target = move.y * maxSpeed * .04f; a = accel * .3f; }", blok)
        import kola
        for tyl in (False, True): self.assertFalse(any("hamul" in m for m in kola.kolo(tyl)[0].cz))


class Tor(unittest.TestCase):
    def test_tor_wg_norm_fim(self):
        import stadion as S
        p = json.loads((T / "osiedle_bdg/gen/osiedle_punkty.json").read_text(encoding="utf-8"))
        t = p["zuzel_tor"]; self.assertEqual(len(t), 1); t = t[0]; self.assertEqual(len(t), 12)
        self.assertEqual(t[4:12], [S.HS, S.AE, S.BW, S.SZ_PROSTA, S.SZ_LUK, S.Y_TOR, S.START_V, S.TASMA_PODNIESIENIE])
        self.assertAlmostEqual(math.hypot(t[2], t[3]), 1.0, places=4)
        # FIM 79.3: długość 260–425 m (mierzona 1 m od krawężnika), proste ≥ 10 m, łuki ≥ 14 m, nachylenie ≤ 5 % i ≤ 10 %
        a, b = S.AE + 1, S.BW + 1; dl = 4 * S.HS + math.pi * (3 * (a + b) - math.sqrt((3 * a + b) * (a + 3 * b)))
        self.assertTrue(340 < dl < 360, dl)                                           # tor w Bydgoszczy: 348 m
        self.assertGreaterEqual(S.SZ_PROSTA, 10); self.assertGreaterEqual(S.SZ_LUK, 14)
        self.assertLessEqual(S.NACH_PROSTA, .05); self.assertLessEqual(S.NACH_LUK, .10)
        # FIM 79.7.2: linia startu co najmniej 35 m przed wejściem w pierwszy łuk
        self.assertGreaterEqual(S.HS - S.START_V, 35.0); self.assertLess(abs(S.START_V), 3.0)
        # FIM 79.7.3: słupki ok. 3 m, 1 m od krawężnika i ≥ 60 cm za bandą, dolna taśma ok. 30 cm, suwak staje ok. 2,9 m
        self.assertEqual((S.SLUPEK_START_H, S.SLUPEK_OD_KRAW, S.TASMA_DOL), (3.0, 1.0, .30)); self.assertGreaterEqual(S.SLUPEK_ZA_BANDA, .6)
        self.assertTrue(2.7 < S.TASMA_DOL + S.TASMA_ODSTEP + S.TASMA_PODNIESIENIE < 2.95)
        self.assertLessEqual(S.TASMA_SZER, .025)

    def test_tasmy_i_swiatla_w_siatce(self):
        import stadion as S
        nag, sia = siatki_bin()
        A = np.array(S.OS_A); B = np.array(S.OS_B); C0 = np.array(S.C0)
        vw = lambda P: np.stack([(P[:, [0, 2]] - C0) @ A, (P[:, [0, 2]] - C0) @ B], axis=1)
        # taśmy: osobna grupa (gra ją podnosi), dwie taśmy w płaszczyźnie linii startu, od murawy do słupka za bandą
        self.assertIn(("stadion_tasma", "st_tasma"), sia)
        tp = sia[("stadion_tasma", "st_tasma")]; t = vw(tp)
        self.assertLess(float(np.abs(t[:, 0] - S.START_V).max()), .01)
        d = -t[:, 1] - S.BW                                                           # odległość od krawężnika
        self.assertAlmostEqual(float(d.min()), -S.SLUPEK_OD_KRAW + .30, places=2)
        self.assertAlmostEqual(float(d.max()), S.SZ_PROSTA + S.BANDA_GR + S.SLUPEK_ZA_BANDA - .05, places=2)
        nad = tp[:, 1] - (S.Y_TOR + d * S.NACH_PROSTA)                                 # wysokość nad nawierzchnią (prosta ma 4 % spadku)
        srodki = sorted({round(float(x), 1) for x in nad})
        self.assertTrue(abs(float(nad.min()) - (S.TASMA_DOL - S.TASMA_SZER / 2)) < .004, nad.min())
        self.assertTrue(abs(float(nad.max()) - (S.TASMA_DOL + S.TASMA_ODSTEP + S.TASMA_SZER / 2)) < .004, nad.max())
        self.assertEqual(len(tp), 2 * 24)                                             # dwie taśmy = dwa prostopadłościany
        # linie: linia startu 10 cm na całej szerokości toru i trzy linie pól 5 cm cofnięte o 1 m — wycięte w nawierzchni
        ln = next(v for (g, m), v in sia.items() if m == "st_linia_startu"); l = vw(ln)
        self.assertAlmostEqual(float(l[:, 0].max()), S.START_V + .05, places=3); self.assertAlmostEqual(float(l[:, 0].min()), S.START_V - 1.0, places=3)
        dl = -l[:, 1] - S.BW
        self.assertAlmostEqual(float(dl.min()), 0.0, places=3); self.assertAlmostEqual(float(dl.max()), S.SZ_PROSTA, places=3)
        self.assertLess(float(np.abs(ln[:, 1] - (S.Y_TOR + dl * S.NACH_PROSTA)).max()), 1e-3)   # w płaszczyźnie toru, nie nad nią
        cof = dl[l[:, 0] < S.START_V - .5]
        self.assertEqual(sorted({round(float(x), 3) for x in cof}), [3.225, 3.275, 6.475, 6.525, 9.725, 9.775])
        # światła: klosze jako osobna grupa, każdy rodzaj z własnym materiałem (zapalane niezależnie)
        for m in ("st_swiatlo_zielone", "st_swiatlo_czerwone", "st_swiatlo_zolte", "st_wykl_czerwony", "st_wykl_niebieski", "st_wykl_zielony", "st_wykl_zolty"):
            self.assertIn(("stadion_sygnaly", m), sia, m); self.assertIn(m, nag["materialy"])
            self.assertTrue(nag["materialy"][m].get("tex"), m)                        # ze skanu, nic rysowanego
        ziel = vw(sia[("stadion_sygnaly", "st_swiatlo_zielone")])[:, 0]
        self.assertGreaterEqual(float(ziel.max()) - S.START_V, 10.0)                  # FIM 79.7.5: zielone ≥ 10 m przed linią startu
        self.assertLessEqual(float(ziel.min()) - S.START_V, -9.5)                     # drugie 10 m za linią
        cz = sia[("stadion_sygnaly", "st_swiatlo_czerwone")]
        skupiska = []                                                                 # sześć czerwonych dookoła toru (klosz ma 20 cm)
        for q in cz:
            if not any(np.linalg.norm(q - c) < 1.0 for c in skupiska): skupiska.append(q)
        self.assertEqual(len(skupiska), 6)
        kat = sorted(math.degrees(math.atan2(*(vw(np.array([c]))[0][::-1]))) % 360 for c in skupiska)
        self.assertGreater(min(b_ - a_ for a_, b_ in zip(kat, kat[1:])), 25)             # rozstawione, nie w jednym miejscu


class Dojazd(unittest.TestCase):
    def test_z_boksu_na_tor_i_pod_tasme(self):
        import dojazd
        w = dojazd.sprawdz(T / "osiedle_bdg/gen/osiedle.bin", T / "osiedle_bdg/gen/osiedle_punkty.json")
        self.assertTrue(w["tor_wolny"]); self.assertTrue(w["pod_tasme"])
        self.assertEqual(w["wejscia"], {"Sportowa": True, "trybuna_B": True}, w)
        self.assertEqual(w["boksy_z_dojazdem"], list(range(1, 21)), w)                # każdy z 20 motorów wyjedzie z boksu na tor
        self.assertEqual(w["bez_bramy_dojezdza"], [])                                 # jedyna droga to brama wjazdowa — banda jest szczelna (szczelina na taśmy ma 6 cm)


class Bieg(unittest.TestCase):
    def setUp(self):
        self.b = (R / "unity-city/Assets/Claude/Runtime/BraxZuzelBieg.cs").read_text(encoding="utf-8")
        self.s = (R / "unity-city/Assets/Claude/Runtime/BraxZuzelStart.cs").read_text(encoding="utf-8")
        self.z = (R / "unity-city/Assets/Editor/Claude/Region/BraxR1Zuzel.cs").read_text(encoding="utf-8")

    def test_przepisy_startu(self):
        b = self.b
        self.assertIn("public enum Faza { Brak, Dojazd, PodTasma, Zielone, Jazda, Meta, Przerwany }", b)
        # pod taśmą nieruchomo → zielone → taśma po losowej chwili
        self.assertIn("if (t - stoiOd >= 1.2f)", b); self.assertIn("zwolnienie = t + Random.Range(1.2f, 3.2f);", b)
        # dotknięcie taśmy po zielonym = wykluczenie; przed zielonym i ruch pod taśmą = ostrzeżenie, drugie przewinienie = wykluczenie
        self.assertIn('if (doTasmy < -.02f * skala) { Wyklucz("DOTKNIĘCIE TAŚMY PO ZIELONYM ŚWIETLE", t); break; }', b)
        self.assertIn('if (doTasmy < -.02f * skala) { Ostrzez("DOTKNIĘCIE TAŚMY PRZED ZIELONYM ŚWIATŁEM", t); break; }', b)
        self.assertIn('{ Ostrzez("RUCH POD TAŚMĄ", t); break; }', b)
        self.assertIn('if (Ostrzezenia >= 2) { Wyklucz(powod + " · DRUGIE PRZEWINIENIE", t, "wykluczenie_drugie"); return; }', b)   # 10.12: + kwestia spikera
        # po niewłaściwym starcie taśma nie spada na motor stojący za linią — najpierw trzeba go cofnąć
        self.assertIn("bool dojazd = wStrefie && (uzbrojona ? doTasmy > -.3f * skala : doTasmy > .05f * skala);", b)
        # zielone gaśnie 10 s po starcie
        self.assertIn("if (Zielone && Stan != Faza.Zielone && t > tStart + 10f) Zielone = false;", b)

    def test_przepisy_biegu(self):
        b = self.b
        self.assertIn("int okrazen = 4;", b)
        # okrążenie liczy się tylko po przejechaniu łuku, prostej przeciwległej i drugiego łuku w tej kolejności (przeciwnie do zegara)
        self.assertIn("if (v > hs) sektory |= 1;", b); self.assertIn("else if (v < -hs) { if ((sektory & 3) == 3) sektory |= 4; }", b)
        self.assertIn("else if (w > 0f && (sektory & 1) != 0) sektory |= 2;", b)
        self.assertIn("if (prostaStartu && poprzOk && poprzVf < startV && vf >= startV)", b)      # linię mija przód przedniego koła
        self.assertIn("float vf = Vector3.Dot(pos + przod * (pol + m.rKola) - srodek, osA);", b)
        self.assertIn('if (Okrazenie == okrazen) { Kom("OSTATNIE OKRĄŻENIE", 2.5f); Mow("ostatnie"); }', b)
        self.assertIn('Wyklucz("WYJAZD DWOMA KOŁAMI ZA KRAWĘŻNIK", t, "wykluczenie_kraweznik")', b)
        self.assertIn('Przerwij("UPADEK — BIEG PRZERWANY", t, "upadek")', b)
        self.assertIn('if (Czas > 180f) { Przerwij("LIMIT 3 MINUT — BIEG NIEUKOŃCZONY", t, "limit"); break; }', b)
        self.assertIn("if (m && !m.zuzel) m = null;", b)                              # bieg tylko na motorze żużlowym
        # ten sam kształt toru co w generatorze i w symulacji: odległość od krawężnika
        import jazda
        def cs_od(v, w, hs=jazda.HS, ae=jazda.AE, bw=jazda.BW):
            if abs(v) <= hs: return abs(w) - bw
            ex, ey = (abs(v) - hs) / ae, w / bw; ro = math.sqrt(ex * ex + ey * ey); px, py = ae * ex / ro, bw * ey / ro
            return (ro - 1) * math.sqrt(px * px + py * py)
        self.assertIn("if (Mathf.Abs(v) <= hs) return Mathf.Abs(w) - bw;", b)
        self.assertIn("return (ro - 1f) * Mathf.Sqrt(px * px + py * py);", b)
        for v, w in ((0, -44), (40, 20), (-60, 5), (10, 40), (64.0, 0.0)):
            self.assertAlmostEqual(cs_od(v, w), jazda.tor(v, w)[0], places=6)
        self.assertAlmostEqual(cs_od(64.0, 0.0), 0.0, places=6)                       # szczyt łuku: krawężnik 31 m od końca prostej

    def test_start_w_scenie(self):
        s, z = self.s, self.z
        # nazwa pliku = nazwa klasy (inaczej „brakujący skrypt” w APK)
        self.assertIn("public sealed class BraxZuzelStart : MonoBehaviour", s); self.assertIn("public sealed class BraxZuzelBieg : MonoBehaviour", self.b)
        self.assertIn("void OnEnable() { BraxZuzelBieg.Podlacz(this); }", s)
        # taśma idzie w górę szybko (guma), opada wolno; światła emisją materiałów, zgaszone przy wyłączeniu
        self.assertIn("tasmaY = Mathf.MoveTowards(tasmaY, cel, Time.deltaTime * podniesienie / (b.TasmaWGorze ? .2f : 1.6f));", s)
        self.assertIn("void OnDisable() { Swiatla(false, false, false, -1); stanSwiatel = -1; }", s)
        # edytor: dane toru w jednostkach gry, taśmy ruchome i bez kolizji, materiały świateł z grupy stadion_sygnaly
        self.assertIn("s.hs = f[4] * K; s.ae = f[5] * K; s.bw = f[6] * K; s.szProsta = f[7] * K; s.szLuk = f[8] * K; s.startV = f[10] * K;", z)
        self.assertIn("s.osA = new Vector3(f[2], 0f, f[3]).normalized; s.osB = new Vector3(-f[3], 0f, f[2]).normalized;", z)
        self.assertIn('var tasma = root.Find("stadion_tasma");', z); self.assertIn("GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);", z)
        self.assertIn('s.zielone = MaterialGrupy(root, "stadion_sygnaly", "st_swiatlo_zielone");', z)
        import stadion as S
        self.assertEqual(re.search(r"Kolory = \{ ([^}]*) \}", z).group(1).replace('"', "").split(", "), list(S.KOLORY_WYKLUCZEN))
        self.assertEqual(list(S.KOLORY_WYKLUCZEN), list(S.ZUZEL_DRUZYNY))
        self.assertEqual((-S.OS_A[1], S.OS_A[0]), (S.OS_B[0], S.OS_B[1]))             # osB w grze liczona z osA tak samo jak w generatorze
        by = (R / "unity-city/Assets/Editor/Claude/Region/BraxBydgoszcz.cs").read_text(encoding="utf-8")
        self.assertIn('Bezpiecznie(przedrostek + " żużel start", () => BraxR1Zuzel.Start(root, Swiat, punkty));', by)
        self.assertLess(by.index('" żużel start"'), by.index('Zasiegi(root, napisy)'))
        self.assertIn('mat == "st_tasma" || mat.StartsWith("st_swiatlo") || mat.StartsWith("st_wykl"));', by)


if __name__ == "__main__":
    unittest.main()
