# film z jednej kamery + symetria ciała = dwa widoki. Punkty 2D -> ruch 3D przez dopasowanie (bundle adjustment)
import numpy as np; from scipy.optimize import least_squares; from scipy.sparse import lil_matrix; from scipy.spatial.transform import Rotation as Ro; from scipy.ndimage import median_filter,gaussian_filter1d
# pary (lewy,prawy): barki, łokcie, nadgarstki, biodra, kolana, kostki, pięty, palce stóp, uszy, śródręcze(19/20 palec wsk.)
PA=dict(S=(11,12),E=(13,14),W=(15,16),H=(23,24),K=(25,26),A=(27,28),P=(29,30),T=(31,32),U=(7,8),I=(19,20)); N=list(PA)
def rekon(plik,a,b,stale=(),co=2,foc=1700.,wz=1.75,it=80,bez=(),lawka=False,wisi=False,nogi=1.,slabe={},sstat=.004):
    d=np.load(plik); A,v,W,fps=d['A'],d['v'],d['W'],float(d['fps']); i0,i1=int(a*fps),min(len(A),int(b*fps)+1); A,v,W=A[i0:i1],v[i0:i1],W[i0:i1]
    A=median_filter(A,size=(5,1,1)); A=A[::co]; v=v[::co]; W=W[::co]; f=fps/co; n=len(A)
    o2=np.stack([np.stack([A[:,PA[k][s]] for k in N],1) for s in(0,1)],1)   # n,2,10,2
    vi=np.stack([np.stack([v[:,PA[k][s]] for k in N],1) for s in(0,1)],1); w=np.clip((vi-.25)/.5,0.04,1); 
    for k in bez: w[:,:,N.index(k)]=0
    for k in('K','A','P','T'): w[:,:,N.index(k)]*=nogi
    for k,x in slabe.items(): w[:,:,N.index(k)]*=x
    o3=np.stack([np.stack([W[:,PA[k][s]] for k in N],1) for s in(0,1)],1)
    l=((o3[:,0,N.index('H')]-o3[:,1,N.index('H')]).mean(0)+(o3[:,0,N.index('S')]-o3[:,1,N.index('S')]).mean(0)); l/=np.linalg.norm(l); u=np.array([0,-1.,0]); u-=l*(u@l); u/=np.linalg.norm(u); fw=np.cross(l,u); R0=np.stack([l,u,fw],1)
    B=np.einsum('ij,nskj->nski',R0.T,o3); M=np.zeros((n,10,3)); M[...,0]=(B[:,0,:,0]-B[:,1,:,0])/2; M[...,1:]=(B[:,0,:,1:]+B[:,1,:,1:])/2   # x = pół rozstawu, y, z
    M=gaussian_filter1d(M,1.5,axis=0); iS,iH=N.index('S'),N.index('H')
    # proporcje człowieka (Drillis i Contini / Winter): ułamek wzrostu
    AN={'SE':.186,'EW':.146,'HK':.245,'KA':.246,'AP':.050,'AT':.110,'PT':.135,'WI':.050,'SU':.125}; ls=np.median(np.linalg.norm(M[:,N.index('H')]-M[:,N.index('K')],axis=-1))+np.median(np.linalg.norm(M[:,N.index('S')]-M[:,N.index('E')],axis=-1)); k_=wz*(.245+.186)/ls; M=M*k_; o3=o3*k_
    # skala i głębia
    px=np.median(np.linalg.norm((o2[:,:,iS]-o2[:,:,iH]),axis=-1)); C3=o3[:,:,iS]-o3[:,:,iH]; m2=np.median(np.linalg.norm(C3[...,:2],axis=-1)); Z0=foc*m2/px; ce=(o2[:,:,iS]+o2[:,:,iH]).mean((0,1))/2; cm=(o3[:,:,iS]+o3[:,:,iH]).mean((0,1))/2
    M0=M.copy(); t0=np.array([(ce[0]-640)/foc*Z0,(ce[1]-360)/foc*Z0,Z0])-cm
    # ruch całego ciała w czasie (MediaPipe ma biodra w zerze): przesunięcie na klatkę z 2D
    for i in range(n):
        q=np.einsum('ij,skj->ski',R0,np.stack([M[i]*[1,1,1],M[i]*[-1,1,1]])); ww=w[i][...,None]; p=(o2[i]-[640,360])/foc*(Z0); dx=((p-(q[...,:2]+t0[:2]))*ww).sum((0,1))/ww.sum((0,1)); M0[i,:,1:]+=(R0.T@np.array([dx[0],dx[1],0]))[1:]
    KO=[('S','E'),('E','W'),('H','K'),('K','A'),('A','P'),('A','T'),('P','T'),('W','I'),('S','U')]; ko=[(N.index(a_),N.index(b_)) for a_,b_ in KO]; L0=np.array([AN[a_+b_]*wz for a_,b_ in KO]); SH0=.285*wz; ST=[N.index(k) for k in stale]
    g=np.concatenate([Ro.from_matrix(R0).as_rotvec(),t0,[0.],L0,[SH0,.108*wz,.052*wz,.043*wz]]); ng=len(g); x0=np.concatenate([g,M0.ravel()])
    sc=dict(px=2.5,ko=.006,sm=.010,st=sstat)
    o_top=M0[:,N.index('W'),1]-M0[:,iS,1]
    def res(x):
        gg=x[:ng]; M=x[ng:].reshape(n,10,3); R=Ro.from_rotvec(gg[:3]).as_matrix(); fo=foc*np.exp(gg[6]); P=np.stack([M,M*[-1,1,1]],1); c=np.einsum('ij,nskj->nski',R,P)+gg[3:6]; p=c[...,:2]/np.maximum(c[...,2:],.3)*fo+[640,360]; r=((p-o2)/sc['px']); r=r/np.sqrt(1+(np.linalg.norm(r,axis=-1,keepdims=True)/3)**2)**.5*w[...,None]
        L=gg[7:7+len(ko)]; kr=np.stack([(np.linalg.norm(M[:,a_]-M[:,b_],axis=-1)-L[j])/(sc['ko']*(3 if KO[j] in(('S','U'),('W','I')) else 1)) for j,(a_,b_) in enumerate(ko)],1); h=gg[7+len(ko):]
        k2=np.stack([(np.linalg.norm((M[:,iS]-M[:,iH])[:,1:],axis=-1)-h[0])/.02,(M[:,iS,0]-h[1])/.012,(M[:,iH,0]-h[2])/.004,(M[:,N.index('U'),0]-h[3])/.004],1)
        s2=(M[2:]-2*M[1:-1]+M[:-2])/sc['sm']; stl=(M[1:,ST]-M[:-1,ST])/sc['st'] if ST else np.zeros((n-1,0,3))
        pr=np.concatenate([gg[6:7]/.06,(L-L0)/(np.where(np.isin(np.arange(len(ko)),[4,5,6,7,8]),.03,.008)*L0),(h-g[7+len(ko):])/(np.array([.010,.015,.02,.05])*np.abs(g[7+len(ko):]))])
        iW,iK,iA=N.index('W'),N.index('K'),N.index('A')
        if lawka: # plaska lawka: bark i biodro na tej samej wysokosci; na gorze sztanga nad barkiem (inaczej nie daloby sie jej utrzymac)
            top=np.argsort(-o_top)[:max(4,n//9)]; pr=np.concatenate([pr,[(M[:,iS,1]-M[:,iH,1]).mean()/.002],(M[top,iW,2]-M[top,iS,2])/.006])
        if wisi: # w zwisie srodek ciala pod drazkiem
            dno=np.argsort(M0[:,iS,1])[:max(4,n//9)]; pr=np.concatenate([pr,(M[dno,iW,2]-(M[dno,iH,2]*.6+M[dno,iS,2]*.4))/.015])
        k2=np.concatenate([k2,np.minimum(M[:,[iK,iA],0]-.045,0)/.01],1)
        return np.concatenate([r.reshape(n,-1),kr,k2],1).ravel(),s2.reshape(n-2,-1).ravel(),stl.reshape(n-1,-1).ravel(),pr
    def F(x): return np.concatenate(res(x))
    a_,b_,c_,d_=res(x0); m1=len(a_)//n; m=len(a_)+len(b_)+len(c_)+len(d_); J=lil_matrix((m,len(x0)),dtype=int)
    for i in range(n): J[i*m1:(i+1)*m1,ng+i*30:ng+(i+1)*30]=1
    J[:len(a_),:ng]=1; o=len(a_); q=len(b_)//(n-2)
    for i in range(n-2): J[o+i*q:o+(i+1)*q,ng+i*30:ng+(i+3)*30]=1
    o+=len(b_); q=len(c_)//(n-1)
    for i in range(n-1):
        if q: J[o+i*q:o+(i+1)*q,ng+i*30:ng+(i+2)*30]=1
    o+=len(c_); J[o:,:ng]=1
    s=least_squares(F,x0,jac_sparsity=J,method='trf',x_scale='jac',tr_solver='lsmr',max_nfev=it,ftol=1e-5); x=s.x; gg=x[:ng]; M=x[ng:].reshape(n,10,3); R=Ro.from_rotvec(gg[:3]).as_matrix(); fo=foc*np.exp(gg[6]); P=np.stack([M,M*[-1,1,1]],1); c=np.einsum('ij,nskj->nski',R,P)+gg[3:6]; p=c[...,:2]/c[...,2:]*fo+[640,360]; e=np.linalg.norm(p-o2,axis=-1); bl=[float(np.sum(e[:,:,k]*w[:,:,k])/max(1e-6,np.sum(w[:,:,k]))) for k in range(10)]
    L=gg[7:7+len(ko)]; print(plik.split('/')[-1],'klatek',n,'koszt',round(s.cost),'ogniskowa',round(fo),'błąd px',dict(zip(N,np.round(bl,1)))); print('   kości',dict(zip([a+b for a,b in KO],np.round(L,3))),'tułów,bark,biodro,ucho',np.round(gg[7+len(ko):],3))
    # nos: na osi ciala, stala odleglosc od uszu -> pochylenie glowy
    no=A[:,0]; U=M[:,N.index('U')]; best=[]
    for i in range(n):
        an=np.linspace(-2.6,2.6,261); Q=np.stack([0*an,U[i,1]+.115*wz/1.75*np.sin(an),U[i,2]+.115*wz/1.75*np.cos(an)],1); q=Q@R.T+gg[3:6]; p2=q[:,:2]/q[:,2:]*fo+[640,360]; best.append(np.linalg.norm(p2-no[i],axis=1))
    return dict(M=M,f=f,L=L,R=R,N=N,bl=bl,glowa=np.array(best),kat=np.linspace(-2.6,2.6,261),wz=wz,vn=v[:,0])
if __name__=='__main__':
    import sys,pickle
    D='/home/claude/nagr/wideo/'; Z={}
    for n,a,b,st,op in[('Bench_press',0,7.1,('A','P','T','H','S','U'),dict(lawka=False,sstat=.0015,wz=1.66,nogi=.5)),('Pull-ups',.1,6,('W',),dict(wisi=True,nogi=.35,wz=1.8)),('Deadlift',.1,7.4,('A','P','T'),dict(wz=1.8)),('Bent-over_row',0,5.1,('A','P','T'),dict(wz=1.66)),('Shoulder_press',.1,6.9,('A','P','T'),dict(wz=1.8)),('Squat',0,7.1,('A','P','T'),dict(wz=1.8))]:
        if len(sys.argv)>1 and n not in sys.argv[1:]: continue
        Z[n]=rekon(D+n+'.npz',a,b,st,**op,bez=('A','P','T') if n in('Shoulder_press',) else ()); pickle.dump(Z[n],open(D+n+'.pkl','wb'))
