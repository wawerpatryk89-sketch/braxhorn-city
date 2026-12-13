"""R1. Wybór animacji przy wsiadaniu, ręce, geometria i kolejne fazy biegu."""
import json
import math
import re
import unittest
from pathlib import Path

A = Path(__file__).resolve().parents[2] / 'unity-city/Assets'


def kod(plik):
    tekst = (A / plik).read_text(encoding='utf-8')
    return re.sub(r'\s+', ' ', re.sub(r'//[^\n]*', '', tekst))


V = kod('Claude/BraxVessel.cs')
P = kod('Claude/BraxPose.cs')
G = kod('BraxGymPlayer.cs')
B = kod('Claude/Runtime/BraxZuzelBieg.cs')
R = kod('Claude/Runtime/BraxZuzelRuch.cs')
Z = kod('Editor/Claude/Region/BraxR1Zuzel.cs')


class ZuzelPozycja(unittest.TestCase):
    def test_motocykl_bez_klipu_kierowcy_i_bez_drugiego_przenikania(self):
        self.assertRegex(V, r'bool jazda = !zuzel && sit .*?if \(jazda\).*?CrossFade\("Jazda"')
        self.assertRegex(V, r'if \(zuzel\).*?Play\("Idle", PlayMode.StopAll\); player.clips.Sample\(')
        jazda = G.split('vessel.Drive(', 1)[1].split('clips.CrossFade(', 1)[0]
        self.assertRegex(jazda, r'if\s*\(vessel && vessel.zuzel\).*?return;')
        self.assertRegex(G, r'void JumpHips\(\) \{ if\s*\(vessel && vessel.zuzel\)\s*return;')

    def test_wsiadanie_i_zejscie_bez_dziedziczenia_poprzedniego_luku(self):
        self.assertRegex(V, r'void Board\(.*?if \(zuzel\) \{ ruchZuzla.Reset\(\); .*?Slizg = .*?rollS = .*?0f;')
        self.assertRegex(R, r'void Reset\(\) \{ this = default; podparcie = 1f;')
        self.assertRegex(R, r'void Krok\(.*?\) \{ if \(dt <= 0f\) return;')
        self.assertRegex(P, r'void Set\(Mode .*?PrzywrocTor\(\); .*?kosciTor.Clear\(\).*?if \(zuzel\) weight = 1f;')
        self.assertIn('if (biodraZapisane) { PrzywrocTor(); return; }', P)
        self.assertRegex(V, r'BraxPose.Get\(p\).Set\(BraxPose.Mode.None, null\); ZdejmijJazde\(p\);')

    def test_zuzel_bez_jednego_uchwytu_nie_zmienia_sie_w_skuter(self):
        late = P.split('void LateUpdate()', 1)[1].split('case Mode.Ride:', 1)[0]
        self.assertRegex(late, r'if \(zuzel\) \{ JazdaZuzlowa\(.*?return;')
        self.assertRegex(P, r'void Reka\(.*?if \(!dlon \|\| !chwyt\) return;')
        for bok, chwyt in [('l', 'leftGrip'), ('r', 'rightGrip')]:
            self.assertRegex(P, rf'Reka\({bok}Bark, [^;]*{chwyt},')
        self.assertIn('chwyt.rotation * Quaternion.Inverse(baza)', P)

    def test_wymiary_z_czterech_modeli_a_nie_wspolne_siodlo(self):
        m = json.loads((A/'Source/Claude/Zuzel/zuzel_ustawienie.json').read_text(encoding='utf-8'))['motory']
        self.assertEqual(len(m), 4)
        for kolor, motor in m.items():
            with self.subTest(kolor=kolor):
                c = Z.split('case "' + kolor + '": siodlo', 1)[1].split('return;', 1)[0]
                xyz = re.findall(r'new Vector3\(([^)]*)\)', c)
                self.assertEqual(len(xyz), 3)
                for s, nazwa in zip(xyz, ('siodlo', 'uchwyt_prawy', 'uchwyt_lewy')):
                    przod, gora, prawo = motor['jezdziec'][nazwa]
                    blad = math.dist([float(t.rstrip('f')) for t in s.split(',')], [prawo, gora, przod])
                    self.assertLess(blad, .001)
        self.assertIn('v.skalaZuzla = K', Z)
        self.assertIn('speed / SkalaTorowa', V)

    def test_noga_wyprzedza_slizg_i_reaguje_na_przechyl_zamiast_kontry(self):
        self.assertIn('yawVel, rollS, Slizg', V)
        self.assertRegex(R, r'zamiar = Pas\([^;]*-obrot\) \* ruch')
        self.assertRegex(R, r'bok = Mathf.Max\([^;]*-slizg\)[^;]*przechyl\)\) \* ruch')
        self.assertIn('Mathf.Max(zamiar, bok)', R)
        self.assertIn('SzczytLuku(transform.position)', V)
        self.assertIn('Mathf.Abs(v) <= hs', B.split('float SzczytLuku', 1)[1])
        self.assertIn('Mathf.Clamp01(wierzcholek) * bok', R)
        self.assertIn('celL = Vector3.Lerp(celL, slizgacz, faza.stopa)', P)
        self.assertIn('Vector3.Lerp(hak, prawy, prawyDol)', P)
        self.assertNotIn('localScale', P.split('void JazdaZuzlowa', 1)[1].split('void LateUpdate', 1)[0])

    def test_start_i_powrot_nogi_przy_roznych_odswiezaniach(self):
        self.assertIn('Faza.PodTasma', V)
        self.assertIn('Faza.Zielone', V)
        self.assertRegex(P, r'prawyDol = Mathf.Max\(faza.start \* faza.podparcie, faza.cofanie\)')
        self.assertIn('Mathf.Exp(-k * dt)', R)
        w = re.search(r'stopa = Filtr\(stopa, celStopy, celStopy > stopa \? ([.\d]+)f : ([.\d]+)f, dt\)', R)
        self.assertIsNotNone(w)
        wejscie, powrot = map(float, w.groups())
        wyniki = []
        for fps in (30, 60, 120):
            stopa, probki = 0., []
            for cel, k in [(1., wejscie), (0., powrot)]:
                for i in range(fps):
                    stopa += (cel - stopa) * (1. - math.exp(-k / fps))
                    if (i + 1) % (fps // 10) == 0:
                        probki.append(stopa)
            self.assertGreater(probki[1], .90)
            self.assertGreater(probki[10], .20)
            self.assertLess(probki[-1], .01)
            wyniki.append(probki)
        for a, b in zip(wyniki, wyniki[1:]):
            self.assertLess(math.dist(a, b), 1e-6)


if __name__ == '__main__':
    unittest.main()
