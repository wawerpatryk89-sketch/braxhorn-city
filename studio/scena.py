"""Złóż scenę z odebranych nagrań Sound, bez generowania nowych głosów."""
import array, csv, io, json, math, os, sys, tempfile, wave
from pathlib import Path
from silnik import ROOT, SETS, jobs, check, key, filename, clean_path, hash_file

RATE = 48000

def render(root=ROOT):
    root=root.resolve()
    public = not clean_path(root, "glosy.csv").exists()
    if public:
        from studio import validate
        from zwrot import verify
        entries, _ = validate(root)
        received = clean_path(root, "Odbior")
        clips = verify(received, entries)
    raw=clean_path(root,"scena.csv").read_text(encoding="utf-8-sig")
    reader=csv.reader(io.StringIO(raw,newline=""),delimiter=";" if ";" in raw.split("\n")[0] else ",",strict=True)
    check(next(reader,[])==["zestaw","postać","nazwa pliku","start_ms","głośność_db"],"Sprawdź nagłówek scena.csv")
    cache={}; rows=[]
    for n,row in enumerate(reader,2):
        if not row or not any(v.strip() for v in row):continue
        msg=f"scena.csv, wiersz {n}"
        check(len(row)==5,msg+" — oczekuję 5 pól")
        group,role,name,start,db=[v.strip() for v in row]
        check(group in SETS,msg+" — nieznany zestaw")
        k=key(filename(name,msg))
        if public:
            check(group=="teksty" and k in clips,msg+" — oczekiwano nagrania produkcyjnego")
            actor,target,digest=clips[k]
        else:
            if group not in cache:
                cache[group]={key(j.name):j for j in jobs(group,root)}
            j=cache[group].get(k)
            check(j and j.status()=="pomin",msg+" — nagranie nie jest gotowe lub zmieniło się")
            actor,target,digest=j.role,j.target,hash_file(j.target)
        check(key(role)==key(actor),msg+" — brak takiej kwestii u tej postaci")
        ms=int(start); db=float(db.replace(",","."))
        check(0<=ms<900000 and -60<=db<=12,msg+" — start 0–899999 ms, poziom od -60 do +12 dB")
        with wave.open(str(target),'rb') as w:
            check(w.getframerate()==RATE and w.getnchannels()==1 and w.getsampwidth()==2,msg+" — wymagany WAV z tego studia")
            count=w.getnframes()
        first=ms*48
        check(first+count<=900*RATE,msg+" — scena przekracza 15 minut")
        rows.append((first,count,db,actor,target,digest))
    check(rows,"Brak kwestii do złożenia")
    rows.sort(key=lambda r:r[0])
    total=max(s+n for s,n,*_ in rows)
    out=clean_path(root,"Scena");out.mkdir(exist_ok=True)
    dest=[clean_path(root,Path("Scena")/f) for f in ("rozmowa.wav","os_czasu.json")]
    meta={"sampleRate":RATE,"durationSamples":total,"events":[]}
    mix=array.array("f",[0])*total
    for start,count,db,actor,target,digest in rows:
        with wave.open(str(target),"rb") as w:
            pcm=array.array("h",w.readframes(count))
        check(len(pcm)==count and hash_file(target)==digest,"Plik zmienił się w czasie montażu")
        if sys.byteorder!="little":pcm.byteswap()
        gain=10**(db/20)
        for i,x in enumerate(pcm):
            mix[start+i]+=x*gain
        meta["events"].append(dict(character=actor,clip=target.relative_to(received if public else root).as_posix(),
            startMs=start//48,startSample=start,durationSamples=count,endSample=start+count,
            gainDb=db,sha256=digest))
    peak=max(abs(min(mix)),abs(max(mix)))
    check(peak>0,"Scena jest pusta")
    factor=min(1,30000/peak)
    meta["masterGain"]=factor
    with tempfile.TemporaryDirectory(dir=out) as temp:
        wav=Path(temp)/"dialog.wav"; js=Path(temp)/"czas.json"
        with wave.open(str(wav),"wb") as w:
            w.setparams((1,2,RATE,0,"NONE","not compressed"))
            for pos in range(0,total,RATE):
                y=array.array("h",(round(v*factor) for v in mix[pos:pos+RATE]))
                if sys.byteorder!="little": y.byteswap()
                w.writeframesraw(y.tobytes())
        js.write_text(json.dumps(meta,ensure_ascii=False,indent=2),encoding="utf-8")
        os.replace(wav,dest[0]);os.replace(js,dest[1])
    return meta

if __name__=="__main__":
    try:
        m=render()
        print("OK |",len(m['events']),"kwestii |",m['durationSamples']/RATE,"s | Scena/rozmowa.wav + Scena/os_czasu.json")
    except (ValueError,OSError,EOFError,KeyError,TypeError,csv.Error,wave.Error) as exc:
        sys.exit("STOP | "+str(exc))
