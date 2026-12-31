# pelna darmowa paczka Rokoko (263) -> wspolny zapis
import json,glob,os,numpy as np
from rokoko import raw
def klipy(kat='npz'):
    o={}
    for f in sorted(glob.glob('/home/claude/rk263/'+kat+'/*.npz')):
        z=np.load(f,allow_pickle=True); m=json.loads(str(z['meta'])); K_=m['klipy']
        if not K_: continue
        i=max(range(len(K_)),key=lambda i:K_[i]['n']); q,h,L,P=raw(z,i,m['rig']); o[m['id']]=dict(q=q,h=h,L=L,P=P,T=K_[i]['T'],n=len(q),rig=m['rig'])
    return o
if __name__=='__main__':
    import stawy as S
    o=klipy(); print(len(o),round(sum(c['T'] for c in o.values())/60,1),'min',sum(c['n'] for c in o.values()),'klatek')
    for k,c in o.items():
        q=np.asarray(c['q'],float)[::7]; p=S.pomiar(q); f=S.rot(q[:,5],[0,0,1.])
        print('%-34s %5.1fs mied %.2f plecy %3.0f glowa %3.0f nad %4.0f/%4.0f kol %3.0f..%3.0f h %.2f..%.2f stopy %.2f'%(k,c['T'],np.median(p['miednica_przod']),np.median(p['Spine2_przod']),np.degrees(np.arcsin(np.clip(np.median(f[:,1]),-1,1))),np.median(p['Leftnad_skret']),np.median(p['Rightnad_skret']),min(p['Leftkol_zgiecie'].min(),p['Rightkol_zgiecie'].min()),max(p['Leftkol_zgiecie'].max(),p['Rightkol_zgiecie'].max()),c['h'][:,1].min(),c['h'][:,1].max(),min(np.percentile(c['L'][:,1],5),np.percentile(c['P'][:,1],5))))
