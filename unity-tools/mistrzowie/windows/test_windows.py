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
        for f in w_git:
            if f.startswith('unity-city/Assets/') and not f.endswith('.meta'):
                self.assertIn(f + '.meta', w_git)
        nowe = git('ls-files', '--others', '--exclude-standard', 'unity-city/Assets/Windows', 'unity-city/Assets/Editor/Windows', 'unity-city/Prywatne')
        self.assertEqual([n for n in nowe if n], [])

    def test_workflow_tylko_reczny_i_osobny(self):
        import yaml
        t = (TU.parents[2] / '.github/workflows/mistrzowie-backup-after14.yml').read_text(encoding='utf-8')
        y = yaml.safe_load(t)
        self.assertEqual(y[True], {'workflow_dispatch': {}})
        self.assertEqual(y['concurrency']['group'], 'mistrzowie-windows')
        for zle in ('ci_machines.py save', 'ci_machines.py prepare', 'mistrzowie-etapy', 'publish-base', 'braxhorn.keystore\n'):
            self.assertNotIn(zle, t)

    def test_pamiec_pakowania(self):
        """przebieg 10: twardy limit mniejszy niż pamięć maszyny (12 GB) zabił Unity, exit 137; przebieg 9: bez limitu maszyna zamilkła"""
        import yaml
        kroki = yaml.safe_load((TU.parents[2] / '.github/workflows/mistrzowie-backup-after14.yml').read_text(encoding='utf-8'))['jobs']['win-gra']['steps']
        nr = {k.get('id') or k.get('name'): i for i, k in enumerate(kroki)}
        u = kroki[nr['unity_build']]['with']
        self.assertGreaterEqual(int(u['dockerMemoryLimit'].removesuffix('g')), 22)
        self.assertEqual(u['dockerCpuLimit'], '3')
        self.assertIn('-nographics', u['customParameters'].split())      # przebieg 11: udawana karta graficzna trzymała obrazy miasta w zwykłej pamięci, 28 GB
        self.assertIn('memory.high', kroki[nr['Dziennik poza maszyną']]['run'])
        self.assertIn('swapon', kroki[nr['Dziennik poza maszyną']]['run'])      # przebieg 11: wymiana pełna po 5 minutach, Unity stało 3 godziny
        self.assertLess(nr['Dziennik poza maszyną'], nr['unity_build'])
        self.assertEqual(nr['Koniec dziennika: dlaczego Unity skończyło'], nr['unity_build'] + 1)
        b = (TU.parents[2] / 'unity-city/Assets/Editor/Windows/BraxWindowsBuild.cs').read_text(encoding='utf-8')
        self.assertLess(b.index('EditorUtility.UnloadUnusedAssetsImmediate();'), b.index('BuildPipeline.BuildPlayer('))

    def test_podzial_danych(self):
        """przebieg 14: dane miasta przekroczyły 4 GB w jednym pliku; magazyny stoją przed miastem, a gra szuka miasta z nazwy"""
        b = (TU.parents[2] / 'unity-city/Assets/Editor/Windows/BraxWindowsBuild.cs').read_text(encoding='utf-8')
        self.assertIn('new[] { startPath }.Concat(magazyny).Concat(swiat)', b)
        self.assertLess(b.index('BraxWindowsPodzial.Magazyny('), b.index('Miejsce(); const'))
        self.assertLess(b.index('BuildPipeline.BuildPlayer('), b.index('BraxWindowsPodzial.Sprawdz('))
        import naloz_windows as nw
        self.assertIn('"Mistrzowie_Explore"', [p[2] for p in nw.POPRAWKI if p[0] == 'Assets/Updates/BraxContent.cs'])

    def test_skrypty_w_scenie_maja_swoj_plik(self):
        """przebieg 14: Unity zgubiło BraxZycieHud i BraxProgramMM, bo klasa zapisana w scenie musi leżeć w pliku o swojej nazwie"""
        import re
        a = TU.parents[2] / 'unity-city/Assets'
        gdzie = {}
        for f in (a / 'Windows').rglob('*.cs'):
            for k in re.findall(r'\bclass\s+(\w+)\s*:\s*MonoBehaviour', f.read_text(encoding='utf-8')):
                gdzie[k] = f.stem
        for f in (a / 'Editor/Windows').glob('*.cs'):
            t = f.read_text(encoding='utf-8')
            for k in set(re.findall(r'AddComponent<(\w+)>', t)) | set(re.findall(r'typeof\((\w+)\)', t)):
                if k in gdzie:
                    self.assertEqual(gdzie[k], k, f.name)

    def test_dziennik_bez_danych_wlasciciela(self):
        """dziennik jest publiczny: wiersze konta i licencji Unity nie mogą się w nim znaleźć"""
        import subprocess, zrob_workflow as zw  # noqa: E401
        wzor = [l for l in zw.DZIENNIK_KONIEC.splitlines() if l.startswith('sed -i -E')][0]
        with tempfile.TemporaryDirectory() as t:
            f = Path(t) / 'd.txt'
            f.write_text('User ktos@poczta.pl logged in\n[Licensing::Client] serial number : "F4-1"\nBRAX_RUCHY 79\nkontakt ktos@poczta.pl\n')
            subprocess.run(['bash', '-c', wzor], env={'f': str(f), 'PATH': '/usr/bin:/bin', 'LANG': 'C.UTF-8'}, check=True)
            self.assertEqual(f.read_text(), 'BRAX_RUCHY 79\nkontakt (usunięte)\n')

    def test_postacie_wlasciciela(self):
        """24.12.2026: „wziął same postacie bez animacji, to był błąd”: 79 postaci gra ruchy z własnych plików"""
        import postacie_wlasciciela as pw
        d = json.loads(pw.LISTA.read_text(encoding='utf-8'))
        self.assertEqual(len(d['postacie']), 79)
        self.assertEqual({p['paczka'] for p in d['postacie'].values()}, {p['nazwa'] for p in d['paczki']})
        modele = json.loads((TU.parents[2] / 'unity-city/Prywatne/braxhorn-windows-zycie-20261222/manifest.json').read_text())['files']
        for i in d['postacie']:
            self.assertIn(f'Assets/Windows/Modele/Zycie/Postacie/{i}.fbx', modele)
        import yaml
        kroki = [k.get('id') or k.get('name') for k in yaml.safe_load((TU.parents[2] / '.github/workflows/mistrzowie-backup-after14.yml').read_text(encoding='utf-8'))['jobs']['win-miasto']['steps']]
        self.assertLess(kroki.index('Nałóż sterowanie PC i własne pliki na odtworzone miasto'), kroki.index('Pobierz postacie właściciela'))
        self.assertLess(kroki.index('Pobierz postacie właściciela'), kroki.index('unity_build'))
        self.assertLess(kroki.index('Dziennik poza maszyną'), kroki.index('unity_build'))
        # przebieg 13: 79 oryginałów wczytanych naraz przy otwartym mieście zabiło Unity; leżą więc obok Assets i wchodzą po jednym, zanim miasto się otworzy
        self.assertFalse(pw.CEL.startswith('Assets'))
        ed = TU.parents[2] / 'unity-city/Assets/Editor/Windows'
        self.assertIn('Zrodla = "%s"' % pw.CEL, (ed / 'BraxWindowsRuchy.cs').read_text(encoding='utf-8'))
        b = (ed / 'BraxWindowsBuild.cs').read_text(encoding='utf-8')
        self.assertLess(b.index('BraxWindowsRuchy.Przygotuj'), b.index('EditorSceneManager.OpenScene('))
        self.assertNotIn('BraxWindowsRuchy.Przygotuj', (ed / 'BraxWindowsZycie.cs').read_text(encoding='utf-8'))
        self.assertLess(kroki.index('Dysk projektu pakowany w locie'), kroki.index('phases'))      # przebieg 7: 0,5 GB wolnego dysku jeszcze bez oryginałów
        with tempfile.TemporaryDirectory() as t:
            import zipfile
            z = Path(t) / 'a.zip'
            with zipfile.ZipFile(z, 'w') as f:
                f.writestr('x/y.fbx', b'abc')
            p = {'y': dict(paczka='a.zip', plik='x/y.fbx', sha256='ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad')}
            self.assertEqual(pw.wypakuj(z, 'a.zip', p, Path(t)), 1)
            p['y']['sha256'] = '0' * 64
            with self.assertRaises(SystemExit):
                pw.wypakuj(z, 'a.zip', p, Path(t))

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
