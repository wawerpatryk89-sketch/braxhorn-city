# co stoi w bryle świata (domyślnie mieszkanie Braxa) — z plików APK: hierarchia sceny + podsiatki (trójkąty, AABB), ze scalaniem statycznym
import sys,json,re,struct,collections,io,time,os,wirt,zdalny,UnityPy
nr=sys.argv[1]
VOL=[float(v) for v in sys.argv[2].split(',')] if len(sys.argv)>2 else [38.2,51.2,5.3,7.8,36.9,47.4]
z=zdalny.otworz(); envs={}
def plik(n):
    if n not in envs:
        env,w=wirt.laduj(z,n); envs[n]=([f for f in env.files.values()][0],w)
    return envs[n]
sf,wL=plik('level'+nr); ext=[getattr(e,'name',None) or getattr(e,'path','') for e in sf.externals]
ck=f'level{nr}.pelny.json'
if os.path.exists(ck): D=json.load(open(ck))
else:
    go={};tr={};mf={};mr={}
    for pid,o in sf.objects.items():
        t=o.type.name
        try:
            if t=='GameObject': d=o.read_typetree(); go[pid]=(d['m_Name'],d.get('m_IsActive',True))
            elif t in('Transform','RectTransform'): d=o.read_typetree(); tr[pid]=(d['m_GameObject']['m_PathID'],d['m_Father']['m_PathID'],d['m_LocalPosition'],d['m_LocalRotation'],d['m_LocalScale'])
            elif t=='MeshFilter': d=o.read_typetree(); mf[d['m_GameObject']['m_PathID']]=(d['m_Mesh']['m_FileID'],d['m_Mesh']['m_PathID'])
            elif t=='MeshRenderer': d=o.read_typetree(); sb=d.get('m_StaticBatchInfo') or {}; mr[d['m_GameObject']['m_PathID']]=(sb.get('firstSubMesh',0),sb.get('subMeshCount',0),d.get('m_Enabled',True))
        except Exception as e: pass
    D={'go':go,'tr':tr,'mf':mf,'mr':mr}; json.dump(D,open(ck,'w'))
go={int(k):v for k,v in D['go'].items()}; tr={int(k):v for k,v in D['tr'].items()}; mf={int(k):v for k,v in D['mf'].items()}; mr={int(k):v for k,v in D['mr'].items()}
go2tr={v[0]:k for k,v in tr.items()}
print('level',nr,'GO',len(go),'siatek',len(mf),'rendererów',len(mr),'scalonych statycznie',sum(1 for v in mr.values() if v[1]>0),file=sys.stderr,flush=True)
def naglowek(n,pid):
    s,w=plik(n); o=s.objects.get(pid)
    if o is None or o.type.name!='Mesh': return None
    w.seek(o.byte_start); d=w.read(min(o.byte_size,1024))
    ln=struct.unpack_from('<i',d,0)[0]; name=d[4:4+ln].decode('utf8','replace'); p=4+ln; p+=(-p)%4
    cnt=struct.unpack_from('<i',d,p)[0]; p+=4
    if p+cnt*48>len(d): w.seek(o.byte_start); d=w.read(p+cnt*48)
    sm=[]
    for i in range(cnt):
        ic=struct.unpack_from('<I',d,p+4)[0]; c=struct.unpack_from('<6f',d,p+24); p+=48
        sm.append((ic//3,(c[0]-c[3],c[1]-c[4],c[2]-c[5]),(c[0]+c[3],c[1]+c[4],c[2]+c[5])))
    return name,sm
def qmul(a,b):
    ax,ay,az,aw=a; bx,by,bz,bw=b
    return (aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx, aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz)
def qrot(q,v):
    x,y,z_,w=q; vx,vy,vz=v
    tx=2*(y*vz-z_*vy); ty=2*(z_*vx-x*vz); tz=2*(x*vy-y*vx)
    return (vx+w*tx+(y*tz-z_*ty), vy+w*ty+(z_*tx-x*tz), vz+w*tz+(x*ty-y*tx))
wp={}
def world(t):
    if t in wp: return wp[t]
    g,f,p,r,s=tr[t]; loc=(p['x'],p['y'],p['z']); q=(r['x'],r['y'],r['z'],r['w']); sc=(s['x'],s['y'],s['z'])
    if f not in tr: wp[t]=(loc,q,sc); return wp[t]
    pp,pq,ps=world(f); v=qrot(pq,(loc[0]*ps[0],loc[1]*ps[1],loc[2]*ps[2]))
    wp[t]=((pp[0]+v[0],pp[1]+v[1],pp[2]+v[2]),qmul(pq,q),(ps[0]*sc[0],ps[1]*sc[1],ps[2]*sc[2])); return wp[t]
def sciezka(g):
    t=go2tr.get(g); ch=[]
    while t in tr: ch.append(go[tr[t][0]][0]); t=tr[t][1]
    return ch[::-1]
cache={}; wyn=[]; razem=0
for g,(fid,pid) in mf.items():
    if pid==0: continue
    name='level'+nr if fid==0 else ext[fid-1]
    if name.startswith('unity default'): continue
    k=(name,pid)
    if k not in cache:
        try: cache[k]=naglowek(name,pid)
        except Exception as e: cache[k]=None
    h=cache[k]
    if not h: continue
    mname,sm=h; first,count,en=mr.get(g,(0,0,True))
    if count>0:
        cz=sm[first:first+count]; lo=[min(s[1][a] for s in cz) for a in range(3)] if cz else None; hi=[max(s[2][a] for s in cz) for a in range(3)] if cz else None
        tris=sum(s[0] for s in cz)
        if not cz: continue
    else:
        tris=sum(s[0] for s in sm)
        if not sm: continue
        l=[min(s[1][a] for s in sm) for a in range(3)]; h2=[max(s[2][a] for s in sm) for a in range(3)]
        t=go2tr.get(g)
        if t is None: continue
        P,Q,S=world(t); lo=[1e30]*3; hi=[-1e30]*3
        for cx in (l[0],h2[0]):
            for cy in (l[1],h2[1]):
                for cz_ in (l[2],h2[2]):
                    v=qrot(Q,(cx*S[0],cy*S[1],cz_*S[2])); v=(v[0]+P[0],v[1]+P[1],v[2]+P[2])
                    for a in range(3): lo[a]=min(lo[a],v[a]); hi[a]=max(hi[a],v[a])
    razem+=tris
    wyn.append((g,tris,lo,hi,en,count>0))
json.dump([(sciezka(g),t,lo,hi,en,sb) for g,t,lo,hi,en,sb in wyn],open(f'level{nr}.obiekty.json','w'))
print('obiektów z siatką',len(wyn),'trójkątów razem',razem,'unikalnych siatek',len(cache))
