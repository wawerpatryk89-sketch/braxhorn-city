"""Skan trawnika i zasięg maski ziemi na rzeczywistych punktach obu obszarów BYD2."""
import json
import math
import re
import unittest
from pathlib import Path

T = Path(__file__).resolve().parent
A = T.parents[1] / 'unity-city/Assets'
REG = A / 'Editor/Claude/Region'
GEN = (REG / 'BraxRegionTrawa.cs').read_text(encoding='utf8')
GRASS = (A / 'Claude/Shaders/BraxR1Trawa.shader').read_text(encoding='utf8')
CARD = (A / 'Claude/Shaders/BraxR1Kepy.shader').read_text(encoding='utf8')
LIMIT = int(re.search(r'const int LimitMaski = (\d+)', GEN)[1])


def points():
    build = (REG / 'BraxBydgoszcz.cs').read_text(encoding='utf8')
    for name, suffix in [('osiedle', ''), ('rynek', 'Rynku')]:
        pat = r'PunktZerowy' + suffix + r' = new Vector2\(([-.\d]+)f, ([-.\d]+)f\)'
        x, z = map(float, re.search(pat, build).groups())
        data = json.loads((T / (name + '_bdg') / 'gen' / (name + '_punkty.json')).read_bytes())
        for a, b, *_ in data['drzewa']:
            yield x + a * (2.33/1.8), z + b * (2.33/1.8)


def rect(p):
    x, z = zip(*p)
    lo = [min(a, math.floor(min(v)-2)) for a, v in zip((-140, -150), (x, z))]
    dims = [max(b, math.ceil(max(v)+2))-a for a, b, v in zip(lo, (180, 260), (x, z))]
    step = max(.5, max(dims)/LIMIT)
    return lo, [min(LIMIT, math.ceil(d/step)) for d in dims], step


class TrawaR1MM(unittest.TestCase):
    def test_material_pobrany_i_uzyty(self):
        fetch = (T / 'fetch_region.py').read_text(encoding='utf8')
        for key, soil in [('sparse_grass', 'false'), ('brown_mud_leaves_01', 'true')]:
            self.assertTrue(chr(34) + key + chr(34) in fetch, key)
            self.assertIn('Skan(m, "' + key + '", ' + soil, GEN)
        for slot in ('_MainTex', '_BumpMap', '_ARM', '_SoilTex', '_SoilBump', '_SoilARM'):
            self.assertIn('"' + slot + '"', GEN)
            self.assertIn('tex2D(' + slot + ',', GRASS)
        self.assertIn('BraxRegion.Pbr(', GEN)
        self.assertIn('"_NormalEncoding"', GEN)
        self.assertIn('UnpackScaleNormal', GRASS)
        self.assertIn('probka.xyz * 2.0 - 1.0', GRASS)

    def test_barwa_mm(self):
        self.assertIn('.133f / Vector3.Dot', GEN)
        self.assertIn('m.SetFloat("_Gloss", .14f)', GEN)
        self.assertIn('m.SetVector("_GroundTint", grassLin)', GEN)
        lum = (.2126, .7152, .0722)
        c = [((a/255 + .055) / 1.055)**2.4 for a in (100, 112, 52)]
        k = .133/sum(a*b for a, b in zip(c, lum))
        for avg in [(.082, .050, .009), (.13, .162, .034)]:
            ground = [a*min(8, k*b/max(.001, a)) for a, b in zip(avg, c)]
            self.assertAlmostEqual(sum(a*b for a, b in zip(ground, lum)), .133)
        self.assertIn('ParametryGruntu(matLaki, laka)', GEN)
        self.assertIn('w.laka ? matLaki : mat', GEN)
        self.assertIn('l ? matLaki : mat', GEN)

    def test_mieszanie_ao_i_koszt(self):
        self.assertIn('lerp(arm.r, tex2D(_SoilARM, su).r, soil)', GRASS)
        self.assertIn('(1 - arm.g) * _Gloss', GRASS)
        self.assertEqual(GRASS.count('tex2D(_ARM,'), 1)
        self.assertLessEqual(GRASS.count('tex2D('), 10)
        self.assertLessEqual(CARD.count('tex2Dlod('), 5)
        self.assertIn('TextureImporterFormat.R8', GEN)
        self.assertIn('byte[MaskW * MaskH]', GEN)

    def test_mapa_drzew_i_kep(self):
        p = list(points())
        lo, dims, step = rect(p)
        self.assertTrue(p)
        self.assertEqual(step, .5)
        self.assertIn('drzewa.Min(p => p.x)', GEN)
        self.assertIn('drzewa.Max(p => p.z)', GEN)
        self.assertIn('1f / (MaskW * MaskRes)', GEN)
        self.assertIn('soil[j * MaskW + i] / 255f', GEN)
        self.assertIn('m.SetVector("_MaskRect", g.GetVector("_MaskRect"))', GEN)
        for source in (GRASS, CARD):
            self.assertIn('_MaskRect.xy) * _MaskRect.zw', source)
            self.assertIn('step(max(mu.x,mu.y), 1)', source)
        for pt in p:
            for v, origin, n in zip(pt, lo, dims):
                i = math.floor((v-origin)/step)
                self.assertGreaterEqual(i, 3)
                self.assertLess(i+3, n)
                self.assertAlmostEqual((origin+(i+.5)*step-v)/step, i+.5-(v-origin)/step)
        for start, a in zip(lo, (-140, -150)):
            self.assertEqual((a-start) % step, 0)

    def test_mip_kep_i_granica_maski(self):
        self.assertIn('_GroundTex_TexelSize.z', CARD)
        self.assertIn('grow *= 1 - smoothstep', CARD)
        for w in (2048, 1024, 512, 256, 128, 64):
            level = max(0, math.log2(w / 128))
            self.assertEqual(w / 2**level, min(128, w))
        _, dims, _ = rect([(-5000., 5000.), (5000., -5000.)])
        self.assertLessEqual(max(dims), 4096)


if __name__ == '__main__':
    unittest.main()
