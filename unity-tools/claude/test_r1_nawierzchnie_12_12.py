"""Korekta R1 na źródłowych materiałach BYD2 i pobieranie wariantów map CC0."""
import gzip
import json
from pathlib import Path
import re
import struct
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import patch

from osiedle_bdg import paleta
import fetch_region as fetch

T = Path(__file__).resolve().parent
ROOT = T.parents[1]
E = ROOT / 'unity-city/Assets/Editor'
R = E / 'Claude/Region'


def tekst(path):
    return path.read_text(encoding="utf-8")


def paleta_bin(nazwa):
    with gzip.open(T / (nazwa + "_bdg") / "gen" / (nazwa + ".bin")) as f:
        assert f.read(4) == b'BYD2'
        return json.loads(f.read(struct.unpack("<I", f.read(4))[0]))["materialy"]


class Materialy(unittest.TestCase):
    def test_zrodlo_osiedla(self):
        kod = tekst(R / 'BraxR1Barwa.cs')
        rgb = {n: [int(x) for x in (r, g, b)] for n, r, g, b in re.findall(
            r'"(\w+)", new Color32\((\d+), (\d+), (\d+), 255\)', kod)}
        sr = {n: list(map(float, (r, g, b))) for n, r, g, b in re.findall(
            r'"(\w+)", new Color\(([.0-9]+)f, ([.0-9]+)f, ([.0-9]+)f\)', kod)}
        m = paleta_bin("osiedle")
        rodziny = {t for skany in paleta.TYNKI_SKANY.values() for t in skany}
        self.assertEqual(rgb, {k: paleta._KOL0[k] for k, d in m.items()
            if d.get("tex") in rodziny and not d.get("nakl") and k in paleta._KOL0 and 1 in d["tint"]})
        self.assertEqual(len(rgb), 95)
        detale = re.findall(r'"(\w+)"', kod.split('HashSet<string> Detale')[1].split('};')[0])
        self.assertTrue(set(['cokol', 'beton_schody', 'beton_balkon', 'st_park_posadzka',
                             'st_kratownica', 'st_wejscie_czerw', 'pcv']).issubset(detale))
        for n in list(rgb) + detale:
            skan = "white_stucco" if n == "st_park_sciana" else m[n]['tex']
            self.assertEqual(sr[skan], list(paleta.SREDNIE[skan]))
            self.assertFalse(m[n].get("nakl") or m[n].get("alfa") or m[n].get("okno"))
            for z, cel in zip(sr[skan], rgb[n] if n in rgb else m[n]["kol"]):
                def linear(x):
                    return x / 12.92 if x <= .04045 else ((x + .055) / 1.055) ** 2.4
                a = linear(z)
                c = min(.94, max(.005, linear(cel / 255)))
                b = a * (1 - c) / ((1 - a) * c)
                def krzywa(x):
                    return x / (x + b * (1 - x))
                self.assertAlmostEqual(krzywa(a), c)
                self.assertTrue(all(krzywa(i / 255) < krzywa((i+1) / 255) for i in range(255)))
                self.assertEqual((krzywa(0), krzywa(1)), (0, 1))
        shader = tekst(ROOT / 'unity-city/Assets/CityRebuild/Shaders/CityStaticPBR.shader')
        self.assertIn('#pragma shader_feature_local _ _BRAX_R1_TYNK', shader)
        self.assertLess(shader.index('tynk / (tynk + _R1Parametr.rgb'), shader.index('albedo *= WorkingColour(tex2D(_BrudTex'))
        self.assertIn('material.EnableKeyword("_BRAX_R1_TYNK")', kod)

    def test_osiedle_i_rynek_osobno_od_placu(self):
        importer = tekst(R / "BraxBydgoszcz.cs")
        drogi = tekst(R / "BraxMiastoDrogi.cs")
        self.assertIn('if (r.name.StartsWith("teren_plac_chroniony", StringComparison.Ordinal)) continue;', drogi)
        self.assertIn('g.StartsWith("teren#", StringComparison.Ordinal)', importer)
        self.assertIn('!g.StartsWith("teren_plac_chroniony")', importer)
        self.assertIn('asfaltSieci || piesze ? "R1/" + mn : mn', importer)
        self.assertIn('n[i].y > .9f', importer)
        for strefa, nazwy in [('rynek', ('kostka','krawoznik','droga_rowerowa')),
                              ('osiedle', ('kostka','kraweznik','asfalt_czerwony'))]:
            m = paleta_bin(strefa)
            for n in nazwy:
                self.assertIn(n, m)
                self.assertIn('mn == "' + n + '"', importer)
        # Oba skany asfaltu mają to samo powtórzenie w metrach. Zmiana skanu
        # nie może zmieniać skali ziarna na połączeniu dzielnic.
        jezdnia = re.findall(r'Skan\("asfalt jezdni", "([^"]+)", ([0-9.]+)f', drogi)
        self.assertEqual([n for n, _ in jezdnia], ["clean_asphalt", "asphalt_track"])
        self.assertEqual({float(m) for _, m in jezdnia}, {3.65})
        self.assertIn("33f / 255f", drogi)
        for p in ('"concrete_pavers", 1.8f', '"concrete_pavement_02", 1.8f', '"concrete_wall_001", 2f'):
            self.assertIn(p, drogi)
        for k in ('_MainTex', '_BumpMap', '_ARM'):
            self.assertIn('m.GetTexture("' + k + '")', drogi)

    def test_jakosc_kopii_android(self):
        kod = tekst(E / 'CityRebuild/Materials/BraxCityMaterials.cs')
        # Biblioteka R1 i równoległa ścieżka CityRebuild muszą obejmować komplet.
        filtr = kod.split('static bool SkanR1(')[1].split('static Texture CityTexture(')[0]
        for plik in ('diffuse.jpg', 'normal.jpg', 'arm.jpg', '_diff_2k.jpg', '_nor_gl_2k.png', '_arm_2k.jpg'):
            self.assertIn('"' + plik + '"', filtr)
        self.assertNotIn('BliskieSkanyR1.Contains', filtr)
        self.assertIn("BliskaKopiaR1(importer.assetPath) ? 100 : 50", kod)
        self.assertIn("BraxCityMaterials.BliskaKopiaR1(path)", tekst(E / 'BraxGymBuild.cs'))
        self.assertIn('target==BuildTarget.Android', tekst(E / 'BraxGymBuild.cs'))

    def test_warianty_koloru_i_niepelne_mapy(self):
        from io import BytesIO
        from PIL import Image
        for nazwa, klucz in [('leather_red_02','coll1'),('leather_red_03','coll2'),('fabric_pattern_05','col_01')]:
            warianty = {k:{'2k':{'jpg':{'url':k}}} for k in (klucz,'nor_gl','arm')}
            mapy = {}
            for i, k in enumerate(warianty):
                buf = BytesIO()
                Image.new('RGB', (2048, 16), (40 + 80*i, 128, 180)).save(buf, 'JPEG')
                mapy[k] = buf.getvalue()
            with TemporaryDirectory() as tmp, patch.object(fetch, 'ROOT', Path(tmp)), patch.object(fetch, 'files', return_value=warianty):
                dst = Path(tmp) / 'textures' / nazwa
                with patch.object(fetch, 'get', side_effect=[b'kolor',b'normalna',OSError('przerwane')]):
                    with self.assertRaises(OSError):
                        fetch.texture(nazwa, {'textures':{}})
                    self.assertFalse((dst / 'diffuse.jpg').exists())
                with patch.object(fetch, 'get', side_effect=mapy.__getitem__):
                    fetch.texture(nazwa, {'textures':{}})
                    for nazwa_pliku, dane in (('diffuse',klucz),('normal','nor_gl'),('arm','arm')):
                        self.assertEqual((dst / (nazwa_pliku+'.jpg')).read_bytes(), mapy[dane])

    def test_przed_pobraniem_trawy(self):
        yaml = tekst(ROOT / '.github/workflows/claude-region-build.yml')
        krok = yaml.split("python3 unity-tools/claude/fetch_region.py")[0].rsplit("python3 -m pip install", 1)[1]
        for lib in ("opencv-python-headless==4.12.0.88", "Pillow==11.3.0", "numpy==2.2.6"):
            self.assertIn(lib, krok)
