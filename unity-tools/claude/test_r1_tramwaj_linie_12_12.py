"""Spójność oznaczeń pokazywanych pasażerom dwóch pętli R1."""
import json
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / 'unity-city/Assets'


class TramwajLinie(unittest.TestCase):
    def test_oznaczenie_podczas_postoju_i_jazdy(self):
        runtime = (ASSETS / 'Claude/Runtime/BraxTramT1.cs').read_text(encoding='utf-8')
        edytor = ASSETS / 'Editor/Claude/Region'
        t1 = (edytor / 'BraxRegionMiastoBDzielnice.cs').read_text(encoding='utf-8')
        t2 = (edytor / 'BraxRynekTramwajT2.cs').read_text(encoding='utf-8')
        nazwy = json.loads((ROOT / 'unity-tools/claude/rynek_bdg/gen/rynek_tramwaj_t2.json').read_text(encoding='utf-8'))['nazwy']
        self.assertTrue(nazwy)
        self.assertTrue(all(n.startswith('T2 · ') for n in nazwy))
        self.assertIn('svc.przystankiNazwy = nazwy.ToArray()', t2)
        self.assertRegex(t1, r'\("T1 · TRAMWAJOWA ZACHÓD", new Vector3')
        self.assertIn('przystankiNazwy[0].StartsWith("T2 · ", StringComparison.Ordinal)', runtime)
        kontekst = runtime.split('public string Kontekst(Vector3 g)')[1].split('public bool Wykonaj')[0]
        for formatka in ('WSIĄDŹ · TRAMWAJ {}', 'TRAMWAJ {} · NASTĘPNY: '):
            wariant = 'LiniaT2 ? "' + formatka.format('T2') + '" : "' + formatka.format('T1') + '"'
            self.assertIn(wariant, kontekst)
        self.assertIn('Nazwa(NastepnyPrzystanek())', kontekst)
        self.assertIn('Nazwa(celPrzystanek)', kontekst)


if __name__ == '__main__':
    unittest.main()
