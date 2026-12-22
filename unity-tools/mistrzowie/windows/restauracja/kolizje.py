import numpy as np,json; from PIL import Image
G='/home/claude/win/restauracja/gra/'; D=dict(np.load(G+'geo.npz')); MA=json.load(open(G+'maty.json')); P=D['P'];M=D['M'].astype(int);C=D['C']; nm=np.array(MA)[M]
n=np.cross(P[:,1]-P[:,0],P[:,2]-P[:,0]); ar=np.linalg.norm(n,axis=1)/2; nz=n[:,2]/np.maximum(ar*2,1e-12); q=P.mean(1)
gorne=(nz>.8)&(ar>.02)&(C==0); h=np.round(P[gorne].reshape(-1,3,3)[:,:,2].mean(1),2); v,ix=np.unique(h,return_inverse=True); s=np.bincount(ix,weights=ar[gorne]); o=np.argsort(-s)[:16]; print('poziomy podłóg (z, m2):',[(float(v[i]),round(float(s[i]))) for i in o])
S=.05; X0,Y0=-26.6,-15; W,H=int(53.4/S),int(28.8/S)
def mapa(z0,z1,w):
    """zajętość rzutu między wysokościami: próbkowanie powierzchni trójkątów"""
    I=np.zeros((H,W),bool); t=P[w]; t=t[(t[:,:,2].min(1)<z1)&(t[:,:,2].max(1)>z0)]; a=np.linalg.norm(np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0]),axis=1)/2; e=np.max([np.linalg.norm(t[:,(i+1)%3]-t[:,i],axis=1) for i in range(3)],0); k=np.maximum(np.ceil(e/(S*.7)).astype(int),1); 
    for kk in np.unique(k):
        u=t[k==kk]; m=kk+1; a_,b_=np.meshgrid(np.arange(m+1)/m,np.arange(m+1)/m); f=(a_+b_)<=1+1e-6; a1,b1=a_[f],b_[f]
        for c in range(0,len(u),4000):
            z=u[c:c+4000]; p=z[:,None,0]*(1-a1-b1)[None,:,None]+z[:,None,1]*a1[None,:,None]+z[:,None,2]*b1[None,:,None]; p=p.reshape(-1,3); p=p[(p[:,2]>z0)&(p[:,2]<z1)]; ix=((p[:,0]-X0)/S).astype(int); iy=((p[:,1]-Y0)/S).astype(int); g=(ix>=0)&(ix<W)&(iy>=0)&(iy<H); I[iy[g],ix[g]]=True
    return I
if __name__=='__main__':
    ob=(C!=2)&~np.isin(nm,['płomień','lustro wody','fern_02','calathea_orbifolia_01','anthurium_botany_01','pachira_aquatica_01_leaves','shrub_04','palma liść'])
    a=mapa(.62,2.0,ob); 
    for zz in v[o]:
        if 4<zz<6.5: MZ=zz; break
    print('antresola',MZ); b=mapa(MZ+.15,MZ+1.5,ob); np.savez(G+'mapy.npz',a=a,b=b,MZ=MZ)
    im=np.zeros((H*2,W,3),np.uint8); im[:H][a]=(255,255,255); im[H:][b]=(255,200,120); im=im.copy(); im[:H]=im[:H][::-1]; im[H:]=im[H:][::-1]; J=Image.fromarray(im); 
    from PIL import ImageDraw; d=ImageDraw.Draw(J)
    for x in range(-25,27,5): d.line([((x-X0)/S,0),((x-X0)/S,H*2)],fill=(60,60,120)); d.text(((x-X0)/S+2,2),str(x),fill=(120,200,255))
    for y in range(-15,14,5): d.line([(0,H-(y-Y0)/S),(W,H-(y-Y0)/S)],fill=(60,60,120)); d.text((2,H-(y-Y0)/S+1),str(y),fill=(120,200,255))
    for f,c in(('kelnerka',(255,60,60)),):
        I=json.load(open(G+'zaloga_'+f+'.json')); d.line([((x-X0)/S,H-(y-Y0)/S) for x,y,z in I['droga']],fill=c,width=4); print('droga',I['droga'][0],I['droga'][len(I['droga'])//2],I['droga'][-1])
    J.save('/home/claude/win/restauracja/mapa.png')
def prostokaty(I):
    """rozłączne prostokąty przykrywające zajęte pola (zachłannie, największe najpierw po wierszach)"""
    I=I.copy(); R=[]
    for y in range(H):
        x=0
        while x<W:
            if not I[y,x]: x+=1; continue
            x1=x
            while x1<W and I[y,x1]: x1+=1
            y1=y+1
            while y1<H and I[y1,x:x1].all(): y1+=1
            I[y:y1,x:x1]=False; R.append((X0+x*S,Y0+y*S,X0+x1*S,Y0+y1*S)); x=x1
    return R
def zamknij(I,r=1):
    """domknięcie: szpary węższe niż 2r pól znikają"""
    def roz(A):
        for _ in range(r): B=A.copy(); B[1:]|=A[:-1]; B[:-1]|=A[1:]; B[:,1:]|=A[:,:-1]; B[:,:-1]|=A[:,1:]; A=B
        return A
    return ~roz(~roz(I))
def grubo(I,k):
    h,w=I.shape[0]//k*k,I.shape[1]//k*k; J=I[:h,:w].reshape(h//k,k,w//k,k).any((1,3)); O=np.zeros_like(I); O[:h,:w]=np.repeat(np.repeat(J,k,0),k,1); return O
if __name__=='__main__':
    ys,xs=np.mgrid[0:H,0:W]; cx=X0+(xs+.5)*S; cy=Y0+(ys+.5)*S; sch=(cx>14.75)&(cx<18.6)&(cy>-.25)&(cy<3.65); dr=(cx>1.9)&(cx<4.15)&(cy>9.8)&(cy<10.2); B=[]
    def dodaj(I,z0,z1,k): 
        R=prostokaty(grubo(zamknij(I&~sch&~dr),k)&~sch&~dr); B.extend([[round(float(v),3) for v in(x0,y0,z0,x1,y1,z1)] for x0,y0,x1,y1 in R]); return len(R)
    os_=lambda *n: np.isin(nm,n); bez=['płomień','lustro wody','fern_02','calathea_orbifolia_01','anthurium_botany_01','pachira_aquatica_01_leaves','shrub_04','palma liść']; ob=(C!=2)&(C<4)&~np.isin(nm,bez)
    wys=mapa(1.25,2.0,ob); nis=mapa(.60,1.25,ob)&~wys
    print('parter wysokie',dodaj(wys,.0,4.0,3),'niskie',dodaj(nis,.0,1.3,5))
    mur=mapa(4.6,7.0,(C==0)&~np.isin(nm,['orzech','led słaby','szkło balustrady','mosiądz'])); ant=(cx>-9.45)&(cy>2.9)
    print('ściany w górę',dodaj(mur&((cy<-3.3)|(cy>9.45)|(cx<-19.2)|(cx>19.2))&(abs(cx)<20.1)&(cy<10.7)&(cy>-8.2),4.0,9.0,5))
    g=mapa(MZ+.15,MZ+1.6,ob); print('antresola',dodaj(g&ant&(cy<9.5)&(cx<19.3),MZ,MZ+1.35,3))
    # podłogi i schody: prawdziwe trójkąty (bez zagęszczania)
    n_=nz>.75; pod=(C==0)&n_&(ar>.0008)&(q[:,2]<4.6)&~np.isin(nm,['led słaby','szkło','szkło balustrady','klosz','neon litery','zaprawa','lustro wody']); po=pod&((np.abs(q[:,2]-.45)<.03)|(np.abs(q[:,2]-MZ)<.03)|(q[:,2]<.32)|(np.abs(q[:,2]-.35)<.02))&~(sch_:=((q[:,0]>14.7)&(q[:,0]<18.6)&(q[:,1]>-.3)&(q[:,1]<3.7)&(q[:,2]>.5)))
    sk=(C==0)&(q[:,0]>14.75)&(q[:,0]<18.6)&(q[:,1]>-.25)&(q[:,1]<3.65)&(q[:,2]>.44)&(q[:,2]<5.7)&~np.isin(nm,['led słaby','kamień murowany','zaprawa','klosz'])
    T=P[(po&(ar>.004))|sk]; vv,ii=np.unique(np.round(T.reshape(-1,3),3),axis=0,return_inverse=True); print('siatka podłóg i schodów',len(T),'wierzchołki',len(vv),'pudeł',len(B))
    # Unity: (x,y,z) = (Bx,Bz,By)
    json.dump(dict(pudla=[dict(a=[b[0],b[2],b[1]],b=[b[3],b[5],b[4]]) for b in B],wierz=[round(float(x),3) for v_ in vv for x in(v_[0],v_[2],v_[1])],troj=ii.reshape(-1,3)[:,::-1].ravel().tolist()),open(G+'Restauracja_Kolizje.json','w'),separators=(',',':'))
    im=np.zeros((H*2,W,3),np.uint8); d=np.zeros((2,H,W),np.uint8)
    for b in B:
        i=0 if b[2]<3.9 else 1; x0,x1=int((b[0]-X0)/S+.5),int((b[3]-X0)/S+.5); y0,y1=int((b[1]-Y0)/S+.5),int((b[4]-Y0)/S+.5); d[i,y0:y1,x0:x1]=120+(hash(tuple(b))%130)
    im[:H,:,0]=d[0][::-1]; im[H:,:,1]=d[1][::-1]; Image.fromarray(im).save('/home/claude/win/restauracja/mapa_kol.png')
