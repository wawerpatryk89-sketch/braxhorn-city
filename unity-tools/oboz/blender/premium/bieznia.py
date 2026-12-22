"""Bieżnia od nowa: pełna pętla z czterema torami i osobna prosta 100 m w środku pętli — nic się nie nakłada.
bieznia.py <szer> <próbki> <widoki po przecinku> [noc]"""
from stanowiska import *
import stanowiska as S
AX,AY,CY=81.2,94.2,-22.0; TOR=1.2; Z=.092; PX_,PY_=63.2,-22.5; PT=1.5   # pętla jak w grze; prosta przesunięta z (68,−24) na (63,2,−22,5)
KW=1.294
def elipsa(d,n): return [((AX+d)*math.cos(2*math.pi*i/n),CY+(AY+d)*math.sin(2*math.pi*i/n)) for i in range(n)]
def pas(bm,d0,d1,z0,z1,n=512,boki=True):
    uv=bm.loops.layers.uv.verify(); A,B_=elipsa(d0,n),elipsa(d1,n); R=[[bm.verts.new((x,y,z)) for x,y in L] for L,z in ((A,z0),(A,z1),(B_,z1),(B_,z0))]
    for i in range(n):
        j=(i+1)%n
        for a,b in (((1,2),) if not boki else ((0,1),(1,2),(2,3))):
            f=bm.faces.new((R[a][i],R[b][i],R[b][j],R[a][j]))
            for l in f.loops: l[uv].uv=(l.vert.co.x*KW,(l.vert.co.y+(l.vert.co.z if a!=1 else 0))*KW)
def plyta(bm,x0,x1,y0,y1,z0,z1):
    uv=bm.loops.layers.uv.verify(); g=bmesh.ops.create_cube(bm,size=1,matrix=Matrix.Translation(((x0+x1)/2,(y0+y1)/2,(z0+z1)/2))@Matrix.Diagonal((x1-x0,y1-y0,z1-z0,1)))
    for f in {f for v in g['verts'] for f in v.link_faces}:
        for l in f.loops: l[uv].uv=(l.vert.co.x*KW,(l.vert.co.y+l.vert.co.z)*KW)
def dl(k): return sum(math.dist(a,b) for a,b in zip(k,k[1:]+k[:1]))
def na_petli(p,s,n=4096):
    """Punkt i kierunek biegu na środku toru p, s metrów za linią mety."""
    k=elipsa((p+.5)*TOR,n); i=0
    while s>0: q=math.dist(k[i%n],k[(i+1)%n]); s-=q; i+=1
    a,b=Vector(k[i%n]),Vector(k[(i+1)%n]); return a,(b-a).normalized()
def brama_mety(x0,x1,y,t='META'):
    """Skromna brama z bali nad metą, deska z napisem, dzwon i dwie lampy."""
    for x in (x0,x1): bele((x,y,-.2),(x,y,3.75),.15,.125,seg=22); cegly_kamienne((x,y,0),.28,.28,.5,m_['kam'],.18,.26); s=1 if x==x0 else -1; bele((x,y,2.75),(x+s*.75,y,3.50),.065)
    bele((x0-.45,y,3.62),(x1+.45,y,3.62),.135,.125,seg=22); [wiazanie((x,y,3.62),(1,0,0),.135,8) for x in (x0,x1)]; cx=(x0+x1)/2
    bm=bmesh.new(); [deska(bm,(cx,y,2.86+.215*i),(2.7-.05*(i%2),.07,.208),None,.012) for i in range(3)]; kon(bm,'Deska mety',m_['des']); bm=bmesh.new(); [walec(bm,(cx+s*1.05,y,3.40),(cx+s*1.05,y,3.56),.012,8) for s in (-1,1)]; [deska(bm,(cx+s*1.05,y,3.07),(.06,.084,.66),None,.004) for s in (-1,1)]; kon(bm,'Zawieszenie deski',m_['zel'])
    for kat,dy in ((0,-.040),(math.pi,.040)): q=napis(t,(cx,y+dy,3.06),(math.pi/2,0,kat),.52,mat('litery szyldu','#D8C79C',.8,szum=.3,skala=90),.006,ANT); q.data.space_character=1.12
    for s in (-1,1): klosz((cx+s*(x1-x0)*.36,y-.30,3.40),(cx+s*(x1-x0)*.22,y-1.2,0),160,110,.5); bm=bmesh.new(); rura(bm,[(cx+s*(x1-x0)*.36,y,3.60),(cx+s*(x1-x0)*.36,y-.24,3.62),(cx+s*(x1-x0)*.36,y-.30,3.50)],.012,7); kon(bm,'Wysięgnik lampy',m_['zel'])
def buduj():
    S.materialy(); tar=bpy.data.materials['owner-rubberized-track-2k']; zw=bpy.data.materials['gravel']; bia=bpy.data.materials['bieznia-biale-linie']; print('usunięte',usun(lambda p:'/BIEZNIA' in p))
    for n,d0,d1,z0,z1,m in (('Podbudowa pętli',-.10,4.90,0,Z-.011,zw),('Tartan pętli',0,4.80,Z-.02,Z,tar)): bm=bmesh.new(); pas(bm,d0,d1,z0,z1); kon(bm,n,m)
    bm=bmesh.new()
    for i in range(5): d=i*TOR; a,b=((0,.055) if i==0 else (-.055,0) if i==4 else (-.0275,.0275)); pas(bm,d+a,d+b,Z,Z+.004)
    kon(bm,'Linie pętli',bia)
    bm=bmesh.new(); [pas(bm,a,b,0,Z+.012,384) for a,b in ((-.09,-.005),(4.805,4.89))]; kon(bm,'Drewniana krawędź pętli',m_['des'])
    x0,x1,y0,y1=PX_-2*PT,PX_+2*PT,PY_-50,PY_+50   # ---- prosta 100 m + 3 m wybiegu za metą i 1,5 m przed startem
    bm=bmesh.new(); plyta(bm,x0-.10,x1+.10,y0-1.6,y1+2.6,0,Z-.011); kon(bm,'Podbudowa prostej',zw); bm=bmesh.new(); plyta(bm,x0,x1,y0-1.5,y1+2.5,Z-.02,Z); kon(bm,'Tartan prostej',tar)
    bm=bmesh.new(); [plyta(bm,x-w,x+w,y0,y1+2.5,Z,Z+.004) for i in range(5) for x,w in ((x0+i*PT+(.0275 if i==0 else -.0275 if i==4 else 0),.0275),)]; plyta(bm,x0,x1,y0-.06,y0+.06,Z,Z+.0045); plyta(bm,x0,x1,y1-.06,y1+.06,Z,Z+.0045)
    [plyta(bm,x1-.34,x1-.06,y0+m-.04,y0+m+.04,Z,Z+.0045) for m in range(10,100,10)]; kon(bm,'Linie prostej',bia)
    bm=bmesh.new(); [deska(bm,((x0+x1)/2+s*3.05,(y0+y1)/2+.5,.052),(.085,104.1,.104),None,.012) for s in (-1,1)]; [deska(bm,((x0+x1)/2,y,.052),(6.18,.085,.104),None,.012) for y in (y0-1.55,y1+2.55)]; kon(bm,'Drewniana krawędź prostej',m_['des'])
    def farba(t,p,kat,w): q=napis(t,(p[0],p[1],Z+.0035),(0,0,kat),w,bia,.0006,ANT); q.data.space_character=1.06
    for i in range(4): farba(str(i+1),(x0+(i+.5)*PT,y0+1.0),0,1.05); farba(str(i+1),(x0+(i+.5)*PT,y1+1.3),0,.9)
    L=[dl(elipsa((p+.5)*TOR,4096)) for p in range(4)]; bm=bmesh.new(); plyta(bm,AX+.03,AX+4.77,CY-.06,CY+.06,Z,Z+.0045)   # meta pętli i starty z przesunięciem, liczone z prawdziwej długości torów
    for p in range(4):
        c,k=na_petli(p,L[p]-L[0]) if p else (Vector((AX+.6,CY)),Vector((0,1))); kat=math.atan2(-k.x,k.y)
        if p:
            m=Matrix.Translation((c.x,c.y,Z+.0022))@Matrix.Rotation(kat,4,'Z')@Matrix.Diagonal((TOR-.07,.12,.0045,1)); bmesh.ops.create_cube(bm,size=1,matrix=m)
        q=c+k*.95; farba(str(p+1),(q.x,q.y),kat,.95)
    kon(bm,'Meta i starty pętli',bia); print('długość torów pętli',[round(v,1) for v in L])
    brama_mety(x0-.42,x1+.42,y1+.0); brama_mety(AX-.42,AX+4.8+.42,CY); 
    for m in (25,50,75): x=x0-.55; y=y0+m; bele((x,y,-.15),(x,y,1.02),.062,ma=m_['jasny']); bm=bmesh.new(); deska(bm,(x,y-.075,.80),(.44,.03,.28),None,.008); kon(bm,'Tabliczka dystansu',m_['jas']); napis(f'{m} M',(x,y-.093,.80),ROT,.20,m_['wyp'],.0015,ANT)
    S.szyld((58.35,-74.4),0,None,'BIEŻNIA\n100 M'); st=set(bibl.kol.objects); S.lawka(58.7,22.6); S.beczka(58.5,24.4); S.lawka(78.6,-27.0); S.beczka(78.5,-25.2); bpy.context.view_layer.update()
    for o in set(bibl.kol.objects)-st: o.matrix_world=Matrix.Translation((0,0,-.05))@o.matrix_world
    # ---- przesunięcia tego, co stało na nowym miejscu prostej ----
    for y in (4.9,15.9,-6.1,-17.1,-28.1,-39.1,-50.1,-61.1): przesun_obozowe('światła dojścia',(63.2,y),1.3,(-3.75,0,0))
    for o in [o for o in bpy.data.objects if 'światła dojścia' in o.get('unity_sciezka','') and 'słup' in o.name.lower() and abs(o.matrix_world.translation.x-79.5)<2.5]: print('LATARNIA',[round(v,1) for v in o.matrix_world.translation])
    przesun_obozowe('światła dojścia',(79.7,-22.0),1.6,(-.3,6.5,0))
    przesun_obozowe('światła dojścia',(67.1,28.1),1.4,(-8.0,5.0,0)); przesun_obozowe('Las —',(60.7,-65.0),2.6,(13.0,25.0,-.05))
KAM={'gora':((88,-112,40),(60,-22,0),50),'start':((61.2,-79.5,2.1),(64.2,-50,.4),58),'meta':((66.8,38.5,2.6),(62.8,12,.6),58),'petla':((80.2,-33.5,2.0),(84.2,-14,.9),60)}
if __name__=='__main__':
    szer,spp=int(sys.argv[1]),int(sys.argv[2]); w=[x for x in sys.argv[3].split(',') if x]; sc=otworz(BAZA+'oboz.blend','PREMIUM · bieżnia'); buduj(); bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_bieznia.blend',compress=True); print('zapisane',flush=True)
    if 'noc' in sys.argv: e=noc(1.0)
    else: slonce(-125,34,3.8,(1,.86,.68)); e=-.1
    for k in w: render(BAZA+f'v/bi_{k}.jpg',*KAM[k],szer,spp,.56,e)
