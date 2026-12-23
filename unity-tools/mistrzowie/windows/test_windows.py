"""Szybkie testy ścieżki Windows (bez Unity i bez sieci): python3 -m unittest unity-tools/mistrzowie/windows/test_windows.py"""
import json
import os
import re
import sys
import tempfile
import unittest
from pathlib import Path
from unittest import mock

TU = Path(__file__).resolve().parent
sys.path.insert(0, str(TU))
SHA = '4fee90ca41adbda6b03b686599ebedae33f25a16'
os.environ.update(MM_ZAPISY=SHA, SOURCE_SHA=SHA, GITHUB_REPOSITORY='a/b', KLUCZ='test', RUNNER_TEMP=tempfile.mkdtemp(), GITHUB_RUN_ID='7', GITHUB_RUN_ATTEMPT='1',
                  GITHUB_OUTPUT=os.path.join(tempfile.mkdtemp(), 'o'), GITHUB_STEP_SUMMARY=os.path.join(tempfile.mkdtemp(), 's'))
import ci_windows as w  # noqa: E402
import pobierz_bat  # noqa: E402

cm = w.cm
JEGO, NASZE = 'mistrzowie-etapy-' + SHA, 'mistrzowie-windows-' + SHA


class GitHub:
    """dwa wydania w pamięci; zapis poza naszym wydaniem = błąd"""
    def __init__(self):
        self.wyd = {JEGO: {}}

    def gh(self, *a):
        if a[:2] == ('release', 'view'):
            if a[2] not in self.wyd:
                raise cm.sp.CalledProcessError(1, a)
            return ''
        if a[:2] == ('release', 'create'):
            self.wyd[a[2]] = {}
            return ''
        if a[:2] == ('release', 'upload'):
            assert a[2] == NASZE, 'zapis do cudzego wydania: ' + a[2]
            self.wyd[a[2]][Path(a[5]).name] = Path(a[5]).read_bytes()
            return ''
        if a[:2] == ('release', 'download'):
            (Path(a[8]) / a[6]).write_bytes(self.wyd[a[2]][a[6]])
            return ''
        if a[0] == 'api':
            t = list(self.wyd)[int(re.search(r'releases/(\d+)/', ' '.join(a))[1]) - 1]
            return '\n'.join(f'{n}\t{len(b)}\tsha256:{cm.hashlib.sha256(b).hexdigest()}' for n, b in self.wyd[t].items())
        raise AssertionError(a)

    def run(self, cmd, **k):
        t = cmd[2].rsplit('/', 1)[1]
        ok = t in self.wyd
        return mock.Mock(returncode=0 if ok else 1, stdout=str(list(self.wyd).index(t) + 1) if ok else '', stderr='' if ok else 'HTTP 404')

    def etap(self, tag, nazwa, pelny):
        c = f'{nazwa}-5-1-0000.enc'
        d = nazwa.encode() * 9
        doc = dict(stage=nazwa, identity=cm.identity(), complete=pelny, run='5-1', parts=[dict(name=c, hash=cm.hashlib.sha256(d).hexdigest(), size=len(d))])
        doc['signature'] = cm.index_mac(doc)
        self.wyd[tag][c] = d
        self.wyd[tag][nazwa + '.json'] = cm.canon(doc)


class Zapisy(unittest.TestCase):
    def setUp(self):
        self.g = GitHub()
        for p in (mock.patch.object(cm, 'gh', self.g.gh), mock.patch.object(w.sp, 'run', self.g.run)):
            p.start()
            self.addCleanup(p.stop)
        os.environ['RUNNER_TEMP'] = tempfile.mkdtemp()
        self.g.etap(JEGO, 'city', False)
        self.g.etap(JEGO, 'city2', False)
        self.g.wyd[JEGO]['mm-phase-x-grass-000000001-1-1-' + 'a' * 64 + '.enc'] = b'1'
        self.g.wyd[JEGO]['data.json'] = b'{}'

    def test_czyta_wykonawce_pisze_do_siebie(self):
        przed = dict(self.g.wyd[JEGO])
        r = w.Zapisy()
        n = r.list()
        self.assertEqual({x for x in n if x.endswith('.json')}, {'city.json', 'city2.json'})       # bez danych APK i bez jego partii trawy
        self.assertEqual(cm.previous('player', n), 'city2')
        doc = cm.read_index(r.download('city2.json'), 'city2')
        r.check(doc['parts'])
        p = Path(os.environ['RUNNER_TEMP']) / 'city3-7-1-0000.enc'
        p.write_bytes(b'nasze')
        r.upload(p)
        self.assertIn(p.name, self.g.wyd[NASZE])
        self.assertEqual(przed, self.g.wyd[JEGO])

    def test_nasz_zapis_ma_pierwszenstwo(self):
        self.g.wyd[NASZE] = {}
        self.g.etap(NASZE, 'city3', True)
        self.g.etap(JEGO, 'city3', False)
        r = w.Zapisy()
        r.list()
        self.assertTrue(cm.read_index(r.download('city3.json'), 'city3')['complete'])

    def test_stan(self):
        w.stan(w.Zapisy())
        self.assertIn('miasto_pelne=false', Path(os.environ['GITHUB_OUTPUT']).read_text())

    def test_zapis_poza_nasze_wydanie_zabroniony(self):
        r = w.Zapisy()
        r.list()
        r.tag = JEGO
        with self.assertRaises(RuntimeError):
            r.upload(Path('x'))


class Galeria(unittest.TestCase):
    """następna aktualizacja: miasto od nowa z nową galerią, w osobnym wydaniu"""
    def test_wariant(self):
        import subprocess
        k = "import ci_windows as w, sys; r = object.__new__(w.Zapisy); import ci_machines as cm; cm.Remote.__init__ = lambda s, **q: setattr(s, 'sha', 'a' * 40); w.Zapisy.__init__(r); print(r.tag); r._wydanie = lambda: None; r._pliki = lambda t: {n + '.json': (1, '-') for n in ('import', 'city', 'world')} if 'etapy' in t else {}; print(sorted(r.list()))"
        for g, tag, jest in (('0', 'mistrzowie-windows-' + 'a' * 40, ['city.json', 'import.json', 'world.json']), ('1', 'mistrzowie-windows-' + 'a' * 40 + '-galeria1', ['import.json'])):
            o = subprocess.run([sys.executable, '-c', k], cwd=Path(__file__).parent, env=dict(os.environ, BRAX_GALERIA=g), capture_output=True, text=True, check=True).stdout.splitlines()
            self.assertEqual(o, [tag, str(jest)])

    def test_pliki_galerii_sa_na_galezi(self):
        import hashlib
        import json
        import subprocess
        repo = Path(__file__).resolve().parents[3]
        s = json.loads((Path(__file__).parent / 'galeria_pliki.json').read_text(encoding='utf-8'))
        for x in s['pliki']:
            b = subprocess.run(['git', 'show', 'HEAD:unity-city/' + x['plik']], cwd=repo, capture_output=True).stdout
            self.assertEqual(hashlib.sha256(b).hexdigest(), x['nowy'], x['plik'])
        for p in ('meble', 'elektronika'):
            subprocess.run(['git', 'cat-file', '-e', f'HEAD:unity-city/Prywatne/braxhorn-windows-{p}-20261223/manifest.json'], cwd=repo, check=True)


class Reszta(unittest.TestCase):
    def test_wszystko_zapisane_w_repozytorium(self):
        """git w okrojonej kopii potrafi po cichu pominąć nowe pliki: wtedy na maszynie budującej brakuje paczki z budynkiem"""
        import subprocess
        repo = Path(__file__).resolve().parents[3]
        def git(*a): return subprocess.run(['git', *a], cwd=repo, check=True, capture_output=True, text=True).stdout.split('\n')
        w_git = set(git('ls-files', 'unity-city/Assets/Windows', 'unity-city/Assets/Editor/Windows', 'unity-city/Prywatne'))
        for p in ('fitness-v5', 'restauracja-marina-v3', 'samolot', 'zycie'):
            k = f'unity-city/Prywatne/braxhorn-windows-{p}-20261222/'
            self.assertIn(k + 'manifest.json', w_git)
            self.assertIn(k + 'part-000.cms', w_git)
        self.assertIn('unity-city/Prywatne/braxhorn-windows-obsada-galerii-20261223/manifest.json', w_git)
        for f in w_git:
            if f.startswith('unity-city/Assets/') and not f.endswith('.meta'):
                self.assertIn(f + '.meta', w_git)
        nowe = git('ls-files', '--others', '--exclude-standard', 'unity-city/Assets/Windows', 'unity-city/Assets/Editor/Windows', 'unity-city/Prywatne')
        self.assertEqual([n for n in nowe if n], [])

    def test_workflow_tylko_reczny_i_osobny(self):
        import yaml
        t = (TU.parents[2] / '.github/workflows/mistrzowie-backup-after14.yml').read_text(encoding='utf-8')
        y = yaml.safe_load(t)
        self.assertEqual(list(y[True]), ['workflow_dispatch'])                      # tylko ręczny
        w = y[True]['workflow_dispatch']['inputs']
        self.assertEqual((list(w), w['calosc']['default']), (['calosc'], False))      # samo uruchomienie = próba, bez miasta i gry
        self.assertEqual(y['jobs']['start']['if'], '${{ inputs.calosc }}')
        for n, j in y['jobs'].items():
            if n not in ('start', 'win-proba'):
                self.assertIn('start', j['needs'], n)
        self.assertEqual(y['concurrency']['group'], 'mistrzowie-windows-nastepna')     # nie czeka na bieżący build Windows
        for zle in ('ci_machines.py save', 'ci_machines.py prepare', 'mistrzowie-etapy', 'publish-base', 'braxhorn.keystore\n'):
            self.assertNotIn(zle, t)

    def test_poprawki_pasuja_do_miasta(self):
        import naloz_windows
        self.assertEqual(naloz_windows.naloz(TU.parents[2] / 'unity-city', zapisz=False), 0)       # pliki wykonawcy na gałęzi są nietknięte

    def test_bat(self):
        b = pobierz_bat.bat([('gra.part00', 5), ('gra.part01', 3)], 'a/b', 'miasto-mistrzow-windows-1')
        self.assertIn('copy /b gra.part00+gra.part01 gra.tar.gz', b)
        self.assertTrue(all(len(x) < 8000 for x in b.split('\r\n')))
        b.encode('ascii')
        for e in re.findall(r'goto (\w+)|call :(\w+)', b):
            self.assertIn('\r\n:' + (e[0] or e[1]) + '\r\n', b)

    def test_paczka_bez_jawnych_modeli(self):
        kat = TU.parents[2] / 'unity-city'
        self.assertFalse((kat / 'Assets/Windows/Modele').exists())
        for m in kat.glob('Prywatne/braxhorn-windows-*/manifest.json'):
            d = json.loads(m.read_text())
            for c in d['parts']:
                self.assertEqual(cm.sha_file(m.parent / c['name']), c['sha256'])


if __name__ == '__main__':
    unittest.main()
