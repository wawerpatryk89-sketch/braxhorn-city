#!/usr/bin/env python3
"""Calibrate all six training strikes using existing Arena assets, never new clips."""
import json
import os
from pathlib import Path
from multiprocessing import Pool
import numpy as np
import tarcze_dane as d
from sprawdz_szesc import IDS, validate

def candidates(side, kind):
    bone=side+("Foot" if kind==2 else "Hand")
    results=[]
    for name, a in d.B.conf.items():
        hits=sorted((int(f), h) for f,h in a.get("hits",{}).items())
        if not a.get("attack") or not hits or hits[0][1].get("bone")!=bone:
            continue
        if not Path(d.B.kat,"actions",name+".bytes").is_file(): continue
        # No unrelated moves, special attacks or high kicks. Use single
        # existing actions and inspect the first impact of legacy punch clips.
        if any(k in name for k in ("ENERGY","SPECIAL","FINISH","GRAPPLE","THROW","JUMP","FLY")): continue
        if kind==0 and not any(k in name for k in ("PUNCH","JAB","CROSS","STRAIGHT")): continue
        if kind==1 and not any(k in name for k in ("HOOK","BODY","PUNCH","COMBO")): continue
        if kind==2 and ("KICK" not in name or any(k in name for k in ("HIGH","HEAVY","JUMP"))): continue
        first=hits[0][0]
        same=[f for f,h in hits if h.get("bone")==bone and h.get("group",0)==hits[0][1].get("group",0)]
        if not same: continue
        times=d.B.akcja(name)[1]
        last=min(len(times)-1,max(same)+5)
        for f in sorted(set(same+[max(3,first-2), min(last,first+2)])):
            if f<3 or f>=len(times): continue
            _,point,vel,_=d.kontakt(d.B,name,f)
            y=float(point[1])
            if not (y>=1.05 if kind==0 else .65<=y<=1.10 if kind==1 else y<.72): continue
            # A hook must have a lateral trajectory, not just a low straight.
            if kind==1 and "HOOK" not in name and abs(float(vel[2]))<.25: continue
            if kind==0 and abs(float(vel[0]))<.25: continue
            next_group=[j for j,h in hits if j>f and (h.get("group",0)!=hits[0][1].get("group",0) or h.get("bone")!=bone)]
            end=min(last, min(next_group)-1 if next_group else last)
            if end<f: continue
            preferred = 0
            if kind==0 and any(k in name for k in ("JAB","CROSS","STRAIGHT")): preferred+=2
            if kind==1 and "HOOK" in name: preferred+=4
            if kind==2 and "LOW" in name: preferred+=4
            if name=="COMBO": preferred-=3
            preferred-=abs(y-(1.28 if kind==0 else .85 if kind==1 else .52))
            results.append((preferred,name,f,end,y))
    return sorted(results,reverse=True)

def main():
    chosen={}
    for i,key in enumerate(IDS):
        kind=i//2; side="Left" if i%2==0 else "Right"
        opts=candidates(side,kind)
        print("KANDYDACI",key,opts[:8],flush=True)
        if opts: chosen[key]=opts[0]
    if len(chosen)!=6:
        raise SystemExit("BRAK KLIPÓW: "+", ".join(k for k in IDS if k not in chosen))
    # Force the requested anatomical opposite pad. Search both lateral
    # positions and real arm reach, with the existing full skin solver.
    d.CIOSY={}; d.KONIEC={}; d.TYP={}; d.NAPIS={}; d.WGN_CEL={}
    for i,key in enumerate(IDS):
        _,name,frame,end,_=chosen[key]; kind=i//2
        d.CIOSY[key]=dict(akcja=name,klatka=frame,opis=key,druga="garda",
            N="brax" if kind==0 else "tor", U="gora" if kind==0 else "dol",
            przysiad=0 if kind==0 else .07 if kind==1 else .16,
            z=(-.5,-.35,-.2,-.06,.12,.25,.38,.5),
            reka_tarcz="Right" if i%2==0 else "Left")
        d.KONIEC[key]=end;d.TYP[key]=i
        d.NAPIS[key]=("LEWY " if i%2==0 else "PRAWY ")+("PROSTY","HAK","LOW KICK")[kind]
        d.WGN_CEL[i]=.025 if kind<2 else .03
    print("WYBRANE KLIPY",json.dumps(chosen),flush=True)
    # Linux fork inherits the configured solver; no mutation of source assets.
    with Pool(2) as pool:
        results=pool.starmap(d.scena,d.CIOSY.items())
    guard,ust=d.garda()
    out=Path(os.environ.get("TARCZE_OUT","tarcze-kalibracja"));out.mkdir(parents=True,exist_ok=True)
    d.zapisz_cs(results,guard,ust,str(out/"BraxObozTarczeDane.cs"))
    for r in results: del r["ust"]
    doc=dict(schema_version=2,ciosy=results,garda=guard,D_gardy=ust.D,Z_nyxy=d.Z_NYXY,psi_stopnie=float(np.degrees(d.PSI)),koniec={r["cios"]:r["klatka_konca"] for r in results},maks_ugiecia=d.MAKS_UGIECIA,typ=d.TYP)
    (out/"tarcze_liczby.json").write_text(json.dumps(doc,ensure_ascii=False,indent=2,default=lambda x:x.item()),encoding="utf-8")
    for r in results: print("POMIAR",r["cios"],r["akcja"],r["kosc"],r["bez_przenikania"],flush=True)
    validate(doc)
    print("PASS: pomiary wszystkich sześciu ciosów; nie jest to render Unity.",flush=True)
if __name__=="__main__": main()
