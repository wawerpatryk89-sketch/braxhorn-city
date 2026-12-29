# POMIAR RUCHU: ślizg łap, zmiana długości kości, kąty stawów, rozciąganie skóry, szarpnięcia, zapętlenie
import sys; sys.path.insert(0,'/home/claude/praca/ruch'); from glb import *
class Zw:
    def __init__(s,f,siatka='Tygrys_LOD2'):
        g=s.g=Glb(f); s.id={n:i for i,n in enumerate(g.naz)}; n=s.id[siatka]; m=g.j['meshes'][g.N[n]['mesh']]['primitives'][0]; sk=g.j['skins'][g.N[n]['skin']]; s.jo=np.array(sk['joints']); s.ib=g.acc(sk['inverseBindMatrices']).reshape(-1,4,4).transpose(0,2,1).astype(float)
        s.V=g.acc(m['attributes']['POSITION']).astype(float); s.J=g.acc(m['attributes']['JOINTS_0']).astype(int); s.W=g.acc(m['attributes']['WEIGHTS_0']).astype(float); s.W/=s.W.sum(1,keepdims=True); s.I=g.acc(m['indices']).ravel().astype(int).reshape(-1,3)
        e=np.sort(np.concatenate([s.I[:,[0,1]],s.I[:,[1,2]],s.I[:,[2,0]]]),1); s.E=np.unique(e,axis=0); s.L0=np.linalg.norm(s.V[s.E[:,0]]-s.V[s.E[:,1]],axis=1)
    def skora(s,M):   # M: (węzły,4,4)
        B=M[s.jo]@s.ib; v=np.c_[s.V,np.ones(len(s.V))]; o=np.zeros((len(s.V),3))
        for k in range(4): o+=s.W[:,k,None]*np.einsum('nij,nj->ni',B[s.J[:,k]][:,:3],v)
        return o
def kat(a,b,c): u=a-b; v=c-b; return np.degrees(np.arccos(((u*v).sum(-1)/np.linalg.norm(u,axis=-1)/np.linalg.norm(v,axis=-1)).clip(-1,1)))
NOGI={'przednia L':('Lopatka_L','Ramie_L','Przedramie_L','Srodrecze_L','Palce_P_L'),'przednia P':('Lopatka_P','Ramie_P','Przedramie_P','Srodrecze_P','Palce_P_P'),'tylna L':('Udo_L','Podudzie_L','Srodstopie_L','Palce_T_L'),'tylna P':('Udo_P','Podudzie_P','Srodstopie_P','Palce_T_P')}
def raport(z,nazwa,v=0.,fps=120,krotko=False,dane=None):
    g=z.g; cz,T,R,S,tm=dane if dane else g.klip(nazwa,fps=fps); fps=(len(cz)-1)/tm; M=g.swiat(T,R,S); P=M[:,:,:3,3]; P0=g.swiat(g.T0[None],g.R0[None],g.S0[None])[0][:,:3,3]; print(f'=== {nazwa}: {tm:.2f} s, prędkość {v} m/s')
    # wierzchołki spodu każdej łapy: 60 najniższych w pozie spoczynkowej wśród należących do palców
    wyn={}
    dl=[]
    for i in range(len(g.N)):
        p=g.par[i]
        if p<0 or i not in z.jo or p not in z.jo or 'pom' in g.naz[i]: continue
        l0=np.linalg.norm(P0[i]-P0[p]); l=np.linalg.norm(P[:,i]-P[:,p],axis=1)
        if l0>.02: dl.append((abs(l/l0-1).max()*100,g.naz[p]+'→'+g.naz[i]))
    dl.sort(reverse=True); print(' zmiana długości kości, najwięcej:',', '.join(f'{b} {a:.1f}%' for a,b in dl[:4]))
    for nz,l in NOGI.items():
        pal=z.id[l[-1]]; wag=(z.W*(z.jo[z.J]==pal)).sum(1)+(z.W*(z.jo[z.J]==z.id[l[-1].replace('_L','_pom_L').replace('_P','_pom_P') if 0 else l[-1]])).sum(1)*0; kan=np.where(wag>.5)[0]; kan=kan[np.argsort(z.V[kan][:,1])[:40]]
        Q=np.stack([sum(z.W[kan,k,None]*np.einsum('nij,nj->ni',(M[f][z.jo]@z.ib)[z.J[kan,k]][:,:3],np.c_[z.V[kan],np.ones(len(kan))]) for k in range(4)) for f in range(len(cz))]); y=Q[:,:,1].min(1); c=Q.mean(1); zsw=c[:,2]+v*cz
        ziem=y<y.min()+.012 if v else np.ones(len(cz),bool); d=np.diff(zsw)*(ziem[1:]&ziem[:-1]); dx=np.diff(c[:,0])*(ziem[1:]&ziem[:-1]); wyn[nz]=(ziem.mean(),)
        # ślizg w jednym podparciu: rozrzut położenia na ziemi w świecie
        gr=[]; f=0; n=len(cz)
        zz=np.r_[ziem,ziem]; pos=np.r_[zsw,zsw+v*tm]; po=0; naj=0; st=0
        for k in range(2*n):
            if zz[k]:
                if po==0: st=k
                po+=1; seg=pos[st:k+1]; naj=max(naj,seg.max()-seg.min()) if po<n else naj
            else: po=0
        print(f'  {nz:11s} na ziemi {ziem.mean()*100:4.0f}% | najniżej {y.min()*100:+.1f} cm, najwyżej {y.max()*100:.1f} cm | ślizg w podparciu {naj*100:.1f} cm')
        k=[z.id[x] for x in l]
        if 'przed' in nz: a=[('bark',kat(P[:,k[0]],P[:,k[1]],P[:,k[2]])),('łokieć',kat(P[:,k[1]],P[:,k[2]],P[:,k[3]])),('nadgarstek',kat(P[:,k[2]],P[:,k[3]],P[:,k[4]]))]
        else: a=[('biodro',kat(P[:,z.id['Ledzwie']],P[:,k[0]],P[:,k[1]])),('kolano',kat(P[:,k[0]],P[:,k[1]],P[:,k[2]])),('skok',kat(P[:,k[1]],P[:,k[2]],P[:,k[3]]))]
        if not krotko: print('              ',', '.join(f'{b} {x.min():.0f}–{x.max():.0f}°' for b,x in a))
    # skóra
    roz=[]; fr=np.linspace(0,len(cz)-1,min(12,len(cz))).astype(int)
    for f in fr:
        o=z.skora(M[f]); L=np.linalg.norm(o[z.E[:,0]]-o[z.E[:,1]],axis=1); ok=z.L0>.004; r=L[ok]/z.L0[ok]; roz.append((np.percentile(r,99.5),np.percentile(r,.5),(r>1.5).mean()*100,(r<.5).mean()*100))
    roz=np.array(roz); print(f' skóra: rozciągnięta ponad 1,5× {roz[:,2].max():.2f}% krawędzi, ściśnięta poniżej 0,5× {roz[:,3].max():.2f}%, skrajne {roz[:,0].max():.2f}× / {roz[:,1].min():.2f}×')
    # szarpnięcia: przyspieszenie kątowe i zapętlenie
    dR=np.abs((R[-1]*R[0]).sum(1)).clip(0,1); sz=np.degrees(2*np.arccos(dR)); ii=np.argsort(-sz)[:2]; pp=np.linalg.norm(T[-1]-T[0],axis=1).max()*1000; print(f' zapętlenie: największy skok kości {sz.max():.2f}° ({g.naz[ii[0]]}), przesunięcie {pp:.1f} mm')
    dq=np.degrees(2*np.arccos(np.abs((R[1:]*R[:-1]).sum(2)).clip(0,1)))*fps; ac=np.abs(np.diff(dq,axis=0)); q=np.unravel_index(ac.argmax(),ac.shape); print(f' największa prędkość kątowa {dq.max():.0f}°/s ({g.naz[np.unravel_index(dq.argmax(),dq.shape)[1]]}), największa zmiana prędkości z klatki na klatkę {ac.max():.0f}°/s ({g.naz[q[1]]} w {cz[q[0]]:.2f} s)')
if __name__=='__main__':
    z=Zw('/mnt/user-data/uploads/BRAXHORN/ProjektURP/Assets/Zwierzeta/Tygrys/Tygrys.glb'); raport(z,'Chodzi',1.); raport(z,'Biegnie',7.2)
    for k in ('Stoi','Rozglada_sie','Reaguje','Je','Spi'): raport(z,k,0,krotko=True,fps=60)
