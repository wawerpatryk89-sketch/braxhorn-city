#!/usr/bin/env python3
"""Tworzy workflow wersji Windows z workflow wykonawcy (kroki budowy miasta bez zmian) i własnych kroków Windows.

Start wyłącznie ręczny (AGENTS.md §5: workflow_dispatch na słowo właściciela, push niczego nie uruchamia). GitHub pozwala ręcznie
uruchomić tylko plik, którego nazwa jest też na main. Dlatego treść stoi pod nazwą nieużywanego od 5.11 mistrzowie-backup-after14.yml;
na main i na gałęzi wykonawcy nic się nie zmienia:
    gh workflow run mistrzowie-backup-after14.yml --ref claude/mm-windows-20261222
Uruchom ten skrypt ponownie po wciągnięciu nowszej wersji miasta. Niczego nie buduje i nie zmienia plików wykonawcy."""
import copy
import re
from pathlib import Path

import yaml

KORZEN = Path(__file__).resolve().parents[3]
ZR = KORZEN / '.github/workflows/mistrzowie-apk.yml'
DO = KORZEN / '.github/workflows/mistrzowie-backup-after14.yml'
GALAZ = 'claude/mm-windows-20261222'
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
narzedzia = krok('mm-city3', 'Pobierz tylko narzędzia')
jobs['start'] = {
    'runs-on': 'ubuntu-24.04', 'timeout-minutes': 15,
    'outputs': {k: '${{ steps.%s.outputs.%s }}' % (s, k)
                for k, s in (('baza', 'zgoda'), ('montaz', 'zgoda'), ('miasto_pelne', 'stan'))},
    'steps': [
        copy.deepcopy(narzedzia),
        {'name': 'Która wersja miasta (USTAWIENIA.txt)', 'id': 'zgoda', 'run': '''set -euo pipefail
f=unity-tools/mistrzowie/windows/USTAWIENIA.txt
test "$GITHUB_REF" = refs/heads/%s
czytaj() { sed -n "s/^$1=//p" "$f"; }
miasto=$(czytaj miasto); montaz=$(czytaj montaz)
[[ "$miasto" =~ ^[0-9a-f]{40}$ && "$montaz" =~ ^[0-9]{1,3}$ ]]
{ echo "baza=$miasto"; echo "montaz=$montaz"; } >> "$GITHUB_OUTPUT"
echo "BRAX_WINDOWS miasto=$miasto montaz=$montaz"
''' % GALAZ},
        {'name': 'Co już jest zapisane', 'id': 'stan',
         'env': dict(SEKRET, MM_ZAPISY='${{ steps.zgoda.outputs.baza }}', SOURCE_SHA='${{ steps.zgoda.outputs.baza }}',
                     BRAX_MONTAZ='${{ steps.zgoda.outputs.montaz }}'),
         'run': 'python3 -u %s stan' % NASZE_CI},
    ],
}
WARUNKI = {
    'mm-city3': (['start'], "${{ needs.start.outputs.miasto_pelne != 'true' }}"),
    'mm-city4': (['start', 'mm-city3'],
                 "${{ !cancelled() && needs.mm-city3.result == 'success' && needs.mm-city3.outputs.complete == 'false' }}"),
    'mm-player': (['start', 'mm-city3', 'mm-city4'],
                  "${{ !cancelled() && !failure() && (needs.start.outputs.miasto_pelne == 'true' || "
                  "needs.mm-city3.outputs.complete == 'true' || needs.mm-city4.outputs.complete == 'true') }}"),
    'mm-shadows': (['start', 'mm-player'], "${{ !cancelled() && needs.mm-player.result == 'success' }}"),
    'mm-grass': (['start', 'mm-shadows'], "${{ !cancelled() && needs.mm-shadows.result == 'success' }}"),
    'mm-world': (['start', 'mm-grass'], "${{ !cancelled() && needs.mm-grass.result == 'success' }}"),
}
for n, (potrzebne, warunek) in WARUNKI.items():
    j = przerob(copy.deepcopy(J[n]))
    j['needs'], j['if'] = potrzebne, warunek
    j['env']['BRAX_MONTAZ'] = '${{ needs.start.outputs.montaz }}'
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
/public/assets/basis/
'''})
nalozyc = {'name': 'Nałóż sterowanie PC i własne pliki na odtworzone miasto', 'if': BEZ_ZAPISU, 'env': {'KLUCZ': SEKRET['KLUCZ']}, 'run': '''set -euo pipefail
sudo chown -R "$(id -u):$(id -g)" unity-city
python3 nasze/unity-tools/mistrzowie/windows/naloz_windows.py unity-city
# obrazy aut zapisane w modelach w formacie telefonu -> PNG dla komputera (BraxWindowsFormaty)
node="$(command -v node || ls /home/runner/runners/*/externals/node2*/bin/node /home/runner/actions-runner/*/externals/node2*/bin/node 2>/dev/null | tail -1)"; "$node" --version
"$node" nasze/unity-tools/mistrzowie/windows/ktx_na_png.mjs unity-city nasze/public/assets/basis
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


# 23.12.2026: przebieg 7 stracił maszynę przy odtwarzaniu miasta („No space left on device”): projekt po przeróbce na Windows ma ok. 95 GiB, wolnych było 97.
# Projekt i gra leżą więc na dysku, który sam pakuje dane (btrfs, zstd, bez strat); miasto w zapisie zajmuje spakowane 62 GiB.
DYSK = '''set -euo pipefail
sudo swapoff /swapfile-mistrzowie-reserve 2>/dev/null && sudo rm -f /swapfile-mistrzowie-reserve || true
# ta maszyna nie robi APK: narzędzia Androida, Java i LLVM są tu zbędne
sudo rm -rf "${ANDROID_HOME:-/usr/local/lib/android/sdk}" /usr/lib/jvm /usr/lib/llvm-* /usr/share/gradle*
command -v mkfs.btrfs > /dev/null || { sudo apt-get update -q; sudo apt-get install -y -q btrfs-progs; }
sudo modprobe btrfs || { sudo apt-get update -q; sudo apt-get install -y -q "linux-modules-extra-$(uname -r)"; sudo modprobe btrfs; }
sudo apt-get clean
wolne=$(df --output=avail -BG / | tail -1 | tr -dc 0-9)
rozmiar=$((wolne - 15))        # 15 GiB zostaje na obraz Unity i pobieraną część zapisu
echo "BRAX_WINDOWS_DYSK wolne ${wolne} GiB, dysk projektu ${rozmiar} GiB"
if [ "$rozmiar" -lt 92 ]; then echo "::error::BRAX_WINDOWS_DYSK za mały"; exit 1; fi
sudo truncate -s "${rozmiar}G" /brax.btrfs
sudo mkfs.btrfs -q -f -m single -d single /brax.btrfs
sudo mkdir -p /mnt/brax
sudo mount -o loop,noatime,compress-force=zstd:1 /brax.btrfs /mnt/brax
for k in unity-city build; do
  sudo mkdir -p "/mnt/brax/$k" && mkdir -p "$k"
  sudo mount --bind "/mnt/brax/$k" "$k"
  sudo chown "$(id -u):$(id -g)" "$k"
done
touch jednorazowa-maszyna.txt
df -h / unity-city build
'''


# przebieg 9 (limit 30 GB): maszyna zamilkła w trakcie Unity i dziennik przepadł. Przebieg 10 (limit 12 GB): Unity zabite (exit 137) niecałe 4 minuty po „przed grą”.
# Twardy limit mniejszy niż pamięć maszyny zabija Unity (tak samo #57 na Androida), a brak limitu zawiesza maszynę. Dlatego limit miękki (memory.high):
# ponad 12,5 GB system odkłada pamięć Unity na dysk i zwalnia Unity, ale go nie zabija, a reszta zostaje dla maszyny.
# Co minutę stan pamięci, dysku i ostatnie kroki budowy, co 2 minuty poza maszynę; na końcu ostatnie wiersze Unity i powód zabicia.
DZIENNIK = '''set -euo pipefail
tag=miasto-mistrzow-windows-dziennik
gh release view "$tag" --repo "$GITHUB_REPOSITORY" > /dev/null 2>&1 || gh release create "$tag" --repo "$GITHUB_REPOSITORY" --prerelease --title 'Miasto Mistrzów · Windows · dziennik pakowania' --notes 'Plik techniczny, nie gra.'
cat > "$RUNNER_TEMP/dziennik.sh" <<'KONIEC'
f="$RUNNER_TEMP/dziennik-$GITHUB_RUN_NUMBER-$MM_STAGE.txt"; n=0; d=0
# plik jest publiczny: bez konta, licencji i adresów
czysc() { sed -i -E '/Licens|serial number|UnityConnect|logged in|Machine Id|Session Id|orrelation Id/Id; s/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+[.][A-Za-z]{2,}/(usunięte)/g' "$f"; }
while sleep 30; do
  n=$((n + 1))
  c=$(docker ps -q --no-trunc | head -1)
  # przebieg 11: Unity zajęło 12,5 GB pamięci i całe 15 GB wymiany po 5 minutach, a potem stało ponad 3 godziny. Po opróżnieniu źródeł obrazów na dysku jest ok. 77 GB:
  # gdy wymiany brakuje, dochodzi po 8 GB, najwyżej 32 GB; na grę zostaje ponad 44 GB
  while [ "$(awk '/^SwapFree/{print int($2/1048576)}' /proc/meminfo)" -lt 10 ] && [ "$d" -lt 4 ] && [ "$(df --output=avail -BG / | tail -1 | tr -dc 0-9)" -gt 52 ]; do
    d=$((d + 1)); s=/wymiana-gra-$d
    if sudo fallocate -l 8G "$s" && sudo chmod 600 "$s" && sudo mkswap "$s" > /dev/null && sudo swapon "$s"; then echo "BRAX_WYMIANA +8 GB, plik $d"; else echo "BRAX_WYMIANA nie dołożono pliku $d"; d=4; fi
  done >> "$f" 2>&1
  [ $((n % 2)) -eq 1 ] || { date -u; free -m | tail -2; df -h / unity-city | tail -2; uptime
    if [ -n "$c" ]; then
      g=$(find /sys/fs/cgroup -maxdepth 5 -type d -name "*$c*" 2>/dev/null | head -1)
      if [ -n "$g" ] && [ -e "$g/memory.high" ]; then
        [ "$(cat "$g/memory.high")" != max ] || echo 12800M | sudo tee "$g/memory.high" > /dev/null
        echo "BRAX_LIMIT miękki $(cat "$g/memory.high") twardy $(cat "$g/memory.max") teraz $(cat "$g/memory.current") wymiana $(cat "$g/memory.swap.current" 2>/dev/null) $(tr '\\n' ' ' < "$g/memory.events")"
      else echo 'BRAX_LIMIT brak miękkiego limitu'; fi
      [ -e "$RUNNER_TEMP/unity-koniec.txt" ] || { docker logs -f "$c" > "$RUNNER_TEMP/unity-koniec.txt" 2>&1 & }
      tail -n 3000 "$RUNNER_TEMP/unity-koniec.txt" 2>/dev/null | grep -E '^BRAX_|^Building |Failed to write|^Error building|Exception:' | grep -v '^BRAX_RES' | tail -5 | cut -c1-200
      echo "ostatnio: $(tail -n 2 "$RUNNER_TEMP/unity-koniec.txt" 2>/dev/null | tr '\\n' ' ' | cut -c1-240)"
    fi; echo; } >> "$f" 2>&1
  [ $((n % 4)) -ne 0 ] || czysc
  [ $((n % 4)) -ne 0 ] || timeout 50 gh release upload "$1" "$f" --repo "$GITHUB_REPOSITORY" --clobber > /dev/null 2>&1 || true
done
KONIEC
nohup bash "$RUNNER_TEMP/dziennik.sh" "$tag" > /dev/null 2>&1 &
'''
DZIENNIK_KONIEC = '''f="$RUNNER_TEMP/dziennik-$GITHUB_RUN_NUMBER-$MM_STAGE.txt"
{ echo "KONIEC UNITY: $WYNIK"; date -u; free -m | tail -2; df -h / unity-city | tail -2
  sudo dmesg | grep -iE 'oom|killed process|out of memory|btrfs.*error|I/O error' | tail -12 | cut -c1-300
  echo '--- ostatnie wiersze Unity'; tail -n 40 "$RUNNER_TEMP/unity-koniec.txt" | cut -c1-240; } >> "$f" 2>&1 || true
sed -i -E '/Licens|serial number|UnityConnect|logged in|Machine Id|Session Id|orrelation Id/Id; s/[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+[.][A-Za-z]{2,}/(usunięte)/g' "$f"
tail -n 60 "$f" || true
timeout 90 gh release upload miasto-mistrzow-windows-dziennik "$f" --repo "$GITHUB_REPOSITORY" --clobber || true
'''


def zadanie(potrzebne, warunek, etap, metoda, koniec):
    miejsce = krok('mm-data', 'Zwolnij rezerwową pamięć')
    stare = 'case "$MM_STAGE" in data) need=45 ;; android) need=30 ;; *) need=10 ;; esac'
    assert stare in miejsce['run']
    miejsce['run'] = miejsce['run'].replace(stare, 'need=42')
    dysk, zapis, po, pamiec = [], [], [], '30g'
    if etap == 'winmiasto':      # oryginały właściciela z jego animacjami, prosto z wydania „Postacie”
        # przebieg 7 skończył ten etap z 0,5 GB wolnego dysku jeszcze bez oryginałów (ok. 4 GB po wczytaniu), więc i tu projekt leży na dysku pakowanym w locie
        dysk = [{'name': 'Dysk projektu pakowany w locie', 'run': DYSK.replace('touch jednorazowa-maszyna.txt\n', '')}]
        for a, b in (('need=42', 'need=30'), ('avail=$(df --output=avail -BG / |', 'avail=$(df --output=avail -BG unity-city |')):
            assert miejsce['run'].count(a) == 1, a
            miejsce['run'] = miejsce['run'].replace(a, b)
        zapis = [{'name': 'Pobierz postacie właściciela', 'if': BEZ_ZAPISU, 'env': {'GH_TOKEN': '${{ github.token }}'}, 'run': 'python3 -u nasze/unity-tools/mistrzowie/windows/postacie_wlasciciela.py unity-city\ndf -h /\n'}]
    if etap in ('winmiasto', 'wingra'):      # stan pamięci i postęp obu etapów widać na bieżąco (przebieg 13 padł o 7:52, a wiadomo było dopiero dwie godziny później)
        # przebieg 14: przy wstawianiu mieszkańców zostało 0,9 GB wymiany, a na dysku było 37 GB, z czego projekt brał już tylko ok. 3; przy grze projekt rośnie o ponad 44
        zapis.append({'name': 'Dziennik poza maszyną', 'env': {'GH_TOKEN': '${{ github.token }}'}, 'run': DZIENNIK if etap == 'wingra' else DZIENNIK.replace('-gt 52 ]', '-gt 30 ]')})
        po = [{'name': 'Koniec dziennika: dlaczego Unity skończyło', 'if': "${{ always() && steps.unity_build.outcome != 'skipped' }}",
               'env': {'GH_TOKEN': '${{ github.token }}', 'WYNIK': '${{ steps.unity_build.outcome }}'}, 'run': DZIENNIK_KONIEC}]
    if etap == 'wingra':
        dysk = [{'name': 'Dysk projektu pakowany w locie', 'run': DYSK}]
        pamiec = '22g'      # więcej niż pamięć maszyny, jak w budowie na Androida: twardy limit nie zabija, pilnuje miękki z dziennika
        for a, b in (('need=42', 'need=26'), ('avail=$(df --output=avail -BG / |', 'avail=$(df --output=avail -BG unity-city |')):
            assert miejsce['run'].count(a) == 1, a
            miejsce['run'] = miejsce['run'].replace(a, b)
    kroki = [krok('mm-world', 'Runner disk check'), krok('mm-world', 'Set up Python'), krok('mm-world', 'Pobierz tylko narzędzia'),
             krok('mm-world', 'Sprawdź wersję narzędzi'), krok('mm-world', 'Prepare runner disk'), *dysk, krok('mm-world', id_='phases'), miejsce,
             nasze, nalozyc, krok('mm-world', id_='preflight'), krok('mm-world', id_='termin'), *zapis, unity(metoda, pamiec), *po,
             {'name': 'Raport: działka i lista nowości', 'if': "${{ always() && steps.unity_build.outcome != 'skipped' }}", 'uses': WYSLIJ,
              'with': {'name': 'raport-' + etap + '-${{ github.run_number }}', 'path': 'mistrzowie-evidence/', 'if-no-files-found': 'ignore'}}]
    return przerob({'needs': potrzebne, 'if': warunek, 'runs-on': 'ubuntu-22.04', 'timeout-minutes': 360,
                    'env': {'MISTRZOWIE_PIPELINE': J['mm-world']['env']['MISTRZOWIE_PIPELINE'],
                            'MM_ZAPISY': '${{ needs.start.outputs.baza }}', 'MM_STAGE': etap,
                            'BRAX_MONTAZ': '${{ needs.start.outputs.montaz }}'},
                    'steps': kroki + koniec})


jobs['win-miasto'] = zadanie(['start', 'mm-world'], "${{ !cancelled() && needs.mm-world.result == 'success' }}", 'winmiasto', 'Przygotuj',
                             [krok('mm-data', 'Zwolnij obraz Unity'), krok('mm-world', id_='saved')])
jobs['win-gra'] = zadanie(['start', 'win-miasto'], "${{ !cancelled() && needs.win-miasto.result == 'success' }}", 'wingra', 'Buduj', [
    {'name': 'Spakuj grę i plik do pobrania', 'run': '''sudo chown -R "$(id -u):$(id -g)" build
sudo docker image prune --all --force > /dev/null
# gra jest złożona; kopia projektu na tej jednorazowej maszynie oddaje miejsce na pliki do pobrania (zapis miasta zostaje w wydaniu)
test -s 'build/Windows/BRAXHORN Miasto Mistrzow/Miasto Mistrzow.exe'
sudo rm -rf unity-city/Library unity-city/Assets
df -h / build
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
jobs['win-proba'] = przerob({'needs': ['start'], 'runs-on': 'ubuntu-22.04', 'timeout-minutes': 90, 'steps': [
    krok('mm-world', 'Set up Python'), calosc, krok('mm-world', 'Prepare runner disk'),
    {'name': 'Nałóż pliki Windows i rozpakuj paczki', 'env': {'KLUCZ': SEKRET['KLUCZ']}, 'run': '''set -euo pipefail
python3 unity-tools/mistrzowie/windows/naloz_windows.py unity-city
python3 unity-tools/mistrzowie/windows/paczka_windows.py rozpakuj unity-city
df -h /
'''}, proba,
    {'name': 'Zdjęcia i raport próby', 'if': '${{ always() }}', 'uses': WYSLIJ,
     'with': {'name': 'raport-proba-${{ github.run_number }}', 'path': 'mistrzowie-evidence/', 'if-no-files-found': 'ignore'}}]})

gra = next(k for k in jobs['win-gra']['steps'] if k.get('id') == 'unity_build')['with']
gra['dockerCpuLimit'] = '3'
# przebieg 11: Unity samo zajmowało 3,6 GB, a cały proces 28 GB, bo na maszynie bez karty graficznej udaje ją program (llvmpipe) i każdy obraz oraz siatka miasta
# ląduje „na karcie”, czyli drugi raz w zwykłej pamięci. Pakowanie gry niczego nie rysuje; -nographics to zalecenie Unity dla maszyn bez karty (etap winmiasto zostaje bez zmian)
gra['customParameters'] = '-nographics'
# próba dotyczy montażu mieszkańców i restauracji; samo pakowanie zapisanego miasta jej nie potrzebuje
PROBA = False
if not PROBA:
    del jobs['win-proba']

# ---- próba końcówki (właściciel 24.12.2026: „sprawdzić całą końcówkę od razu”): mała gra z sześciu prawdziwych aut przechodzi przez TE SAME metody i skrypty co miasto
# (zamiana obrazów, podział danych, pakowanie Unity, części do pobrania), a potem program naprawdę startuje na Windowsie. Idzie obok, niczego nie wstrzymuje.
auta = copy.deepcopy(calosc)
auta['with']['sparse-checkout'] += '/public/assets/basis/\n/public/assets/cars-src/\n'
def koncowka(metoda, bez_karty):
    u = unity('Proba', '14g'); u.pop('if', None); u.pop('id', None)
    u['name'] = 'Unity · próba końcówki · ' + metoda; u['timeout-minutes'] = 60
    u['with'].update(unityVersion=proba['with']['unityVersion'], buildMethod='BraxWindowsKoncowka.' + metoda)
    if bez_karty:
        u['with']['customParameters'] = '-nographics'
    return u
jobs['win-koncowka'] = przerob({'needs': ['start'], 'runs-on': 'ubuntu-22.04', 'timeout-minutes': 150, 'steps': [
    krok('mm-world', 'Set up Python'), auta, krok('mm-world', 'Prepare runner disk'),
    {'name': 'Nałóż pliki Windows i wstaw auta', 'run': '''set -euo pipefail
python3 unity-tools/mistrzowie/windows/naloz_windows.py unity-city
python3 unity-tools/mistrzowie/prepare_kolekcja_aut.py
cp public/assets/cars-src/car_rev.glb unity-city/Assets/Source/Mistrzowie/Vehicles/
node="$(command -v node || ls /home/runner/runners/*/externals/node2*/bin/node /home/runner/actions-runner/*/externals/node2*/bin/node 2>/dev/null | tail -1)"; "$node" --version
"$node" unity-tools/mistrzowie/windows/ktx_na_png.mjs unity-city public/assets/basis
'''}, koncowka('Przygotuj', False), koncowka('Uruchom', True),
    {'name': 'Spakuj i rozpakuj jak gracz', 'run': '''set -euo pipefail
sudo chown -R "$(id -u):$(id -g)" build
ln -s . nasze
bash nasze/unity-tools/mistrzowie/windows/pakuj_gre.sh
( cd build/Windows/wydanie && sha256sum -c SUMY.txt )
mkdir build/rozpakowane
cat build/Windows/wydanie/gra.part* | tar -xzf - -C build/rozpakowane
test -s 'build/rozpakowane/BRAXHORN Miasto Mistrzow/Miasto Mistrzow.exe'
test -s 'build/rozpakowane/BRAXHORN Miasto Mistrzow/UnityPlayer.dll'
du -sh build/rozpakowane; ls -la build/Windows/wydanie
'''},
    {'name': 'Mała gra dla próby na Windowsie', 'uses': WYSLIJ, 'with': {'name': 'proba-koncowki-${{ github.run_number }}', 'path': 'build/rozpakowane/', 'if-no-files-found': 'error', 'retention-days': 3}}]})
jobs['win-start'] = {'needs': ['win-koncowka'], 'runs-on': 'windows-2022', 'timeout-minutes': 25, 'steps': [
    {'name': 'Pobierz małą grę', 'uses': 'actions/download-artifact@d3f86a106a0bac45b974a628896c90dbdf5c8093', 'with': {'name': 'proba-koncowki-${{ github.run_number }}', 'path': 'gra'}},
    {'name': 'Uruchom program na Windowsie', 'shell': 'pwsh', 'run': '''$exe = Get-ChildItem gra -Recurse -Filter 'Miasto Mistrzow.exe' | Select-Object -First 1
$log = Join-Path $PWD 'gracz.log'
$p = Start-Process $exe.FullName -ArgumentList '-force-d3d11-warp','-screen-width','1280','-screen-height','720','-screen-fullscreen','0','-logFile',"`"$log`"" -PassThru
Start-Sleep 100
$zyje = -not $p.HasExited
Add-Type -AssemblyName System.Windows.Forms,System.Drawing
$b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds; $o = New-Object System.Drawing.Bitmap $b.Width,$b.Height
[System.Drawing.Graphics]::FromImage($o).CopyFromScreen(0,0,0,0,$o.Size); $o.Save((Join-Path $PWD 'ekran.png'))
if ($zyje) { $p.Kill() } else { Write-Host "kod wyjscia $($p.ExitCode)" }
Get-Content $log -TotalCount 60; Write-Host '...'
Select-String -Path $log -Pattern 'Exception|Error|Crash|missing' | Select-Object -First 40 | ForEach-Object { $_.Line }
Write-Host "BRAX_START program dziala po 100 s: $zyje"
if (-not $zyje) { exit 1 }
'''},
    {'name': 'Ekran i dziennik programu', 'if': '${{ always() }}', 'uses': WYSLIJ, 'with': {'name': 'raport-start-${{ github.run_number }}', 'path': 'gracz.log\nekran.png\n', 'if-no-files-found': 'ignore'}}]}

wynik = {
    'name': 'Miasto Mistrzów — Windows',
    'run-name': 'Miasto Mistrzów — Windows — ${{ github.run_number }}',
    'on': {'workflow_dispatch': {}},
    'permissions': {'contents': 'write', 'actions': 'read'},
    'concurrency': {'group': 'mistrzowie-windows', 'cancel-in-progress': False},
    'jobs': jobs,
}


class D(yaml.SafeDumper):
    def ignore_aliases(self, _):
        return True


D.add_representer(str, lambda d, s: d.represent_scalar('tag:yaml.org,2002:str', s, style='|' if '\n' in s else None))
tekst = yaml.dump(wynik, Dumper=D, sort_keys=False, allow_unicode=True, width=4000).replace("'on':", 'on:', 1)
assert 'mm-zapisy' not in tekst and 'gpt/miasto' not in tekst and 'mistrzowie-apk' not in tekst.split('jobs:')[0], 'odwołanie do ścieżki wykonawcy'
assert 'inputs.' not in tekst, 'nieznane ustawienie formularza'
assert 'ci_machines.py prepare' not in tekst and 'ci_machines.py save' not in tekst, 'zapis poza naszą ścieżką'
DO.write_text('# MIASTO MISTRZÓW NA WINDOWS. Plik tworzy unity-tools/mistrzowie/windows/zrob_workflow.py (tam opis nazwy). Start tylko ręczny.\n' + tekst, encoding='utf-8')
print('zapisane', DO.relative_to(KORZEN), len(tekst), 'zadania', list(jobs))
