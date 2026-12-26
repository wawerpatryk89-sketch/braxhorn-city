# Litery 3D do szyldów: tekst z kroju marki → bryła z gładkimi krawędziami, równym licem i fazą, OBJ w metrach (lico w stronę +Z, środek w x, podstawa liter na y=0).
import sys, numpy as np
from fontTools.ttLib import TTFont
from fontTools.pens.recordingPen import DecomposingRecordingPen
from shapely.geometry import Polygon, MultiPolygon
from shapely.ops import unary_union
from shapely import affinity
import mapbox_earcut as ec
KAT='/home/claude/urp/napisy/kroje/'
def otworz(n): return [TTFont(KAT+n+'-latin.ttf'),TTFont(KAT+n+'-latin-ext.ttf')]
def krzywe(p0,p,n):
    if len(p)==2: a,b,c=map(np.array,(p0,p[0],p[1])); t=np.linspace(0,1,n+1)[1:,None]; return (1-t)**2*a+2*(1-t)*t*b+t**2*c
    a,b,c,d=map(np.array,(p0,*p)); t=np.linspace(0,1,n+1)[1:,None]; return (1-t)**3*a+3*(1-t)**2*t*b+3*(1-t)*t**2*c+t**3*d
def glif(fs,ch,n=10):
    for f in fs:
        m=f.getBestCmap()
        if ord(ch) in m:
            gs=f.getGlyphSet(); g=gs[m[ord(ch)]]; pen=DecomposingRecordingPen(gs); g.draw(pen); k=[]; cur=[]
            for op,a in pen.value:
                if op=='moveTo': cur=[a[0]]
                elif op=='lineTo': cur.append(a[0])
                elif op=='curveTo': cur+= [tuple(q) for q in krzywe(cur[-1],a,n)]
                elif op=='qCurveTo':
                    pts=list(a)
                    if pts[-1] is None: pts=pts[:-1]+[cur[0]]
                    for i in range(len(pts)-1):
                        q=pts[i]; e=pts[i+1] if i==len(pts)-2 else ((pts[i][0]+pts[i+1][0])/2,(pts[i][1]+pts[i+1][1])/2); cur+=[tuple(z) for z in krzywe(cur[-1],(q,e),n)]
                elif op in('closePath','endPath'):
                    if len(cur)>2: k.append(cur)
            # niezerowe zawijanie: obrysy w jedną stronę to pełne, w drugą dziury
            P=[Polygon(c).buffer(0) for c in k]; A=[np.sum([(c[i][0]*c[(i+1)%len(c)][1]-c[(i+1)%len(c)][0]*c[i][1]) for i in range(len(c))]) for c in k]
            pel=unary_union([p for p,a in zip(P,A) if a<0]) if any(a<0 for a in A) else Polygon(); dz=unary_union([p for p,a in zip(P,A) if a>0]) if any(a>0 for a in A) else Polygon()
            return (pel.difference(dz) if not pel.is_empty else dz), g.width, f['head'].unitsPerEm
    raise SystemExit('brak znaku '+ch)
def tekst(t,krok='Montserrat-SemiBold',cap=1.0,odstep=0.0):
    fs=otworz(krok); H=glif(fs,'H')[0].bounds[3]; x=0; w=[]
    for ch in t:
        if ch==' ': x+=fs[0].getGlyphSet()[fs[0].getBestCmap()[32]].width+odstep*H; continue
        g,adv,_=glif(fs,ch); w.append(affinity.translate(g,x,0)); x+=adv+odstep*H
    s=cap/H; u=unary_union(w); b=u.bounds; return affinity.scale(affinity.translate(u,-(b[0]+b[2])/2,0),s,s,origin=(0,0))
def wiel(g): return [g] if g.geom_type=='Polygon' else [p for p in g.geoms if p.geom_type=='Polygon']
class Bryla:
    def __init__(s): s.v=[]; s.g={}
    def plaska(s,poly,z,mat,tyl=False):
        for p in wiel(poly):
            if p.area<1e-7: continue
            r=[np.array(p.exterior.coords[:-1])]+[np.array(i.coords[:-1]) for i in p.interiors]; v=np.vstack(r); e=np.cumsum([len(q) for q in r]).astype(np.uint32); t=ec.triangulate_float64(v,e).reshape(-1,3); b=len(s.v); s.v+=[(q[0],q[1],z) for q in v]
            for a in t:
                A,B,C=v[a[0]],v[a[1]],v[a[2]]; ccw=(B[0]-A[0])*(C[1]-A[1])-(B[1]-A[1])*(C[0]-A[0])>0; a=a if ccw!=tyl else a[::-1]; s.g.setdefault(mat,[]).append(tuple(int(q)+b for q in a))
    def scianka(s,r1,z1,r2,z2,mat):
        n=len(r1); b=len(s.v)
        for i in range(n):
            j=(i+1)%n; q=[(*r1[i],z1),(*r1[j],z1),(*r2[j],z2),(*r2[i],z2)]; k=len(s.v); s.v+=q; s.g.setdefault(mat,[]).extend([(k,k+1,k+2),(k,k+2,k+3)])
    def obrys(s,poly,z1,z2,mat):
        for p in wiel(poly):
            for r in [p.exterior]+list(p.interiors):
                c=np.array(r.coords[:-1]); a=np.sum(c[:,0]*np.roll(c[:,1],-1)-np.roll(c[:,0],-1)*c[:,1]); zew=r is p.exterior; c=c if (a>0)==zew else c[::-1]; s.scianka(c,z1,c,z2,mat)
    def zapisz(s,plik,nazwa):
        with open(plik,'w') as f:
            f.write('o '+nazwa+'\n'); [f.write('v %.5f %.5f %.5f\n'%(-x,y,z)) for x,y,z in s.v]; [f.write('vt %.4f %.4f\n'%(x,y)) for x,y,z in s.v]
            for m,t in s.g.items():
                f.write('usemtl '+m+'\n'); [f.write('f %d/%d %d/%d %d/%d\n'%(a+1,a+1,c+1,c+1,b+1,b+1)) for a,b,c in t]
def litery(t,cap,gl,faza=None,krok='Montserrat-SemiBold',odstep=.02):
    p=tekst(t,krok,cap,odstep); faza=cap*.018 if faza is None else faza; b=Bryla(); b.obrys(p,0,gl-faza,'boki'); lico=p.buffer(-faza,join_style=2); b.plaska(lico,gl,'lico'); b.plaska(p.difference(lico),gl-faza*.5,'lico'); return b,p.bounds
if __name__=='__main__':
    t,cap,gl,plik=sys.argv[1],float(sys.argv[2]),float(sys.argv[3]),sys.argv[4]; b,o=litery(t,cap,gl); b.zapisz(plik,t.replace(' ','_')); print(t,'szer %.2f wys %.2f, wierzchołków %d'%(o[2]-o[0],o[3]-o[1],len(b.v)))
