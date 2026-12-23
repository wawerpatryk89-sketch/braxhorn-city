#!/usr/bin/env python3
"""Tworzy workflow wersji Windows z workflow wykonawcy (kroki budowy miasta bez zmian) i własnych kroków Windows.

Start wyłącznie ręczny (AGENTS.md §5: workflow_dispatch na słowo właściciela, push niczego nie uruchamia). GitHub pozwala ręcznie
uruchomić tylko plik, którego nazwa jest też na main. Dlatego treść stoi pod nazwą nieużywanego od 5.11 mistrzowie-backup-after14.yml;
na main i na gałęzi wykonawcy nic się nie zmienia:
    gh workflow run mistrzowie-backup-after14.yml --ref claude/mm-windows-nastepna-20261223
Uruchom ten skrypt ponownie po wciągnięciu nowszej wersji miasta. Niczego nie buduje i nie zmienia plików wykonawcy."""
import copy
import json
import re
from pathlib import Path

import yaml

KORZEN = Path(__file__).resolve().parents[3]
ZR = KORZEN / '.github/workflows/mistrzowie-apk.yml'
DO = KORZEN / '.github/workflows/mistrzowie-backup-after14.yml'
GALAZ = 'claude/mm-windows-nastepna-20261223'
OBRAZ = 'unityci/editor:ubuntu-6000.0.85f2-windows-mono-3@sha256:54a1114bdde19651d990ba8eb06f84f8df2603e8e95af772628ab71400c5a720'
CI = 'unity-tools/mistrzowie/ci_machines.py'
NASZE_CI = 'unity-tools/mistrzowie/windows/ci_windows.py'
SEKRET = {'GH_TOKEN': '${{ github.token }}', 'KLUCZ': '${{ secrets.BRAXHORN_KEYSTORE_PASS }}'}
BEZ_ZAPISU = "${{ steps.phases.outputs.saved == 'false' }}"

W = yaml.safe_load(ZR.read_text(encoding='utf-8'))
J = W['jobs']
# te same ustawienia budowy miasta, z jakimi wykonawca puszcza APK (wartości domyślne jego formularza)
USTAWIENIA = {k: v.get('default', '') for k, v in W[True]['workflow_dispatch']['inputs'].items()}


def krok(job, nazwa=None, id_=None):
    k = [s for s in J[job]['steps'] if (nazwa and s.get('name', '').startswith(nazwa)) or (id_ and s.get('id') == id_)]
    assert len(k) == 1, (job, nazwa, id_, len(k))
    return copy.deepcopy(k[0])


def przerob(o):
    if isinstance(o, str):
        def wartosc(m):
            v = USTAWIENIA[m[1]]
            return str(v).lower() if isinstance(v, bool) else "'%s'" % v
        o = re.sub(r'\binputs\.(\w+)', wartosc, o)
        return o.replace(CI, NASZE_CI).replace('needs.mm-zapisy.outputs.baza', 'needs.start.outputs.baza')
    if isinstance(o, dict):
        return {k: przerob(v) for k, v in o.items()}
    return [przerob(v) for v in o] if isinstance(o, list) else o


jobs = {}
PLIKI_GALERII = json.loads((KORZEN / 'unity-tools/mistrzowie/windows/galeria_pliki.json').read_text(encoding='utf-8'))['pliki']
PACZKI_GALERII = 'braxhorn-windows-meble-20261223 braxhorn-windows-elektronika-20261223'


def galeria_kroki():
    """nowa galeria: jej pliki i modele mebli wchodzą na odtworzony projekt, zanim Unity zacznie budować miasto"""
    warunek = "${{ steps.phases.outputs.saved == 'false' && needs.start.outputs.galeria != '0' }}"
    pobierz = copy.deepcopy(narzedzia)
    pobierz.pop('id', None)
    pobierz.update({'name': 'Pobierz nową galerię (osobny katalog)', 'if': warunek})
    wzory = ['/unity-tools/mistrzowie/'] + sorted('/unity-city/' + x['plik'] for x in PLIKI_GALERII) + ['/unity-city/Prywatne/%s/' % p for p in PACZKI_GALERII.split()]
    pobierz['with'] = dict(pobierz['with'], path='nasze', **{'sparse-checkout': '\n'.join(wzory) + '\n'})
    return [pobierz, {'name': 'Nałóż nową galerię i meble', 'if': warunek, 'env': {'KLUCZ': SEKRET['KLUCZ']}, 'run': '''set -euo pipefail
sudo chown -R "$(id -u):$(id -g)" unity-city
python3 nasze/unity-tools/mistrzowie/windows/naloz_galerie.py naloz nasze unity-city
python3 nasze/unity-tools/mistrzowie/windows/paczka_windows.py rozpakuj unity-city %s
rm -rf nasze
''' % PACZKI_GALERII}]


narzedzia = krok('mm-city3', 'Pobierz tylko narzędzia')
jobs['start'] = {
    'runs-on': 'ubuntu-24.04', 'timeout-minutes': 15,
    'outputs': {k: '${{ steps.%s.outputs.%s }}' % (s, k)
                for k, s in (('baza', 'zgoda'), ('montaz', 'zgoda'), ('galeria', 'zgoda'), ('miasto_pelne', 'stan'))},
    'steps': [
        copy.deepcopy(narzedzia),
        {'name': 'Która wersja miasta (USTAWIENIA.txt)', 'id': 'zgoda', 'run': '''set -euo pipefail
f=unity-tools/mistrzowie/windows/USTAWIENIA.txt
test "$GITHUB_REF" = refs/heads/%s
czytaj() { sed -n "s/^$1=//p" "$f"; }
miasto=$(czytaj miasto); montaz=$(czytaj montaz); galeria=$(czytaj galeria)
[[ "$miasto" =~ ^[0-9a-f]{40}$ && "$montaz" =~ ^[0-9]{1,3}$ && "$galeria" =~ ^[0-9]{1,3}$ ]]
{ echo "baza=$miasto"; echo "montaz=$montaz"; echo "galeria=$galeria"; } >> "$GITHUB_OUTPUT"
echo "BRAX_WINDOWS miasto=$miasto montaz=$montaz galeria=$galeria"
''' % GALAZ},
        {'name': 'Co już jest zapisane', 'id': 'stan',
         'env': dict(SEKRET, MM_ZAPISY='${{ steps.zgoda.outputs.baza }}', SOURCE_SHA='${{ steps.zgoda.outputs.baza }}',
                     BRAX_MONTAZ='${{ steps.zgoda.outputs.montaz }}', BRAX_GALERIA='${{ steps.zgoda.outputs.galeria }}'),
         'run': 'python3 -u %s stan' % NASZE_CI},
    ],
}
WARUNKI = {
    'mm-city': (['start'], "${{ needs.start.outputs.miasto_pelne != 'true' }}"),
    'mm-city2': (['start', 'mm-city'],
                 "${{ !cancelled() && needs.mm-city.result == 'success' && needs.mm-city.outputs.complete == 'false' }}"),
    'mm-city3': (['start', 'mm-city2'],
                 "${{ !cancelled() && needs.mm-city2.result == 'success' && needs.mm-city2.outputs.complete == 'false' }}"),
    'mm-city4': (['start', 'mm-city3'],
                 "${{ !cancelled() && needs.mm-city3.result == 'success' && needs.mm-city3.outputs.complete == 'false' }}"),
    'mm-player': (['start', 'mm-city', 'mm-city2', 'mm-city3', 'mm-city4'],
                  "${{ !cancelled() && !failure() && (needs.start.outputs.miasto_pelne == 'true' || "
                  "needs.mm-city.outputs.complete == 'true' || needs.mm-city2.outputs.complete == 'true' || "
                  "needs.mm-city3.outputs.complete == 'true' || needs.mm-city4.outputs.complete == 'true') }}"),
    'mm-shadows': (['start', 'mm-player'], "${{ !cancelled() && needs.mm-player.result == 'success' }}"),
    'mm-grass': (['start', 'mm-shadows'], "${{ !cancelled() && needs.mm-shadows.result == 'success' }}"),
    'mm-world': (['start', 'mm-grass'], "${{ !cancelled() && needs.mm-grass.result == 'success' }}"),
}
for n, (potrzebne, warunek) in WARUNKI.items():
    j = przerob(copy.deepcopy(J[n]))
    j['needs'], j['if'] = potrzebne, warunek
    j['env']['BRAX_MONTAZ'] = '${{ needs.start.outputs.montaz }}'
    j['env']['BRAX_GALERIA'] = '${{ needs.start.outputs.galeria }}'
    if n.startswith('mm-city'):
        i = next(k for k, s in enumerate(j['steps']) if s.get('id') == 'phases')
        j['steps'][i + 1:i + 1] = galeria_kroki()
    jobs[n] = j

# ---- dwa własne zadania: miasto na Windows z siłownią, potem gra ----
nasze = copy.deepcopy(narzedzia)
nasze['name'] = 'Pobierz pliki wersji Windows (osobny katalog)'
nasze['with'] = dict(nasze['with'], path='nasze', **{'sparse-checkout': '''/unity-tools/mistrzowie/
/unity-city/Assets/Windows/
/unity-city/Assets/Windows.meta
/unity-city/Assets/Editor/Windows/
/unity-city/Assets/Editor/Windows.meta
/unity-city/Prywatne/braxhorn-windows-*/
'''})
nalozyc = {'name': 'Nałóż sterowanie PC i własne pliki na odtworzone miasto', 'if': BEZ_ZAPISU, 'env': {'KLUCZ': SEKRET['KLUCZ']}, 'run': '''set -euo pipefail
sudo chown -R "$(id -u):$(id -g)" unity-city
python3 nasze/unity-tools/mistrzowie/windows/naloz_windows.py unity-city
python3 nasze/unity-tools/mistrzowie/windows/paczka_windows.py rozpakuj unity-city
python3 -m pip install --disable-pip-version-check -r unity-tools/validation/requirements.txt
python3 unity-tools/validation/check_csharp_scopes.py unity-city/Assets
'''}
WYSLIJ = next(s['uses'] for j in J.values() for s in j.get('steps', []) if s.get('uses', '').startswith('actions/upload-artifact@'))


def unity(metoda, pamiec):
    u = krok('mm-world', id_='unity_build')
    u['name'] = 'Unity · ' + metoda
    u['with'] = dict(projectPath='unity-city', unityVersion='${{ steps.preflight.outputs.unity }}', customImage=OBRAZ,
                     targetPlatform='StandaloneWindows64', buildMethod='BraxWindowsBuild.' + metoda, versioning='None',
                     allowDirtyBuild=True, dockerMemoryLimit=pamiec)
    return u


def zadanie(potrzebne, warunek, etap, metoda, koniec):
    miejsce = krok('mm-data', 'Zwolnij rezerwową pamięć')
    stare = 'case "$MM_STAGE" in data) need=45 ;; android) need=30 ;; *) need=10 ;; esac'
    assert stare in miejsce['run']
    miejsce['run'] = miejsce['run'].replace(stare, 'need=42')
    kroki = [krok('mm-world', 'Runner disk check'), krok('mm-world', 'Set up Python'), krok('mm-world', 'Pobierz tylko narzędzia'),
             krok('mm-world', 'Sprawdź wersję narzędzi'), krok('mm-world', 'Prepare runner disk'), krok('mm-world', id_='phases'), miejsce,
             nasze, nalozyc, krok('mm-world', id_='preflight'), krok('mm-world', id_='termin'), unity(metoda, '30g'),
             {'name': 'Raport: działka i lista nowości', 'if': "${{ always() && steps.unity_build.outcome != 'skipped' }}", 'uses': WYSLIJ,
              'with': {'name': 'raport-' + etap + '-${{ github.run_number }}', 'path': 'mistrzowie-evidence/', 'if-no-files-found': 'ignore'}}]
    return przerob({'needs': potrzebne, 'if': warunek, 'runs-on': 'ubuntu-22.04', 'timeout-minutes': 360,
                    'env': {'MISTRZOWIE_PIPELINE': J['mm-world']['env']['MISTRZOWIE_PIPELINE'],
                            'MM_ZAPISY': '${{ needs.start.outputs.baza }}', 'MM_STAGE': etap,
                            'BRAX_MONTAZ': '${{ needs.start.outputs.montaz }}', 'BRAX_GALERIA': '${{ needs.start.outputs.galeria }}'},
                    'steps': kroki + koniec})


jobs['win-miasto'] = zadanie(['start', 'mm-world'], "${{ !cancelled() && needs.mm-world.result == 'success' }}", 'winmiasto', 'Przygotuj',
                             [krok('mm-data', 'Zwolnij obraz Unity'), krok('mm-world', id_='saved')])
jobs['win-gra'] = zadanie(['start', 'win-miasto'], "${{ !cancelled() && needs.win-miasto.result == 'success' }}", 'wingra', 'Buduj', [
    {'name': 'Spakuj grę i plik do pobrania', 'run': '''sudo chown -R "$(id -u):$(id -g)" build
sudo docker image prune --all --force > /dev/null
bash nasze/unity-tools/mistrzowie/windows/pakuj_gre.sh
'''},
    {'name': 'Wydaj grę na Windows', 'env': dict(SEKRET, SOURCE_SHA='${{ needs.start.outputs.baza }}'),
     'run': 'python3 -u %s wydaj build/Windows/wydanie/*' % NASZE_CI}])

# ---- szybka próba: sam kod i paczki Windows na pustej planszy. Idzie obok, niczego nie wstrzymuje; usterki importu widać po kilkunastu minutach ----
KOD = ['cs', 'asmdef', 'asmref', 'rsp', 'dll', 'shader', 'cginc', 'hlsl', 'compute', 'xml']
calosc = copy.deepcopy(narzedzia)
calosc['name'] = 'Pobierz kod gry i pliki wersji Windows'
calosc['with'] = dict(calosc['with'], **{'sparse-checkout': ''.join(w + '\n' for w in ['/unity-tools/', '/unity-city/Packages/', '/unity-city/ProjectSettings/',
    '/unity-city/Assets/Windows/', '/unity-city/Assets/Windows.meta', '/unity-city/Assets/Editor/Windows/', '/unity-city/Assets/Editor/Windows.meta',
    '/unity-city/Prywatne/braxhorn-windows-*/'] + ['/unity-city/Assets/**/*.%s%s' % (e, m) for e in KOD for m in ('', '.meta')])})
proba = unity('Proba', '14g')
proba.pop('if', None)
proba['timeout-minutes'] = 45        # zawieszenie nie trzyma maszyny; zrobione do tej pory zdjęcia i tak trafiają do raportu
proba['with'].update(unityVersion=re.search(r'ubuntu-([0-9a-f.]+)-windows', OBRAZ)[1], buildMethod='BraxWindowsProba.Uruchom')
jobs['win-proba'] = przerob({'runs-on': 'ubuntu-22.04', 'timeout-minutes': 90, 'steps': [
    krok('mm-world', 'Set up Python'), calosc, krok('mm-world', 'Prepare runner disk'),
    {'name': 'Nałóż pliki Windows i rozpakuj paczki', 'env': {'KLUCZ': SEKRET['KLUCZ']}, 'run': '''set -euo pipefail
python3 unity-tools/mistrzowie/windows/naloz_windows.py unity-city
python3 unity-tools/mistrzowie/windows/paczka_windows.py rozpakuj unity-city
df -h /
'''}, proba,
    {'name': 'Zdjęcia i raport próby', 'if': '${{ always() }}', 'uses': WYSLIJ,
     'with': {'name': 'raport-proba-${{ github.run_number }}', 'path': 'mistrzowie-evidence/', 'if-no-files-found': 'ignore'}}]})

jobs['start']['if'] = '${{ inputs.calosc }}'
wynik = {
    'name': 'Miasto Mistrzów — Windows',
    'run-name': 'Miasto Mistrzów — Windows — ${{ github.run_number }}',
    # sama próba w Unity idzie zawsze; miasto i gra dopiero z calosc=true (słowo właściciela)
    'on': {'workflow_dispatch': {'inputs': {'calosc': {'type': 'boolean', 'default': False, 'description': 'zbuduj całe miasto i grę (tylko na słowo właściciela)'}}}},
    'permissions': {'contents': 'write', 'actions': 'read'},
    'concurrency': {'group': 'mistrzowie-windows-nastepna', 'cancel-in-progress': False},
    'jobs': jobs,
}


class D(yaml.SafeDumper):
    def ignore_aliases(self, _):
        return True


D.add_representer(str, lambda d, s: d.represent_scalar('tag:yaml.org,2002:str', s, style='|' if '\n' in s else None))
tekst = yaml.dump(wynik, Dumper=D, sort_keys=False, allow_unicode=True, width=4000).replace("'on':", 'on:', 1)
assert 'mm-zapisy' not in tekst and 'gpt/miasto' not in tekst and 'mistrzowie-apk' not in tekst.split('jobs:')[0], 'odwołanie do ścieżki wykonawcy'
assert tekst.count('inputs.') == 1, 'nieznane ustawienie formularza'
assert 'ci_machines.py prepare' not in tekst and 'ci_machines.py save' not in tekst, 'zapis poza naszą ścieżką'
DO.write_text('# MIASTO MISTRZÓW NA WINDOWS. Plik tworzy unity-tools/mistrzowie/windows/zrob_workflow.py (tam opis nazwy). Start tylko ręczny.\n' + tekst, encoding='utf-8')
print('zapisane', DO.relative_to(KORZEN), len(tekst), 'zadania', list(jobs))
