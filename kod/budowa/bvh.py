import numpy as np,re
def wczytaj(p,co=1,do=None,od=0):
    """BVH -> nazwy, rodzice, offsety, obroty lokalne (macierze), pozycje korzenia, fps"""
    with open(p,errors='ignore') as f:
        N,PA,OF,CH,st=[],[],[],[],[]; end=False; 
        for l in f:
            w=l.split()
            if not w: continue
            if w[0] in('ROOT','JOINT'): N.append(w[1]); PA.append(st[-1] if st else -1); CH.append([]); OF.append([0,0,0]); cur=len(N)-1; end=False
            elif w[0]=='End': N.append(N[st[-1]]+'_kon'); PA.append(st[-1]); CH.append([]); OF.append([0,0,0]); cur=len(N)-1
            elif w[0]=='{': st.append(cur)
            elif w[0]=='}': st.pop()
            elif w[0]=='OFFSET': OF[cur]=[float(x) for x in w[1:4]]
            elif w[0]=='CHANNELS': CH[cur]=w[2:]
            elif w[0]=='Frames:': n=int(w[1])
            elif w[0]=='Frame': dt=float(w[2]); break
        R=[]
        for i,l in enumerate(f):
            if i<od: continue
            if do is not None and i>=do: break
            if (i-od)%co==0 and l.strip(): R.append(np.array(l.split(),np.float32))
    M=np.stack(R); return N,PA,np.array(OF,float),CH,M,1/dt/co
def fk(N,PA,OF,CH,M):
    n=len(M); J=len(N); GR=np.zeros((n,J,3,3)); GP=np.zeros((n,J,3)); k=0
    for j in range(J):
        L=np.broadcast_to(np.eye(3),(n,3,3)).copy(); t=np.broadcast_to(OF[j],(n,3)).copy(); pos=False
        for c in CH[j]:
            v=M[:,k]; k+=1; ax='XYZ'.index(c[0])
            if c.endswith('position'):
                if not pos: t=np.zeros((n,3)); pos=True
                t[:,ax]=v
            else:
                a=np.radians(v); co,s=np.cos(a),np.sin(a); R=np.zeros((n,3,3)); i1,i2=(ax+1)%3,(ax+2)%3; R[:,ax,ax]=1; R[:,i1,i1]=co; R[:,i2,i2]=co; R[:,i1,i2]=-s; R[:,i2,i1]=s; L=L@R
        if PA[j]<0: GR[:,j]=L; GP[:,j]=t
        else: GR[:,j]=GR[:,PA[j]]@L; GP[:,j]=GP[:,PA[j]]+np.einsum('nij,nj->ni',GR[:,PA[j]],t)
    return GR,GP
