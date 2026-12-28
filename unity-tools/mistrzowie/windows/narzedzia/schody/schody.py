from wy import *
import zlib
from scipy.spatial import cKDTree
rng=np.random.default_rng(281226)
h1=raw(U+'Teren/wysokosc_4097_16bit.raw'); h0=raw(PI+'wysokosc_przed_przejsciami.raw')
def pudla(v,t):
    for i in range(len(t)//12): yield np.unique(v[np.unique(t[i*12:i*12+12])].round(4),axis=0)
BIEGI={}   # nazwa -> lista (srodek przod dol, srodek tyl gora, kier szer, pol szer)
for f in('kolizje_dojscia_i_wieze','kolizje_skoki','kolizje_budowli'):
    for nm,m,v,t in glb(U+'Kolizje/'+f+'.glb'):
        if not(nm.startswith('KOL_stopnie_') or nm.startswith('KOL_schody_szlak')): continue
        L=[]
        for q in pudla(v,t):
            if len(q)!=8: continue
            if 'szlak' in nm:
                if not .3<np.ptp(q[:,1])<.6: continue
                top=q[q[:,1]>q[:,1].max()-.05]
                if len(top)!=4: continue
                d=top[:,[0,2]]-top[:,[0,2]].mean(0); w,V=np.linalg.eigh(d.T@d); sz=np.ptp(d@V[:,1]); gl=np.ptp(d@V[:,0])
                if sz<1.3: continue
                L.append((top.mean(0),V[:,1],sz/2,gl))
            else:
                k=[tuple(a) for a in q[:,[0,2]].round(3)]; u={}
                for a,p in zip(k,q): u[a]=max(u.get(a,-1e9),p[1])
                p=np.array([(a[0],y,a[1]) for a,y in u.items()])
                if len(p)!=4: continue
                p=p[np.argsort(p[:,1])]; a,b=p[:2],p[2:]; s=a[1]-a[0]; sz=np.hypot(s[0],s[2])
                if sz<1.0: s=p[3]-p[0]; continue
                L.append((p.mean(0),np.array([s[0],s[2]])/sz,sz/2,np.linalg.norm((b.mean(0)-a.mean(0))[[0,2]])))
        # kolejnosc: od najnizszego, najblizszy sasiad
        L=sorted(L,key=lambda e:e[0][1]); o=[L.pop(0)]
        while L:
            c=o[-1][0]; i=min(range(len(L)),key=lambda i:np.hypot(L[i][0][0]-c[0],L[i][0][2]-c[2])+abs(L[i][0][1]-c[1])*.6+(3 if L[i][0][1]<c[1]-.05 else 0)); 
            if np.linalg.norm(L[i][0]-c)>3.5: L.pop(i); continue
            o.append(L.pop(i))
        BIEGI[nm[4:]]=o
if 'stopnie_klif_burz_01' in BIEGI: BIEGI.pop('stopnie_klif_burz_01')     # te same schody co klif_orli_01
for n,o in BIEGI.items():
    P=np.array([e[0] for e in o]); d=np.diff(P,axis=0); print('%-34s stopni %d y %.1f-%.1f wzrost %.2f/%.2f bieg %.2f/%.2f szer %.2f'%(n,len(o),P[0,1],P[-1,1],np.median(d[:,1]),d[:,1].max(),np.median(np.hypot(d[:,0],d[:,2])),np.hypot(d[:,0],d[:,2]).max(),2*np.median([e[2] for e in o])))
import pickle; pickle.dump(BIEGI,open('/tmp/biegi.pkl','wb'))
# przelozenie dolnego biegu przy drodze do domku: pierwsze stopnie lezaly na srodku jezdni (wlasciciel 28.12.2026, 21:04)
o=BIEGI['schody_szlak_domek']; z=np.linspace(244.1,248.1,11); y=np.linspace(39.47,41.42,11); kx=np.array([1.,0.])
BIEGI['schody_szlak_domek']=[(np.array([125.75,yy,zz]),kx,.95,.45) for zz,yy in zip(z,y)]+[(np.array([125.75,41.55,248.52]),kx,.95,.45),(np.array([125.74,41.74,248.86]),kx,.95,.4),(np.array([125.73,41.95,249.10]),kx,.95,.4)]+o[15:]
pickle.dump(BIEGI,open('/tmp/biegi.pkl','wb'))
