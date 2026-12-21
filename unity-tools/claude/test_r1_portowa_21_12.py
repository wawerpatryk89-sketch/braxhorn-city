"""Wiązanie generatora z grą. Próby zdarzeń i pamięci w r1_20261221/TestWidoku.cs."""
import unittest
from pathlib import Path

A = Path(__file__).resolve().parents[2] / 'unity-city/Assets'
def kod(p):
    return (A / (p + '.cs')).read_text(encoding='utf-8')


class WidokPortowej(unittest.TestCase):
    def test_kopia_przed_wydzieleniem(self):
        gen = kod('Editor/Claude/BraxClaudeObszary')
        kod_zew = gen[gen.index('bool zewnetrzeR1'):gen.index('world.doors =')]
        self.assertIn('!wnetrze', kod_zew)
        self.assertIn('PoprawnaKopia(kopia, nazwaSceny)', kod_zew)
        self.assertIn('return null;', kod_zew.split('if (!kopia && zewnetrzeR1)')[1])
        self.assertLess(gen.index('world.doors ='), gen.index('SceneManager.MoveGameObjectToScene(w.gameObject, part)'))

    def test_budzet_i_kontrola_zapisanego_swiata(self):
        tlo = kod('Editor/Claude/BraxClaudeZDaleka')
        for s in ['m.GetIndexCount(i) < 3', 'm.vertexCount < 3', 'zd.scena != scena',
                  'm.subMeshCount == 0', 'mat.Length != m.subMeshCount', 'r.forceRenderingOff',
                  'IProcessSceneWithReport', 'kopie[o.scena]', 'zestaw.Count() != 1', 'o.wnetrze',
                  'wybrane.Sum(k => (long)k.tris) > maxTris', 'pokrycie.Contains(k)']:
            self.assertIn(s, tlo)

    def test_detal_i_jeden_uklad_znaku(self):
        znaki = kod('Editor/Claude/Region/BraxZnakiPL').split('g.transform.position = stopa;')[-1]
        self.assertNotIn('TransformPoint', znaki)
        for s in ['sl.Cyl(Vector3.zero, Vector3.up', 'slupek.transform.localPosition = Vector3.zero',
                  'obejmy.transform.localPosition = Vector3.zero', 'BraxR1Wydajnosc.WarstwaMale']:
            self.assertIn(s, znaki)
        self.assertIn('t.Find("Znak: kolizja słupka")', kod('Editor/Claude/BraxClaudeObszary'))
        self.assertIn('FrontPortowej(r)', kod('Editor/Claude/Region/BraxR1WarstwyDrobne'))
        self.assertIn('FrontPortowej(r)', kod('Editor/Claude/BraxClaudeZDaleka'))

    def test_grafika_kamery_i_start(self):
        self.assertIn('if (!BraxGrafika.StartR1)', kod('BraxGymPlayer'))
        self.assertIn('QualitySettings.shadows != ShadowQuality.Disable', kod('Claude/Runtime/BraxClaudeKamera'))
        self.assertIn('kameraZWarstwami != kamera', kod('Claude/Runtime/BraxR1Wydajnosc'))
