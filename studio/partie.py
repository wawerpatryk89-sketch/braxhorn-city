"""Jedna rola na nagranie. Teksty przechodzą bez zmian, WAV wracają pod nazwami z CSV."""
import argparse
import array
import collections
import json
import sys
import tempfile
import wave
from pathlib import Path
from glosy import cut_wav, save, show
from silnik import ROOT, check, clean_path, jobs, sha, hash_file

def batch_id(members):
    return sha(('partia-1|'+'|'.join(j.code for j in members)).encode())

def slots(members):
    result=[]
    elapsed=0
    for line,group in by_line(members).items():
        j=group[0]
        end=elapsed+round(j.win*10)
        check(end<=300 and all(x.role==members[0].role and x.voice==members[0].voice
                                and x.args['caption']==members[0].args['caption'] for x in group),
              'Niespójna partia')
        result.append((elapsed/10,end/10,group))
        elapsed=end
    return result

def by_line(jobs_in):
    unique=collections.defaultdict(list)
    for j in jobs_in:
        # Ten sam tekst przy innym tempie wymaga własnego okna.
        unique[(j.line,j.win,json.dumps(j.args['transcript'],sort_keys=True))].append(j)
    return unique

def batches(queue):
    actors=collections.defaultdict(list)
    for j in queue:
        if j.status()=='nagrywaj':
            actors[(j.role,j.voice,json.dumps(j.args['caption'],sort_keys=True))].append(j)
    for items in actors.values():
        group=[];ticks=0
        for same in by_line(items).values():
            t=round(same[0].win*10)
            if ticks+t>300:
                if group:yield group
                group=[];ticks=0
            check(0<t<=300,'Za długa wypowiedź')
            group.extend(same);ticks+=t
        if group:yield group

def summary(members):
    windows=slots(members)
    return {'job':batch_id(members),'postać':members[0].role,'pliki':[j.name for j in members],
            'kwestie':len(windows),'sekundy':windows[-1][1],'status':'nagrywaj'}

def plan(root=ROOT,first=False,code=None):
    queue=jobs('teksty',root)
    rows=[]
    for group in batches(queue):
        if code and batch_id(group)!=code:continue
        rows.append(summary(group))
        if first:break
    if code:check(rows,'Partia zmieniona lub zarezerwowana')
    return dict(wiersze=rows,stan=dict(collections.Counter(j.status() for j in queue)),
                zlecenia=len(rows),sekundy=round(sum(r['sekundy'] for r in rows),1))

def payload(group):
    req=dict(group[0].args)
    windows=slots(group)
    req.update(seconds=windows[-1][1],transcript=[])
    for start,stop,same in windows:
        fragments=same[0].args['transcript']
        check(fragments,'Brak fragmentów wypowiedzi')
        previous=start
        for t in fragments:
            a,b=round(start+t['start'],2),round(start+t['end'],2)
            check(previous<=a<b<=stop,'Fragment poza oknem lub nachodzi na poprzedni')
            req['transcript'].append(dict(t,start=a,end=b))
            previous=b
    if len(windows)>1:
        req['caption']=dict(req['caption'],description=req['caption']['description']+
            ' Speak each line once. Keep the gaps between lines completely silent. No extra words.')
    return req

def reserve(code,root=ROOT):
    group=next((b for b in batches(jobs('teksty',root)) if batch_id(b)==code),None)
    check(group,'Nieaktualna partia lub nagranie w toku')
    data=summary(group);data.update(status='oczekuje',sound=payload(group))
    ids=[j.code for j in group]
    owned=[]
    try:
        for j in group:
            j.lock.parent.mkdir(exist_ok=True,parents=True)
            with j.lock.open('x',encoding='utf8') as f:
                owned.append(j)
                json.dump({'job':j.code,'wariant':0,'partia':code,'kolejność':ids},f)
        fresh={j.code:j for j in jobs('teksty',root)}
        check(all(j.code in fresh and fresh[j.code].status()=='w_toku' for j in group),
              'Zmiana w czasie rezerwacji')
    except Exception:
        for j in owned:j.lock.unlink(missing_ok=True)
        raise
    return data

def recover(code,root):
    queue={j.code:j for j in jobs('teksty',root)}
    ids=None
    for j in queue.values():
        if not j.lock.is_file():continue
        meta=json.loads(j.lock.read_text(encoding='utf8'))
        if meta.get('partia')==code:
            ids=meta['kolejność'];break
    check(ids and all(i in queue for i in ids),'Brak rezerwacji lub zmieniony CSV')
    group=[queue[i] for i in ids]
    check(batch_id(group)==code,'Niezgodna partia')
    for j in group:
        if j.status()=='pomin':continue
        check(j.status() in ('w_toku','niepotwierdzone'),'Zmiana w zleceniu')
        data=json.loads(j.lock.read_text(encoding='utf8'))
        check(data.get('partia')==code and data.get('kolejność')==ids,'Inna rezerwacja')
    return group

def bounds(wav,windows):
    # Wybierz środek najcichszego odcinka w planowanej pauzie.
    with wave.open(str(wav),'rb') as w:
        rate=w.getframerate();ch=w.getnchannels()
        check(rate==48000 and w.getsampwidth()==2 and ch in (1,2),'Wymagany WAV PCM16 48 kHz')
        duration=w.getnframes()/rate
        check(abs(duration-windows[-1][1])<=.08,'Długość nagrania nie odpowiada partii')
        cuts=[0.]
        for _,end,_ in windows[:-1]:
            w.setpos(round((end-.53)*rate))
            x=array.array('h',w.readframes(round(.72*rate)))
            if sys.byteorder!='little':x.byteswap()
            energy=[max(map(abs,x[i:i+480*ch])) for i in range(0,len(x),480*ch)]
            i=min(range(5,len(energy)-5),key=lambda i:(max(energy[i-5:i+5]),abs(i-32)))
            check(max(energy[i-5:i+5])<=650,'Brak wyraźnej pauzy. Sprawdź plik i odbierz zakresy ręcznie.')
            cuts.append(round(end-.53+i*.01,3))
        return cuts+[duration]

def receive(code,src,heard,root=ROOT):
    check(heard,'Przed odbiorem odsłuchaj każdą kwestię')
    group=recover(code,root)
    windows=slots(group)
    check(src and src.is_file() and all(src.resolve()!=j.target.resolve() for j in group),'Podaj oryginał WAV')
    digest=hash_file(src)
    cuts=bounds(src,windows)
    todo=[]
    for i,(_,_,same) in enumerate(windows):
        for j in same:
            if j.status()=='pomin':continue
            a,b=cuts[i:i+2]
            # Skróć zapas ciszy w razie przesunięcia granicy.
            if b-a>j.win:
                before,after=windows[i][:2]
                a=max(a,before);b=min(b,after)
            todo.append((j,a,b))
    with tempfile.TemporaryDirectory() as t:
        for j,a,b in todo:cut_wav(src,Path(t)/'sprawdz.wav',a,b)
    check(hash_file(src)==digest,'Plik zmienił się w czasie cięcia')
    for j,a,b in todo:save(j,src,a,b,True)
    return {'pliki':[j.name for j,_,_ in todo],'granice_s':cuts,'sekundy':windows[-1][1]}

def main():
    if hasattr(sys.stdout,'reconfigure'):sys.stdout.reconfigure(encoding='utf8')
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('akcja',choices=['plan','nastepne','zlecenie','odbierz'])
    p.add_argument('job',nargs='?')
    p.add_argument('--wav',type=Path)
    p.add_argument('--odsluchane',action='store_true')
    a=p.parse_args()
    if a.akcja in ('plan','nastepne'):show(plan(first=a.akcja=='nastepne',code=a.job))
    elif a.akcja=='zlecenie':show(reserve(a.job))
    else:show(receive(a.job,a.wav,a.odsluchane))
if __name__=='__main__':
    try:main()
    except (ValueError,KeyError,OSError,EOFError,TypeError,wave.Error) as e:sys.exit('STOP — '+str(e))
