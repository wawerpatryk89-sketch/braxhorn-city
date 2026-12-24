#!/usr/bin/env python3
"""Zapisy etapów wersji Windows: osobne wydanie `mistrzowie-windows-<gra>`, nigdy zapisy wykonawcy.

Miasto (city3 … world) buduje ten sam kod i te same narzędzia co na Androida (ci_machines.py wykonawcy, bez zmian). Różnica jest jedna:
  czytanie  — najpierw nasze wydanie, a czego w nim nie ma, to z zapisów wykonawcy (`mistrzowie-etapy-<gra>`), tylko do odczytu;
  pisanie   — wyłącznie do naszego wydania.
Dalej są dwa własne etapy: `winmiasto` (miasto przerobione na Windows z siłownią) i gra.

    ci_windows.py stan                      wypisz, co jest zapisane (dla pierwszego zadania workflow)
    ci_windows.py prepare | deadline | save jak ci_machines.py, etap w MM_STAGE
    ci_windows.py wydaj <plik>…             dodaj pliki gry do naszego wydania z grą

Nie uruchamia Unity ani żadnego buildu."""
import json
import os
import subprocess as sp
import sys
import time
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import ci_machines as cm  # noqa: E402

# 23.12.2026: z poprawek etapu „świat” bierzemy blokady kamery (próbka 51236250560 w Unity: Akademia MMA 168 kolizji z blokadami, 166 bez nich, wieże całe).
# Podmiana obrazów z .glb zmienia jeszcze nazwy materiałów (ten sam przebieg), więc na Windows czeka, aż przejdzie próbkę. Obrazy zostają jak dotąd.
cm.FIXES_WORLD = [r for r in cm.FIXES_WORLD if r[0] != cm.TEXTURE_EDITOR]
cm.require(len(cm.FIXES_WORLD) == 1, 'bad world fixes')

MIASTO = ('import', 'city', 'city2', 'city3', 'city4', 'player', 'shadows', 'grass', 'world')
# numer montażu: nowy numer w USTAWIENIA.txt = budynki wstawiane od nowa na zapisanym mieście
NASZ = 'winmiasto' + (os.environ.get('BRAX_MONTAZ') or '1')
cm.require(NASZ[9:].isdigit(), 'bad BRAX_MONTAZ')
# minuty zarezerwowane na zapis i najmniej minut dla Unity
cm.RESERVE.update({NASZ: 85, 'wingra': 40})
cm.MINIMUM.update({NASZ: 120, 'wingra': 90})
MIEJSCE = {NASZ: 30, 'wingra': 26}      # wolne na dysku pakowanym w locie; przy grze resztę pilnuje BraxWindowsBuild.Miejsce


class Zapisy(cm.Remote):
    def __init__(self, **kw):
        super().__init__(**kw)
        self.wykonawcy = 'mistrzowie-etapy-' + self.sha
        self.tag = 'mistrzowie-windows-' + self.sha
        self.nasze = set()

    def _wydanie(self):
        try:
            cm.gh('release', 'view', self.tag, '--repo', self.repo, '--json', 'tagName')
        except sp.CalledProcessError:
            cm.gh('release', 'create', self.tag, '--repo', self.repo, '--prerelease', '--title', 'Miasto Mistrzów · Windows · zaszyfrowane etapy ' + self.sha[:7],
                  '--notes', 'Zaszyfrowane zapisy wersji na Windows. Pliki techniczne, nie gra.')

    def _pliki(self, tag):
        r = sp.run(['gh', 'api', f'repos/{self.repo}/releases/tags/{tag}', '--jq', '.id'], capture_output=True, text=True)
        if r.returncode != 0:
            cm.require('HTTP 404' in r.stderr, 'no answer from GitHub about ' + tag)
            return {}
        rows = cm.gh('api', '--paginate', f'repos/{self.repo}/releases/{r.stdout.strip()}/assets?per_page=100',
                     '--jq', '.[] | select(.state=="uploaded") | [.name, .size, (.digest // "-")] | @tsv')
        out = {}
        for row in rows.splitlines():
            n, s, d = row.split('\t')
            out[n] = (int(s), d)
        return out

    def list(self, create=False):
        self._wydanie()
        nasze = self._pliki(self.tag)
        self.nasze = set(nasze)
        # od wykonawcy tylko pełne etapy miasta; jego częściowe partie cieni i trawy nie są nasze
        jego = {n: v for n, v in self._pliki(self.wykonawcy).items() if n.split('-')[0].removesuffix('.json') in MIASTO}
        mam = {n.removesuffix('.json') for n in nasze if n.endswith('.json')}
        self.assets = {n: v for n, v in jego.items() if n.split('-')[0].removesuffix('.json') not in mam} | nasze
        return set(self.assets)

    def download(self, name):
        if name in self.nasze or (self.tmp / name).exists():
            return super().download(name)
        moj, self.tag = self.tag, self.wykonawcy
        try:
            return super().download(name)
        finally:
            self.tag = moj

    def upload(self, path):
        cm.require(self.tag.startswith('mistrzowie-windows-'), 'write outside our own release')
        super().upload(path)
        self.nasze.add(Path(path).name)


def sprawdz(root, etap, zrodlo):
    """verify() wykonawcy dla naszego etapu: jego świat + nasze znaczniki"""
    if etap != NASZ:
        return cm_verify(root, etap, zrodlo)
    cm_verify(root, 'world', zrodlo)
    cm.require((root / 'mistrzowie-windows-gotowe.txt').read_text().strip() == zrodlo, 'windows city not finished')
    for p in ('Assets/PlayableGenerated/Mistrzowie/Obszary/Mistrzowie_H4_Fitness.unity', 'Assets/csc.rsp', 'Assets/Windows/BraxPC.cs'):
        cm.require((root / p).is_file(), 'missing ' + p)
    return True


cm_verify = cm.verify
cm.verify = sprawdz


def prepare(etap, r):
    if etap in cm.STAGES:
        return cm.prepare(etap, r)
    nazwy = r.list()
    if etap == NASZ and NASZ + '.json' in nazwy:
        r.check(cm.read_index(r.download(NASZ + '.json'), NASZ)['parts'])
        cm.out('saved', 'true')
        return print('BRAX_WINDOWS juz zapisane', etap)
    przed = 'world' if etap == NASZ else NASZ
    cm.require(przed + '.json' in nazwy, 'missing checkpoint ' + przed)
    cm.require(cm.restore(r, cm.PROJECT, przed)['complete'], 'incomplete ' + przed)
    cm.out('saved', 'false')


def deadline(etap):
    if etap in cm.STAGES:
        return cm.deadline(etap)
    import shutil
    import time
    teraz = int(time.time())
    minut = cm.budget(etap, teraz - int(os.environ['START_ZADANIA']))
    wolne = shutil.disk_usage(cm.PROJECT).free // 1024 ** 3
    print('BRAX_WINDOWS_MIEJSCE', etap, wolne, 'GiB, potrzeba', MIEJSCE[etap], flush=True)
    cm.require(wolne >= MIEJSCE[etap], 'insufficient free space for ' + etap)
    cm.out('min', minut)
    print('BRAX_WINDOWS_CZAS', etap, 'minut dla Unity', minut)


def stan(r):
    nazwy = r.list()
    jest = [e for e in MIASTO + (NASZ,) if e + '.json' in nazwy]
    nasze = [e for e in jest if e + '.json' in r.nasze]
    pelne = 'false'
    for e in ('city4', 'city3', 'city2', 'city'):
        if e in jest:
            pelne = str(cm.read_index(r.download(e + '.json'), e)['complete']).lower()
            break
    cm.out('miasto_pelne', 'true' if 'player' in jest else pelne)
    linie = ['## Miasto Mistrzów · Windows', '', f'Gra `{r.sha}`. Własne zapisy: `{r.tag}`.', '', '| etap | skąd |', '|---|---|']
    linie += [f'| {e} | {"nasz" if e in nasze else "wykonawca, tylko odczyt" if e in jest else "do zrobienia"} |' for e in MIASTO + (NASZ,)]
    print('\n'.join(linie))
    with open(os.environ['GITHUB_STEP_SUMMARY'], 'a') as f:
        print('\n'.join(linie), file=f)


def wydaj(pliki):
    repo, nr = os.environ['GITHUB_REPOSITORY'], os.environ['GITHUB_RUN_NUMBER']
    tag = 'miasto-mistrzow-windows-' + nr
    cm.gh('release', 'create', tag, '--repo', repo, '--prerelease', '--title', 'BRAXHORN Miasto Mistrzów na Windows · wersja próbna ' + nr,
          '--notes', 'Pobierz tylko POBIERZ_GRE.bat i uruchom go na komputerze z Windows. Sam ściągnie resztę, rozpakuje i włączy grę.')
    # to ostatni krok po trzech godzinach: chwilowa usterka sieci nie może skasować gotowej gry. POBIERZ_GRE.bat na końcu, gdy reszta już leży
    for p in sorted(pliki, key=lambda x: (x.endswith('.bat'), x)):
        for proba in range(5):
            try:
                cm.gh('release', 'upload', tag, '--repo', repo, p, '--clobber')
                break
            except sp.CalledProcessError:
                if proba == 4:
                    raise
                print('BRAX_WINDOWS_WYDANE ponawiam', Path(p).name, proba + 1, flush=True)
                time.sleep(20 * (proba + 1))
        print('BRAX_WINDOWS_WYDANE', tag, Path(p).name, Path(p).stat().st_size, flush=True)
    with open(os.environ['GITHUB_STEP_SUMMARY'], 'a') as f:
        print(f'## Gra na Windows\n\nhttps://github.com/{repo}/releases/tag/{tag}', file=f)


if __name__ == '__main__':
    co = sys.argv[1] if len(sys.argv) > 1 else ''
    if co == 'stan':
        stan(Zapisy())
    elif co == 'wydaj' and len(sys.argv) > 2:
        wydaj(sys.argv[2:])
    elif co in ('prepare', 'save', 'deadline') and len(sys.argv) == 2:
        etap = os.environ['MM_STAGE']
        etap = NASZ if etap == 'winmiasto' else etap
        cm.require(etap in ('city3', 'city4', 'player', 'shadows', 'grass', 'world', NASZ, 'wingra'), 'invalid stage ' + etap)
        if co == 'deadline':
            deadline(etap)
        elif co == 'prepare':
            prepare(etap, Zapisy())
        elif etap == NASZ:
            z = cm.identity()['source']
            cm.require(cm.verify(cm.PROJECT, NASZ, z), 'incomplete windows city')
            r = Zapisy()
            r.list()
            cm.publish(r, cm.PROJECT, NASZ, True)
            cm.out('complete', 'true')
        else:
            r = Zapisy()
            r.list()
            cm.save(etap, r)
    else:
        raise SystemExit(__doc__)
