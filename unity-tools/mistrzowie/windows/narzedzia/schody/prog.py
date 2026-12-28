from wy import *
Hn=np.load('/tmp/Hn.npy')
o=glb(U+'Kolizje/kolizje_budowli.glb'); 
for nm,m,v,t in o:
    a,b,c=v[t[:,0]],v[t[:,1]],v[t[:,2]]; n=np.cross(b-a,c-a); ar=np.linalg.norm(n,axis=1)/2+1e-9; up=(abs(n[:,1])/2/ar>.98)&(ar>2.5); ce=(a+b+c)/3
    if not up.any() or any(q in nm for q in('schody','pomost_','kladka')): continue
    h=ce[:,1]-g(Hn,ce[:,0],ce[:,2]); s=up&(h>-.3)&(h<1.6)
    if not s.any(): continue
    y=ce[s,1].max(); P=np.concatenate([a[s],b[s],c[s]]); P=P[abs(P[:,1]-y)<.12]; lo,hi=P.min(0),P.max(0); r=[]
    for f in np.linspace(.1,.9,7):
        for x,z in((lo[0]+f*(hi[0]-lo[0]),lo[2]-.7),(lo[0]+f*(hi[0]-lo[0]),hi[2]+.7),(lo[0]-.7,lo[2]+f*(hi[2]-lo[2])),(hi[0]+.7,lo[2]+f*(hi[2]-lo[2]))): r.append(y-g(Hn,x,z))
    r=np.array(r).reshape(7,4); print('%-30s podloga %.2f  prog S %.2f N %.2f W %.2f E %.2f  x %.1f..%.1f z %.1f..%.1f'%(nm[4:],y,*np.median(r,0),lo[0],hi[0],lo[2],hi[2]))
