"""holes of the underground: rays from points in the workings in every direction must hit a front face"""
import sys; from kbuild import *; import numpy as np
lod=int(sys.argv[1]) if len(sys.argv)>1 else 0
V=[];F=[];n=0;src=[]
for k,f in mine.MODULES.items():
    if k not in mine.UNDER and k not in('Podszybie_stal','Portal','Nasyp','Plac','Nadszybie'): continue
    m=M(lod); f(m); mine.drop(m); vv=np.array([tuple(q) for q in m.v]) if len(m.v) else np.zeros((0,3)); V.append(vv); Q=[(q,mt) for q,mt in zip(m.f,[m.mats[i] for i in m.m]) if mt not in('Netting','GlassMine')]; F+=[tuple(i+n for i in q) for q,_ in Q]; src+=[k+':'+str(mt) for _,mt in Q]; n+=len(vv)
from mathutils.bvhtree import BVHTree; V=np.concatenate(V); t=BVHTree.FromPolygons([tuple(v) for v in V],F)
g=np.random.default_rng(1); P=[]
for p in mk.resample(mine.G1,2.): P.append(p+(0,0,1.7))
for x in np.arange(53,110,2.): P.append(np.array([x,mine.DY+.6,(-(x-52)*mine.TAN if x<mine.DEC_END else mine.LV)+1.7]))
P.append(np.array([mine.ROOM[0],mine.ROOM[1]-.6,mine.LV+1.6])); P.append(np.array([109.5,24.8,mine.LV+1.6])); P.append(np.array([110,58.,mine.LV+1.6]))
miss=[];back=[];N=0
for p in P:
    for _ in range(900):
        d=g.normal(size=3); d/=np.linalg.norm(d); N+=1; o=Vector(p); dd=Vector(d); h=t.ray_cast(o,dd,200)
        if h[0] is None: miss.append((p,d)); continue
        if h[1].dot(dd)>0: back.append((tuple(round(c,1) for c in h[0]),src[h[2]]))
print('lod',lod,'rays',N,'miss',len(miss),'back',len(back)); 
import collections; print(collections.Counter(b[1] for b in back).most_common(24)); print([ (tuple(np.round(p,1)),tuple(np.round(d,2))) for p,d in miss[:3]]); print(back[:12])
