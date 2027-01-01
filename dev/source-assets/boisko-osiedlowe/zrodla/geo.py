import bpy,bmesh,math,numpy as np,shapely
from mathutils import Vector
from shapely.geometry import box as sbox, Polygon
from shapely.ops import unary_union
def U2B(p): return (-p[0],-p[2],p[1])
def B2U(p): return (-p[0],p[2],-p[1])
def polys(g):
    if g.is_empty: return []
    return [p for p in getattr(g,'geoms',[g]) if p.geom_type=='Polygon' and p.area>1e-8]
def cdt(p):
    p=shapely.remove_repeated_points(p,1e-6)
    return [list(t.exterior.coords)[:3] for t in shapely.constrained_delaunay_triangles(p).geoms]
class MB:
    """Siatka w ukladzie Unity lokalnym."""
    def __init__(s): s.v=[];s.f=[];s.m=[];s.uv=[];s.want=[];s.mats=[];s.w2=None;s.smooth=[]
    def mi(s,n):
        if n not in s.mats: s.mats.append(n)
        return s.mats.index(n)
    def add(s,vs,fs,mat,want=None,uvs=None,smooth=False):
        o=len(s.v); s.v+=[tuple(map(float,v)) for v in vs]
        for i,f in enumerate(fs):
            s.f.append([o+k for k in f]); s.m.append(s.mi(mat if isinstance(mat,str) else mat[i])); s.want.append(want)
            s.uv.append([uvs[k] for k in f] if uvs else None); s.smooth.append(smooth)
        return s
    def box(s,x0,x1,y0,y1,z0,z1,mat):
        v=[(x,y,z) for x in(x0,x1) for y in(y0,y1) for z in(z0,z1)]
        return s.add(v,[(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)],mat)
    def prism(s,poly,plane,a0,a1,mat,side=None):
        """plane XZ: wysokosc y; XY: gleb. z; ZY: gleb. x"""
        mp={'XZ':lambda u,w,a:(u,a,w),'XY':lambda u,w,a:(u,w,a),'ZY':lambda u,w,a:(a,w,u)}[plane]
        for p in polys(poly):
            idx={};vs=[]
            def I(u,w,k,a):
                key=(round(u,6),round(w,6),k)
                if key not in idx: idx[key]=len(vs);vs.append(mp(u,w,a))
                return idx[key]
            fs=[]
            for t in cdt(p):
                fs.append([I(u,w,0,a0) for u,w in t]); fs.append([I(u,w,1,a1) for u,w in t][::-1])
            nc=len(fs)
            for r in [p.exterior]+list(p.interiors):
                c=[q for i,q in enumerate(r.coords[:-1])]
                for i in range(len(c)):
                    p0,p1=c[i],c[(i+1)%len(c)]
                    if abs(p0[0]-p1[0])+abs(p0[1]-p1[1])<1e-6: continue
                    fs.append([I(*p0,0,a0),I(*p1,0,a0),I(*p1,1,a1),I(*p0,1,a1)])
            mm=mat if isinstance(mat,tuple) else (mat,mat); s.add(vs,fs,[mm[k%2] for k in range(nc)]+[side or mm[0]]*(len(fs)-nc))
        return s
    def sheet(s,poly,y,mat,want=(0,1,0)):
        for p in polys(poly):
            idx={};vs=[];fs=[]
            for t in cdt(p):
                f=[]
                for u,w in t:
                    k=(round(u,6),round(w,6))
                    if k not in idx: idx[k]=len(vs);vs.append((u,y,w))
                    f.append(idx[k])
                fs.append(f)
            s.add(vs,fs,mat,want)
        return s
    def quad(s,pts,mat,want=None,uvs=None): return s.add(pts,[tuple(range(len(pts)))],mat,want,uvs)
    def tube(s,pts,r,mat,n=8,cap=True,smooth=True):
        P=[np.array(p,float) for p in pts]; R=r if isinstance(r,(list,tuple)) else [r]*len(P); vs=[];fs=[]
        t0=P[1]-P[0]; ref=np.array([0,1,0.]) if abs(t0[1])<0.9*np.linalg.norm(t0) else np.array([1.,0,0])
        for i,p in enumerate(P):
            a=P[min(i+1,len(P)-1)]-P[i]; b=P[i]-P[max(i-1,0)]
            a=a/(np.linalg.norm(a) or 1); b=b/(np.linalg.norm(b) or 1); t=a+b; t/=np.linalg.norm(t)
            u=np.cross(ref,t); u/=np.linalg.norm(u); w=np.cross(t,u)
            for k in range(n):
                q=2*math.pi*(k+.5)/n; vs.append(tuple(p+R[i]*(math.cos(q)*u+math.sin(q)*w)))
        for i in range(len(P)-1):
            for k in range(n): fs.append((i*n+k,i*n+(k+1)%n,(i+1)*n+(k+1)%n,(i+1)*n+k))
        ns=len(fs)
        if cap: fs+=[tuple(range(n))[::-1],tuple((len(P)-1)*n+k for k in range(n))]
        s.add(vs,fs[:ns],mat,smooth=smooth)
        if cap:
            o=len(s.v)-len(vs)
            for f in fs[ns:]: s.f.append([o+k for k in f]);s.m.append(s.mi(mat));s.want.append(None);s.uv.append(None);s.smooth.append(False)
        return s
    def sphere(s,c,r,mat,u=16,v=10):
        vs=[(c[0],c[1]+r,c[2])]
        for j in range(1,v):
            a=math.pi*j/v
            for i in range(u): b=2*math.pi*i/u; vs.append((c[0]+r*math.sin(a)*math.cos(b),c[1]+r*math.cos(a),c[2]+r*math.sin(a)*math.sin(b)))
        vs.append((c[0],c[1]-r,c[2])); fs=[]
        for i in range(u): fs.append((0,1+i,1+(i+1)%u))
        for j in range(v-2):
            for i in range(u): a=1+j*u+i;b=1+j*u+(i+1)%u; fs.append((a,b,b+u,a+u))
        for i in range(u): fs.append((len(vs)-1,1+(v-2)*u+(i+1)%u,1+(v-2)*u+i))
        return s.add(vs,fs,mat,smooth=True)
    def mesh(s,name,pivot=(0,0,0)):
        me=bpy.data.meshes.new(name); pv=np.array(pivot)
        me.from_pydata([U2B(np.array(v)-pv) for v in s.v],[],s.f)
        for m in s.mats: me.materials.append(bpy.data.materials[m])
        me.polygons.foreach_set('material_index',s.m); me.polygons.foreach_set('use_smooth',s.smooth)
        lay=me.uv_layers.new(name='UV0_metry')
        bm=bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table(); uvl=bm.loops.layers.uv[0]
        for f in bm.faces:
            u=s.uv[f.index]
            if u:
                for l,c in zip(f.loops,u): l[uvl].uv=c
        bmesh.ops.recalc_face_normals(bm,faces=[f for f in bm.faces if s.want[f.index] is None])
        bm.normal_update()
        fl=[f for f in bm.faces if s.want[f.index] is not None and f.normal.dot(Vector(U2B(s.want[f.index])))<0]
        if fl: bmesh.ops.reverse_faces(bm,faces=fl)
        bm.normal_update()
        for f in bm.faces:            # rzut pudelkowy, 1 jednostka UV = 1 m
            if s.uv[f.index]: continue
            n=B2U(f.normal); a=max(range(3),key=lambda i:abs(n[i]))
            for l in f.loops:
                q=np.array(B2U(l.vert.co))+pv
                l[uvl].uv=(q[2],q[1]) if a==0 else (q[0],q[2]) if a==1 else (q[0],q[1])
        bm.to_mesh(me); bm.free()
        if s.w2 is not None:          # drugi kanal UV: x = swoboda siatki (0 krawedz przypieta)
            l2=me.uv_layers.new(name='UV1_swoboda')
            for lp in me.loops: l2.data[lp.index].uv=(s.w2[lp.vertex_index],0)
        me.validate(); me.update(); return me
