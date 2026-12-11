"""R1. Granice etapów muszą przetrwać wznowienie, reklamy marketu muszą przetrwać porządki."""
import gzip
import json
import struct
import unittest
import tempfile
from pathlib import Path

T = Path(__file__).resolve().parent
E = T.parents[1] / 'unity-city/Assets/Editor/Claude'
R = E / 'Region'


class Etapy(unittest.TestCase):
    def test_klucz_stadionu_i_pozycji(self):
        from rejon_buildu import klucz
        with tempfile.TemporaryDirectory() as d:
            root = Path(d)
            gen = root / "unity-tools/claude/osiedle_bdg/gen"
            gen.mkdir(parents=True)
            def key():
                return klucz(root/"unity-city", "miasto", "android", "6000.0.58f2")
            (gen/"osiedle.bin").write_bytes(b"BYD2-A")
            a = key()
            (gen/"osiedle.bin").write_bytes(b"BYD2-B")
            b = key()
            self.assertNotEqual(a, b)
            (gen/"osiedle_punkty.json").write_text('{"zuzel_motory":[]}')
            self.assertNotEqual(b, key())
            (gen/"osiedle_punkty.json").unlink()
            self.assertEqual(b, key())

    def test_granice_i_zapis(self):
        kod = (R/'BraxRegion.cs').read_text(encoding='utf-8')
        granice = [x.strip() for x in kod.splitlines() if x.strip().startswith('Step(') and x.endswith(', true);')]
        oczekiwane = ['BraxRegionVegetation.Apply', 'BraxMiastoDworzec.Apply', 'BraxBydgoszcz.Apply', 'BraxBydgoszcz.Rynek', 'Slim(root)']
        self.assertEqual(len(granice), len(oczekiwane))
        for granica, krok in zip(granice, oczekiwane):
            self.assertIn(krok, granica)
        step = kod[kod.index('static void Step('):]
        self.assertLess(step.index('BraxPostep.Pomin(name)'), step.index('action();'))
        self.assertLess(step.index('action();'), step.index('BraxPostep.PoKroku(name, koniecEtapu)'))
        zapis = (E/'BraxPostep.cs').read_text(encoding='utf-8')
        koniec = zapis[zapis.index('public static void PoKroku'):zapis.index('public static bool Zapisz')]
        self.assertLess(koniec.index('stan.kroki.Add(krok)'), koniec.index('if (Zapisz(powod))'))
        self.assertLess(koniec.index('if (Zapisz(powod))'), koniec.index('Zatrzymano = true'))
        self.assertIn('return mig;', zapis)

    def test_zrodla_byd2_i_ochrona_banerow(self):
        kod = (R/'BraxBydgoszcz.cs').read_text(encoding='utf-8')
        self.assertIn('new BufferedStream(gz,', kod)
        self.assertNotIn('gz.CopyTo(pamiec)', kod)
        for nazwa in ('osiedle', 'rynek'):
            with gzip.open(T/(nazwa+'_bdg')/'gen'/(nazwa+'.bin'),'rb') as f:
                self.assertEqual(f.read(4), b'BYD2')
                m = json.loads(f.read(struct.unpack('<i', f.read(4))[0]))['materialy']
                if nazwa == 'osiedle':
                    for znak in ['baner_f%d' % x for x in range(1,6)] + ['szyld_wieza']:
                        self.assertEqual(m[znak]['nakl'], znak+'.png')
                        self.assertIn('"'+znak+'"', kod)
        sprzatanie = (R/'BraxMiastoBillboardy.cs').read_text(encoding='utf-8')
        self.assertIn('StartsWith("BYDGOSZCZ ", StringComparison.Ordinal)) return false;', sprzatanie)
        self.assertIn('"BYDGOSZCZ osiedle ', kod)
