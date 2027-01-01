import pickle,struct,os,subprocess,sys,glob,numpy as np,shutil
from buduj import kwat; from ciecie import K
W='test/praca/'; shutil.rmtree(W,ignore_errors=True); os.makedirs(W+'we'); os.makedirs(W+'wy'); os.makedirs(W+'Assets/Braxhorn/AutaPoprawki/Dane')
for f in glob.glob('wynik/*.bytes'): shutil.copy(f,W+'Assets/Braxhorn/AutaPoprawki/Dane/')
PL={'E7':'E7','SHOOTING_BRAKE_GT':'GT4','S9':'S9','GRAN_COUPE':'grancoupe_bx10019','HYPER_GT':'hypergt_bx10018','GRAPHITE':'graphite_bx10014','ROADSTER_METALIK':'metalik_bx10010','VANTA_X':'vanta_bx10020','R9_SPYDER':'r9_bx10021','B69':'b69_bx10022','V77':'v77_bx10023','K88':'k88_bx10024','S62':'s62_bx10025','GT_V5':'gt_bx10026','ROADSTER':'roadster_bx10009','S2_SPIDER':'s2_spider_bx10008'}
def napis(t):
    b=t.encode(); n=len(b); o=b''
    while n>=128: o+=bytes([n&127|128]); n>>=7
    return o+bytes([n])+b
for a,plik in PL.items():
    N=pickle.load(open(f'auta/{a}.pkl','rb'))
    for suf,nz in (('',(plik+' | GLB',plik+'(Clone)')),('_lod1',('LOD1 '+plik,plik+'_LOD1(Clone)'))):
        r=[i for i,x in enumerate(N) if x['name'] in nz]
        if not r: continue
        ids=[r[0]]; 
        for i,x in enumerate(N):
            if x['parent'] in ids and i not in ids: ids.append(i)
        m={i:k for k,i in enumerate(ids)}
        with open(W+f'we/{a}{suf}.bin','wb') as f:
            f.write(napis(plik)+napis(suf)+struct.pack('<i',len(ids)))
            for k,i in enumerate(ids):
                x=N[i]; L=x['L'] if k else x['W']; sk=np.linalg.norm(L[:3,:3],axis=0); f.write(napis(x['name'])+struct.pack('<i',m[x['parent']] if k else -1)+struct.pack('<10f',*L[:3,3],*kwat(L[:3,:3]/sk),*sk))
                g=x.get('mesh')
                if not g: f.write(struct.pack('<i',-1)); continue
                f.write(struct.pack('<ii',len(g['tri']),len(g['v']))+g['v'].astype('<f4').tobytes())
                for t in g['tri']: f.write(struct.pack('<i',t.size)+t.astype('<i4').tobytes())
r=subprocess.run(['dotnet','test/bin/test.dll',W],capture_output=True,text=True); print(r.stdout[-9000:],r.stderr[-1500:])
