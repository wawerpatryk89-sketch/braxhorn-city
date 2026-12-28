import sys,cv2,numpy as np; from wy import *
def rys(li,oko,cel,W=1100,H=700,fov=60):
    f=np.array(cel,float)-oko; f/=np.linalg.norm(f); r=np.cross([0,1,0],f); r/=np.linalg.norm(r); u=np.cross(f,r); I=np.full((H,W,3),(235,200,160),'u1'); Q=[];D=[];C=[]; s=H/2/np.tan(np.radians(fov/2)); L=np.array([.45,.8,-.4]); L/=np.linalg.norm(L)
    for v,t,k in li:
        p=v-oko; x=p@r; y=p@u; z=p@f; q=np.stack([W/2+x/np.maximum(z,.05)*s,H/2-y/np.maximum(z,.05)*s,z],1); n=np.cross(v[t[:,1]]-v[t[:,0]],v[t[:,2]]-v[t[:,0]]); n/=np.linalg.norm(n,axis=1,keepdims=True)+1e-9; ok=(z[t].min(1)>.15)&((n*(v[t[:,0]]-oko)).sum(1)<0); a=.35+.65*np.clip(n@L,0,1); Q.append(q[t][ok]); D.append(z[t].mean(1)[ok]); C.append((a[:,None]*np.array(k))[ok])
    import ctypes; l=ctypes.CDLL('./zb.so'); Q=np.concatenate(Q).astype('f4'); C=np.concatenate(C).astype('f4').copy(); Zb=np.zeros((H,W),'f4'); F=lambda a,t:a.ctypes.data_as(ctypes.POINTER(t)); I=I.copy(); l.rys(len(Q),F(Q,ctypes.c_float),F(C,ctypes.c_float),W,H,F(Zb,ctypes.c_float),F(I,ctypes.c_ubyte)); return I
def grunt(h,x,z,r):
    X=np.arange(np.floor(x-r),x+r,.5); Z=np.arange(np.floor(z-r),z+r,.5); XX,ZZ=np.meshgrid(X,Z); V=np.stack([XX,g(h,XX,ZZ),ZZ],-1).reshape(-1,3); n=len(X); a=(np.arange(len(Z)-1)[:,None]*n+np.arange(n-1)).ravel(); return V,np.concatenate([np.stack([a,a+n,a+1],1),np.stack([a+1,a+n,a+n+1],1)])
if __name__=='__main__':
    Hn=np.load('/tmp/Hn2.npy'); K={'schody_kamien':(150,160,165),'porecz_drewno':(70,100,130),'porecz_lina':(90,150,190),'kolizja':(0,0,200)}
    o=glb('/tmp/schody_kamienne.glb'); print(len(o)); R=[]
    for oko,cel in(((121.5,41.5,240),(125.7,40.5,246)),((119,46,244),(128,45,252)),((174,37.5,-25),(166,41,-10))):
        c=np.array(cel); li=[(v,t[:,::-1],K[m]) for n,m,v,t in o if n.endswith('LOD0') and np.hypot(*(v.mean(0)-c)[[0,2]])<22]; vg,tg=grunt(Hn,c[0],c[2],14); li.append((vg,tg,(60,110,90))); R.append(rys(li,np.array(oko),c))
    cv2.imwrite('/tmp/pod.jpg',np.hstack(R))
