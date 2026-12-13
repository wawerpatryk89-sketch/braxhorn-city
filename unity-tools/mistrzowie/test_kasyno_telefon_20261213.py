"""Mobile casino audio integration. Works on the source checkout without a scene."""
from pathlib import Path
import re
import unittest

ASSETS = Path(__file__).resolve().parents[2] / 'unity-city' / 'Assets'
def text(name):
    return (ASSETS/'Mistrzowie'/('BraxChampions'+name+'.cs')).read_text(encoding='utf-8')

class AudioTelefon(unittest.TestCase):
    def test_priorytety_i_glosnosc(self):
        fx = text('KasynoDzwieki')
        pr = [int(re.search(rf'{n} = (\d+)', fx)[1]) for n in ('Akcja', 'Mechanizm', 'Otoczenie')]
        self.assertTrue(0 <= pr[0] < pr[1] < pr[2] < 64)
        self.assertIn('s.isVirtual', fx)
        self.assertIn('if (c && c.SetData(x, 0))', fx)
        self.assertEqual(fx.count('if (!Podepnij(s, p))'), 2)
        self.assertIn('ponow[i] = Time.unscaledTime + 1f', fx)
        self.assertNotRegex(fx, r'AudioListener\.(pause|volume)\s*=(?!=)')
        self.assertGreaterEqual(fx.count('BraxUstawienia.Efekty <= 0f'), 3)
        self.assertLess(fx.index('gracz.transform.position - pos'), fx.index('ucho.position - pos'))

    def test_petle_nie_zostaja_po_wylaczeniu(self):
        for typ, petla in [('Automaty','BebnyMech'), ('Ruletka','Kulka'), ('Lototo','Mieszanie')]:
            fin = text(typ).split('void OnDisable()', 1)[1].split('\n    }', 1)[0]
            self.assertIn('P.' + petla + ', false)', fin)

    def test_poker_i_lototo(self):
        video = text('Automaty').split('bool PokerAkcja', 1)[1].split('bool KenoAkcja', 1)[0]
        for s in ('Karta', 'Przycisk', 'Odkryj', 'Wygrana', 'Przegrana'):
            self.assertIn('Dz.D.'+s, video)
        self.assertIn('og > ok) BraxChampionsKasynoDzwieki.Graj', text('Holdem'))
        show = text('Lototo')
        self.assertIn('widz && (rozruch || miesza)', show)
        self.assertIn('widz && !slyszal', show)
        self.assertIn('if (pokaz && brudna) { Tablicuj(); brudna = false; }', show)
        self.assertIn('t += Time.deltaTime;', show)
        self.assertIn('if (!final && t >= Z.Koniec)', show)

    def test_odsluch_tylko_w_mistrzach(self):
        menu = (ASSETS/'Claude'/'BraxMenuGry.cs').read_text(encoding='utf8')
        t = menu.split('void Test(BraxGymPlayer g)', 1)[1].split('void Miejsca()', 1)[0]
        self.assertIn('g.cityWorld.area == "mistrzowie"',t)
        self.assertLess(t.index('BraxUstawienia.Efekty <= 0f'), t.index('D.Fanfara'))
        self.assertNotRegex(t, r'BraxUstawienia.Efekty\s*=(?!=)')
        lang = (ASSETS/'Claude'/'BraxTeksty.cs').read_text(encoding='utf8')
        for key in ('audio','audioZero','audioBrak','audioProba'):
            self.assertIn('"test.'+key+'"',t)
            self.assertEqual(lang.count('"test.'+key+'"'), 1)

    def test_trzy_rozne_pomieszczenia(self):
        for plik, dzwiek in [('KasynoGwar','Sala'),('Bukmacher','SalonBet'),('Lototo','Kolektura')]:
            src = text(plik)
            self.assertIn('P.' + dzwiek + ', 0f)',src)
            self.assertGreaterEqual(src.count('P.'+dzwiek),2)
        bet = text('Bukmacher')
        self.assertIn('transform.InverseTransformPoint(gracz.transform.position)',bet)
        self.assertIn('stan == 1 && karta != null && ekrany.Length > 0',bet)
        self.assertIn('BraxChampionsGala.Chwila(', bet)
        self.assertIn('faza != teraz',bet)
        for s in ('Gong','Terminal','Typ','DrukBet','Skan'):
            self.assertIn('Dz.D.'+s,bet)
        self.assertLess(bet.index('l.Add(k); Zapisz(l);'),bet.index('Dz.D.DrukBet'))
        self.assertLess(bet.index('Zapisz(zostaja);'),bet.index('Dz.D.Skan'))
        self.assertIn('Dz.P.Trybuny, 0f', bet)
        self.assertIn('D.Wieszak',text('KasynoObsluga'))
        self.assertIn('D.Zetony',text('KasynoObsluga'))
