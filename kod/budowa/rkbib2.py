# biblioteka z pelnej paczki Rokoko: przyciecie pozy T z poczatku i konca, zapis do rkbib.pkl
import pickle,re,json,os,numpy as np,rokoko2
from cialo import *
NAZ=json.load(open('/home/claude/brax/rk_nazwy.json')) if os.path.exists('/home/claude/brax/rk_nazwy.json') else {}
def poza_t(q): # rece w bok i proste = poza kalibracji
    o=np.ones(len(q),bool)
    for s,g in(('Left',1),('Right',-1)):
        a=rot(q[:,I[s+'Arm']],[g,0,0]); f=rot(q[:,I[s+'ForeArm']],[g,0,0]); y=rot(q[:,3],[1.,0,0]); o&=(np.abs(a[:,1])<.42)&((a*f).sum(1)>.9)&((a*y).sum(1)*g>.8)
    return o
def przytnij(c):
    q=np.asarray(c['q'],float); fps=(c['n']-1)/c['T']; t=poza_t(q); n=len(q); a,b=0,n; m=int(fps*4)
    s=np.where(t[:min(n,m*2)])[0]; a=int(s[-1]+fps*.9) if len(s) and s[0]<fps*2.5 else 0
    s=np.where(t[max(0,n-m*2):])[0]; b=int(max(0,n-m*2)+s[0]-fps*.7) if len(s) and n-(max(0,n-m*2)+s[-1])<fps*2.5 else n
    if b-a<fps*1.5: a,b=0,n
    return a,b
def biblio():
    o={}
    for k,c in rokoko2.klipy().items():
        a,b=przytnij(c); fps=(c['n']-1)/c['T']; se=k.endswith('_seg'); a+=int((0 if se else 1.0 if k[0]=='H' else .2)*fps); b-=int((0 if se else 2.3 if k[0]=='H' else 1.4)*fps); a,b=(a,b) if b-a>fps*3 else przytnij(c); q=ciag(np.asarray(c['q'],float)[a:b]); h=np.asarray(c['h'],float)[a:b].copy(); L=np.asarray(c['L'],float)[a:b]; P=np.asarray(c['P'],float)[a:b]
        if k.startswith('M_'): h[:,1]+=.05
        y=-yaw(q[:max(2,int(fps*.5)),0]).mean(); r=os_(1,np.array(y)); q=qm(np.broadcast_to(r,q.shape),q); h,L,P=[rot(np.broadcast_to(r,(len(v),4)),v) for v in(h,L,P)]; m=np.array([h[0,0],0,h[0,2]])
        o[k]=dict(q=q,h=h-m,L=L-m,P=P-m,T=(b-a-1)/fps,n=b-a,ciecie=(round(a/fps,1),round((c['n']-b)/fps,1)))
    return o
if __name__=='__main__':
    B=biblio(); pickle.dump(B,open('/home/claude/rk263/bib.pkl','wb')); print(len(B),[(k,c['ciecie'],round(c['T'],1)) for k,c in list(B.items())[::12]])
    pickle.dump([dict(nazwa='Rokoko: '+NAZ.get(k,[k])[0],kat_=NAZ.get(k,['','Ulica'])[1],q=c['q'].astype(np.float32),h=c['h'].astype(np.float32),L=c['L'].astype(np.float32),P=c['P'].astype(np.float32),T=c['T']) for k,c in B.items() if NAZ.get(k,[1])[0]],open('/home/claude/brax/rkbib.pkl','wb'))
