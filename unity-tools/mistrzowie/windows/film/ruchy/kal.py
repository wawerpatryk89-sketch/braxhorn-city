import sys,numpy as np; sys.path.insert(0,'/home/claude/film'); import ruchy as R
K=R.kos
def mul(a,b):
    ax,ay,az,aw=np.moveaxis(a,-1,0); bx,by,bz,bw=np.moveaxis(b,-1,0); return np.stack([aw*bx+ax*bw+ay*bz-az*by,aw*by-ax*bz+ay*bw+az*bx,aw*bz+ax*by-ay*bx+az*bw,aw*bw-ax*bx-ay*by-az*bz],-1)
inv=lambda q:q*np.array([-1,-1,-1,1])
def ang(a,b): return np.degrees(2*np.arccos(np.clip(np.abs((a*b).sum(-1)),0,1)))
def sred(c):
    A=np.einsum('ni,nj->ij',c,c); w,v=np.linalg.eigh(A); return v[:,-1]
q=R.R['Rozgrzewka'][5].astype(float); q/=np.linalg.norm(q,axis=-1,keepdims=True); Q=np.load('Warming_Up.npz')['Q'][:len(q)]
C=np.stack([sred(mul(inv(Q[:,j]),q[:,j])) for j in range(len(K))]); C*=np.sign(C[:,3:4]+1e-9)
if __name__=='__main__':
    e=ang(mul(Q,C[None]),q); print('reszta Rozgrzewka',' '.join(f'{K[j]}:{e[:,j].mean():.1f}/{e[:,j].max():.0f}' for j in range(26)))
    for n,f in (('Wygrana','Victory'),):
        q2=R.R[n][5].astype(float); Q2=np.load(f+'.npz')['Q']; m=min(len(q2),len(Q2)); e=ang(mul(Q2[:m],C[None]),q2[:m]); print(n,' '.join(f'{K[j]}:{e[:,j].mean():.1f}' for j in range(26)))
    print('korekty',' '.join(f'{K[j]}:{ang(C[j],np.array([0,0,0,1.])):.0f}' for j in range(52)))
    np.save('C.npy',C)
