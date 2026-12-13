"""R1. Doczytywanie podczas mijania zabudowy. Prostokąty z logu #196.
Model matematyczny i kontrola źródeł, bez Unity i bez pomiaru czasu wczytania.
"""
from pathlib import Path
import math
import random
import re
import unittest

SRC = (Path(__file__).resolve().parents[2] / 'unity-city/Assets/Claude/BraxObszary.cs').read_text(encoding='utf-8')
FUNKCJA = SRC.split('static float DystansNaTrasie(', 1)[1].split('void Update()', 1)[0]
KROKI = int(re.search(r'for \(int i = 0; i < (\d+);', FUNKCJA)[1])


def odstep(p, pudlo):
    return tuple(x - max(lo, min(hi, x)) for x, lo, hi in zip(p, *pudlo))


def dystans(a, b, pudlo, wnetrze=False):
    n = tuple(y - x for x, y in zip(a, b))
    wynik = min(math.hypot(*odstep(a, pudlo)), math.hypot(*odstep(b, pudlo)))
    if wnetrze or math.hypot(*n) < 1 or wynik == 0:
        return wynik
    for _ in range(KROKI):
        p = tuple((x + y) / 2 for x, y in zip(a, b))
        v = odstep(p, pudlo)
        wynik = min(wynik, math.hypot(*v))
        rzut = sum(x * y for x, y in zip(v, n))
        if rzut < 0:
            a = p
        elif rzut > 0:
            b = p
        else:
            break
    return wynik


def odniesienie(a, b, pudlo):
    # Niezależna metoda dokładna. Po przecięciu odcinka płaszczyznami ścian
    # kwadrat odległości na każdym fragmencie jest funkcją kwadratową.
    n = [y-x for x, y in zip(a, b)]
    granice = {0., 1.}
    for sciana in pudlo:
        for x, z, v in zip(a, sciana, n):
            if v and 0 < (z - x) / v < 1:
                granice.add((z - x) / v)

    def roznica(t):
        return odstep([x + t*v for x, v in zip(a, n)], pudlo)

    punkty = sorted(granice)
    for l, r in zip(punkty, punkty[1:]):
        t = (l + r) / 2
        v = roznica(t)
        kw = sum(y*y for x, y in zip(v, n) if x)
        if kw:
            granice.add(min(r, max(l, t - sum(x*y for x, y in zip(v, n)) / kw)))
    return min(math.hypot(*roznica(t)) for t in granice)


class DojazdR1(unittest.TestCase):
    def test_kolejnosc_budynkow_po_obu_stronach_trasy(self):
        zachod = ((-649, 0, -43), (-608, 140, -2))
        wschod = ((-592, 0, -43), (-538, 119, -2))
        for start, koniec, pierwszy in [(-700, -560, zachod), (-510, -650, wschod)]:
            a, b = (start, 2, 15), (koniec, 2, 15)
            for lista in [[zachod, wschod], [wschod, zachod]]:
                def klucz(pudlo):
                    return dystans(a, b, pudlo), math.hypot(*odstep(a, pudlo))
                self.assertEqual([klucz(p)[0] for p in lista], [17, 17])
                self.assertEqual(min(lista, key=klucz), pierwszy)

    def test_osiedle_krotki_sektor_tuz_przy_drodze(self):
        k = ((-1093, 0, 410), (-1079, 11, 435))
        self.assertEqual(dystans((-1160, 2, 436), (-1000, 2, 436), k), 1)

    def test_sklep_przy_drodze_bez_wczytywania_wnetrza_przy_mijaniu(self):
        lokal = ((-104, 0, 14), (-87, 4, 20))
        a, b = (-175, 2, 12), (-35, 2, 12)
        self.assertGreater(dystans(a, b, lokal, True), 35)
        self.assertEqual(dystans(a, b, lokal), 2)

    def test_przekatne_wzniesienia_i_waski_budynek(self):
        rng = random.Random(196)
        for _ in range(1000):
            a = [rng.uniform(-80, 80) for _ in range(3)]
            n = [rng.uniform(-1, 1) for _ in range(3)]
            k = rng.uniform(1, 160) / math.hypot(*n)
            b = [x + k * v for x, v in zip(a, n)]
            pudlo = ([-7, 0, -23], [7, 14, 23])
            self.assertAlmostEqual(dystans(a, b, pudlo), odniesienie(a, b, pudlo), delta=.16)

    def test_kontroler_respektuje_przeciecie_granice_i_wyjatki(self):
        self.assertIn('granice.IntersectRay(trasa, out float wjazd) && wjazd <= dlugosc', FUNKCJA)
        self.assertIn('Vector3.Dot(roznica, n)', FUNKCJA)
        self.assertIn('punkt - granice.ClosestPoint(punkt)', FUNKCJA)
        self.assertIn('Mathf.Min(d2, roznica.sqrMagnitude)', FUNKCJA)
        self.assertIn('if (!o.wnetrze) d2 = DystansNaTrasie', SRC)
        self.assertIn('o.doGracza2 = teraz2;', SRC)
        self.assertIn('o.doGracza2 < doWczytania.doGracza2', SRC)
        self.assertIn('MaxWyprzedzenie = 160f', SRC)
        self.assertLessEqual(160 / 2 ** KROKI, .16)
