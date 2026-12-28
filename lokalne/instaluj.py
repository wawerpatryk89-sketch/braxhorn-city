"""Python 3.10+, Node.js 18+. Weryfikacja przed rozpakowaniem i po kompresji."""
import argparse
import hashlib
import json
import os
import shutil
import subprocess
import tarfile
import tempfile
import urllib.request
from pathlib import Path
from sumy import MODULY, PLIKI

ROOT=Path(__file__).resolve().parent
DEST=ROOT/'modules'
NPM='https://registry.npmjs.org/'
HF='https://huggingface.co/rhasspy/piper-voices/resolve/main/pl/pl_PL/'
LIBS=[
 ('onnxruntime-web','onnxruntime-web-1.18.0.tgz',{'ort.js':'dist/ort.wasm.min.js','ort-wasm-simd.wasm':'dist/ort-wasm-simd.wasm'}),
 ('@diffusionstudio/piper-wasm','diffusionstudio-piper-wasm-1.0.0.tgz',{'pl.'+e:'build/piper_phonemize.'+e for e in ['js','data','wasm']}),
 ('@fontsource-variable/manrope','fontsource-variable-manrope-6.0.0.tgz',{s+'.woff2':'files/manrope-'+s+'-wght-normal.woff2' for s in ['latin','latin-ext']})
]
def ok(f,h):
    if not f.is_file() or f.is_symlink():return False
    return hashlib.sha256(f.read_bytes()).hexdigest()==h

def prepare(folder,src=None,check=False):
    def get(name,url):
        print('Przygotowuję',name,flush=True)
        file=folder/name
        if src:
            file=src/name
        else:
            with urllib.request.urlopen(url,timeout=180) as resp,file.open('wb') as f:
                shutil.copyfileobj(resp,f)
        if not ok(file,PLIKI[name]):raise ValueError('Niezgodna suma źródła '+name)
        return file
    pending={n for n,h in MODULY.items() if not ok(DEST/n,h)}
    if check and pending:raise ValueError('Brak lub zmiana danych: '+', '.join(sorted(pending)))
    for pkg,name,files in LIBS:
        if not pending.intersection(files):continue
        tarname=name.replace('diffusionstudio-','').replace('fontsource-variable-','')
        p=get(name,NPM+pkg+'/-/'+tarname)
        with tarfile.open(p,'r:gz') as archive:
            for n,member in files.items():
                (folder/n).write_bytes(archive.extractfile('package/'+member).read())
        if 'pl.js' in files:
            s=(folder/'pl.js').read_text(encoding='utf8')
            a=s.index('{"files":')
            m,b=json.JSONDecoder().raw_decode(s[a:])
            data=(folder/'pl.data').read_bytes()
            entries=[];blob=bytearray()
            for f in m['files']:
                n=f['filename']
                if n.endswith('_dict') and n.split('/')[-1] not in ['pl_dict','en_dict']:continue
                x,y=f['start'],f['end']
                f['start']=len(blob);blob.extend(data[x:y]);f['end']=len(blob)
                entries.append(f)
            js=json.dumps(dict(files=entries,remote_package_size=len(blob)),separators=(',',':'))
            (folder/'pl.data').write_bytes(blob)
            (folder/'pl.js').write_bytes((s[:a]+js+s[a+b:]).encode())
    for role in ('gosia','darkman','mc_speech'):
        if role+'.bin' not in pending:continue
        name='pl_PL-'+role+'-medium.onnx'
        p=get(role+'.'+name,HF+role+'/medium/'+name)
        subprocess.run(['node',str(ROOT/'pakuj.cjs'),str(p),str(folder/(role+'.bin'))],check=True)
    for n in pending:
        if not ok(folder/n,MODULY[n]):raise ValueError('Niezgodna suma modułu '+n)
    for n in pending:os.replace(folder/n,DEST/n)
    print('Gotowe. Sprawdzono',len(MODULY),'plików. Użyj node glos.cjs --lista')

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('--sprawdz',action='store_true',help='Tylko kontrola lokalnych danych bez pobierania')
    p.add_argument('--zrodla',type=Path,help='Lokalny folder z pobranymi paczkami i ONNX, z nazwami z sumy.py')
    a=p.parse_args()
    try:
        DEST.mkdir(exist_ok=True)
        if DEST.is_symlink():raise ValueError('Katalog modules jest linkiem')
        with tempfile.TemporaryDirectory(dir=ROOT) as temp:prepare(Path(temp),a.zrodla,a.sprawdz)
    except (ValueError,OSError,subprocess.CalledProcessError,tarfile.TarError) as e:
        raise SystemExit('STOP — '+str(e))
