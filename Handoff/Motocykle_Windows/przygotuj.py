"""BRAXHORN CITY. Weryfikacja pobranych modeli i scalanie podzielonych plików."""
from pathlib import Path
import sys,hashlib,os,shutil,tempfile
base=Path(__file__).resolve().parent
def sha(f):
 h=hashlib.sha256()
 with f.open('rb') as raw:
  for b in iter(lambda:raw.read(1024**2),b''): h.update(b)
 return h.hexdigest()
def check(d):
 count=0
 for line in (d/'SHA256.txt').read_text(encoding="utf-8-sig").splitlines():
  if not line.strip():continue
  checksum,rel=line.strip().split(maxsplit=1)
  path=(d/rel).resolve()
  if d not in path.parents:raise ValueError(rel)
  if path.exists():
   if sha(path)!=checksum:raise SystemExit(f'Zmieniony plik {path}. Zachowano obecną wersję.')
  else:
   parts=base/'_parts'/d.name/rel
   pieces=sorted(parts.parent.glob(parts.name+'.part[0-9][0-9]'))
   if not pieces:raise FileNotFoundError(f'Pobierz cały katalog ze wszystkimi częściami dla {path}')
   path.parent.mkdir(parents=True,exist_ok=True)
   with tempfile.NamedTemporaryFile(dir=path.parent,delete=False) as t:
    save=Path(t.name)
    for p in pieces:
     with p.open('rb') as src:shutil.copyfileobj(src,t)
   try:
    if sha(save)!=checksum:raise ValueError(f'Błąd weryfikacji części pliku {path.name}')
    if path.exists():raise FileExistsError(path)
    save.replace(path)
   finally:
    if save.exists():save.unlink()
  count+=1
 print(f'{d.name}   OK   {count} plików')
if __name__=='__main__':
 options={d.parent.name:d.parent for d in base.glob('*/SHA256.txt')}
 if not options:raise SystemExit('Brak plików SHA256.txt')
 for name in (sys.argv[1:] or sorted(options)):
  if name not in options:raise SystemExit('Wybierz model spośród '+', '.join(options))
  check(options[name])

