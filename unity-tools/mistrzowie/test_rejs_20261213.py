"""Regresja W01/W02. Wymiary pokładu i relingów pochodzą z dwóch GLB właściciela."""
import math
from pathlib import Path
import re
import unittest

A = Path(__file__).resolve().parents[2] / "unity-city/Assets"
R = A / "Mistrzowie"
E = A / "Editor/Mistrzowie"
def source(p):
    return p.read_text(encoding="utf8")

T = source(E / "BraxChampionsHarbourTrap.cs")
H = source(E / "BraxChampionsHarbourWycieczkowce02.cs")
S = source(R / "BraxRejsStatku.cs")
P = source(R / "BraxTrapStatku.cs")
B = source(E / "BraxChampionsBuild.cs")

def nums(text, prefix):
    line = next(l for l in text.splitlines() if prefix in l)
    return list(map(float, re.findall(r"([0-9.]+)f\b", line.split(prefix)[-1])))


class Rejs(unittest.TestCase):
    def test_schody_na_kei_i_zawias(self):
        self.assertIn('dock.SetParent(root.parent,false)', T)
        self.assertIn('rejs.trap.SetParent(pivot,false)', T)
        self.assertIn('bramkaBurty=BramkaTrapu(root,', T)
        self.assertIn('bramkaKei=BramkaTrapu(dock,', T)
        turn = nums(T,'turn=')[0]
        limit = nums(T,'Mathf.CeilToInt(rise/')[0]
        tread = nums(T,'run=steps*')[0]
        for h, count, wharf, half, deck, stern, side, entry in zip(
                nums(H,'float yTrap='), (43,22), (16.50,11.118), (1.04,1.04),
                nums(T,'float xDeck='), (-171.65,-170.40), (13.837,9.666), (-187.712,-179.763)):
            rise = h - (.16+2+.015)
            self.assertEqual(math.ceil(rise/limit), count)
            self.assertLess(math.degrees(math.atan2(rise, count*tread)), 30)
            self.assertAlmostEqual(stern-turn-count*tread-.22-1, entry, places=3)
            self.assertGreater(side-deck, .4)
            length = wharf+2.35-half-deck
            self.assertGreater(length, 2)
            self.assertGreater(wharf+2.35-half-length*math.cos(math.radians(87))-side, 1.45)

    def test_koncowki_poreczy_oba_modele(self):
        self.assertIn('foreach(float burta in new[]{-1f,1f})',T)
        self.assertIn('foreach(float kier in new[]{-1f,1f})',T)
        for z, x, (a,b,c,d) in zip(nums(T,'float koniec=div?'),nums(T,'float skraj=div?'),(
                (2.234,2.277,13.394,13.508),(2.497,2.538,13.766,13.880),
                (1.709,1.766,9.421,9.501),(1.498,1.555,9.571,9.651))):
            self.assertTrue(a-.01 <= z <= b+.01 and c <= x <= d)
        self.assertIn('coll.sharedMesh=dst', T)
        self.assertIn('n.Contains("grand_promenade") && n.Contains("railings")', H)

    def test_tor_plynie_na_poludnie(self):
        self.assertIn('port+transform.forward*(odleglosc*metrow)', S)
        self.assertIn('pasazer.transform.position=p;', S)
        self.assertIn('g.body.Move(Vector3.down*(.30f*metrow))',S)
        length = nums(S, 'float dystans =')[0]
        self.assertEqual(length,340)
        self.assertGreater(1136.500-15.514-(1083.882+10.530),26)
        for x, z in ((1156.134,-171.65),(1069.232,-170.40)):
            self.assertLess(z-length,-500)
            self.assertTrue(852+8<x<1200-8)

    def test_powrot_takze_z_przerwanego_rejsu(self):
        self.assertIn('odcinek=start?dystans:odleglosc', S)
        self.assertIn('Mathf.SmoothStep(0f,odcinek,next/duration)', S)
        self.assertIn('float cel=odplywa?d:odcinek-d', S)
        self.assertIn('if(postoj<2f) return;', S)
        self.assertIn('stan=Stan.Kotwica; pasazer=null;', S)
        for remaining in (0.01,18.6,137.3,340):
            duration = max(.1,1.5*remaining/11)
            last = remaining
            for i in range(math.ceil(duration*30)+1):
                t = min(1,i/30/duration)
                now = remaining*(1-t*t*(3-2*t))
                self.assertTrue(0 <= last-now <= 11/30+.00001)
                last = now
            self.assertEqual(last,0)

    def test_przywolanie_tylko_z_kei(self):
        self.assertIn('statek.wejdz == this && statek.NaKotwicy',P)
        self.assertIn('return statek.Przywolaj(this)',P)
        self.assertIn('!NaKotwicy || punkt!=wejdz || !punkt || BraxLinaStatku.Zajeta',S)
        self.assertIn('if(!g && start) return false',S)
        self.assertIn('if(!TorWolny(odleglosc,start?dystans:0f))',S)
        self.assertIn('if(podnos) stan=Stan.Odplywa',S)
        self.assertIn('stan=Stan.Port; bramkaKei.SetActive(false); bramkaBurty.SetActive(false)',S)

    def test_plan_i_zapis_swiata(self):
        names = set(re.findall(r'"(rejs\.[a-z]+)"',T+S+P))
        pl = source(A / 'Claude/BraxTeksty.cs')
        for key in names:
            self.assertEqual(pl.count('"'+key+'"'),1,key)
        self.assertIn('SprawdzPortITor(gotowa);',B)
        self.assertIn('BraxChampionsHarbour.SprawdzStatki(scene);', B)
        self.assertIn('SprawdzPrzeniesienie(SceneManager.GetActiveScene());',B)
        for expr in ('div?6:7','div?2:3','div?128:60','klub.plytki.Length!=36',
                     '!s.GetComponentInChildren<BraxLinaStatku>(true)'):
            self.assertIn(expr,T)
