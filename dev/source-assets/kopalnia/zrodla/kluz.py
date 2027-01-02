"""truck swept path against the real mine geometry: tractor 2.5x6.2 m, trailer 2.55x10.6 m, height 0.45-4.0 m"""
import sys; from kbuild import *; import numpy as np
S=np.loadtxt('minisim2/slad.txt'); P=[]
for k in ('Silos','Portal','Waga','Ogrodzenie','Oswietlenie','Most_tasmy','Skladowisko','Drewno','Laznia','Nadszybie','Maszynownia','Wentylator','Nasyp','Wieza'):
    m=M(0); mine.MODULES[k](m); V=np.array([tuple(v) for v in m.v]); T=[]
    for q in m.f: T+= [(q[0],q[i],q[i+1]) for i in range(1,len(q)-1)]
    T=np.array(T); A=V[T]; L=np.linalg.norm(A[:,1]-A[:,0],axis=1)+np.linalg.norm(A[:,2]-A[:,0],axis=1); n=np.minimum(400,np.ceil(L/.12)).astype(int); g=np.random.default_rng(1); r=np.repeat(np.arange(len(T)),n); u=g.random((len(r),2)); u=np.where(u.sum(1,keepdims=True)>1,1-u,u); X=A[r,0]+(A[r,1]-A[r,0])*u[:,:1]+(A[r,2]-A[r,0])*u[:,1:]; X=X[(X[:,2]>.45)&(X[:,2]<4.05)]; P.append((k,X))
def clear(x,y,a,z0,z1,hw,X):
    f=np.array([math.sin(a),math.cos(a)]); r=np.array([f[1],-f[0]]); d=X[:,:2]-np.array([x,y]); s=d@f; t=d@r; dx=np.maximum(0,np.maximum(z0-s,s-z1)); dy=np.maximum(0,np.abs(t)-hw); return np.hypot(dx,dy).min() if len(X) else 99
best={}
for x,z,a,b in S[::4]:
    a,b=math.radians(a),math.radians(b); px,pz=x+.55*math.sin(a),z+.55*math.cos(a)
    for k,X in P:
        c=min(clear(x,z,a,-1.1,5.2,1.25,X),clear(px,pz,b,-9.6,1.2,1.28,X))
        if c<best.get(k,(99,))[0]: best[k]=(c,round(float(x),1),round(float(z),1))
print({k:(round(float(v[0]),2),)+v[1:] for k,v in sorted(best.items(),key=lambda q:q[1][0])})
# height under the silo
V=np.concatenate([X for k,X in P if k in('Silos','Most_tasmy')]); m=M(0); mine.Silo(m); V=np.array([tuple(v) for v in m.v]); q=V[(abs(V[:,1]-22)<1.3)&(abs(V[:,0]+2)<8)&(V[:,2]>1)]; print('najniżej nad pasem przy silosie',q[:,2].min())
m=M(0); mine.Bridge(m); V=np.array([tuple(v) for v in m.v]); q=V[(abs(V[:,0]-26)<1.4)&(V[:,2]>1)]; print('most taśmy nad pasem x=26 (y 8-36)', q[:,2].min())
