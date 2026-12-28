#!/usr/bin/env python3
"""Dostęp do BRAXHORN Character Lab 71 z pełną kolekcją i źródłami.
    python3 studio_dostep.py otworz <folder>   otwiera studio w pustym katalogu poza projektem
    python3 studio_dostep.py zrodlo <kopia> <folder>   otwiera już pobraną gałąź character-lab
    python3 studio_dostep.py otworz <czat> <folder>   zgodność ze starszą komendą
    python3 studio_dostep.py start  <folder>          3. włącza studio: http://127.0.0.1:41771/index.html
    python3 studio_dostep.py zdjecie <folder> ustawienia.json obraz.jpg [front|side|back|face|headSide|headBack]
                                                      zdjęcie postaci bez okna (Linux, Playwright i Chrome)

<czat> to nazwa Twojego czatu małymi literami, na przykład: kamil, monika, artur.
Klucz prywatny zostaje tylko u Ciebie w ~/.braxhorn/. Nigdy go nie wypychać ani nie wklejać do czatu. Otwartego studia nie wrzucać do repozytorium.
Potrzebny jest Python 3.8+ oraz Git. Istniejące klucze wykorzystują też OpenSSL."""
import hashlib, json, os, re, subprocess as sp, sys, tarfile, tempfile
from pathlib import Path

TU = Path(__file__).resolve().parent; GALAZ = 'character-lab-wykonawcy'; TAJNE = Path.home() / '.braxhorn'
SW = ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--no-sandbox', '--no-proxy-server']


def nazwa(n):
    if not re.fullmatch(r'[a-z0-9-]{2,30}', n): raise SystemExit('Nazwa czatu: małe litery, cyfry i myślnik.')
    return n


def klucz(n):
    TAJNE.mkdir(mode=0o700, exist_ok=True); pr = TAJNE / (n + '.key'); pub = TU / 'klucze' / (n + '.pem'); pub.parent.mkdir(exist_ok=True)
    if not pr.exists() and (pub.exists() or (TU / 'dostep' / (n + '.json')).exists()):
        raise SystemExit('Ta nazwa jest zajęta. Użyj oryginalnego środowiska albo nowej nazwy czatu.')
    if not pr.exists():
        os.umask(0o077); sp.run(['openssl', 'genpkey', '-algorithm', 'RSA', '-pkeyopt', 'rsa_keygen_bits:3072', '-out', str(pr)], check=True, capture_output=True); pr.chmod(0o600)
    pem = sp.run(['openssl', 'pkey', '-in', str(pr), '-pubout'], check=True, capture_output=True).stdout
    if pub.exists() and pub.read_bytes().replace(b'\r\n', b'\n') != pem.replace(b'\r\n', b'\n'):
        raise SystemExit('Ta nazwa ma już inny klucz publiczny. Nie nadpisano.')
    pub.write_bytes(pem); pub.chmod(0o644)
    print('Wypchnij na claude/mm-windows-20261222 TYLKO ten plik:', pub, '\nPełna wersja: character-lab-claude, instrukcja w README.md.')


def git(*a, **k): return sp.run(['git', '-C', str(TU), *a], check=True, capture_output=True, **k).stdout



def zespol(cel, nazwa_czatu=None):
    from studio_zespol import open_team, registered
    kto = registered(TU / 'dostep', TAJNE, nazwa_czatu)
    if kto is None:
        open_team(cel)
    else:
        otworz(kto, cel)

def otworz(n, cel):
    from studio_zespol import target, finish
    dest = target(cel)
    with tempfile.TemporaryDirectory(dir=dest.parent) as tmp:
        stage = Path(tmp) / 'studio'
        pobierz(n, stage)
        finish(stage, dest)


def pobierz(n, cel):
    pr, moj = TAJNE / (n + '.key'), TU / 'dostep' / (n + '.json')
    if not pr.exists(): raise SystemExit('Nie ma Twojego klucza. Najpierw: studio_dostep.py klucz ' + n)
    if not moj.exists(): raise SystemExit('Jeszcze nie ma dostep/' + n + '.json. Zrób git pull za chwilę.')
    cel = Path(cel).resolve(); cel.mkdir(parents=True, exist_ok=True)
    if any(cel.iterdir()): raise SystemExit('Folder nie jest pusty: ' + str(cel))
    d = json.loads(moj.read_bytes())
    d = d.get('pelne', d)
    galaz = d.get('galaz', GALAZ)
    if galaz not in (GALAZ, 'character-lab-claude'):
        raise SystemExit('Nieznana gałąź studia.')
    git('fetch', '--depth=1', 'origin', galaz)
    wersja = git('rev-parse', 'FETCH_HEAD', text=True).strip()
    b_spisu = git('show', wersja + ':studio/spis.json')
    if galaz == 'character-lab-claude' and hashlib.sha256(b_spisu).hexdigest() != d.get('spis_sha256'):
        raise SystemExit('Inny spis studia. Pobierz aktualne przydziały z gałęzi character-lab-claude.')
    spis = json.loads(b_spisu)
    if d['paczka'] != spis['paczka']: raise SystemExit('Studio ma nowszą paczkę niż Twój dostęp. Poczekaj na odświeżenie dostep/' + n + '.json.')
    aes = sp.run(['openssl', 'pkeyutl', '-decrypt', '-inkey', str(pr), '-pkeyopt', 'rsa_padding_mode:oaep', '-pkeyopt', 'rsa_oaep_md:sha256'], input=bytes.fromhex(d['klucz']), check=True, capture_output=True).stdout
    tmp = cel / '_paczka.bin'
    with open(tmp, 'wb') as f:
        for i, k in enumerate(spis['kawalki']):
            b = git('cat-file', 'blob', wersja + ':studio/' + k['n'])
            if hashlib.sha256(b).hexdigest() != k['h']: raise SystemExit('Uszkodzona część ' + k['n'])
            f.write(b); print('część', i + 1, 'z', len(spis['kawalki']), flush=True)
    q = sp.Popen(['openssl', 'enc', '-d', '-aes-256-cbc', '-K', aes.hex(), '-iv', spis['iv'], '-in', str(tmp)], stdout=sp.PIPE); ile = 0
    with tarfile.open(fileobj=q.stdout, mode='r|gz') as t:
        for m in t:
            c = (cel / m.name).resolve()
            if not m.isfile() or cel not in c.parents: raise SystemExit('Zła ścieżka w paczce: ' + m.name)
            c.parent.mkdir(parents=True, exist_ok=True)
            with open(c, 'wb') as w, t.extractfile(m) as r:
                while x := r.read(1 << 20): w.write(x)
            ile += 1
    q.stdout.read(); q.wait(); tmp.unlink()
    if q.returncode: raise SystemExit('Nie udało się otworzyć całej paczki.')
    if ile != spis['plikow']: raise SystemExit('Niepełne: %d z %d plików' % (ile, spis['plikow']))



def serwer(cel): return [sys.executable, '-I', '-m', 'http.server', '41771', '--bind', '127.0.0.1', '--directory', str(Path(cel).resolve() / 'www')]


def zdjecie(cel, ust, obraz, widok='front'):
    from playwright.sync_api import sync_playwright
    import shutil, time
    w = json.loads(Path(ust).read_text(encoding='utf-8')); s = sp.Popen(serwer(cel), stdout=sp.DEVNULL, stderr=sp.DEVNULL); time.sleep(1.5)
    try:
        with sync_playwright() as p:
            ch = shutil.which('google-chrome') or shutil.which('chromium') or shutil.which('chromium-browser')
            b = p.chromium.launch(headless=True, args=SW, **({'executable_path': ch} if ch else {})); pg = b.new_page(viewport={'width': 1280, 'height': 860})
            pg.goto('http://127.0.0.1:41771/index.html', wait_until='domcontentloaded'); pg.wait_for_timeout(9000)
            brak = pg.evaluate("""w=>{const brak=[];for(const [id,v] of Object.entries(w)){const e=document.getElementById(id)||document.querySelector('input[aria-label="'+id+'"]');if(!e){brak.push(id);continue}
              if(e.type==='checkbox'){if(e.checked!==v)e.click();continue} if(typeof v==='number'&&e.tagName==='SELECT')e.selectedIndex=v;else e.value=v;e.dispatchEvent(new Event('input',{bubbles:true}));e.dispatchEvent(new Event('change',{bubbles:true}))}return brak}""", w)
            pg.evaluate("v=>document.querySelector('[data-view='+v+']').click()", widok); pg.wait_for_timeout(9000); pg.evaluate("()=>document.querySelectorAll('dialog[open]').forEach(d=>d.close())"); pg.wait_for_timeout(500)
            pg.screenshot(path=obraz, type='jpeg', quality=88, timeout=90000); b.close(); print('zdjęcie', obraz, '| nieznane ustawienia:', brak or 'brak')
    finally: s.terminate()


if __name__ == '__main__':
    os.umask(0o077)
    a = sys.argv[1:]
    if len(a) == 2 and a[0] == 'klucz': klucz(nazwa(a[1]))
    elif len(a) == 2 and a[0] == 'otworz': zespol(a[1])
    elif len(a) == 3 and a[0] == 'otworz': zespol(a[2], nazwa(a[1]))
    elif len(a) == 3 and a[0] == 'zrodlo':
        from studio_zespol import open_team
        open_team(a[2], a[1])
    elif len(a) == 2 and a[0] == 'start': print('http://127.0.0.1:41771/index.html'); sp.run(serwer(a[1]))
    elif len(a) in (4, 5) and a[0] == 'zdjecie': zdjecie(*a[1:])
    else: raise SystemExit(__doc__)
