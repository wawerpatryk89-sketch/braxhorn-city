from wy import *
from scipy.spatial import cKDTree
import collections
Hn=np.load('/tmp/Hn2.npy'); h1=raw(U+'Teren/wysokosc_4097_16bit.raw'); S=np.load('/tmp/S.npy'); T=cKDTree(S[:,[0,2]]); L=open(PI+'rozmieszczenie_roslin.csv').read().split('\n'); out=[];us=collections.Counter();pr=0
for l in L:
    c=l.split(';')
    if len(c)==6 and c[0]!='model':
        x,y,z=float(c[1]),float(c[2]),float(c[3]); d,j=T.query((x,z)); r={'krz':1.6,'ban':1.4,'pal':1.0,'dz_':1.2,'s_p':.45,'pap':.7}.get(c[0][:3],.35)
        if d<S[j,3]+r and abs(y-S[j,1])<3.5 or (105.2<x<138.8 and -274.6<z<-259.9 and y<9): us[c[0][:8]]+=1; continue
        dh=float(g(Hn,x,z)-g(h1,x,z))
        if abs(dh)>.03 and abs(y-g(h1,x,z))<2.5: c[2]='%.2f'%(y+dh); pr+=1; l=';'.join(c)
    out.append(l)
open('/tmp/rozmieszczenie_roslin.csv','w').write('\n'.join(out)); print('usuniete',sum(us.values()),dict(us),'przesuniete w pionie',pr)
