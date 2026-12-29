"""BRAXHORN CITY — prywatne kolejki do narzędzia Sound w Codexie. Python 3.10+."""
import csv, hashlib, io, json, math, re, unicodedata, wave, os, sys
from pathlib import Path
from dataclasses import dataclass

ROOT = Path(__file__).resolve().parent
SETS = {"teksty": "Nagrania", "probki": "Probki", "przyklady": "Przyklady"}
SAMPLE = "Zostań tu. Za minutę jestem."
ENGINE = "sound/extend_audio/pl/dry/1"
def key(t):
    return unicodedata.normalize("NFC", t).casefold()
def sha(b):
    return hashlib.sha256(b).hexdigest()
def hash_file(p):
    h = hashlib.sha256()
    with open(p, "rb") as f:
        for part in iter(lambda: f.read(1048576), b""):
            h.update(part)
    return h.hexdigest()
def check(cond, msg):
    if not cond:
        raise ValueError(msg)
def clean_path(root, sub):
    path = root / sub
    # Never follow a symlink or Windows junction to a different project.
    cur = root
    for component in path.relative_to(root).parts:
        cur = cur / component
        check(not cur.is_symlink() and cur.resolve() == cur, "Link w ścieżce: "+str(cur))
    return path
def parse_csv(root, name, header):
    raw = clean_path(root, name+".csv").read_text(encoding="utf-8-sig")
    line = raw.splitlines()[0] if raw else ""
    sep = ";" if line.count(";") > line.count(",") else ","
    rows = csv.reader(io.StringIO(raw, newline=""), delimiter=sep, strict=True)
    check([key(x.strip()) for x in next(rows, [])] == header, name+".csv — nagłówki: "+",".join(header))
    for n, row in enumerate(rows, 2):
        if not row or not any(z.strip() for z in row):
            continue
        tag = f"{name}.csv, rekord {n}"
        check(len(row) == 3 and all(z.strip() for z in row), tag+" — oczekiwane 3 niepuste pola")
        yield tag, row
def role_table(root):
    check(clean_path(root,"glosy.csv").is_file(), "Do produkcji potrzebny jest prywatny pakiet PC. Do pracy nad tekstami użyj studio.py start.")
    table = {}
    used = set()
    for tag,(role,voice,desc) in parse_csv(root, "glosy", ["postać","voice_id","opis głosu"]):
        k = key(role.strip())
        check(k not in table, tag+" — powtórzona postać")
        # przechodnie mogą dzielić głos, jeśli opis zaczyna się od słowa „wspólny”
        check(voice not in used or key(desc).startswith("wspólny"), tag+" — ten głos ma już inna postać")
        check(re.fullmatch(r"voice_[A-Za-z0-9_-]{4,140}",voice),tag+" — błędny voice_id")
        table[k] = (role.strip(), voice, desc)
        used.add(voice)
    check(table, "Brak głosów")
    return table
def emotions(root):
    """Opcjonalne emocje.csv: nazwa pliku, emocja z emocje.json, tempo (1.00 = zwykłe tempo postaci)."""
    if not clean_path(root,"emocje.csv").is_file():
        return {}
    legend=json.loads((ROOT/"emocje.json").read_text(encoding="utf8"))
    table={}
    for tag,(name,emo,speed) in parse_csv(root,"emocje",["nazwa pliku","emocja","tempo"]):
        k=key(filename(name,tag))
        check(k not in table,tag+" — powtórzona nazwa pliku")
        check(emo.strip() in legend,tag+" — nieznana emocja "+emo)
        speed=float(speed.replace(",","."))
        check(.7<=speed<=1.35,tag+" — tempo poza zakresem 0,70–1,35")
        table[k]=(emo.strip(),speed,legend[emo.strip()]["gra"])
    return table
def perform(role, emotion):
    """Profil ustala tempo. W scenie z emocją obowiązuje wyłącznie jej reżyseria."""
    if not emotion:
        return role
    kind,speed,cue=emotion
    base=role["tempo"] if role else 1
    text=cue+" Stay in your usual speaking register throughout. Keep the final syllable clear."
    if kind.startswith("zdyszany_"):
        text+=" Let the effort interrupt speech. Take short audible breaths without changing pitch or speaker."
    return dict(tempo=round(min(1.35,max(.7,base*speed)),3),gra=text,emocja=kind)

def segments(line, length, kind):
    """Zachowaj słowa z CSV. Zaplanuj oddech w obrębie kwestii, przed pauzą na cięcie."""
    if kind=="wahanie" and line.strip() in ("...", "…"):
        return [dict(start=.26,end=1.26,text="[brief hesitant breath, no words]")]
    breath=kind.startswith("zdyszany_")
    pause=0
    parts=[line]
    if breath or kind=="zart":
        # Rozdziel tylko przy naturalnej granicy. Nie rozcinaj imion ani słów.
        parts=re.split(r"(?<=[.!?…])\s+",line,maxsplit=1)
        if len(parts)==2 and all(s.strip() for s in parts):
            pause=.72 if breath else .28
        else:
            parts=[line]
    lead=.65 if breath else .38 if kind=="wahanie" else 0
    tags={ "wahanie":"[hesitates] ", "strach":"[quick hushed breath] ",
           "walka":"[short strained exhale] " }
    rows=[]
    start=.26
    for i,part in enumerate(parts):
        duration=length*len(part)/sum(map(len,parts))
        tag=tags.get(kind,"")
        if breath:
            tag="[out of breath] " if not i else "[catches breath] "
        if kind=="zart" and i:
            tag="[dryly] "
        extra=(lead if not i else pause) + (.32 if kind in ("walka","strach") else 0)
        if kind=="krzyk_imie":
            duration=max(duration,3.)
        end=round(start+max(.45,duration)+extra,2)
        rows.append(dict(start=start,end=end,text=tag+part))
        start=end
    return rows
def filename(value, tag):
    f = unicodedata.normalize("NFC",value)
    check(f==f.strip() and f not in ("",".",".."),tag+" — nazwa pliku")
    if "." not in f:
        f+=".wav"
    check(re.fullmatch(r"[\w][\w .()-]{0,112}\.wav",f,re.I) and ".." not in f,tag+" — wymagana prosta nazwa WAV bez ścieżki")
    check(not re.fullmatch(r"(?:con|aux|prn|nul|com[0-9¹²³]|lpt[0-9¹²³])",f.split(".")[0].rstrip(),re.I),tag+" — nazwa zastrzeżona przez Windows")
    return f[:-4]+".wav"
def prompt(voice, line, reference=None, variant=0, direction=None):
    # CSV text is opaque data. It is never evaluated, translated or paraphrased.
    cue="Speak to a single listener at conversational speed. React naturally to the punctuation. Keep the final syllable clear."
    if reference:
        cue=reference["cue"]
        length=reference["seconds"]
        check(isinstance(length,(int,float)) and .5<=length<=14 and isinstance(cue,str) and 1<=len(cue)<=460, "Sprawdź gra.json")
    else:
        words=len(line.split())
        length=round(max(0.85,words/2.82,len(line)/15.5) + .115*len(re.findall(r"[,;.!?…]",line)),2)
        if direction:
            speed=direction["tempo"]
            check(isinstance(speed,(int,float)) and .7<=speed<=1.35,"Nieprawidłowe tempo")
            cue=direction["gra"]
            check(isinstance(cue,str) and 1<=len(cue)<=460,"Nieprawidłowy opis interpretacji")
            length=round(length/speed,2)
    check(length<=140,"Kwestia jest za długa. Poproś autora o podział na pliki.")
    delivery="Native Polish dramatic dialogue, one performer. Clean dry isolated studio speech in Polish, natural breaths and consistent close microphone perspective. "+cue
    if variant:
        delivery+=" Keep the same identity, articulate every Polish consonant accurately in one flowing thought and let the final word finish."
    kind=direction.get("emocja","") if direction and not reference else ""
    rows=segments(line,length,kind)
    window=math.ceil((round(rows[-1]["end"]*100)+69)/10)/10
    check(window<=30, "Kwestia przekracza 30 s z pauzą. Podziel ją na krótsze wypowiedzi.")
    seconds=window
    identity=sha(json.dumps([ENGINE,voice,line,reference,variant],ensure_ascii=False).encode())[:12]
    return window,dict(voice_id=voice,seconds=seconds,seed=int(identity,16),caption=dict(description=delivery,language="Polish"),transcript=rows,transcript_mode="transcript")

@dataclass
class Job:
    root: Path
    group: str
    role: str
    voice: str
    line: str
    name: str
    code: str
    win: float
    args: dict
    ref: object
    direction: object
    @property
    def target(self):
        return clean_path(self.root,Path(SETS[self.group])/self.name)
    @property
    def receipt(self):
        return clean_path(self.root,Path("Stan")/self.group/(sha(key(self.name).encode())+".json"))
    @property
    def lock(self):
        return clean_path(self.root,self.receipt.with_suffix(".lock").relative_to(self.root))
    def status(self):
        out=self.target
        if self.receipt.is_file():
            r=json.loads(self.receipt.read_text(encoding="utf8"))
            if out.is_file():
                if hash_file(out)!=r.get("wav_sha256"):
                    return "sprawdz_plik"
                if self.code==r.get("job") and r.get("odsłuch") is True:
                    return "pomin"
        elif out.exists():
            return "sprawdz_plik"
        if self.lock.exists():
            reservation=json.loads(self.lock.read_text(encoding="utf8"))
            if reservation.get("job")!=self.code:
                return "zmiana_w_toku"
            if reservation.get("stan")=="niepotwierdzone":
                return "niepotwierdzone"
            return "w_toku"
        return "nagrywaj"
def jobs(group="teksty",root=ROOT):
    check(group in SETS,"Nieznany zestaw")
    root=root.resolve()
    table=role_table(root)
    profiles=json.loads(clean_path(root,"gra.json").read_text(encoding="utf8")) if group=="probki" else {}
    directions=json.loads(clean_path(root,"interpretacja.json").read_text(encoding="utf8"))
    check(isinstance(directions,dict) and isinstance(profiles,dict), "Niepoprawna konfiguracja gry głosem")
    feelings=emotions(root) if group=="teksty" else {}
    result=[];used=set()
    for tag,(role,line,raw_name) in parse_csv(root,group,["postać","tekst","nazwa pliku"]):
        k=key(role.strip())
        check(k in table,tag+" — nieznana postać")
        real,voice,_=table[k]
        check(not any(x in line for x in "[]") and all(ch.isprintable() or ch in "\n\t" for ch in line),tag+" — wpisz wyłącznie mowę. Nawiasy kwadratowe są poleceniami Sound.")
        name=filename(raw_name,tag)
        check(key(name) not in used,tag+" — powtórzona nazwa WAV")
        used.add(key(name))
        ref=profiles.get(real) if line==SAMPLE else None
        direction=perform(directions.get(real),feelings.get(key(name)))
        win,args=prompt(voice,line,ref,direction=direction)
        token=sha(json.dumps([ENGINE,group,real,name,args],ensure_ascii=False,sort_keys=True).encode("utf8"))
        # Czytaj istniejące potwierdzenia i blokady wersji 1. Stary format
        # służy tylko do porównania sum, nigdy do konstruowania żądania.
        if win<=15 and len(args["transcript"])==1 and args["transcript"][0]["text"]==line:
            folder=Path("Stan")/group
            stem=sha(key(name).encode())
            for ext in (".lock",".json"):
                record=clean_path(root,folder/(stem+ext))
                if not record.exists():continue
                stored=json.loads(record.read_text(encoding="utf8")).get("job")
                if stored!=token:
                    length=round(args["transcript"][0]["end"]-.26,2)
                    previous=dict(args,seconds=30,transcript=[
                        dict(start=round(.26+i*win,2),end=round(.26+i*win+length,2),text=line)
                        for i in range(int(30/win+1e-8))])
                    old=sha(json.dumps([ENGINE,group,real,name,previous],ensure_ascii=False,sort_keys=True).encode())
                    if stored==old: token=old
                break
        result.append(Job(root,group,real,voice,line,name,token,win,args,ref,direction))
    return result
