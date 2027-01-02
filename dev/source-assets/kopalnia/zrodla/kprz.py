"""can a person (radius .32, height 1.8) walk from the shaft to the workshop, the coal face and up the drift? grid on the collision meshes (LOD1)"""
from kbuild import *; import numpy as np; from scipy import ndimage as ndi; from collections import deque
X=[]
for k in mine.UNDER+['Podszybie_stal','Wysyp_stal','Przodek_wegiel','Portal','Most_tasmy']:
    m=M(1); mine.MODULES[k](m); V=np.array([tuple(v) for v in m.v]); T=np.array([(q[0],q[i],q[i+1]) for q,mt in zip(m.f,m.m) for i in range(1,len(q)-1)]); A=V[T]; L=np.linalg.norm(A[:,1]-A[:,0],axis=1)+np.linalg.norm(A[:,2]-A[:,0],axis=1); n=np.clip(np.ceil((L/.07)**2/3),3,3000).astype(int); g=np.random.default_rng(1); r=np.repeat(np.arange(len(T)),n); u=g.random((len(r),2)); u=np.where(u.sum(1,keepdims=True)>1,1-u,u); X.append(A[r,0]+(A[r,1]-A[r,0])*u[:,:1]+(A[r,2]-A[r,0])*u[:,1:])
X=np.concatenate(X); fl=np.where((np.abs(X[:,1]-mine.DY)<3.2)&(X[:,0]<mine.DEC_END),np.where(X[:,0]<52,0,-(X[:,0]-52)*mine.TAN),mine.LV); h=X[:,2]-fl; X=X[(h>.45)&(h<1.8)]
g=.08; lo=np.array([46,-21.]); n=np.array([int(72/g),int(86/g)]); O=np.zeros(n,bool); I=((X[:,:2]-lo)/g).astype(int); ok=((I>=0)&(I<n)).all(1); O[I[ok,0],I[ok,1]]=True
for z in(-14.,): pass
# the cage gate opens, the cage itself is passable
free=ndi.distance_transform_edt(~O)*g
def reach(a,b,R):
    F=free>R; s=tuple(((np.array(a)-lo)/g).astype(int)); e=tuple(((np.array(b)-lo)/g).astype(int)); q=deque([s]); D={s:0}
    if not F[s]: return 'start zajęty %.2f'%free[s]
    while q:
        c=q.popleft()
        if abs(c[0]-e[0])+abs(c[1]-e[1])<5: return round(D[c]*g,1)
        for d in((1,0),(-1,0),(0,1),(0,-1)):
            t=(c[0]+d[0],c[1]+d[1])
            if 0<=t[0]<n[0] and 0<=t[1]<n[1] and F[t] and t not in D: D[t]=D[c]+1; q.append(t)
    return 'BRAK'
for R in(.32,.40,.50):
    print(R,{k:reach(a,b,R) for k,(a,b) in dict(szyb_warsztat=((59.3,-14),(79.8,-7.6)),warsztat_skrzynia=((79.8,-7.6),(114.2,57.6)),skrzynia_wyjscie=((114.2,57.6),(48.8,24.2)),szyb_upadowa=((59.3,-14),(48.8,24.2))).items()})
import sys
if len(sys.argv)>1:
    from PIL import Image
    im=np.zeros((*n,3),np.uint8); im[...,0]=np.where(O,255,0); im[...,1]=np.clip(free/1.0,0,1)*255; F=free>.32; im[...,2]=np.where(F,120,0)
    def crop(x0,x1,y0,y1,f): a=im[int((x0-lo[0])/g):int((x1-lo[0])/g),int((y0-lo[1])/g):int((y1-lo[1])/g)]; I_=Image.fromarray(a.transpose(1,0,2)[::-1]); I_=I_.resize((I_.size[0]*5,I_.size[1]*5),0); I_.save(f); print(f,I_.size)
    crop(100,118,17,31,'/tmp/c1.png'); crop(48,66,19,27.5,'/tmp/c2.png'); crop(54,86,-19,-4,'/tmp/c3.png')
