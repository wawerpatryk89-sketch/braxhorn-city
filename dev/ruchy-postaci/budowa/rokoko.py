# prawdziwe nagrania Rokoko z Twojego repo (galaz claude/pokoj-prob-postaci) -> wspolny zapis
import sys; sys.path[:0]=['/home/claude/work','/home/claude/brax/py']
import numpy as np,json,glob,os
src=open('/home/claude/brax/py/baza.py').read(); i=src.index('def raw('); 
G={}; exec(src[:src.index('byn=')].replace("WL=gra.wszystkie(); ",""),G)
raw=G['raw']
def klipy():
    o={}
    for f in sorted(glob.glob('/home/claude/brax/rk/npz/*.npz'),key=os.path.getmtime):
        z=np.load(f,allow_pickle=True); m=json.loads(str(z['meta'])); id_=m['id'].split('.')[0]
        for i,k in enumerate(m['klipy']):
            q,h,L,P=raw(z,i,m['rig']); n=k['nazwa']; key=n if n.startswith('Rk') else id_[2:].replace('_rk','')+' '+n; o.setdefault(key,dict(q=q,h=h,L=L,P=P,T=k['T'],n=len(q),plik=id_))
    return o
if __name__=='__main__':
    o=klipy(); import stawy as S
    for k,c in o.items(): p=S.pomiar(np.asarray(c['q'],float)[::5]); print(k,c['n'],round(c['T'],1),'mied %.2f wys %.2f plecy %.0f nad skret %.0f/%.0f kolano bok %.0f'%(np.median(p['miednica_przod']),np.median(p['wys']),np.median(p['Spine2_przod']),np.median(p['Leftnad_skret']),np.median(p['Rightnad_skret']),np.abs(p['Leftkol_bok']).mean()))
