"""Kolejka sterowana przez Codex. Nie zawiera syntezatora ani kluczy API."""
import argparse, sys, tempfile, shutil
from silnik import *

def show(d):
    print(json.dumps(d,ensure_ascii=False,indent=2))
def prepare(j,variant=0):
    check(any(a.code==j.code for a in jobs(j.group,j.root)),"Zadanie zmieniło się od czasu odczytu")
    if not variant:
        status=j.status()
        if status=="pomin":
            return {"status":"pomin","plik":j.name}
        check(status=="nagrywaj","Zadanie w toku albo plik wymaga kontroli")
        j.lock.parent.mkdir(parents=True,exist_ok=True)
        with j.lock.open('x',encoding="utf8") as f:
            json.dump({"job":j.code,"wariant":0},f)
    else:
        check(j.lock.exists(),"Brak aktywnego zlecenia")
        old=json.loads(j.lock.read_text(encoding="utf8"))
        check(old=={"job":j.code,"wariant":0},"Niedozwolona korekta")
        guard=clean_path(j.root,j.lock.with_suffix(".korekta").relative_to(j.root))
        with guard.open("x",encoding="utf8") as f:
            f.write(j.code)
        try:
            check(json.loads(j.lock.read_text(encoding="utf8"))==old,"Uruchomiono już korektę")
            write_receipt(j.lock,{"job":j.code,"wariant":1})
        finally:
            guard.unlink(missing_ok=True)
    req=j.args if not variant else prompt(j.voice,j.line,j.ref,variant,j.direction)[1]
    return dict(status="oczekuje",job=j.code,próbka_s=j.win,plik=j.name,sound=req)
def plan(group):
    items=[dict(job=j.code,postać=j.role,plik=j.name,status=j.status()) for j in jobs(group)]
    return {"zestaw":group,"liczba":len(items),"gotowe":sum(j["status"]=="pomin" for j in items),"wiersze":items}
def next_ready(group, code=None):
    # Bounded output for large spreadsheets. Always validate the entire CSV first.
    queue=jobs(group)
    for j in queue:
        if code and code!=j.code:
            continue
        status=j.status()
        if code or status=="nagrywaj":
            return {"zestaw":group,"liczba":len(queue),"wiersze":[
                dict(job=j.code,postać=j.role,plik=j.name,status=status)]}
    check(not code, "Nieaktualny identyfikator, sprawdź plan")
    return {"zestaw":group,"liczba":len(queue),"wiersze":[]}

def find(group,code):
    matches=[j for j in jobs(group) if j.code==code]
    check(len(matches)==1,"Nieaktualne zlecenie. Sprawdź CSV i plan.")
    return matches[0]

def cut_wav(src, target, start=0., end=None):
    # Operujemy wyłącznie na gotowym WAV z Sound. Bez dodatkowej syntezy.
    import array
    with wave.open(str(src),"rb") as w:
        rate=w.getframerate()
        channels=w.getnchannels()
        check(w.getsampwidth()==2 and channels in (1,2) and rate==48000,
              "Wymagany WAV PCM16, mono lub stereo, 48 kHz. Skonwertuj kopię WAV z Sound.")
        pos=round(start*rate);stop=w.getnframes() if end is None else round(end*rate)
        check(0<=pos<stop<=w.getnframes()+1 and stop-pos>=rate*.1 and stop-pos<=180*rate,"Błędny zakres nagrania")
        stop=min(w.getnframes(),stop)
        w.setpos(pos)
        samples=array.array("h",w.readframes(stop-pos))
        check(len(samples)==channels*(stop-pos),"Niepełny plik WAV")
    if sys.byteorder!="little":samples.byteswap()
    if channels==2:
        samples=array.array("h",((a+b)//2 for a,b in zip(samples[::2], samples[1::2])))
    hi=max(abs(min(samples)),max(samples))
    check(hi>70,"Cisza zamiast mowy")
    # Jedno wzmocnienie dla całej wypowiedzi, bez kompresji i zmiany wysokości.
    gain=min(6.0,25200/hi)
    edge=min(144,len(samples)//4)
    for k,x in enumerate(samples):
        f=min(1,k/edge,(len(samples)-1-k)/edge)
        samples[k]=round(x*gain*f)
    if sys.byteorder!="little":samples.byteswap()
    with wave.open(str(target),"wb") as w:
        w.setparams((1,2,rate,0,"NONE","not compressed"));w.writeframes(samples.tobytes())
    return len(samples)/rate

def write_receipt(p,data):
    tmp=None
    try:
        with tempfile.NamedTemporaryFile("w",dir=p.parent,suffix=".tmp",encoding="utf8",delete=False) as f:
            tmp=Path(f.name)
            json.dump(data,f,ensure_ascii=False,indent=2);f.flush();os.fsync(f.fileno())
        os.replace(tmp,p)
    finally:
        if tmp:tmp.unlink(missing_ok=True)

def save(j,src,start=0.,end=None,heard=False,selected=None):
    check(heard,"Najpierw odsłuchaj i potwierdź słowa oraz tożsamość głosu")
    check(j.lock.exists() and j.status() in ("w_toku","niepotwierdzone"), "Zlecenie nie jest aktywne lub plik został zmieniony")
    lock=json.loads(j.lock.read_text(encoding="utf8"))
    check(lock["job"]==j.code,"Zmieniono dane po zamówieniu")
    check(src.is_file() and src.resolve()!=j.target.resolve(),"Użyj oryginalnego WAV Sound spoza folderu docelowego")
    if selected is None:selected=lock["wariant"]
    check(selected in (0,1) and selected<=lock["wariant"],"Nie było takiego wariantu")
    if end is None:
        with wave.open(str(src),"rb") as w:
            end=min(start+j.win,w.getnframes()/w.getframerate())
    check(end-start<=j.win+.005,"W próbce musi pozostać dokładnie jedna wypowiedź")
    dst=j.target
    dst.parent.mkdir(parents=True,exist_ok=True)
    with tempfile.TemporaryDirectory(dir=dst.parent) as temp:
        temp=Path(temp)
        seconds=cut_wav(src,temp/"wynik.wav",start,end)
        check(j.status() in ("w_toku","niepotwierdzone") and any(a.code==j.code for a in jobs(j.group,j.root)),"Zmiana w trakcie importu")
        receipt={"job":j.code,"rola":j.role,"plik":j.name,"silnik":ENGINE,
                 "wav_sha256":hash_file(temp/"wynik.wav"),"sekundy":round(seconds,4),
                 "odsłuch":True,"wariant":selected,"początek":round(start,4)}
        if dst.exists():shutil.copyfile(dst,temp/"stary.wav")
        os.replace(temp/"wynik.wav",dst)
        try:write_receipt(j.receipt,receipt)
        except Exception:
            if (temp/"stary.wav").exists(): os.replace(temp/"stary.wav",dst)
            else: dst.unlink(missing_ok=True)
            raise
    j.lock.unlink()
    return receipt

def main():
    for pipe in (sys.stdin,sys.stdout,sys.stderr):
        if hasattr(pipe,"reconfigure"):pipe.reconfigure(encoding="utf-8")
    p=argparse.ArgumentParser(description="BRAXHORN CITY • stanowisko nagrań Codex / Sound")
    p.add_argument("operacja",choices=["plan","nastepne","zlecenie","korekta","odbierz","stan"])
    p.add_argument("id",nargs="?")
    p.add_argument("--zestaw",choices=SETS,default="teksty")
    p.add_argument("--wav",type=Path);p.add_argument("--start",type=float,default=0.0)
    p.add_argument("--koniec",type=float);p.add_argument("--odsluchane",action="store_true")
    p.add_argument("--wariant",type=int,choices=(0,1),help="0 = pierwsze nagranie, 1 = poprawka")
    p.add_argument("--blad-nagrania",action="store_true",help="Potwierdzona wada gotowego klipu")
    a=p.parse_args()
    if a.operacja=="nastepne":
        show(next_ready(a.zestaw,a.id))
        return 0
    if a.operacja in ("plan","stan"):
        result=plan(a.zestaw);show(result)
        if a.operacja=="stan" and result["gotowe"]!=result["liczba"]:return 2
        return 0
    j=find(a.zestaw,a.id)
    if a.operacja=="zlecenie":show(prepare(j))
    if a.operacja=="korekta":
        check(a.blad_nagrania,"Korekta tylko dla ukończonego, wadliwego nagrania po odsłuchu")
        show(prepare(j,1))
    if a.operacja=="odbierz":
        check(a.wav is not None,"Podaj plik --wav")
        show(save(j,a.wav,a.start,a.koniec,a.odsluchane,a.wariant))
    return 0
if __name__=="__main__":
    try:sys.exit(main())
    except (ValueError,OSError,EOFError,wave.Error,csv.Error,KeyError,OverflowError,TypeError,AttributeError) as e:
        print("STOP —",e,file=sys.stderr);sys.exit(1)
