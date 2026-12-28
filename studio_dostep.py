#!/usr/bin/env python3
"""BRAXHORN Character Lab 71 | pełna wersja dla zespołu
python3 studio_dostep.py otworz ~/CharacterLab71
python3 studio_dostep.py otworz <czat> ~/CharacterLab71
python3 studio_dostep.py start ~/CharacterLab71
python3 studio_dostep.py klucz <nowy-czat>
python3 studio_dostep.py udostepnij <twój-czat> <nowy-czat> <plik-publiczny.pem>
"""
import hashlib, json, os, re, subprocess as sp, sys, tarfile, tempfile
from pathlib import Path

TU = Path(__file__).resolve().parent
TAJNE = Path.home() / '.braxhorn'
GALAZ = 'character-lab-claude'
DANE = TU / 'studio'
SPIS = DANE / 'spis.json'

def nazwa(n):
    if not re.fullmatch(r'[a-z0-9-]{2,30}', n):
        raise SystemExit('Nazwa czatu powinna mieć od 2 do 30 małych liter, cyfr lub myślników.')
    return n

def openssl(*args, data=None):
    p = sp.run(['openssl', *map(str,args)], input=data, capture_output=True)
    if p.returncode:
        raise SystemExit('Nie udało się wykonać operacji OpenSSL. Sprawdź klucz tego czatu i wersję OpenSSL.')
    return p.stdout

def skrot(b):
    return hashlib.sha256(b).hexdigest()

def klucz(n):
    TAJNE.mkdir(mode=0o700, parents=True, exist_ok=True)
    pr = TAJNE / (n+'.key')
    folder = TU / 'klucze'
    pub = folder / (n+'.pem')
    if not pr.exists():
        if (TU/'dostep'/(n+'.json')).exists() or pub.exists():
            raise SystemExit('Ta nazwa ma już klucz. Wróć do właściwego środowiska albo wybierz nową nazwę.')
        with pr.open('xb') as f:
            f.write(openssl('genpkey','-algorithm','RSA','-pkeyopt','rsa_keygen_bits:3072'))
        pr.chmod(0o600)
    folder.mkdir(exist_ok=True)
    pem = openssl('pkey','-in',pr,'-pubout')
    if pub.exists() and pub.read_bytes()!=pem:
        raise SystemExit('Inny klucz pod tą nazwą. Nie nadpisano.')
    pub.write_bytes(pem)
    print('Do repozytorium dodaj tylko',pub)
    print('Odcisk SHA-256',skrot(openssl('pkey','-pubin','-outform','DER',data=pem)))

OAEP = ['-pkeyopt','rsa_padding_mode:oaep','-pkeyopt','rsa_oaep_md:sha256']

def prawo(n):
    pr = TAJNE / (n+'.key')
    plik = TU / 'dostep' / (n+'.json')
    if not pr.is_file() or not plik.is_file():
        raise SystemExit('Brak lokalnego klucza lub przydziału. Sprawdź README.md i pobierz aktualną wersję.')
    d = json.loads(plik.read_bytes())
    b = SPIS.read_bytes()
    if d['galaz']!=GALAZ or d['spis_sha256']!=skrot(b) or d['paczka']!=json.loads(b)['paczka']:
        raise SystemExit('Plik dostępu i spis pochodzą z różnych wersji. Pobierz pełną gałąź.')
    if skrot(openssl('pkey','-in',pr,'-pubout','-outform','DER'))!=d['odbiorca_sha256']:
        raise SystemExit('To inny klucz czatu. Nie zastępuj oryginału.')
    aes = openssl('pkeyutl','-decrypt','-inkey',pr,*OAEP,data=bytes.fromhex(d['klucz']))
    if len(aes)!=32:
        raise SystemExit('Błędna długość klucza paczki.')
    return aes

def automatycznie():
    for f in sorted((TU / 'dostep').glob('*.json')):
        pr=TAJNE/(nazwa(f.stem)+'.key')
        if pr.is_file() and skrot(openssl('pkey','-in',pr,'-pubout','-outform','DER'))==json.loads(f.read_bytes())['odbiorca_sha256']:
            return f.stem
    raise SystemExit('Nie ma tu klucza zespołu z przydziałem. Nowy czat rejestruje się raz według README.md.')

def udostepnij(n, nowy, plik):
    aes = prawo(n)
    doc = TU / 'dostep' / (nowy+'.json')
    if doc.exists():
        raise SystemExit('Ten przydział już istnieje. Nie nadpisano.')
    pem=Path(plik).read_bytes()
    if not pem.strip().startswith(b'-----BEGIN PUBLIC KEY-----') or b'PRIVATE KEY' in pem:
        raise SystemExit('Podaj wyłącznie klucz publiczny odbiorcy.')
    otwarty=openssl('pkey','-pubin','-outform','DER',data=pem)
    if len(otwarty)<398:
        raise SystemExit('Użyj klucza RSA 3072 z polecenia klucz.')
    ident=skrot(otwarty)
    print('Odbiorca',nowy,'SHA-256',ident)
    if input('Po porównaniu odcisku z kluczem wykonawcy wpisz nazwę jego czatu: ').strip()!=nowy:
        raise SystemExit('Anulowano.')
    with tempfile.TemporaryDirectory() as tmp:
        pub=Path(tmp)/'publiczny.der'
        pub.write_bytes(otwarty)
        zaszyfrowany=openssl('pkeyutl','-encrypt','-pubin','-keyform','DER','-inkey',pub,*OAEP,data=aes)
    d=dict(paczka=json.loads(SPIS.read_bytes())['paczka'],klucz=zaszyfrowany.hex(),galaz=GALAZ,
           spis_sha256=skrot(SPIS.read_bytes()),odbiorca_sha256=ident)
    with doc.open('x',encoding='utf-8') as f:
        json.dump(d,f,indent=1)
        f.write('\n')
    print('Na gałąź',GALAZ,'dodaj wyłącznie',doc)

def otworz(n, cel):
    cel = Path(cel).expanduser().resolve()
    if TU==cel or TU in cel.parents:
        raise SystemExit('Wybierz pusty folder poza repozytorium.')
    if cel.exists() and (not cel.is_dir() or any(cel.iterdir())):
        raise SystemExit('Wskaż nowy lub pusty folder.')
    aes=prawo(n)
    spis=json.loads(SPIS.read_bytes())
    cel.parent.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory(dir=cel.parent) as tmp:
        tmp=Path(tmp)
        folder=tmp/'studio'
        folder.mkdir()
        dane=tmp/'paczka.bin'
        with dane.open('wb') as fp:
            for k in spis['kawalki']:
                if not re.fullmatch(r'studio-\d{3}\.bin',k['n']):
                    raise SystemExit('Nieprawidłowa część pakietu.')
                b=(DANE/k['n']).read_bytes()
                if len(b)!=k['b'] or skrot(b)!=k['h']:
                    raise SystemExit('Uszkodzona część '+k['n'])
                fp.write(b)
        # openssl enc z parametrem -K nie pyta o hasło. Nie zapisuj tej komendy do logów.
        q=sp.Popen(['openssl','enc','-d','-aes-256-cbc','-K',aes.hex(),'-iv',spis['iv'],'-in',str(dane)], stdout=sp.PIPE)
        ile=0
        try:
            with tarfile.open(fileobj=q.stdout,mode='r|gz') as t:
                for m in t:
                    c=(folder/m.name).resolve()
                    if not m.isfile() or folder not in c.parents:
                        raise SystemExit('Niepoprawna ścieżka pliku w paczce.')
                    c.parent.mkdir(parents=True,exist_ok=True)
                    with c.open('xb') as f, t.extractfile(m) as r:
                        while b:=r.read(1<<20):
                            f.write(b)
                    ile+=1
            q.stdout.read()
        finally:
            q.stdout.close()
            if q.poll() is None and sys.exc_info()[0] is not None:
                q.terminate()
            q.wait()
        if q.returncode or ile!=spis['plikow']:
            raise SystemExit('Niepełne studio. Sprawdź wersję i spis.')
        for path in ['START.cmd','serwer.ps1','www/index.html','www/kolekcja/index.html','www/przymiarka/atleta-baza.glb','src/build.mjs']:
            if not (folder/path).is_file():
                raise SystemExit('Brak '+path)
        if cel.exists():
            cel.rmdir()
        folder.rename(cel)
    print('GOTOWE',ile,'plików w',cel)
    print('Uruchom START.cmd albo python3 studio_dostep.py start',cel)

def start(cel):
    katalog = Path(cel).expanduser().resolve() / 'www'
    if not (katalog / 'index.html').is_file():
        raise SystemExit('Brak rozpakowanego studia w podanym folderze.')
    print('Studio http://127.0.0.1:41771/index.html',flush=True)
    print('Kolekcja http://127.0.0.1:41771/kolekcja/',flush=True)
    sp.run([sys.executable,'-I','-m','http.server','41771','--bind','127.0.0.1','--directory',str(katalog)], check=True)

if __name__=='__main__':
    os.umask(0o077)
    a=sys.argv[1:]
    if len(a)==2 and a[0]=='klucz':klucz(nazwa(a[1]))
    elif len(a)==2 and a[0]=='otworz':otworz(automatycznie(),a[1])
    elif len(a)==3 and a[0]=='otworz':otworz(nazwa(a[1]),a[2])
    elif len(a)==4 and a[0]=='udostepnij':udostepnij(nazwa(a[1]),nazwa(a[2]),a[3])
    elif len(a)==2 and a[0]=='start':start(a[1])
    else:raise SystemExit(__doc__)
