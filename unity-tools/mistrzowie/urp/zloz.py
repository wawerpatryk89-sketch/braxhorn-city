#!/usr/bin/env python3
"""PRÓBA URP: Galeria Główna V2 jako osobna, mała aplikacja (właściciel 24.12.2026). Miasta, wykonawcy ani ich zapisów nie zmienia.

    zloz.py klucz                         numer zapisu kroku 1 (zależy tylko od tego, co krok 1 składa)
    zloz.py odtworz                       odtwarza zapisany świat (etap „world”) do unity-city, tylko do odczytu
    zloz.py przygotuj <galeria> <paczki>  nakłada kod nowej galerii, meble, sprzęt i kilku pracowników na odtworzone miasto
    zloz.py zbierz <maly>                 po Unity: przenosi samą galerię i skrypty gry do małego projektu
    zloz.py zapisz <maly>                 szyfruje mały projekt i wysyła jako zapis (następna próba nie składa galerii od nowa)
    zloz.py pobierz <maly>                pobiera i odszyfrowuje ten zapis
    zloz.py uzupelnij <maly>              dokłada pliki URP z katalogu projekt/ i wpina je w skrypt grafiki gry
    zloz.py kino <maly>                   dokłada repertuar, plakaty, filmy i reklamy właściciela (te same pliki co w grze)
"""
import hashlib
import json
import os
import re
import shutil
import subprocess as sp
import sys
import tempfile
from pathlib import Path

TU = Path(__file__).resolve().parent
NARZEDZIA = TU.parent
SPIS = TU / 'galeria_pliki.json'
WYDANIE = 'galeria-urp-proba'
CZESC = 1900 * 1024 * 1024
WERSJA = '1'                       # podnieś, gdy zmienisz przygotuj() albo zbierz()
PACZKI = {'braxhorn-windows-meble-20261223': ('Assets/Windows/Modele/Meble/', 'Assets/Source/Mistrzowie/Meble/'),
          'braxhorn-windows-elektronika-20261223': ('Assets/Windows/Modele/Elektronika/', 'Assets/Source/Mistrzowie/Elektronika/')}
OBSADA = 'braxhorn-windows-obsada-galerii-20261223'
OBSADA_SKAD, OBSADA_DOKAD = 'Assets/Windows/Modele/ObsadaG/', 'Assets/Proba/ObsadaZrodlo/'
KOD_BEZ_PACZEK = ('.asmdef', '.asmref', '.dll', '.rsp')
ZASOBY = ('BraxStart', 'braxhorn_autorzy')          # jedyne pliki Resources, których używa sterowanie i menu


def wymagaj(ok, co):
    if not ok:
        raise SystemExit('BRAX_URP_STOP ' + co)


def sha(b):
    return hashlib.sha256(b).hexdigest()


def sha_pliku(p):
    with open(p, 'rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()


def klucz():
    h = hashlib.sha256(WERSJA.encode())
    for p in [SPIS] + sorted(q for k in ('miasto', 'projekt/Assets/Proba/Obsada/Skrypty') for q in (TU / k).rglob('*') if q.is_file()):
        h.update(p.relative_to(TU).as_posix().encode() + b'\0' + p.read_bytes() + b'\0')
    return h.hexdigest()[:16]


def pracownicy():
    """id pracowników, których stawia BraxProbaGaleria (tabela Kto)"""
    t = (TU / 'miasto/Assets/Editor/ProbaURP/BraxProbaGaleria.cs').read_text(encoding='utf-8')
    w = re.findall(r'\("[^"]+", "([a-z_]+)", "[A-Za-z]+"\)', t[t.index(' Kto = {'):t.index('static void Ludzie')])
    wymagaj(len(w) >= 3 and len(w) == len(set(w)), 'lista pracowników')
    return w


def odtworz():
    sys.path.insert(0, str(NARZEDZIA))
    import ci_machines
    r = ci_machines.Remote()
    r.list()
    ci_machines.restore(r, ci_machines.PROJECT, 'world')


def naloz_galerie(skad, projekt, spis=None):
    S = spis or json.loads(SPIS.read_text(encoding='utf-8'))
    wymagaj((projekt / 'mistrzowie.source-commit').read_text().strip() == S['gra'], 'miasto z innej wersji gry niż galeria')
    zle = []
    for x in S['pliki']:
        a, b = skad / 'unity-city' / x['plik'], projekt / x['plik']
        wymagaj(b.resolve().is_relative_to(projekt.resolve()), 'ścieżka ' + x['plik'])
        if not a.is_file() or sha(a.read_bytes()) != x['nowy']:
            zle.append('brak nowej wersji ' + x['plik'])
        elif b.exists() and sha(b.read_bytes()) not in (x['stary'], x['nowy']):
            zle.append('w mieście inna wersja ' + x['plik'])
        elif x['stary'] and not b.exists():
            zle.append('w mieście brak ' + x['plik'])
    wymagaj(not zle, 'galeria nie pasuje:\n' + '\n'.join(zle))
    for x in S['pliki']:
        kopiuj(skad / 'unity-city' / x['plik'], projekt / x['plik'])
    print('BRAX_URP galeria nałożona, plików', len(S['pliki']))


def kopiuj(a, b):
    b.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(a, b)


def kopiuj_drzewo(a, b):
    n = 0
    for p in sorted(a.rglob('*')):
        if p.is_file():
            kopiuj(p, b / p.relative_to(a))
            n += 1
    return n


def obrazy_osoby(opis):
    return {m[k] for m in opis['materialy'] for k in ('tex', 'norm', 'polysk') if m.get(k)}


def wstaw_obsade(paczka, projekt, kto):
    skad, dokad = paczka / OBSADA_SKAD, projekt / OBSADA_DOKAD
    pliki = {'obsada.json', 'Resources/ZycieMM/ruchy2.bytes'}
    for k in kto:
        pliki |= {k + '.brl', k + '.json'} | {'tex/' + t for t in obrazy_osoby(json.loads((skad / (k + '.json')).read_text(encoding='utf-8')))}
    brak = sorted(p for p in pliki if not (skad / p).is_file())
    wymagaj(not brak, 'w paczce obsady brak: ' + ', '.join(brak[:8]))
    for p in sorted(pliki):
        kopiuj(skad / p, dokad / p)
    print('BRAX_URP pracownicy', len(kto), 'plików', len(pliki))


def przygotuj(galeria, paczki, projekt=Path('unity-city')):
    naloz_galerie(galeria, projekt)
    wymagaj(not (projekt / 'Assets/Windows').exists() and not (projekt / 'Assets/Proba').exists(), 'w mieście są już pliki próby')
    print('BRAX_URP kod próby, plików', kopiuj_drzewo(TU / 'miasto', projekt) + kopiuj_drzewo(TU / 'projekt/Assets/Proba/Obsada/Skrypty', projekt / 'Assets/Proba/Obsada/Skrypty'))
    sys.path.insert(0, str(NARZEDZIA))
    import install_owner_media as media
    media.PACKS = paczki
    for nazwa, (a, b) in list(PACZKI.items()) + [(OBSADA, (None, None))]:
        with tempfile.TemporaryDirectory(dir=os.environ.get('RUNNER_TEMP')) as t:
            p = media.open_pack(nazwa, t)
            wymagaj(p, 'nie otwarto paczki ' + nazwa)
            if a:
                n = kopiuj_drzewo(p / a, projekt / b)
                wymagaj(n > 10, 'pusta paczka ' + nazwa)
                print('BRAX_URP', nazwa, 'plików', n)
            else:
                wstaw_obsade(p, projekt, pracownicy())


def zbierz(maly, projekt=Path('unity-city')):
    lista = [l.strip() for l in (projekt / 'proba-pliki.txt').read_text(encoding='utf-8').splitlines() if l.strip()]
    wymagaj('Assets/Proba/Zlozone/Galeria.unity' in lista and len(lista) > 50, 'Unity nie złożyło galerii')
    wymagaj(not maly.exists(), 'katalog małego projektu już jest')
    skrypty = []
    for p in sorted((projekt / 'Assets').rglob('*')):
        w = p.relative_to(projekt)
        if not p.is_file() or 'Editor' in w.parts or p.name == 'proba-pliki.txt':
            continue
        if p.suffix == '.cs' or p.suffix in KOD_BEZ_PACZEK or 'Resources' in w.parts and p.stem in ZASOBY and p.suffix != '.meta':
            skrypty.append(w.as_posix())
    wymagaj(sum(s.endswith('.cs') for s in skrypty) > 300, 'za mało skryptów gry')
    for s in ('BraxGymPlayer.cs', 'Claude/BraxTouchControls.cs', 'Claude/BraxGrafika.cs', 'City/BraxCityWorld.cs'):
        wymagaj('Assets/' + s in skrypty, 'brak skryptu gry ' + s)
    b = 0
    for w in sorted(set(lista) | set(skrypty)):
        a = projekt / w
        wymagaj(w.startswith('Assets/') and '..' not in w and a.is_file(), 'brak pliku ' + w)
        wymagaj(Path(str(a) + '.meta').is_file(), 'brak pliku .meta: ' + w)
        kopiuj(a, maly / w)
        kopiuj(Path(str(a) + '.meta'), Path(str(maly / w) + '.meta'))
        b += a.stat().st_size
    (maly / 'proba.json').write_text(json.dumps({'klucz': klucz(), 'plikow': len(set(lista) | set(skrypty)), 'mb': b >> 20}) + '\n')
    print('BRAX_URP mały projekt: plików', len(set(lista) | set(skrypty)), 'w tym skryptów gry', len(skrypty), 'razem MB', b >> 20)


# to samo miejsce w grze, inna obsługa grafiki; plik gry w mieście zostaje bez zmian
GRAFIKA = 'Assets/Claude/BraxGrafika.cs'
ZMIANY = [('        Mistrzowie = Application.identifier == "com.braxhorn.mistrzowie";\n',
           '        Mistrzowie = true;                                  // próba URP: te same zasady co w Mieście Mistrzów\n'),
          ('    void Zastosuj()\n    {\n',
           '    void Zastosuj()\n    {\n        if (Mistrzowie) { GaleriaSwiatlo.Ustawienia((int)Aktualny); return; }      // próba URP: cienie, wygładzanie i skalę ma zestaw URP\n')]


def uzupelnij(maly):
    n = kopiuj_drzewo(TU / 'projekt', maly)
    p = maly / GRAFIKA
    t = p.read_bytes().decode('utf-8-sig').replace('\r\n', '\n')
    for a, b in ZMIANY:
        wymagaj(t.count(a) == 1, 'BraxGrafika.cs wygląda inaczej niż przy pisaniu próby')
        t = t.replace(a, b)
    p.write_text(t, encoding='utf-8')
    print('BRAX_URP dołożone pliki URP', n)


KINO = 'Assets/StreamingAssets/Mistrzowie/Kino'


def kino(maly, projekt=Path('unity-city')):
    sys.path.insert(0, str(NARZEDZIA))
    import install_owner_media as media
    cel = maly / KINO
    n = kopiuj_drzewo(projekt / KINO, cel)
    wymagaj((cel / 'repertuar.json').is_file(), 'brak repertuaru kina')
    for paczka, pliki in (('mistrzowie-kino-filmy-20261111', media.FILMS), ('mistrzowie-kino-reklamy-20261112', media.ADS)):
        with tempfile.TemporaryDirectory(dir=os.environ.get('RUNNER_TEMP')) as t:
            p = media.open_pack(paczka, t)
            wymagaj(p, 'nie otwarto paczki ' + paczka)
            for nazwa, suma in pliki.items():
                f = next(iter(sorted(p.rglob(nazwa))), None)
                wymagaj(f and sha_pliku(f) == suma, 'zły plik kina ' + nazwa)
                kopiuj(f, cel / nazwa)
    r = json.loads((cel / 'repertuar.json').read_text(encoding='utf-8'))
    brak = [x for x in [f['plik'] for f in r['filmy']] + r['reklamy'] + [f[k] for f in r['filmy'] for k in ('plakat', 'baner')] if not (cel / x).is_file()]
    wymagaj(not brak, 'kino bez plików: ' + ', '.join(brak))
    print('BRAX_URP kino: plików', n, 'filmy', len(r['filmy']), 'reklamy', len(r['reklamy']), 'razem MB', sum(f.stat().st_size for f in cel.iterdir()) >> 20)


def gh(*a, wynik=False):
    r = sp.run(['gh', *map(str, a)], check=True, text=True, stdout=sp.PIPE if wynik else None)
    return r.stdout if wynik else None


def repo():
    return os.environ['GITHUB_REPOSITORY']


def wydanie():
    if sp.run(['gh', 'release', 'view', WYDANIE, '--repo', repo(), '--json', 'tagName'], capture_output=True).returncode:
        gh('release', 'create', WYDANIE, '--repo', repo(), '--prerelease', '--title', 'Próba: Galeria Główna w URP',
           '--notes', 'Osobna aplikacja próbna „Galeria URP”. Nie jest częścią gry i jej nie zmienia. Pliki .enc to zaszyfrowany zapis techniczny.')


def zapisz(maly):
    k, tmp = klucz(), Path(tempfile.mkdtemp(dir=os.environ['RUNNER_TEMP']))
    cel = tmp / f'maly-{k}.enc'
    with open(cel, 'wb') as f:
        sp.run(['bash', '-eo', 'pipefail', '-c', 'tar -cf - Assets proba.json | zstd -T0 -6 -q | openssl enc -aes-256-cbc -pbkdf2 -salt -pass env:KLUCZ'], cwd=maly, stdout=f, check=True)
    sp.run(['split', '-b', str(CZESC), '-d', '-a', '3', cel, str(cel) + '.'], check=True)
    cel.unlink()
    czesci = [{'plik': p.name, 'sha256': sha_pliku(p), 'rozmiar': p.stat().st_size} for p in sorted(tmp.glob(cel.name + '.*'))]
    wymagaj(czesci, 'pusty zapis')
    wydanie()
    for c in czesci:
        gh('release', 'upload', WYDANIE, '--repo', repo(), '--clobber', tmp / c['plik'])
    opis = tmp / f'maly-{k}.json'
    opis.write_text(json.dumps({'klucz': k, 'czesci': czesci}, indent=1) + '\n')      # na końcu: jest opis = zapis jest cały
    gh('release', 'upload', WYDANIE, '--repo', repo(), '--clobber', opis)
    print('BRAX_URP zapisane części', len(czesci), 'MB', sum(c['rozmiar'] for c in czesci) >> 20)


def pobierz(maly):
    k, tmp = klucz(), Path(tempfile.mkdtemp(dir=os.environ['RUNNER_TEMP']))
    gh('release', 'download', WYDANIE, '--repo', repo(), '-p', f'maly-{k}.json', '-D', tmp)
    opis = json.loads((tmp / f'maly-{k}.json').read_text())
    wymagaj(opis['klucz'] == k and not maly.exists(), 'zapis innej wersji')
    for c in opis['czesci']:
        wymagaj(re.fullmatch(r'maly-[0-9a-f]{16}\.enc\.[0-9]{3}', c['plik']), 'nazwa części')
        gh('release', 'download', WYDANIE, '--repo', repo(), '-p', c['plik'], '-D', tmp)
        wymagaj(sha_pliku(tmp / c['plik']) == c['sha256'], 'uszkodzona część ' + c['plik'])
    maly.mkdir(parents=True)
    sp.run(['bash', '-eo', 'pipefail', '-c', 'cat "$0"/*.enc.* | openssl enc -d -aes-256-cbc -pbkdf2 -pass env:KLUCZ | zstd -qd | tar -xf - --no-same-owner', str(tmp)], cwd=maly, check=True)
    shutil.rmtree(tmp)
    wymagaj(json.loads((maly / 'proba.json').read_text())['klucz'] == k, 'zapis innej wersji')
    print('BRAX_URP zapis pobrany', opis['klucz'])


if __name__ == '__main__':
    a = sys.argv[1:]
    DZIALANIA = {'klucz': (0, lambda: print(klucz())), 'odtworz': (0, odtworz), 'przygotuj': (2, przygotuj), 'zbierz': (1, zbierz), 'zapisz': (1, zapisz), 'pobierz': (1, pobierz), 'uzupelnij': (1, uzupelnij), 'kino': (1, kino)}
    if not a or a[0] not in DZIALANIA or len(a) - 1 != DZIALANIA[a[0]][0]:
        raise SystemExit(__doc__)
    DZIALANIA[a[0]][1](*(Path(x) for x in a[1:]))
