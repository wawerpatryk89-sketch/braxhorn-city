# ŚLIZG: dla każdej pary klatek bierze punkty spodu łapy, które w obu dotykają ziemi (do 4 mm), i liczy, o ile przesunęły się po ziemi
from chod import *
def slizg(z,T,R,S,cz,v,prog=.004,prn=True):
    g=z.g; M=g.swiat(T,R,S); wyn={}
    for nz,l in NOGI.items():
        pal=z.id[l[-1]]; pom=z.id[l[-1][:-2]+'_pom'+l[-1][-2:]]; w=(z.W*((z.jo[z.J]==pal)|(z.jo[z.J]==pom))).sum(1); k=np.where((w>.55)&(z.V[:,1]<.05))[0]; Q=[]
        for f in range(len(cz)):
            B=M[f][z.jo]@z.ib; h=np.c_[z.V[k],np.ones(len(k))]; Q.append(sum(z.W[k,q,None]*np.einsum('nij,nj->ni',B[z.J[k,q]][:,:3],h) for q in range(4)))
        Q=np.array(Q); Q[:,:,2]+=v*cz[:,None]; dno=np.percentile(Q[:,:,1].min(1),20); st=Q[:,:,1]<dno+prog; d=[]; sm=0; naj=0; ak=0
        for f in range(1,len(cz)):
            b=st[f]&st[f-1]
            if b.sum()>=3: x=np.linalg.norm(np.median((Q[f]-Q[f-1])[b][:,[0,2]],axis=0)); ak+=x; naj=max(naj,ak); d.append(x)
            else: ak=0
        wyn[nz]=(naj*100,len(d)/(len(cz)-1)*100,Q[:,:,1].min()*100,Q[:,:,1].min(1).max()*100)
        if prn: print(f'  {nz:11s} dotyka ziemi {wyn[nz][1]:3.0f}% kroku | ślizg w jednym podparciu {naj*100:4.1f} cm | najniżej {wyn[nz][2]:+.1f} cm | uniesienie {wyn[nz][3]:.1f} cm')
    return wyn
if __name__=='__main__':
    z=Zw('/mnt/user-data/uploads/BRAXHORN/ProjektURP/Assets/Zwierzeta/Tygrys/Tygrys.glb')
    for k,v in (('Chodzi',1.),('Biegnie',7.2)): cz,T,R,S,tm=z.g.klip(k,fps=120); print('OBECNY',k); slizg(z,T,R,S,cz,v)
