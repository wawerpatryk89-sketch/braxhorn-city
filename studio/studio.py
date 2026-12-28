"""Studio Sound PL. Koordynacja pracy autora, wykonawcy Windows i Codexa."""
import argparse
import csv
import io
import json
import os
import sys
import tempfile
import zipfile
from pathlib import Path
from silnik import ROOT, SETS, check, key, clean_path, parse_csv, filename, prompt, role_table, emotions

DIALOG=["postać","tekst","nazwa pliku"]
EVENT=["zestaw","postać","nazwa pliku","start_ms","głośność_db"]
EMOTION=["nazwa pliku","emocja","tempo"]

def roster(root):
    with clean_path(root,"postacie.csv").open(encoding="utf-8-sig",newline="") as f:
        rows=csv.reader(f,strict=True)
        check(next(rows,None)==["postać"],"Sprawdź postacie.csv")
        table={}
        for row in rows:
            if not row:continue
            check(len(row)==1 and row[0].strip() and key(row[0].strip()) not in table,"Błędna lub podwójna postać")
            table[key(row[0].strip())]=row[0].strip()
    check(table,"Brak postaci")
    return table

def init(root):
    roster(root)
    for file,cols in [("teksty.csv",DIALOG),("scena.csv",EVENT)]:
        p=clean_path(root,file)
        if not p.exists():
            with p.open("x",encoding="utf-8-sig",newline="") as out:
                csv.writer(out).writerow(cols)
            print("Utworzono",file)
    return 0

def lines(root,group,roles):
    result={}
    for tag,(actor,line,name) in parse_csv(root,group,DIALOG):
        k=key(actor.strip())
        check(k in roles,tag+" — nieznana postać")
        check(not any(x in line for x in "[]") and all(ch.isprintable() or ch in "\n\t" for ch in line),tag+" — wpisz wyłącznie tekst mówiony")
        name=filename(name,tag)
        check(key(name) not in result,tag+" — nazwa pliku powtarza się")
        prompt(None,line) # wyłącznie oszacowanie długości, bez zapisania lub użycia ID
        result[key(name)]=(roles[k],line,name)
    return result

def validate(root,production=False):
    roles=roster(root)
    cache={"teksty":lines(root,"teksty",roles)}
    check(emotions(root).keys()<=cache["teksty"].keys(),"emocje.csv wymienia plik, którego nie ma w teksty.csv")
    path=clean_path(root,"scena.csv")
    timeline=[]
    if path.exists():
        raw=path.read_text(encoding="utf-8-sig")
        reader=csv.reader(io.StringIO(raw,newline=""),delimiter=";" if ";" in raw.split("\n")[0] else ",",strict=True)
        check(next(reader,None)==EVENT,"Sprawdź nagłówek scena.csv")
        for i,row in enumerate(reader,2):
            if not row or not any(c.strip() for c in row):continue
            tag=f"scena.csv, wiersz {i}"
            check(len(row)==5,tag+" — oczekuję 5 pól")
            group,actor,name,start,db=[c.strip() for c in row]
            check(group in SETS,tag+" — nieznany zestaw")
            # Próbki demonstracyjne zawsze zostają w studiu.
            if production and group!="teksty":continue
            if group not in cache:cache[group]=lines(root,group,roles)
            line=cache[group].get(key(filename(name,tag)))
            check(line and key(line[0])==key(actor),tag+" — błędna rola lub nazwa WAV")
            start=int(start);db=float(db.replace(",","."))
            check(0<=start<900000 and -60<=db<=12,tag+" — start lub głośność poza zakresem")
            timeline.append((group,line[0],line[2],start,db))
    return cache["teksty"], timeline

def csv_data(cols,rows):
    buf=io.StringIO(newline="")
    out=csv.writer(buf)
    out.writerow(cols)
    out.writerows(rows)
    return buf.getvalue().encode("utf-8-sig")

def export(root):
    entries,events=validate(root,True)
    check(entries,"Brak tekstów do przekazania")
    out=clean_path(root,"Do_Sound.zip")
    with zipfile.ZipFile(out,"x",compression=zipfile.ZIP_DEFLATED) as z:
        z.writestr("teksty.csv",csv_data(DIALOG,entries.values()))
        z.writestr("scena.csv",csv_data(EVENT,events))
        if clean_path(root,"emocje.csv").is_file():
            z.writestr("emocje.csv",clean_path(root,"emocje.csv").read_bytes())
    print(out.name,"• kwestie",len(entries),"• wejścia",len(events))

def import_set(root,path,replace=False):
    with tempfile.TemporaryDirectory(dir=root) as td:
        tmp=Path(td)
        (tmp/"postacie.csv").write_bytes(clean_path(root,"postacie.csv").read_bytes())
        with zipfile.ZipFile(path) as z:
            names=sorted(z.namelist())
            check(names in (["scena.csv","teksty.csv"],["emocje.csv","scena.csv","teksty.csv"]),"Oczekiwano scena.csv, teksty.csv i ewentualnie emocje.csv")
            for info in z.infolist():
                check(info.file_size<=16000000,"Zbyt duży CSV")
                (tmp/info.filename).write_bytes(z.read(info))
        lineset,events=validate(tmp)
        check(lineset and all(e[0]=="teksty" for e in events),"Pusta lub demonstracyjna paczka")
        if "emocje.csv" not in names:
            check(not clean_path(root,"emocje.csv").exists(),"Projekt ma emocje.csv, a paczka nie. Dołącz emocje.csv do paczki.")
        dest=[clean_path(root,n) for n in ("teksty.csv","scena.csv","emocje.csv") if n in names]
        glosy=clean_path(root,"glosy.csv")
        if glosy.exists():
            from silnik import jobs
            for f in [glosy,clean_path(root,"interpretacja.json")]:
                (tmp/f.name).write_bytes(f.read_bytes())
            jobs("teksty",tmp)
        old={p:p.read_bytes() for p in dest if p.exists()}
        if all(p in old and old[p]==(tmp/p.name).read_bytes() for p in dest):
            print("Pliki są już aktualne.")
            return
        if clean_path(root,"Stan/teksty").exists():
            check(not any((root/"Stan/teksty").glob("*.lock")),"W toku jest zlecenie produkcyjne")
        check(not old or replace,"Docelowe CSV już istnieją. Po sprawdzeniu pełnej listy użyj --zastap. Powstanie kopia.")
        if old:
            backup=Path(tempfile.mkdtemp(prefix="Poprzednie-",dir=root))
            for p,b in old.items():(backup/p.name).write_bytes(b)
            print("Kopia poprzednich CSV",backup.name)
        moved=[]
        try:
            for p in dest:
                os.replace(tmp/p.name,p)
                moved.append(p)
        except Exception:
            for p in moved:
                if p in old:p.write_bytes(old[p])
                else:p.unlink(missing_ok=True)
            raise
        print("Przyjęto pełną listę • kwestie",len(lineset),"• wejścia",len(events))

def status(root):
    roles=roster(root)
    private=clean_path(root,"glosy.csv").is_file()
    if private:
        actual=role_table(root)
        check(roles.keys()<=actual.keys(),"W prywatnej tabeli brakuje profili")
    print("Postacie",len(roles),"• lokalne przypisania Sound", "tak" if private else "brak")
    if not clean_path(root,"teksty.csv").exists():
        print("Rozpocznij pracę poleceniem studio.py start")
        return
    entries,events=validate(root)
    print("Kwestie do gry",len(entries),"• zdarzenia na osi",len(events),"• z emocją i tempem",len(emotions(root)))
    if private:
        from silnik import jobs
        print("WAV bez zmian",sum(j.status()=="pomin" for j in jobs("teksty",root)))
    print("Sprawdzenie lokalne nie zleca nagrań.")

def main():
    for out in (sys.stdout,sys.stderr):
        if hasattr(out,"reconfigure"):out.reconfigure(encoding="utf-8")
    p=argparse.ArgumentParser(description="BRAXHORN CITY • studio głosów PL")
    p.add_argument("akcja",choices=["start","sprawdz","oddaj","przyjmij","postacie","zwroc","odbierz"],nargs="?",default="sprawdz")
    p.add_argument("zip",nargs="?",type=Path)
    p.add_argument("--zastap",action="store_true")
    p.add_argument("--projekt",type=Path,help="Katalog danych, także z dotychczasowej paczki Windows")
    a=p.parse_args()
    root=a.projekt.resolve(strict=True) if a.projekt else ROOT
    if a.akcja=="postacie":print("\n".join(roster(root).values()));return
    if a.akcja=="oddaj":export(root);return
    if a.akcja=="zwroc":
        from zwrot import send
        send(root)
        return
    if a.akcja=="odbierz":
        from zwrot import receive
        receive(root,a.zip or root/"Dla_Claude.zip",a.zastap)
        return
    if a.akcja=="przyjmij":
        check(a.zip is not None,"Podaj ścieżkę do Do_Sound.zip")
        import_set(root,a.zip,a.zastap)
    if a.akcja=="start":init(root)
    status(root)

if __name__=="__main__":
    try:main()
    except (OSError,ValueError,KeyError,csv.Error,zipfile.BadZipFile,RuntimeError,EOFError,TypeError) as e:
        print("STOP",e,file=sys.stderr);sys.exit(1)
