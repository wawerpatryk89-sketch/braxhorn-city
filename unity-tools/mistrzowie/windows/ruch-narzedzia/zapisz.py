# Tygrys_Ruch.glb: sam szkielet (te same nazwy i układ kości co w Tygrys.glb) i nowe klipy
import json,struct,numpy as np,sys
from glb import Glb
def zapisz(zrodlo,cel,klipy):
    j=zrodlo.j; N=[]
    for x in j['nodes']: y={k:v for k,v in x.items() if k in('name','translation','rotation','scale','children')}; N.append(y)
    b=bytearray(); bv=[]; ac=[]; an=[]
    def dod(a,typ):
        a=np.asarray(a,np.float32); bv.append(dict(buffer=0,byteOffset=len(b),byteLength=a.nbytes)); d=dict(bufferView=len(bv)-1,componentType=5126,count=len(a),type=typ)
        if typ=='SCALAR': d['min']=[float(a.min())]; d['max']=[float(a.max())]
        ac.append(d); b.extend(a.tobytes()); return len(ac)-1
    wez=set(); [wez.add(c['target']['node']) for a in j['animations'] for c in a['channels']]
    for n,(T,R,S,cz) in klipy.items():
        t=dod(cz,'SCALAR'); sm=[]; ch=[]
        for k in sorted(wez):
            for p,a,sp,typ in (('translation',T[:,k],zrodlo.T0[k],'VEC3'),('rotation',R[:,k],zrodlo.R0[k],'VEC4'),('scale',S[:,k],zrodlo.S0[k],'VEC3')):
                if p=='scale' and np.abs(a-sp).max()<1e-6: continue
                if p=='translation' and np.ptp(a,0).max()<1e-6 and np.abs(a-sp).max()<1e-6 : t2=dod([cz[0],cz[-1]],'SCALAR'); o=dod(a[[0,-1]],typ); sm.append(dict(input=t2,output=o,interpolation='LINEAR'))
                else: o=dod(a,typ); sm.append(dict(input=t,output=o,interpolation='LINEAR'))
                ch.append(dict(sampler=len(sm)-1,target=dict(node=k,path=p)))
        an.append(dict(name=n,samplers=sm,channels=ch))
    J=dict(asset=dict(version='2.0',generator='Braxhorn ruch 29.12.2026'),scene=0,scenes=[dict(nodes=[k for k in range(len(N)) if zrodlo.par[k]<0 and not ('mesh' in j['nodes'][k])])],nodes=N,animations=an,accessors=ac,bufferViews=bv,buffers=[dict(byteLength=len(b))])
    s=json.dumps(J,separators=(',',':')).encode(); s+=b' '*(-len(s)%4); b+=b'\0'*(-len(b)%4); open(cel,'wb').write(struct.pack('<III',0x46546C67,2,12+8+len(s)+8+len(b))+struct.pack('<II',len(s),0x4E4F534A)+s+struct.pack('<II',len(b),0x004E4942)+bytes(b)); return len(s)+len(b)
if __name__=='__main__':
    from zestaw import *
    w=lambda f:[np.load(f)[k] for k in('T','R','S','cz')]; K={'Chodzi':w('/tmp/chodzi.npz') if 'cz' in np.load('/tmp/chodzi.npz') else None,'Skrada':w('/tmp/SKRADA.npz'),'Trucht':w('/tmp/KLUS.npz'),'Spi':w('/tmp/SPI.npz'),'Je':w('/tmp/JE.npz'),'Lezy':w('/tmp/LEZY.npz')}
    c='/mnt/user-data/outputs/p/Tygrys_Ruch.glb'; print('bajty',zapisz(z.g,c,K)); g=Glb(c); print(g.klipy(),[g.naz[k] for k in g.j['scenes'][0]['nodes']])
    for n,(T,R,S,cz) in K.items():
        c2,T2,R2,S2,tm=g.klip(n,czasy=cz); M=z.g.swiat(T,R,S); M2=g.swiat(T2,R2,S2); print(n,'długość',round(tm,3),'klatek',len(cz),'różnica po zapisie mm',round(float(np.abs(M[:,sz.kol,:3,3]-M2[:,sz.kol,:3,3]).max())*1000,4),'szew pętli mm',round(float(np.abs(M2[0][sz.kol,:3,3]-M2[-1][sz.kol,:3,3]).max())*1000,3))
    cz,T,R,S,tm=z.g.klip('Biegnie'); print('dawny bieg',tm); slizg(z,T,R,S,cz,7.2)
