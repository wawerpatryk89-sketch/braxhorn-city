#!/usr/bin/env python3
"""Calibrate all six training strikes using existing Arena assets, never new clips."""
import json
import os
from pathlib import Path
from multiprocessing import Pool
import numpy as np
import tarcze_dane as d
from sprawdz_szesc import SPEC, validate

def main():
    chosen={}
    d.CIOSY={}; d.KONIEC={}; d.TYP={}; d.NAPIS={}; d.WGN_CEL={}
    for i,(key,name,bone,label,frame,end) in enumerate(SPEC):
        a=d.B.conf.get(name)
        if not a or not a.get("attack") or not Path(d.B.kat,"actions",name+".bytes").is_file():
            raise SystemExit("BRAK ORYGINALNEGO KLIPU: "+name)
        hits=sorted((int(f), h) for f,h in a.get("hits",{}).items())
        if not hits or hits[0][1].get("bone")!=bone:
            raise SystemExit("NIEZGODNA KONCZYNA: "+name)
        times=d.B.akcja(name)[1]
        if not 3<=frame<=end<len(times): raise SystemExit("BLEDNE KLATKI: "+name)
        _,point,vel,_=d.kontakt(d.B,name,frame)
        chosen[key]=(name,frame,end,float(point[1]),vel.tolist())
        high=i in (0,1,4)
        side="Left" if bone.startswith("Left") else "Right"
        d.CIOSY[key]=dict(akcja=name,klatka=frame,opis=label,druga="garda",
            N="brax" if i<2 else "tor", U="gora" if high else "dol",
            przysiad=0 if high else .07 if i<4 else .16,
            z=(-.5,-.35,-.2,-.06,.12,.25,.38,.5),
            reka_tarcz="Right" if side=="Left" else "Left")
        d.KONIEC[key]=end;d.TYP[key]=i;d.NAPIS[key]=label
        d.WGN_CEL[i]=.025 if i<4 else .03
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
