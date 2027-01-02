# K6 z gotowych GLB -> uklad Unity (glTFast odbija X) -> prawdziwy kod gry (Przygotuj + BraxChampionsDrzwiSalonu) -> pomiar i zdjecie
import json,struct,os,shutil,subprocess,sys,numpy as np
W='/home/claude/work/test/praca/'; K=1.2944444
def glb(p):
    d=open(p,'rb').read(); n=struct.unpack_from('<I',d,12)[0]; J=json.loads(d[20:20+n]); B=d[28+n:]
    DT={5123:'<u2',5125:'<u4',5126:'<f4'}; NC={'SCALAR':1,'VEC2':2,'VEC3':3,'VEC4':4}
    def acc(i): a=J['accessors'][i]; v=J['bufferViews'][a['bufferView']]; return np.frombuffer(B,DT[a['componentType']],a['count']*NC[a['type']],v['byteOffset']).reshape(a['count'],-1)
    rod={c:i for i,x in enumerate(J['nodes']) for c in x.get('children',[])}; out=[]
    for i,x in enumerate(J['nodes']):
        t=x.get('translation',[0,0,0]); q=x.get('rotation',[0,0,0,1]); g=None
        if 'mesh' in x:
            pr=J['meshes'][x['mesh']]['primitives']; v=acc(pr[0]['attributes']['POSITION']).astype(float)*[-1,1,1]
            assert all(p['attributes']==pr[0]['attributes'] for p in pr); g=(v,[acc(p['indices']).reshape(-1,3)[:,::-1].astype(int) for p in pr],[J['materials'][p['material']]['name'] for p in pr])
        out.append((x['name'],rod.get(i,-1),[-t[0],t[1],t[2]],[q[0],-q[1],-q[2],q[3]],g))
    return out,J
def napis(t): b=t.encode(); assert len(b)<128; return bytes([len(b)])+b
mats={}
def wy(f):
    d=open(f,'rb').read(); o=0; R=[]
    def st():
        nonlocal o; n=0;s=0
        while 1:
            b=d[o]; o+=1; n|=(b&127)<<s; s+=7
            if b<128: break
        x=d[o:o+n].decode(); o+=n; return x
    def i4(): nonlocal o; x=struct.unpack_from('<i',d,o)[0]; o+=4; return x
    while True:
        n=st()
        if n=='KONIEC': return R
        m=[st() for _ in range(i4())]; c=i4(); v=np.frombuffer(d,'<f4',c*3,o).reshape(-1,3); o+=c*12; t=[]
        for _ in range(i4()): c=i4(); t.append(np.frombuffer(d,'<i4',c,o).reshape(-1,3)); o+=c*4
        R.append((n,[mats[q] for q in m],v/K,t))
if __name__=='__main__':
    shutil.rmtree(W,ignore_errors=True); [os.makedirs(W+x) for x in('we','wy','Assets/Braxhorn/AutaPoprawki/Dane')]
    A,JA=glb('k6out/k6_bx10027.glb'); L,_=glb('k6out/k6_bx10027_lod1.glb')
    T=[('SALON AUTO | BRAXHORN K6 | ekspozycja',-1,[0,0,0],[0,0,0,1],[1,1,1],None),('MODEL | metry GLB',0,[0,0,0],[0,0,0,1],[K]*3,None),('k6_bx10027 | GLB',1,[0]*3,[0,0,0,1],[1]*3,None),('LOD1 k6_bx10027',1,[0]*3,[0,0,0,1],[1]*3,None)]
    for X,r in((A,2),(L,3)):
        o=len(T); T+=[(n,r if p<0 else p+o,t,q,[1]*3,g) for n,p,t,q,g in X]
    mats={}
    with open(W+'we/K6.bin','wb') as f:
        f.write(napis('k6_bx10027')+napis('')+struct.pack('<i',len(T)))
        for i,(n,p,t,q,s,g) in enumerate(T):
            f.write(napis(n)+struct.pack('<i',p)+struct.pack('<10f',*t,*q,*s))
            if g is None: f.write(struct.pack('<i',-1)); continue
            f.write(struct.pack('<ii',len(g[1]),len(g[0]))+g[0].astype('<f4').tobytes())
            for j,tr in enumerate(g[1]): mats[f'{i}:{j}']=g[2][j]; f.write(struct.pack('<i',tr.size)+tr.astype('<i4').tobytes())
    r=subprocess.run('cd /home/claude/work/test && dotnet build -c Release -o bin -v q 2>&1 | grep -E "error|Warn|Error" | head; dotnet bin/test.dll '+W,shell=True,capture_output=True,text=True); print(r.stdout[-1500:],r.stderr[-800:])

    Z,O=wy(W+'wy/K6_zamk.bin'),wy(W+'wy/K6_otw.bin'); V=np.vstack([x[2] for x in Z]); print('zamkniete: dl %.3f szer %.3f wys %.3f dol %.1f mm'%(*np.ptp(V,0)[[2,0,1]],V[:,1].min()*1000))
    for (n,_,a,_),(m,_,b,_) in zip(Z,O):
        if n.startswith('BX_Door') or n=='BX_Klapa': i=np.abs(a[:,2]-(a[:,2].min() if n!='BX_Klapa' else 9)).argmin() if n!='BX_Klapa' else a[:,1].argmax(); print(n,'punkt',np.round(a[i],2),'->',np.round(b[i],2))
        elif np.abs(a-b).max()>1e-4: print('RUSZA SIE',n)
    print('kola', [(x[0],np.round((x[2].min(0)+x[2].max(0))/2,3).tolist()) for x in Z if x[0].startswith('Wheel')][:4])
