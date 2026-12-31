import pickle,numpy as np,gzip,collections,sys,time
QS=np.where(np.arange(52)<22,4095,1023)[None,:,None]
def norm(q): return q/np.linalg.norm(q,axis=-1,keepdims=True)
def ciagle(q):
    q=q.copy(); d=(q[1:]*q[:-1]).sum(-1); s=np.where(d<0,-1.,1.); s=np.concatenate([np.ones((1,)+s.shape[1:]),np.cumprod(s,0)]); return q*s[...,None]
def odtworz(q,n): # liniowo z m do n
    m=len(q); t=np.linspace(0,m-1,n); i=np.minimum(t.astype(int),m-2); u=(t-i)[:,None,None]; return norm(q[i]*(1-u)+q[i+1]*u)
def ang(a,b): return np.degrees(2*np.arccos(np.clip(np.abs((a*b).sum(-1)),0,1)))
def rzadziej(c):
    q=ciagle(norm(c['q'])); n=len(q); best=q; k=1
    for d in(6,4,3,2):
        m=max(2,(n-1)//d+1); 
        if n<20: break
        t=np.linspace(0,n-1,m); i=np.minimum(t.astype(int),n-2); u=(t-i)[:,None,None]; w=norm(q[i]*(1-u)+q[i+1]*u); e=ang(odtworz(w,n),q)
        if np.percentile(e[:,:22],99)<1.3 and e[:,:22].max()<4 and np.percentile(e[:,22:],99)<4: return m
    return n
def tab(x,m):
    n=len(x); t=np.linspace(0,n-1,m); i=np.minimum(t.astype(int),max(0,n-2)); u=(t-i).reshape((-1,)+(1,)*(x.ndim-1)); return x[i]*(1-u)+x[np.minimum(i+1,n-1)]*u
def zapis(c):
    m=rzadziej(c); q=norm(tab(ciagle(norm(c['q'])),m)); s=np.where(q[...,3:]<0,-1,1); v=np.round((q*s)[...,:3]*QS).astype(np.int16).reshape(m,-1)
    r=np.round(np.clip(np.concatenate([tab(c['h'],m),tab(c['L'],m),tab(c['P'],m)],1)*4000,-32767,32767)).astype(np.int16)
    a=np.concatenate([v,r],1); d=np.diff(a,axis=0,prepend=0).astype(np.int16); d2=d.T.copy(); u=d2.reshape(-1).view(np.uint16); z=((d2.reshape(-1).astype(np.int32)<<1)^(d2.reshape(-1).astype(np.int32)>>31)).astype(np.uint16)
    return m,np.concatenate([(z&255).astype(np.uint8),(z>>8).astype(np.uint8)]).tobytes()
if __name__=='__main__':
    b=pickle.load(open('/home/claude/brax/baza.pkl','rb')); C=b['clips']; t=time.time(); tot=0; k=0; f0=f1=0
    for c in C[::12]:
        m,x=zapis(c); g=len(gzip.compress(x,9)); tot+=g; f0+=len(c['q']); f1+=m; k+=1
    print(k,'klipow',tot/1e6,'MB; calosc ok.',tot*len(C)/k/1e6,'MB; klatki',f0,'->',f1,round(time.time()-t),'s')
