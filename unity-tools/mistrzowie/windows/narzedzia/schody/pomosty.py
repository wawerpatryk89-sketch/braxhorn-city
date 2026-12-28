# rosliny i kamyki przebijajace deski: siatka wysokosci poziomych powierzchni budowli i sprawdzenie kazdej rosliny
from wy import *
import collections,glob
R=.2; M={}      # (i,k) -> lista wysokosci
naz={}
for f in sorted(glob.glob(U+'Modele/budowle/*.glb')):
    if '7_jas' in f: continue
    try: G=glb(f)
    except Exception as e: print(f,e); continue
    for n,mt,v,t in G:
        if any(q in n.lower() for q in('lod1','lod2','lod3','kol_')): continue
        a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]; no=np.cross(b-a,c-a); L=np.linalg.norm(no,axis=1)+1e-12; ok=np.abs(no[:,1])/L>.75; a,b,c,L=a[ok],b[ok],c[ok],L[ok]
        if not len(a): continue
        ile=np.clip(np.ceil(np.sqrt(L)/R*1.3).astype(int),1,40)
        for m in np.unique(ile):
            s=ile==m; 
            for i in range(m+1):
                for k in range(m+1-i):
                    u,w=(i+.02)/(m+.06),(k+.02)/(m+.06); p=a[s]*(1-u-w)+b[s]*u+c[s]*w; I=np.floor(p[:,0]/R).astype(int); K_=np.floor(p[:,2]/R).astype(int)
                    for x,z,y in zip(I,K_,np.round(p[:,1],1)): M.setdefault((x,z),set()).add(float(y)); naz[(x,z)]=n
print('kratek',len(M))
WYS={'krz':2.2,'pap':2.0,'trz':2.6,'tra':.9,'wod':1.3,'ban':3.5,'pal':9,'nam':5,'dz_':12,'aka':8,'bao':14,'rog':1.5,'rde':1.5,'lia':0,'kam':.15,'s_n':1.2,'ska':.8,'kor':.6,'gab':.6,'mus':.05}
PR={'krz':.8,'pap':.5,'trz':.5,'tra':.3,'wod':.4,'ban':.7,'pal':.35,'nam':.8,'dz_':.6,'aka':.5,'bao':1.5,'s_n':.8,'ska':.4}
L=open('/tmp/rozmieszczenie_roslin.csv').read().split('\n'); us=collections.Counter(); gdzie=collections.Counter(); out=[]
for l in L:
    c=l.split(';')
    if len(c)==6 and c[0]!='model':
        x,y,z,s=float(c[1]),float(c[2]),float(c[3]),float(c[5]); k=c[0][:3]; w=WYS.get(k,.6)*s; r=PR.get(k,.25)*s; h=None; q=int(np.ceil(r/R)); i0,k0=int(np.floor(x/R)),int(np.floor(z/R))
        if w>.1:
            for i in range(-q,q+1):
                for m in range(-q,q+1):
                    if (i*i+m*m)*R*R>r*r+.02: continue
                    for yy in M.get((i0+i,k0+m),()):
                        if y-.6<yy<y+w: h=(i0+i,k0+m); break
                    if h: break
                if h: break
        if h: us[c[0]]+=1; gdzie[naz[h]]+=1; continue
    out.append(l)
print('usuniete',sum(us.values()),dict(us.most_common(25))); print(gdzie.most_common(40))
open('/tmp/rozmieszczenie_roslin2.csv','w').write('\n'.join(out))
