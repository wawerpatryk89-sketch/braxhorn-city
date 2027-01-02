import bpy,bmesh,math,numpy as np,shapely,itertools
from mathutils import Vector,Matrix
from shapely.geometry import box as sbox,Polygon,Point
from shapely.ops import unary_union
from atlas import DET,SW,DEK,uv as auv
class LV: L=0; decs=[]
def U2B(p): return (-p[0],-p[2],p[1])
def B2U(p): return (-p[0],p[2],-p[1])
def polys(g): return [] if g.is_empty else [p for p in getattr(g,'geoms',[g]) if p.geom_type=='Polygon' and p.area>1e-8]
def cdt(p): return [list(t.exterior.coords)[:3] for t in shapely.constrained_delaunay_triangles(shapely.remove_repeated_points(p,1e-6)).geoms]
TILE={'BO_TrawaA':(2,2),'BO_TrawaB':(2,2),'BO_Linia':(2,2),'BO_Kostka':(2,2),'BO_StrefaGosp':(2,2),'BO_StrefaGosc':(2,2),'BO_Kraweznik':(2,2),'BO_Beton':(2,2),'BO_Dach':(2,2),'BO_TynkGrafit':(3,3),'BO_TynkJasny':(3,3),'BO_Drewno':(1.1,3),'BO_DrewnoDaleko':(1.1,3),'BO_Posadzka':(2,2),'BO_Plytka':(2,2),'BO_Sufit':(1.5,1.5),'BO_Siatka':(.96,.96),'BO_Panel':(1,1)}   # reszta: 1 m
# faza na krawedziach: szablon 24 wierzcholkow
_c=list(itertools.product((0,1),repeat=3)); _vi={}
for c in _c:
    for a in range(3): _vi[(c,a)]=len(_vi)
def _tmpl():
    F=[]
    for a in range(3):
        o=[i for i in range(3) if i!=a]
        for s in(0,1):
            q=[]
            for p in((0,0),(0,1),(1,1),(1,0)): c=[0,0,0];c[a]=s;c[o[0]]=p[0];c[o[1]]=p[1]; q.append(_vi[(tuple(c),a)])
            F.append(q)
        for p in((0,0),(0,1),(1,1),(1,0)):
            c0=[0,0,0];c1=[0,0,0];c1[a]=1
            for c in(c0,c1): c[o[0]]=p[0];c[o[1]]=p[1]
            F.append([_vi[(tuple(c0),o[0])],_vi[(tuple(c1),o[0])],_vi[(tuple(c1),o[1])],_vi[(tuple(c0),o[1])]])
    for c in _c: F.append([_vi[(c,a)] for a in range(3)])
    return F
_CF=_tmpl()
class MB:
    def __init__(s): s.v=[];s.f=[];s.m=[];s.uv=[];s.want=[];s.mats=[];s.w2=None;s.smooth=[];s.g=[]
    def mi(s,n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    def add(s,vs,fs,mat,want=None,uvs=None,smooth=False,g=None):
        o=len(s.v); s.v+=[tuple(map(float,v)) for v in vs]
        for i,f in enumerate(fs):
            mt=mat if isinstance(mat,str) else mat[i]; sw=None
            if mt.startswith('sw:'): sw=('sw',mt[3:]); mt='BO_Detale'
            s.f.append([o+k for k in f]); s.m.append(s.mi(mt)); s.want.append(want); s.uv.append([uvs[k] for k in f] if uvs else None); s.smooth.append(smooth); s.g.append(sw or g)
        return s
    def box(s,x0,x1,y0,y1,z0,z1,mat,ch=None):
        lo=(x0,y0,z0);hi=(x1,y1,z1); d=[hi[i]-lo[i] for i in range(3)]; m=min(d); g=None
        if mat=='BO_Drewno': g=('wood',lo,d,len(s.f)*7%10)
        c=0 if LV.L>0 else (min(.004,.18*m) if ch is None else min(ch,.45*m))
        if m<.011 or c<.0008: 
            v=[(x,y,z) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)]; return s.add(v,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],mat,g=g)
        v=[]
        for k in _c:
            for a in range(3): v.append(tuple((lo[i] if k[i]==0 else hi[i])+(0 if i==a else (c if k[i]==0 else -c)) for i in range(3)))
        return s.add(v,_CF,mat,g=g)
    def prism(s,poly,plane,a0,a1,mat,side=None):
        mp={'XZ':lambda u,w,a:(u,a,w),'XY':lambda u,w,a:(u,w,a),'ZY':lambda u,w,a:(a,w,u)}[plane]; mm=mat if isinstance(mat,tuple) else (mat,mat)
        for p in polys(poly):
            idx={};vs=[]
            def I(u,w,k,a):
                key=(round(u,6),round(w,6),k)
                if key not in idx: idx[key]=len(vs);vs.append(mp(u,w,a))
                return idx[key]
            fs=[]
            for t in cdt(p): fs.append([I(u,w,0,a0) for u,w in t]); fs.append([I(u,w,1,a1) for u,w in t][::-1])
            nc=len(fs)
            for r in [p.exterior]+list(p.interiors):
                c=list(r.coords[:-1])
                for i in range(len(c)):
                    p0,p1=c[i],c[(i+1)%len(c)]
                    if abs(p0[0]-p1[0])+abs(p0[1]-p1[1])>1e-6: fs.append([I(*p0,0,a0),I(*p1,0,a0),I(*p1,1,a1),I(*p0,1,a1)])
            s.add(vs,fs,[mm[k%2] for k in range(nc)]+[side or mm[0]]*(len(fs)-nc))
        return s
    def sheet(s,poly,y,mat,want=(0,1,0),uvf=None):
        for p in polys(poly):
            idx={};vs=[];fs=[]
            for t in cdt(p):
                f=[]
                for u,w in t:
                    k=(round(u,6),round(w,6))
                    if k not in idx: idx[k]=len(vs);vs.append((u,y,w))
                    f.append(idx[k])
                fs.append(f)
            s.add(vs,fs,mat,want,[uvf(v) for v in vs] if uvf else None,g='raw' if uvf else None)
        return s
    def quad(s,pts,mat,want=None,uvs=None): return s.add(pts,[tuple(range(len(pts)))],mat,want,uvs)
    def aq(s,reg,bl,br,tr,tl,sub=None,at='DET'):
        """pole atlasu na czworokacie; rogi widziane przez patrzacego: LD, PD, PG, LG"""
        t=(DET if at=='DET' else DEK)[reg]
        if sub: k,nx,ny=sub; w,h=t[2]//nx,t[3]//ny; t=(t[0]+(k%nx)*w,t[1]+(k//nx)*h,w,h)
        u0,v0,u1,v1=auv(t,0,0); a,b,c=np.array(bl,float),np.array(br,float),np.array(tl,float); n=-np.cross(b-a,c-a)   # uklad lewoskretny
        return s.add([bl,br,tr,tl],[(0,1,2,3)],'BO_Detale' if at=='DET' else 'BO_Dekale',tuple(n/np.linalg.norm(n)),[(u0,v0),(u1,v0),(u1,v1),(u0,v1)],g='raw')
    def decal(s,reg,x,z,w,d,rot=0,y=.004,part=None,flip=False):
        """slad na ziemi; w wzdluz U, d wzdluz V, obrot w stopniach"""
        t=DEK[reg]; u0,v0,u1,v1=auv(t,0,0)
        if part: u0,u1=u0+(u1-u0)*part[0],u0+(u1-u0)*part[1]
        if flip: u0,u1=u1,u0
        a=math.radians(rot); c,q=math.cos(a),math.sin(a); pg=Polygon([(x+i*c-j*q,z+i*q+j*c) for i,j in((-w/2,-d/2),(w/2,-d/2),(w/2,d/2),(-w/2,d/2))]); lv=0
        base=.004 if y<.012 else y                   # slady ukladane warstwami co 2,2 mm, zeby nic nie lezalo w jednej plaszczyznie
        while any(l==lv and b==base and p.intersects(pg) for p,l,b in LV.decs): lv+=1
        LV.decs.append((pg,lv,base)); y=base+.0022*lv; P=[(x+i*c-j*q,y,z+i*q+j*c) for i,j in((-w/2,-d/2),(w/2,-d/2),(w/2,d/2),(-w/2,d/2))]
        return s.add(P,[(0,1,2,3)],'BO_Dekale',(0,1,0),[(u0,v0),(u1,v0),(u1,v1),(u0,v1)],g='raw')
    def tube(s,pts,r,mat,n=8,cap=True,smooth=True):
        L=LV.L; n=n if L==0 else max(4,round(n*.55)) if L==1 else max(3,round(n*.34)); R=r if isinstance(r,(list,tuple)) else [r]*len(pts)
        if L and len(pts)>3:
            k=[i for i in range(len(pts)) if i%(2*L)==0 or i==len(pts)-1]; pts=[pts[i] for i in k]; R=[R[i] for i in k]
        P=[np.array(p,float) for p in pts]; vs=[];fs=[];uv=[]; t0=P[1]-P[0]; ref=np.array([0,1,0.]) if abs(t0[1])<0.9*np.linalg.norm(t0) else np.array([1.,0,0]); ln=0
        for i,p in enumerate(P):
            a=P[min(i+1,len(P)-1)]-P[i]; b=P[i]-P[max(i-1,0)]; ln+=np.linalg.norm(b); a=a/(np.linalg.norm(a) or 1); b=b/(np.linalg.norm(b) or 1); t=a+b; t=a if np.linalg.norm(t)<1e-6 else t/np.linalg.norm(t); assert np.linalg.norm(t)>.5,(pts,'rurka'); u=(np.cross(ref,t) if i==0 else u-t*(u@t)); u/=np.linalg.norm(u); w=np.cross(t,u)
            for k in range(n+1): q=2*math.pi*((k%n)+.5)/n; vs.append(tuple(p+R[i]*(math.cos(q)*u+math.sin(q)*w))); uv.append((2*math.pi*max(R)*k/n,ln))
        m=n+1
        for i in range(len(P)-1):
            for k in range(n): fs.append((i*m+k,i*m+k+1,(i+1)*m+k+1,(i+1)*m+k))
        o=len(s.v); s.add(vs,fs,mat,uvs=None if mat.startswith('sw:') else uv,smooth=smooth,g='met'); s.weld=True
        if cap:
            e=(len(P)-1)*m
            s.add([vs[k] for k in range(n)],[tuple(range(n))[::-1]],mat); s.add([vs[e+k] for k in range(n)],[tuple(range(n))],mat)
        return s
    def sphere(s,c,r,mat,u=16,v=10,atlas=None,sy=1):
        L=LV.L; u=u if L==0 else max(6,u//2) if L==1 else 5; v=v if L==0 else max(4,v//2) if L==1 else 3; vs=[];uvv=[]; rg=auv(DET[atlas],0,0) if atlas else None
        for j in range(v+1):
            a=math.pi*j/v
            for i in range(u+1): b=2*math.pi*(i%u)/u; vs.append((c[0]+r*math.sin(a)*math.cos(b),c[1]+r*sy*math.cos(a),c[2]+r*math.sin(a)*math.sin(b))); uvv.append((rg[0]+(rg[2]-rg[0])*i/u,rg[3]-(rg[3]-rg[1])*j/v) if rg else (2*math.pi*r*i/u,math.pi*r*(1-j/v)))
        m=u+1; fs=[]
        for j in range(v):
            for i in range(u):
                a=j*m+i
                if j==0: fs.append((a,a+m+1,a+m))
                elif j==v-1: fs.append((a,a+1,a+m))
                else: fs.append((a,a+1,a+m+1,a+m))
        s.weld=True; return s.add(vs,fs,'BO_Detale' if atlas else mat,uvs=None if (not atlas and mat.startswith('sw:')) else uvv,smooth=True,g='raw' if atlas else 'met')
    def mesh(s,name,pivot=(0,0,0)):
        me=bpy.data.meshes.new(name); pv=np.array(pivot,float); me.from_pydata([U2B(np.array(v)-pv) for v in s.v],[],s.f)
        for m in s.mats: me.materials.append(bpy.data.materials[m])
        me.polygons.foreach_set('material_index',s.m); me.polygons.foreach_set('use_smooth',s.smooth); me.uv_layers.new(name='UV0'); lay=me.attributes.new('fid','INT','FACE'); lay.data.foreach_set('value',list(range(len(s.f))))
        bm=bmesh.new(); bm.from_mesh(me); uvl=bm.loops.layers.uv[0]; fl=bm.faces.layers.int['fid']
        wt=bm.verts.layers.float.new('w2') if s.w2 is not None else None
        if wt:
            bm.verts.ensure_lookup_table()
            for i,w in enumerate(s.w2): bm.verts[i][wt]=w
        for f in bm.faces:
            u=s.uv[f[fl]]
            if u:
                raw=s.g[f[fl]]=='raw'; tu,tv=(1,1) if raw else TILE.get(s.mats[s.m[f[fl]]],(1,1))
                if s.g[f[fl]]=='met' and s.mats[s.m[f[fl]]]=='BO_Drewno': tu,tv=1.1,3
                for l,c in zip(f.loops,u): l[uvl].uv=(c[0]/tu,c[1]/tv)
        if getattr(s,'weld',False): bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bmesh.ops.dissolve_degenerate(bm,edges=bm.edges,dist=1e-6)
        bmesh.ops.recalc_face_normals(bm,faces=[f for f in bm.faces if s.want[f[fl]] is None]); bm.normal_update()
        rv=[f for f in bm.faces if s.want[f[fl]] is not None and f.normal.dot(Vector(U2B(s.want[f[fl]])))<0]
        if rv: bmesh.ops.reverse_faces(bm,faces=rv)
        bm.normal_update()
        for f in bm.faces:
            k=f[fl]
            if s.uv[k]: continue
            n=B2U(f.normal); a=max(range(3),key=lambda i:abs(n[i])); g=s.g[k]; tu,tv=TILE.get(s.mats[s.m[k]],(1,1))
            for l in f.loops:
                q=np.array(B2U(l.vert.co))+pv
                if g and g[0]=='sw':
                    i=list(SW).index(g[1]); x=DET['PROBKI'][0]+(i%8)*128+64; y=DET['PROBKI'][1]+(i//8)*128+64; p=(q[2],q[1]) if a==0 else (q[0],q[2]) if a==1 else (q[0],q[1]); l[uvl].uv=((x+math.sin(p[0]*9)*44)/4096,1-(y-math.sin(p[1]*9)*44)/4096); continue
                if g and g[0]=='wood':
                    lo,d,pl=g[1:]; ax=max(range(3),key=lambda i:d[i]); ot=[i for i in range(3) if i!=a and i!=ax]; thin=sorted(d)[1]<=.135
                    if a==ax: o=[i for i in range(3) if i!=ax]; l[uvl].uv=((q[o[0]]-lo[o[0]])/1.1+pl*.1,(q[o[1]]-lo[o[1]])/3)
                    else: l[uvl].uv=((pl*.1+.002+(q[ot[0]]-lo[ot[0]])*.72/1.1) if thin else q[ot[0]]/1.1,q[ax]/3+pl*.37)
                    continue
                p=(q[2],q[1]) if a==0 else (q[0],q[2]) if a==1 else (q[0],q[1]); l[uvl].uv=(p[0]/tu,p[1]/tv)
        if wt:
            bm.verts.index_update(); s.w2out=[v[wt] for v in bm.verts]
        ng=[f for f in bm.faces if len(f.verts)>4]
        if ng: bmesh.ops.triangulate(bm,faces=ng)
        bm.to_mesh(me); bm.free(); me.attributes.remove(me.attributes['fid'])
        if s.w2 is not None:
            l2=me.uv_layers.new(name='UV1_swoboda')
            for lp in me.loops: l2.data[lp.index].uv=(s.w2out[lp.vertex_index],0)
            if 'w2' in me.attributes: me.attributes.remove(me.attributes['w2'])
        me.validate(); me.update(); return me
