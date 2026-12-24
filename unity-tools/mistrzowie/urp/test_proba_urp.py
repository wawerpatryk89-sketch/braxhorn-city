#!/usr/bin/env python3
"""Sprawdzenie próby URP bez Unity i bez sieci: python3 test_proba_urp.py"""
import hashlib
import json
import os
import re
import stat
import subprocess as sp
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

import zloz

TU = Path(__file__).resolve().parent
KORZEN = TU.parents[2]
WF = KORZEN / '.github/workflows/mm-urp-galeria.yml'


def guid(p):
    return re.search(r'^guid: ([0-9a-f]{32})', p.read_text(encoding='utf-8'), re.M)[1]


class Pliki(unittest.TestCase):
    def test_te_same_guid_shaderow_w_miescie_i_w_probie(self):
        gra = KORZEN / 'unity-city'
        for w in ('Assets/Mistrzowie/BraxChampionsPBR.shader', 'Assets/CityRebuild/Shaders/CityStaticPBR.shader'):
            self.assertEqual(guid(TU / 'projekt' / (w + '.meta')), guid(gra / (w + '.meta')), w)
        for n in ('Cialo', 'Wlosy', 'Rogowka'):
            w = f'Assets/Proba/Obsada/{n}.shader'
            self.assertEqual(guid(TU / 'projekt' / (w + '.meta')), guid(TU / 'miasto' / (w + '.meta')), w)
            naz = [re.search(r'Shader "([^"]+)"', (TU / k / w).read_text(encoding='utf-8'))[1] for k in ('projekt', 'miasto')]
            self.assertEqual(naz[0], naz[1])

    def test_wlasciwosci_shadera_urp_maja_wszystko_z_oryginalu(self):
        def wl(p):
            t = p.read_text(encoding='utf-8')
            return set(re.findall(r'^\s*(?:\[[^\]]*\]\s*)*(_\w+)\s*\(\s*"', t[:t.index('SubShader')], re.M))
        w = 'Assets/Mistrzowie/BraxChampionsPBR.shader'
        self.assertEqual(wl(KORZEN / 'unity-city' / w) - wl(TU / 'projekt' / w), set())

    def test_nowy_kod_nie_ma_wlasnego_sterowania(self):
        for p in (TU / 'projekt').rglob('*.cs'):
            self.assertNotRegex(p.read_text(encoding='utf-8'), r'Input\.|CharacterController|OnGUI', p.name)
        b = (TU / 'miasto/Assets/Editor/ProbaURP/BraxProbaGaleria.cs').read_text(encoding='utf-8')
        for s in ('AddComponent<BraxGymPlayer>', 'AddComponent<BraxCityWorld>', 'AddComponent<BraxClaudeKamera>', 'BraxChampionsBrax.Create'):
            self.assertIn(s, b)

    def test_osobna_aplikacja(self):
        b = (TU / 'projekt/Assets/Proba/Editor/BraxUrpBuild.cs').read_text(encoding='utf-8')
        self.assertIn('"com.braxhorn.galeriaurp"', b)
        self.assertNotIn('"com.braxhorn.mistrzowie"', b)

    def test_manifest(self):
        gra = json.loads((KORZEN / 'unity-city/Packages/manifest.json').read_text())['dependencies']
        m = json.loads((TU / 'projekt/Packages/manifest.json').read_text())['dependencies']
        self.assertEqual({k: v for k, v in m.items() if k in gra}, gra)
        self.assertEqual(set(m) - set(gra), {'com.unity.render-pipelines.universal'})
        self.assertEqual((TU / 'projekt/ProjectSettings/ProjectVersion.txt').read_text().split()[1], '6000.0.85f2')


class Skladanie(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.TemporaryDirectory()
        self.t = Path(self.d.name)
        self.stare = dict(os.environ)

    def tearDown(self):
        os.environ.clear()
        os.environ.update(self.stare)
        self.d.cleanup()

    def pisz(self, p, t='x'):
        p = self.t / p
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(t, encoding='utf-8')
        return p

    def test_galeria_tylko_na_te_sama_gre(self):
        self.pisz('m/mistrzowie.source-commit', 'abc\n')
        self.pisz('m/Assets/A.cs', 'stary')
        self.pisz('g/unity-city/Assets/A.cs', 'nowy')
        S = {'gra': 'abc', 'pliki': [{'plik': 'Assets/A.cs', 'stary': zloz.sha(b'stary'), 'nowy': zloz.sha(b'nowy')}]}
        zloz.naloz_galerie(self.t / 'g', self.t / 'm', S)
        self.assertEqual((self.t / 'm/Assets/A.cs').read_text(), 'nowy')
        self.pisz('m/Assets/A.cs', 'inny')
        with self.assertRaises(SystemExit):
            zloz.naloz_galerie(self.t / 'g', self.t / 'm', S)
        with self.assertRaises(SystemExit):
            zloz.naloz_galerie(self.t / 'g', self.t / 'm', dict(S, gra='x'))

    def test_obsada_tylko_potrzebne_pliki(self):
        o = 'p/' + zloz.OBSADA_SKAD
        for k in ('adam', 'lena'):
            self.pisz(o + k + '.brl')
            self.pisz(o + k + '.json', json.dumps({'materialy': [{'tex': k + '_kolor.jpg', 'norm': '', 'polysk': 'wspolny.png'}]}))
            self.pisz(o + 'tex/' + k + '_kolor.jpg')
        self.pisz(o + 'tex/wspolny.png')
        self.pisz(o + 'obsada.json', '{}')
        self.pisz(o + 'Resources/ZycieMM/ruchy2.bytes')
        self.pisz(o + 'Resources/ZycieMM/Glosy/a.ogg')
        zloz.wstaw_obsade(self.t / 'p', self.t / 'm', ['adam'])
        self.assertEqual({p.relative_to(self.t / 'm' / zloz.OBSADA_DOKAD).as_posix() for p in (self.t / 'm').rglob('*') if p.is_file()},
                         {'adam.brl', 'adam.json', 'obsada.json', 'tex/adam_kolor.jpg', 'tex/wspolny.png', 'Resources/ZycieMM/ruchy2.bytes'})

    def maly(self):
        g = ['BraxGymPlayer.cs', 'Claude/BraxTouchControls.cs', 'City/BraxCityWorld.cs'] + [f'S/K{i}.cs' for i in range(310)]
        for w in g:
            self.pisz('m/Assets/' + w)
            self.pisz('m/Assets/' + w + '.meta')
        self.pisz('m/' + zloz.GRAFIKA, (KORZEN / 'unity-city' / zloz.GRAFIKA).read_text(encoding='utf-8'))
        self.pisz('m/' + zloz.GRAFIKA + '.meta')
        self.pisz('m/Assets/Editor/Nie.cs')
        lista = ['Assets/Proba/Zlozone/Galeria.unity'] + [f'Assets/T/{i}.png' for i in range(60)]
        for w in lista:
            self.pisz('m/' + w)
            self.pisz('m/' + w + '.meta')
        self.pisz('m/proba-pliki.txt', '\n'.join(lista))
        zloz.zbierz(self.t / 'u', self.t / 'm')
        return self.t / 'u'

    def test_zbieranie_i_grafika(self):
        u = self.maly()
        self.assertFalse((u / 'Assets/Editor').exists())
        self.assertTrue((u / 'Assets/BraxGymPlayer.cs.meta').is_file())
        zloz.uzupelnij(u)
        t = (u / zloz.GRAFIKA).read_text(encoding='utf-8')
        self.assertIn('GaleriaSwiatlo.Ustawienia((int)Aktualny); return;', t)
        self.assertNotIn('Application.identifier ==', t)
        self.assertTrue((u / 'Assets/Proba/Editor/BraxUrpBuild.cs').is_file())

    def test_brak_meta_zatrzymuje(self):
        self.maly()
        (self.t / 'm/Assets/T/3.png.meta').unlink()
        with self.assertRaises(SystemExit):
            zloz.zbierz(self.t / 'u2', self.t / 'm')

    def test_zapis_w_obie_strony(self):
        u = self.maly()
        gh = self.pisz('bin/gh', '''#!/bin/bash
R="$ZAPIS"; mkdir -p "$R"
case "$2" in
 view) test -f "$R/.jest";;
 create) touch "$R/.jest";;
 upload) cp "${@: -1}" "$R/";;
 download) while [ $# -gt 0 ]; do case "$1" in -p) p="$2";; -D) d="$2";; esac; shift; done; cp "$R"/$p "$d/";;
esac
''')
        gh.chmod(gh.stat().st_mode | stat.S_IEXEC)
        os.environ.update(PATH=str(gh.parent) + ':' + os.environ['PATH'], ZAPIS=str(self.t / 'wydanie'), RUNNER_TEMP=str(self.t), GITHUB_REPOSITORY='a/b', KLUCZ='tajne-do-testu')
        zloz.zapisz(u)
        nazwy = sorted(p.name for p in (self.t / 'wydanie').iterdir() if p.name != '.jest')
        self.assertEqual(nazwy, [f'maly-{zloz.klucz()}.enc.000', f'maly-{zloz.klucz()}.json'])
        self.assertNotIn(b'BraxGymPlayer', (self.t / 'wydanie' / nazwy[0]).read_bytes())
        zloz.pobierz(self.t / 'w')
        a, b = ({p.relative_to(k).as_posix(): p.read_bytes() for p in k.rglob('*') if p.is_file()} for k in (u, self.t / 'w'))
        self.assertEqual(a, b)
        c = self.t / 'wydanie' / nazwy[0]
        c.write_bytes(c.read_bytes()[:-1] + b'?')
        with self.assertRaises(SystemExit):
            zloz.pobierz(self.t / 'w2')


class Workflow(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        import yaml
        cls.tekst = WF.read_text(encoding='utf-8')
        cls.w = yaml.safe_load(cls.tekst)

    def test_kino_ma_filmy_reklamy_i_plakaty(self):
        sys.path.insert(0, str(zloz.NARZEDZIA))
        import install_owner_media as media
        with tempfile.TemporaryDirectory() as t, mock.patch.object(media, 'FILMS', dict(media.FILMS)), mock.patch.object(media, 'ADS', dict(media.ADS)):
            t = Path(t)

            def otworz(nazwa, tmp):
                for k, w in ((media.FILMS, ''), (media.ADS, 'kino/')):
                    for n in k:
                        f = t / nazwa / w / n
                        f.parent.mkdir(parents=True, exist_ok=True)
                        f.write_bytes(n.encode())
                        k[n] = zloz.sha(n.encode())
                return t / nazwa
            with mock.patch.object(media, 'open_pack', otworz):
                zloz.kino(t / 'maly', KORZEN / 'unity-city')
            pliki = {p.name for p in (t / 'maly' / zloz.KINO).iterdir()}
            self.assertLessEqual({'repertuar.json', 'bezprawie.mp4', 'bez_granic_1.mp4', 'reklama_03.mp4', 'bezprawie_plakat.jpg'}, pliki)
            with mock.patch.object(media, 'open_pack', lambda *a: None), self.assertRaises(SystemExit):
                zloz.kino(t / 'drugi', KORZEN / 'unity-city')

    def test_rusza_tylko_od_pliku_START(self):
        on = self.w.get('on', self.w.get(True))
        self.assertEqual(on, {'push': {'branches': ['claude/mm-urp-galeria'], 'paths': ['unity-tools/mistrzowie/urp/START.txt']}})

    def test_zdjecia_nie_buduja_apk(self):
        import yaml
        t = (KORZEN / '.github/workflows/mm-urp-zdjecia.yml').read_text(encoding='utf-8')
        w = yaml.safe_load(t)
        self.assertEqual(w.get('on', w.get(True)), {'push': {'branches': ['claude/mm-urp-galeria'], 'paths': ['unity-tools/mistrzowie/urp/ZDJECIA.txt']}})
        self.assertNotRegex(t, r'targetPlatform: Android|BraxUrpBuild\.Zbuduj|KEYSTORE_B64|zloz\.py (zapisz|odtworz)')
        self.assertIn('BraxUrpBuild.Zdjecia', t)

    def test_nie_rusza_zapisow_miasta(self):
        self.assertNotRegex(self.tekst, r'ci_machines\.py (save|prepare)|mistrzowie-etapy')
        self.assertIn('4fee90ca41adbda6b03b686599ebedae33f25a16', self.tekst)

    def test_pobierane_pliki_galerii(self):
        z = self.w['jobs']['galeria']['steps']
        s = next(k for k in z if (k.get('with') or {}).get('path') == 'galeria')['with']
        spis = json.loads(zloz.SPIS.read_text(encoding='utf-8'))
        self.assertEqual(s['ref'], spis['galeria'])
        wz = [l.strip() for l in s['sparse-checkout'].splitlines() if l.strip()]
        for x in spis['pliki']:
            p = '/unity-city/' + x['plik']
            self.assertTrue(any(re.fullmatch(re.escape(q).replace(r'\*', '[^/]*') + ('.*' if q.endswith('/') else ''), p) for q in wz), p)
        s = next(k for k in z if (k.get('with') or {}).get('path') == 'paczki')['with']['sparse-checkout']
        for n in [*zloz.PACZKI, zloz.OBSADA]:
            self.assertIn(n, s)


if __name__ == '__main__':
    unittest.main()
