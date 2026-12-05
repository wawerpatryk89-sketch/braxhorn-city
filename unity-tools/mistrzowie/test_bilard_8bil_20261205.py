"""Owner 5.12: "zrób prawidłową rozgrywkę w bilard, tak jak są gry w bilard bez postaci", "poprawiłeś rozgrywki bilard ...
mechanikę lepszą i zasady jasne?". The E1 billiards as the big mobile pool games: 8-ball by the WPA rules against a rival
(the computer, three levels) or TRENING, the rules on the screen, the guide with the ghost ball, SPIN, the cloth's real
friction (slide -> roll, follow, draw), the cue ball in hand after a foul, a real 8-ball rack."""
import math
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
B = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsBilard.cs").read_text(encoding="utf-8")
BILA = (ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsBilardBila.cs").read_text(encoding="utf-8")


def const(name):
    return float(re.search(name + r" = ([\d.]+)f", B).group(1))


# ---- the cloth (BraxChampionsBilard.Sukno) re-done in Python, the same equations, real metres (skala 1)
R = .0286; G = 9.81; DT = .02
MU_S, MU_R, MU_W = const("TarcieSlizg"), const("TarcieToczenie"), const("TarcieObrot")


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def add(a, b, k=1.):
    return tuple(x + k * y for x, y in zip(a, b))


def mag(a):
    return math.sqrt(sum(x * x for x in a))


def sukno(v, w):
    """One FixedUpdate of the cloth on one ball (v, w: 3-vectors, y up)."""
    down_r = (0., -R, 0.)
    slip = add(v, cross(w, down_r)); slip = (slip[0], 0., slip[2]); u = mag(slip)
    if u > .01:
        a = tuple(-x / u * MU_S * G for x in slip)
        max_a = u / (3.5 * DT)
        if mag(a) > max_a:
            a = tuple(x / mag(a) * max_a for x in a)
        v = add(v, a, DT)
        alpha = tuple(x * (5. / (2. * R * R)) for x in cross(down_r, a))
        w = add(w, alpha, DT)
    else:
        s = mag(v)
        if s > 1e-4:
            dv = MU_R * G * DT
            v = tuple(x * ((s - dv) / s) for x in v) if s > dv else (0., 0., 0.)
        roll = tuple(x / R for x in cross((0., 1., 0.), v))
        wy = w[1]
        step = MU_W * G / R * DT * 10.
        wy = max(wy - step, 0.) if wy > 0 else min(wy + step, 0.)
        w = (roll[0], wy, roll[2])
    return v, w


def strike(v0, spin_y):
    """Uderz: the cue ball along +z at v0, the tip spin_y (1 follow .. -1 draw)."""
    d = (0., 0., 1.)
    w = tuple(x * (v0 / R) * 1.25 * spin_y for x in cross((0., 1., 0.), d))
    return (0., 0., v0), w


class Sukno(unittest.TestCase):
    def test_a_centre_hit_slides_then_rolls_at_five_sevenths(self):
        v, w = strike(2.0, 0.)
        for _ in range(200):
            v, w = sukno(v, w)
            slip = add(v, cross(w, (0., -R, 0.)))
            if mag((slip[0], 0, slip[2])) <= .01:
                break
        self.assertAlmostEqual(v[2], 2.0 * 5 / 7, delta=.05)

    def test_draw_comes_back_after_a_full_hit(self):
        v, w = strike(2.0, -1.)
        for _ in range(8):                      # 16 cm to the object ball, still sliding with backspin
            v, w = sukno(v, w)
        v = (0., 0., 0.)                        # a full hit: the cue ball gives all its speed away, keeps its spin
        for _ in range(100):
            v, w = sukno(v, w)
        self.assertLess(v[2], -.2)              # it comes back toward the player

    def test_follow_goes_on_after_a_full_hit(self):
        v, w = strike(2.0, 1.)
        for _ in range(8):
            v, w = sukno(v, w)
        v = (0., 0., 0.)
        for _ in range(100):
            v, w = sukno(v, w)
        self.assertGreater(v[2], .3)            # it follows the object ball

    def test_a_rolling_ball_runs_as_far_as_on_real_cloth(self):
        v, w = (0., 0., 1.), tuple(x / R for x in cross((0., 1., 0.), (0., 0., 1.)))
        dist = 0.
        for _ in range(5000):
            v, w = sukno(v, w); dist += v[2] * DT
            if v[2] <= 0:
                break
        self.assertTrue(3.0 < dist < 5.5, dist)  # 1 m/s rolls ~4 m (rolling resistance 0.012)


class Zasady(unittest.TestCase):
    def test_wpa_fouls_and_the_eight(self):
        for powod in ('"BIAŁA W ŁUZIE"', '"BIAŁA NIE TRAFIŁA ŻADNEJ BILI"', '"NAJPIERW TRAFIONA BILA RYWALA"',
                      '"NAJPIERW TRAFIONA 8 (STÓŁ OTWARTY)"', '"PO TRAFIENIU ŻADNA BILA NIE DOTKNĘŁA BANDY"', '"BILA ZA STOŁEM"'):
            self.assertIn(powod, B)
        self.assertIn('Koniec(naOsemkePrzed && !faul ? ja : on, naOsemkePrzed && !faul ? "WBITA 8" : faul ? "8 Z FAULEM (" + powod + ")" : "8 WBITA ZA WCZEŚNIE");', B)
        self.assertIn('rozbija = ja; Rozstaw(stol); komunikat = "8 WBITA PRZY ROZBICIU · ROZSTAWIENIE OD NOWA";', B)

    def test_open_table_and_groups(self):
        self.assertIn("grupa[ja] = Grupa(wbiteTeraz[0]); grupa[on] = 3 - grupa[ja];", B)
        self.assertIn("static int Grupa(int n) => n >= 1 && n <= 7 ? 1 : n >= 9 && n <= 15 ? 2 : 0;", B)
        self.assertIn("Zmiana(ja, faul, !faul && swoja, powod, \"\");", B)

    def test_ball_in_hand_after_a_foul(self):
        body = B[B.index("void Zmiana("):B.index("void Koniec(")]
        self.assertIn("naRuchu = on; bilaWReku = true;", body)
        self.assertIn("ustawiaBiala = on == Gracz;", body)
        self.assertIn("bool PolozBiala(int t, Vector3 p)", B)

    def test_first_contact_and_cushion_from_the_balls(self):
        self.assertIn("void OnCollisionEnter(Collision c) { if (stol) stol.Kontakt(k, c); }", BILA)
        self.assertIn("if (pierwsza < 0) { if (ja == 0 && on != 0) pierwsza = on; else if (on == 0 && ja != 0) pierwsza = ja; }", B)
        self.assertIn("if (pierwsza >= 0) banda = true;", B)
        self.assertTrue((ROOT / "unity-city/Assets/Mistrzowie/BraxChampionsBilardBila.cs.meta").exists())

    def test_rules_on_the_screen(self):
        self.assertIn('"8-BIL · ZASADY (WPA)"', B)
        self.assertIn('zasady ? "ZAMKNIJ" : "ZASADY"', B)
        self.assertIn('"PODKRĘCENIE"', B)

    def test_real_eight_ball_rack(self):
        self.assertIn("wynik[1] = p[0]; wynik[8] = p[Mathf.Max(0, srodkowy)];", B)
        self.assertIn("wynik[rogP] = p[Mathf.Max(0, pelnaRog)]; wynik[rogS] = p[Mathf.Max(0, polowkaRog)];", B)


class Rywal(unittest.TestCase):
    def test_three_levels(self):
        self.assertIn('public static readonly string[] Poziomy = { "ŁATWY", "ŚREDNI", "MISTRZ" };', B)
        self.assertIn("static readonly float[] BladKata = { 2.2f, .9f, .3f };", B)

    def test_plays_the_best_pot_with_the_way_clear(self):
        body = B[B.index("void WybierzStrzal("):B.index("void Blad(")]
        self.assertIn("var u2 = doLuzy / d2; var duch = b - u2 * 2f * r;", body)           # the ghost ball
        self.assertIn("if (cos < .26f) continue;", body)                                     # no cut over 75 degrees
        self.assertIn("if (Zaslonieta(t, c0, u1, d1, k) || Zaslonieta(t, b, u2, d2 - promienLuzy * .5f, k)) continue;", body)
        self.assertIn("UstawBialaRywala();", B)

    def test_the_guide_has_the_ghost_ball_and_warns_a_foul(self):
        self.assertIn("Kolko(ui, c1, r, kolor);", B)
        self.assertIn("bool zly = osiem && trafiona && indeksBili.TryGetValue(trafiona, out int ti) && !Dozwolona(ti % Bil);", B)


if __name__ == "__main__":
    unittest.main()
