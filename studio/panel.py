"""Buduje odsłuch pierwszej obsady z lokalnych WAV. Dane pozostają w pliku HTML."""
import base64,json,wave,sys,array,html
from pathlib import Path
from silnik import jobs,role_table,ROOT,key,hash_file

def waveform(p):
    with wave.open(str(p),"rb") as w:
        count=w.getnframes()
        x=array.array('h',w.readframes(count))
        if sys.byteorder!='little':x.byteswap()
        peak=max(map(abs,x)) or 1
        h=[round(100*(max(map(abs,x[i*count//168:(i+1)*count//168]))/peak)**.65) for i in range(168)]
        return [round(count/w.getframerate(),2),h]
def clip(j,embed):
    data={"line":j.line,"sig":j.code[:16],"url":None}
    if j.status()=="pomin":
        f=j.target
        data["url"]=("data:audio/wav;base64,"+base64.b64encode(f.read_bytes()).decode()) if embed else f.relative_to(ROOT).as_posix()
        data["time"],data["waves"]=waveform(f)
        data["sig"]=hash_file(f)[:16]
    return data
def render(out,embed=False):
    d=role_table(ROOT)
    examples={j.role:j for j in jobs("przyklady")}
    rows=[]
    for j in jobs("probki"):
        rows.append(dict(role=j.role,desc=d[key(j.role)][2],files=[clip(j,embed),clip(examples[j.role],embed) if j.role in examples else {"line":"","url":None,"sig":"-"}]))
    content=json.dumps(rows,ensure_ascii=False,separators=(',',':')).replace('<',r'\u003c')
    tpl=(ROOT/"panel.tpl").read_text(encoding="utf8")
    out.write_text(tpl.replace('/*CAST*/',content),encoding="utf8")
if __name__=="__main__":
    render(ROOT/"Odsluch.html")
