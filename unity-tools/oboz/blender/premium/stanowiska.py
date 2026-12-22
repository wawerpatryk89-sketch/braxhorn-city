"""Wszystkie stanowiska obozu: 9 zadań i 7 stanowisk sprzętowych — szyldy z bali, zrębki/piasek, sprzęt z drewna, skóry i kutego żelaza."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
import bibl,json
ANT='/usr/share/fonts/truetype/google-fonts/ofl/anton/Anton-Regular.ttf'; ARCH='/usr/share/fonts/truetype/google-fonts/ofl/archivoblack/ArchivoBlack-Regular.ttf'; ROT=(math.pi/2,0,0); m_={}
def materialy():
    m_.update(zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70),bal=[drewno('bal ciemny',(.40,.29,.21)),przekroj()],jasny=[drewno('bal jasny',(.74,.54,.37)),przekroj()],des=drewno('deska nagłówka',(.52,.36,.24)),jas=drewno('deszczułka 0',(1.02,.84,.60)),jas2=drewno('deszczułka 1',(.88,.71,.50)),sied=drewno('siedzisko ciosane',(.62,.47,.34)),wyp=mat('wypalone','#1C100A',.95),krem=mat('farba kremowa','#EADFC2',.75,szum=.3,skala=90),mosi=mat('mosiądz','#B08A3C',.32,1,szum=.2,skala=60),lina=mat('lina','#A98A5A',.9,szum=.8,skala=120),
        sk=mat('skóra brązowa','#4A2415',.45,plamy=.35,plskala=7,szum=.5,skala=110),skc=mat('skóra czerwona','#6E1114',.42,szum=.35,skala=90),skz=mat('skóra czarna','#191513',.45,szum=.45,skala=100),plo=mat('płótno workowe','#8E7C5B',.96,plamy=.3,plskala=5,szum=1,skala=260),gum=mat('guma opony','#1A1A1A',.88,plamy=.35,plskala=6,szum=.6,skala=60),zr=mat('zrębki','#6B4E33',.97,plamy=.8,plskala=26,szum=1,skala=55,glebia=.02),pia=mat('piasek areny','#8A6E49',.97,plamy=.4,plskala=2.2,szum=1,skala=130,glebia=.012),zie=mat('ubita ziemia','#4B3C2C',.96,plamy=.45,plskala=2.5,szum=.9,skala=45,glebia=.015),
        kam=[mat('głaz ciemny','#5B5954',.88,plamy=.55,plskala=6,szum=.75,skala=24,glebia=.012),mat('głaz jasny','#7D776C',.88,plamy=.5,plskala=6,szum=.7,skala=24,glebia=.012),mat('głaz z mchem','#605F52',.93,plamy=.6,plskala=6,szum=.8,skala=30,glebia=.012)],bordo=mat('koc bordo','#5C1518',.96,szum=.9,skala=200,sheen=.6)); m_['pia']=mat_pole('piasek ćwiczebny','piasek',3.2,(.92,.90,.88),.045); m_['zie']=mat_pole('ziemia ćwiczebna','ziemia',3.0,(.80,.76,.72),.026); m_['kora']=[z_obozu('polyhaven-bark_brown_01','kora ciepła',(1.0,.80,.66)),przekroj()]
def mat_pole(n,tex,bok,ton,gl_):
    """Piasek i ubita ziemia pól ćwiczeń z własnych tekstur 2K, bez widocznego powtarzania."""
    import podloze as Pd
    a=bpy.data.materials.new(n); a.use_nodes=True; w=Pd.W(a.node_tree); b=bsdf(a); p=w.pos(); c,h=w.warstwa(p,tex+'_kolor.jpg',tex+'_wys.png',bok,.4); c=w.mix(1.0,c,(*ton,1),'MULTIPLY'); c=w.mix(w.mr(w.szum(p,.33,4),.42,.70,0,.5),c,w.mix(1.0,c,(.70,.66,.62,1),'MULTIPLY')); w.l(c,b.inputs['Base Color']); b.inputs['Roughness'].default_value=.94; b.inputs['Specular IOR Level'].default_value=.2; bu=w.n('ShaderNodeBump'); bu.inputs['Strength'].default_value=1; bu.inputs['Distance'].default_value=gl_; w.l(h,bu.inputs['Height']); w.l(bu.outputs[0],b.inputs['Normal']); return a
def tocz(p,prof,ma,seg=28,O=None,n='Toczone'):
    """Bryła obrotowa z profilu (r,z)."""
    O=O or Matrix.Translation(p); bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); G=[[bm.verts.new(O@Vector((r*math.cos(2*math.pi*j/seg),r*math.sin(2*math.pi*j/seg),z))) for j in range(seg)] for r,z in prof]
    for i,(a,b) in enumerate(zip(G,G[1:])):
        for j in range(seg):
            f=bm.faces.new((a[j],a[(j+1)%seg],b[(j+1)%seg],b[j])); [setattr(l[uv],'uv',u) for l,u in zip(f.loops,((j/seg*2,i*.2),((j+1)/seg*2,i*.2),((j+1)/seg*2,i*.2+.2),(j/seg*2,i*.2+.2)))]
    bm.faces.new(G[0][::-1]); bm.faces.new(G[-1]); return kon(bm,n,ma,True)
def znak_byka(p,kat,roz,ma,gr=.012):
    """Własny znak byka BRAXHORN jako wypukła żelazna blacha (przód −y)."""
    c=bpy.data.curves.new('znak byka','CURVE'); c.dimensions='2D'; c.fill_mode='BOTH'; c.extrude=gr/2; c.bevel_depth=.0018/roz; c.extrude=gr/2/roz
    for k in json.load(open(BAZA+'premium/byk_znak.json')):
        s=c.splines.new('POLY'); s.points.add(len(k['pkt'])-1); s.use_cyclic_u=True; [setattr(q,'co',(x,y,0,1)) for q,(x,y) in zip(s.points,k['pkt'])]
    c.materials.append(ma); o=bpy.data.objects.new(f'znak byka {licz[0]}',c); licz[0]+=1; bibl.kol.objects.link(o); o.matrix_world=Matrix.Translation(p)@Matrix.Rotation(kat,4,'Z')@Matrix.Rotation(math.pi/2,4,'X')@Matrix.Scale(roz,4); return o
def szyld(p,kat,nr,tekst):
    k=bibl.kol; stare=set(k.objects); w=2.5
    for s in (-1,1): bele((s*1.32,0,.1),(s*1.32,0,3.42),.115,.10); cegly_kamienne((s*1.32,0,0),.26,.26,.55,m_['kam'],.18,.26); wiazanie((s*1.32,0,3.05),(0,0,1),.103,6); bele((s*1.32,-.42,3.30),(s*1.32,.42,3.30),.065)
    bele((-1.6,0,3.42),(1.6,0,3.42),.085); dach(-1.72,1.72,-.44,.44,3.36,3.70,'gont',.14,os='x',krokwie=False)
    bm=bmesh.new()
    for x in (-1.66,1.66):   # zamknięty szczyt daszku
        q=[bm.verts.new((x+d,y,z)) for d in (-.012,.012) for y,z in ((-.40,3.37),(.40,3.37),(0,3.68))]; bm.faces.new((q[2],q[1],q[0])); bm.faces.new((q[3],q[4],q[5])); [bm.faces.new((q[a_],q[b_],q[b_+3],q[a_+3])) for a_,b_ in ((0,1),(1,2),(2,0))]
    kon(bm,'Szczyt szyldu',m_['des'])
    bm=bmesh.new(); [deska(bm,(0,-.02,1.98+.262*i),(w-.04-.03*(i%2),.075,.255),None,.012) for i in range(5)]; kon(bm,'Szyld z desek',m_['des']); bm=bmesh.new(); [deska(bm,(s*.98,-.064,2.5),(.07,.012,1.22),None,.004) for s in (-1,1)]; [walec(bm,(s*.98,-.066,z),(s*.98,-.08,z),.018,10) for s in (-1,1) for z in (2.02,2.5,2.98)]; kon(bm,'Okucie szyldu',m_['zel'])
    walce=bmesh.new(); walec(walce,(-.80 if nr else -.80,-.05,2.52),(-.80,-.115,2.52),.40,34); czola(walce); [setattr(f,'material_index',0) for f in walce.faces if len(f.verts)==4]; kon(walce,'Plaster drewna',[bpy.data.materials['polyhaven-bark_brown_01'],przekroj('przekrój jasny',(.70,.50,.29),(.42,.26,.13))])
    if nr: napis('ZADANIE',(-.80,-.118,2.76),ROT,.095,m_['wyp'],.003,ARCH); napis(str(nr),(-.80,-.118,2.46),ROT,.52,m_['wyp'],.004,ANT)
    else: znak_byka((-.80,-.122,2.52),0,.62,m_['zel'])
    L=tekst.split('\n'); roz=min(.66 if len(L)==1 else .47,1.60/(max(len(t) for t in L)*.455))
    for i,t in enumerate(L): napis(t,(.36,-.066,2.52+(len(L)-1)*.5*roz*1.08-i*roz*1.08-.01),ROT,roz,mat('litery szyldu','#D8C79C',.8,szum=.3,skala=90),.004,ANT).data.space_character=1.10
    for s in (-.55,.55): bm=bmesh.new(); rura(bm,[(s,-.30,3.34),(s,-.62,3.42),(s,-.78,3.34)],.011,7); kon(bm,'Wysięgnik lampy',m_['zel']); klosz((s,-.78,3.24),(s*.9,0,2.45),15,108,.40)
    przestaw([o for o in k.objects if o not in stare],(p[0],p[1],0),kat)
CH={}
def plac(x0,x1,y0,y1,rodzaj='zrębki'):
    """Pole ćwiczeń: obrzeże z półbali wkopanych w ziemię + zrębki, piasek albo ubita ziemia."""
    cx,cy,sx,sy=(x0+x1)/2,(y0+y1)/2,x1-x0,y1-y0
    for a,b in (((x0,y0),(x1,y0)),((x0,y1),(x1,y1)),((x0,y0),(x0,y1)),((x1,y0),(x1,y1))):
        a,b=Vector((*a,.05)),Vector((*b,.05)); L=(b-a).length; n=max(1,round(L/2.6)); e=(b-a)/L
        for i in range(n): r=random.uniform(.115,.135); bele(a+e*(L*i/n+.02),a+e*(L*(i+1)/n-.02),r,r*.96)
        bm=bmesh.new(); u=Vector((-e.y,e.x,0)); [walec(bm,a+e*(L*i/n)+u*s*.16+Vector((0,0,-.2)),a+e*(L*i/n)+u*s*.16+Vector((0,0,.17)),.035,9,.03) for i in range(1,n) for s in (-1,1)]; kon(bm,'Kołki',m_['bal'][0])
    nx,ny=int(sx/.16),int(sy/.16); bm=bmesh.new(); G=[[bm.verts.new((x0+sx*i/nx,y0+sy*j/ny,.052+.022*noise.noise(Vector((i*.16*1.1,j*.16*1.1,cx*.37)))+(.05*math.exp(-min(i,nx-i,j,ny-j)*.16/.18)))) for j in range(ny+1)] for i in range(nx+1)]
    for i in range(nx):
        for j in range(ny): bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1])).smooth=True
    kon(bm,'Nawierzchnia',m_[{'zrębki':'zr','piasek':'pia','ziemia':'zie'}[rodzaj]])
    if rodzaj=='zrębki':
        key=(round(sx,1),round(sy,1))
        if key not in CH:
            n=int(sx*sy*150); rg=np.random.default_rng(3); X=np.c_[rg.uniform(-sx/2+.1,sx/2-.1,n),rg.uniform(-sy/2+.1,sy/2-.1,n),rg.uniform(.055,.085,n)]; a=rg.uniform(0,6.28,n); b=rg.uniform(-.35,.35,n); W=np.c_[rg.uniform(.015,.045,n),rg.uniform(.006,.014,n),rg.uniform(.0015,.004,n)]; K=np.array([[i,j,k] for i in (-1,1) for j in (-1,1) for k in (-1,1)],float); P=K[None]*W[:,None]; P[...,2]+=P[...,0]*np.tan(b)[:,None]; c,s=np.cos(a)[:,None],np.sin(a)[:,None]; V=np.stack([P[...,0]*c-P[...,1]*s,P[...,0]*s+P[...,1]*c,P[...,2]],-1)+X[:,None]; F_=np.array([(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)]); me=bpy.data.meshes.new('Zrębki'); me.from_pydata(V.reshape(-1,3).tolist(),[],(F_[None]+np.arange(n)[:,None,None]*8).reshape(-1,4).tolist()); [me.materials.append(drewno(f'zrębek {i}',q)) for i,q in enumerate(((.95,.72,.48),(.60,.42,.28),(.36,.25,.17)))]; me.polygons.foreach_set('material_index',np.repeat(rg.choice(3,n,p=(.35,.4,.25)),6)); CH[key]=me
        o=dodaj('Zrębki',CH[key]); o.location=(cx,cy,0)
def lawka(x,y,koc_=True):
    bm=bmesh.new(); ciosana(bm,(x,y,.50),(1.5,.36,.10),None,.025,.007); kon(bm,'Ławka',m_['sied']); [bele((x+s*.52,y-.17,.262),(x+s*.52,y+.17,.262),.192) for s in (-1,1)]
    if koc_: bm=bmesh.new(); prof=[(-.20,.20),(-.19,.54),(-.17,.562),(0,.566),(.17,.562),(.19,.53),(.198,.30)]; G=[[bm.verts.new((x+.36+.34*(j/6-.5),y+a,b+.003*math.sin(j*2+a*30))) for a,b in prof] for j in range(7)]; [setattr(bm.faces.new((G[j][c],G[j][c+1],G[j+1][c+1],G[j+1][c])),'smooth',True) for j in range(6) for c in range(6)]; kon(bm,'Ręcznik',random.choice((m_['bordo'],m_['plo'])),True)
    tocz((x-.42,y,.55),[(.055,0),(.062,.02),(.062,.16),(.05,.19),(.02,.205),(.02,.235)],mat('bukłak','#5B3A22',.6,szum=.5,skala=80)); 
def beczka(x,y,r=.28,h=.82):
    k=drewno('klepka',(.62,.42,.28)); bm=bmesh.new(); n=18
    for i in range(n):
        a=2*math.pi*i/n; G=[]
        for t in np.linspace(0,1,9): rr=r*(1+.14*math.sin(math.pi*t)); G.append([bm.verts.new((x+(rr+d)*math.cos(a+s*math.pi/n*.97),y+(rr+d)*math.sin(a+s*math.pi/n*.97),.05+h*float(t))) for d,s in ((0,-1),(0,1),(-.025,1),(-.025,-1))])
        for A,B in zip(G,G[1:]):
            for q in range(4): bm.faces.new((A[q],A[(q+1)%4],B[(q+1)%4],B[q]))
        bm.faces.new(G[-1]); 
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); kon(bm,'Beczka na wodę',k); bm=bmesh.new()
    for t in (.10,.32,.68,.90): rr=r*(1+.14*math.sin(math.pi*t))+.004; [walec(bm,(x,y,.05+h*t-.018),(x,y,.05+h*t+.018),rr,36) ]
    kon(bm,'Obręcz beczki',m_['zel']); bm=bmesh.new(); walec(bm,(x,y,.05+h*.90),(x,y,.05+h*.905),r*.97,30); kon(bm,'Woda',mat('woda beczki','#0E1A1C',.04)); tocz((x+r*.75,y-.05,.05+h),[(.035,0),(.04,.005),(.04,.075),(.036,.08)],mat('emalia kubek','#D8D2C2',.3,szum=.1,skala=40),20)
def skrzynia(p,sx,sy,h,txt=None):
    x,y=p; bm=bmesh.new(); n=max(2,round(h/.155)); z0=.07
    for i in range(n):
        z=z0+h*(i+.5)/n; [deska(bm,(x,y+s*(sy/2-.014),z),(sx,.028,h/n-.006),None,.005) for s in (-1,1)]; [deska(bm,(x+s*(sx/2-.014),y,z),(.028,sy-.06,h/n-.006),None,.005) for s in (-1,1)]
    m=max(3,round(sy/.15)); [deska(bm,(x,y-sy/2+sy*(i+.5)/m,z0+h+.013),(sx+.03,sy/m-.006,.032),None,.007) for i in range(m)]; kon(bm,'Skrzynia',m_['jas']); bm=bmesh.new(); [deska(bm,(x+a*(sx/2-.05),y+b*(sy/2+.008),z0+h/2),(.075,.022,h-.01),None,.005) for a in (-1,1) for b in (-1,1)]; [deska(bm,(x+a*(sx/2+.008),y+b*(sy/2-.05),z0+h/2),(.022,.075,h-.01),None,.005) for a in (-1,1) for b in (-1,1)]; kon(bm,'Listwy skrzyni',m_['des']); bm=bmesh.new()
    for a in (-1,1):
        for b in (-1,1): [deska(bm,(x+a*(sx/2-.02),y+b*(sy/2-.02),z0+q),(.085,.085,.06),None,.008) for q in (.03,h-.012)]
    kon(bm,'Okucia skrzyni',m_['zel'])
    if txt: [napis(txt,(x-s*0,y+s*(sy/2+.0015),z0+h/2),(math.pi/2,0,0 if s<0 else math.pi),min(.24,h*.55),m_['wyp'],.0015,ANT) for s in (-1,1)]; o=napis(txt,(x-sx/2-.0015,y,z0+h/2),(math.pi/2,0,-math.pi/2),min(.24,h*.55),m_['wyp'],.0015,ANT)
def pilka(p,r=.16,ma=None): kulka(p,r,ma or m_['sk'],seg=30); bm=bmesh.new(); p=Vector(p); [rura(bm,okrag(p,r*1.004,40,(Vector((math.cos(a),math.sin(a),0)),Vector((0,0,1)))),.0035,5,True) for a in (0,math.pi/3,2*math.pi/3)]; kon(bm,'Szew',m_['lina'])
def opona(p,R=.52,r=.15,os_=(0,0,1),kloc=26):
    """Opona z klockami bieżnika."""
    O=Matrix.Translation(p)@Vector(os_).to_track_quat('Z','Y').to_matrix().to_4x4(); w=r; prof=[(R-2.0*r*.92,-w*.55),(R-1.75*r,-w*.92),(R-.95*r,-w*1.02),(R-.22*r,-w*.90),(R,-w*.62),(R+.02*r,0),(R,w*.62),(R-.22*r,w*.90),(R-.95*r,w*1.02),(R-1.75*r,w*.92),(R-2.0*r*.92,w*.55),(R-1.55*r,w*.45),(R-.55*r,w*.5),(R-.42*r,0),(R-.55*r,-w*.5),(R-1.55*r,-w*.45)]; bm=bmesh.new(); G=[[bm.verts.new(O@Vector((a*math.cos(2*math.pi*j/48),a*math.sin(2*math.pi*j/48),z))) for j in range(48)] for a,z in prof]; G.append(G[0])
    for a,b in zip(G,G[1:]):
        for j in range(48): bm.faces.new((a[j],a[(j+1)%48],b[(j+1)%48],b[j])).smooth=True
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces); kon(bm,'Opona',m_['gum']); bm=bmesh.new()
    for j in range(kloc):
        for s in (-1,1): a=2*math.pi*(j+(.5 if s>0 else 0))/kloc; deska(bm,O@Vector(((R+.012*R)*math.cos(a),(R+.012*R)*math.sin(a),s*w*.40)),(.05*R/.52,2*math.pi*R/kloc*.42,w*.92),O.to_3x3().to_4x4()@Matrix.Rotation(a,4,'Z')@Matrix.Rotation(s*.55,4,'X'),.008,seg=1)
    kon(bm,'Bieżnik',m_['gum'])
def slup_kam(x,y,r=.27): cegly_kamienne((x,y,0),r,r,.34,m_['kam'],.17,.26)
def wspolne(cx,yc,nr,txt,rodz='zrębki'):
    plac(cx-4.88,cx+4.88,yc-3.88,yc+3.88,rodz); szyld((46.78,yc),-math.pi/2,nr,txt); lawka(55.55,yc-3.05); beczka(56.45,yc-3.1); maszt((cx+5.35,yc+4.2),(cx,yc),5.0,620,.7,2,.9,96)
# ---- zadania ----
def skoki():
    wspolne(52,24,1,'SKOKI NA\nSKRZYNIE')
    for y,h,t in ((21.8,.45,'45'),(24.0,.60,'60'),(26.2,.75,'75')): skrzynia((53.0,y),.80,.66,h,t)
    bele((49.5,22.8,.27),(49.5,25.2,.27),.20,ma=m_['jasny']); [bele((49.28,y,.12),(49.72,y,.12),.07) for y in (23.2,24.8)]; [pilka((51.15+.42*i,26.75+.06*(i%2),.07+r),r) for i,r in enumerate((.17,.15,.13))]
def drabinka():
    wspolne(52,15,2,'DRABINKA\nI PŁOTKI'); bm=bmesh.new(); [rura(bm,[(47.8+8.4*t,y+.012*math.sin(t*23+y),.085) for t in np.linspace(0,1,60)],.017,8) for y in (14.74,15.24)]; kon(bm,'Drabinka z liny',m_['lina']); bm=bmesh.new(); [walec(bm,(47.98+.45*i,14.70,.092),(47.98+.45*i,15.28,.092),.022,10) for i in range(18)]; czola(bm); kon(bm,'Szczeble',m_['jasny'])
    for i in range(4):
        x=48.38+1.8*i; h=.36+.055*i; [bele((x,y,-.05),(x,y,h+.07),.045,.04) for y in (16.92,17.88)]; bele((x,16.82,h),(x,17.98,h),.035,ma=m_['jasny']); [wiazanie((x,y,h),(0,1,0),.045,3) for y in (16.92,17.88)]
def skakanka():
    wspolne(52,6,3,'SKAKANKA'); [bele((54.6,y,0),(54.6,y,2.30),.085) for y in (4.6,7.4)]; bele((54.6,4.3,2.18),(54.6,7.7,2.18),.075); bm=bmesh.new(); [deska(bm,(54.6,6,z),(.05,3.0,.22),None,.01) for z in (1.55,1.80)]; kon(bm,'Deska na skakanki',m_['des']); napis('SKAKANKI',(54.570,6,1.80),(math.pi/2,0,-math.pi/2),.19,m_['krem'],.002,ARCH)
    for i in range(6):
        y=4.85+.46*i; bele((54.62,y,1.42),(54.42,y,1.46),.016,ma=m_['jasny']); bm=bmesh.new(); [rura(bm,[(54.47-.02*k,y+(.10+.012*k)*math.sin(a),1.12+(.33+.02*k)*math.cos(a)) for a in np.linspace(0,2*math.pi,33)[:-1]],.0055,6,True) for k in range(3)]; kon(bm,'Skakanka',random.choice((m_['lina'],m_['skz'],m_['skc']))); [bele((54.44,y+s*.05,.86),(54.44,y+s*.07,.70),.013,ma=m_['jasny']) for s in (-1,1)]
    bm=bmesh.new(); ciosana(bm,(49.0,6.0,.27),(.42,2.6,.40),None,.03,.01); kon(bm,'Belka',m_['sied']); [bele((50.2,y,.02),(50.2,y,.13),.30,seg=26,ma=m_['jasny']) for y in (3.6,5.2,6.8,8.4)]
def gruszka(p,r,h,ma): tocz(p,[(.004,0),(.028,-.004),(.034,-.03),(.05,-.07)]+[(r*math.sin(math.pi*(.18+.80*t))**.85,-.07-(h-.07)*t) for t in np.linspace(.08,1,16)],ma,30); bm=bmesh.new(); p=Vector(p); [rura(bm,[p+Vector((math.cos(a)*r*1.005*math.sin(math.pi*(.18+.80*t))**.85,math.sin(a)*r*1.005*math.sin(math.pi*(.18+.80*t))**.85,-.07-(h-.07)*t)) for t in np.linspace(.06,.99,16)],.003,5) for a in np.linspace(0,2*math.pi,7)[:-1]]; kon(bm,'Szew',m_['lina'])
def wahadlo():
    wspolne(52,-3,4,'WAHADŁO\nUNIKÓW','piasek')
    for y in (-6,0): bele((52,y,0),(52,y,3.16),.15,.135); slup_kam(52,y); s=1 if y<-3 else -1; bele((52,y,2.15),(52,y+s*.95,2.98),.07)
    bele((52,-6.4,3.0),(52,.4,3.0),.14); [wiazanie((52,y,3.0),(0,1,0),.14,7) for y in (-6,0)]
    for i,y in enumerate((-4.6,-3,-1.4)): dx=(.38,-.30,.20)[i]; bm=bmesh.new(); rura(bm,[(52,y,2.88),(52+dx,y,1.86)],.011,8); kon(bm,'Lina wahadła',m_['lina']); wiazanie((52,y,3.0),(0,1,0),.14,3); gruszka((52+dx*1.02,y,1.87),.155,.50,(m_['skc'],m_['sk'],m_['skc'])[i])
def gruszki():
    wspolne(52,-12,5,'GRUSZKI','piasek'); [bele((x,-14.6,0),(x,-14.6,2.80),.10) for x in (50,54)]; bele((49.7,-14.6,2.70),(54.3,-14.6,2.70),.095); [wiazanie((x,-14.6,2.70),(1,0,0),.10,5) for x in (50,54)]
    for x in (51,53): kulka((x,-14.6,1.55),.155,m_['skc'],seg=30); bm=bmesh.new(); [rura(bm,okrag((x,-14.6,1.55),.156,36,(Vector((math.cos(a),math.sin(a),0)),Vector((0,0,1)))),.003,5,True) for a in (0,1.05,2.1)]; rura(bm,[(x,-14.6,2.62),(x,-14.6,1.70)],.009,7); rura(bm,[(x,-14.6,1.40),(x,-14.6,.24)],.009,7); kon(bm,'Naciąg',m_['lina']); bm=bmesh.new(); ciosana(bm,(x,-14.6,.15),(.36,.36,.20),None,.05,.02); kon(bm,'Kamień kotwiący',m_['kam'][1])
    [bele((x,-9.7,0),(x,-9.7,2.62),.09) for x in (51.1,52.9)]; bele((50.85,-9.7,2.08),(53.15,-9.7,2.08),.075); bele((50.95,-9.7,2.56),(53.05,-9.7,2.56),.07); [bele((x,-9.7,2.05),(x,-10.6,2.02),.05) for x in (51.72,52.28)]; bm=bmesh.new(); walec(bm,(52,-10.25,1.90),(52,-10.25,1.965),.44,44); czola(bm); [setattr(f,'material_index',0) for f in bm.faces if len(f.verts)==4]; kon(bm,'Platforma gruszki',m_['jasny']); bm=bmesh.new(); rura(bm,okrag((52,-10.25,1.932),.445,44),.014,6,True); kon(bm,'Obręcz platformy',m_['zel']); gruszka((52,-10.25,1.89),.125,.34,m_['sk'])
def lina():
    wspolne(52,-30,7,'WSPINACZKA\nPO LINIE')
    for x in (50,54): bele((x,-30,0),(x,-30,8.5),.18,.15,seg=24); slup_kam(x,-30,.30); s=1 if x<52 else -1; bele((x,-30,6.9),(x+s*1.3,-30,8.12),.085); [bele((x,-30+t*.05,2.6),(x,-30+t*1.5,.02),.08) for t in (-1,1)]
    bele((49.5,-30,8.2),(54.5,-30,8.2),.155); [wiazanie((x,-30,8.2),(1,0,0),.155,8) for x in (50,54)]
    for x in (51.2,52.8):
        bm=bmesh.new(); P=[Vector((x+.015*math.sin(z*1.7+x),-30+.012*math.cos(z*2.1),z)) for z in np.linspace(.42,8.05,90)]
        for q in range(3): rura(bm,[p+Vector((.013*math.cos(i*.9+q*2.094),.013*math.sin(i*.9+q*2.094),0)) for i,p in enumerate(P)],.015,6)
        kon(bm,'Lina do wspinania',m_['lina'],True); wiazanie((x,-30,8.2),(1,0,0),.155,4); [kulka((x+.015*math.sin(z*1.7+x),-30,z),.052,m_['lina'],(1,1,.85),14) for z in (.42,)+((1.2,1.9,2.6,3.3,4.0,4.7,5.4,6.1,6.8) if x>52 else ())]
    tocz((52,-30,7.62),[(.15,0),(.145,.02),(.115,.08),(.10,.16),(.075,.21),(.02,.235),(.02,.42)],m_['mosi'],30); kulka((52,-30,7.60),.03,m_['zel']); bm=bmesh.new(); vs=deska(bm,(52,-30,.19),(3.3,2.3,.26),None,.09,seg=5); bmesh.ops.subdivide_edges(bm,edges=bm.edges[:],cuts=3,use_grid_fill=True); [setattr(v.co,'z',v.co.z+(.03*noise.noise(v.co*2.6) if v.co.z>.1 else 0)) for v in bm.verts]; kon(bm,'Siennik',m_['plo'],True); bm=bmesh.new(); [rura(bm,[(52+a*1.62,-31.08+2.16*t,.30) for t in np.linspace(0,1,12)],.012,6) for a in (-1,1)]; [rura(bm,[(50.38+3.24*t,-30+b*1.12,.30) for t in np.linspace(0,1,14)],.012,6) for b in (-1,1)]; kon(bm,'Obszycie siennika',m_['lina'])
def worek(p,a=0,s=1.0):
    """Worek z grubego płótna: ciężki, spłaszczony, z marszczeniem przy związanej szyjce, szwem i napisem 25 KG."""
    O=Matrix.Translation(p)@Matrix.Rotation(a,4,'Z')@Matrix.Scale(s,4); z0=random.uniform(0,50); bm=bmesh.new(); prof=((-.375,.02),(-.372,.42),(-.35,.74),(-.30,.93),(-.20,1.0),(-.06,1.03),(.08,1.0),(.19,.90),(.27,.70),(.315,.46),(.340,.27),(.352,.235),(.366,.25),(.39,.34),(.42,.44),(.435,.46)); m=44; G=[]
    for x,k in prof:
        R=[]
        for j in range(m):
            t=2*math.pi*j/m; c_,s_=math.cos(t),math.sin(t); fa=max(0,(x-.10)/.30); f=1+.05*fa*math.sin(t*11+z0)+.09*fa*fa*math.sin(t*7+2*z0); y=math.copysign(abs(c_)**.86,c_)*.235*k*f; z=math.copysign(abs(s_)**.80,s_)*.150*k*f; pg=noise.noise((x*5+z0,y*6,z*6))*.020*(1-.4*fa); z=max(z+pg*.8,-.128+.004*noise.noise((x*20,y*20,z0))); z+=(-.03 if x>.30 else 0)*min(1,(x-.30)/.1) if x>.30 else 0; R.append(bm.verts.new(O@Vector((x+pg*.3,y+pg*.5,z))))
        G.append(R)
    for A,B_ in zip(G,G[1:]):
        for j in range(m): bm.faces.new((A[j],A[(j+1)%m],B_[(j+1)%m],B_[j])).smooth=True
    bm.faces.new(G[0][::-1]); o=kon(bm,'Worek z piaskiem',m_['plo']); md=o.modifiers.new('g','SUBSURF'); md.levels=md.render_levels=1
    bm=bmesh.new(); [rura(bm,[O@Vector((.352+.012*(i-1),.066*math.cos(t),.045*math.sin(t)-.016)) for t in np.linspace(0,2*math.pi,17)[:-1]],.009,6,True) for i in range(3)]; rura(bm,[O@Vector((.352,.05,.03)),O@Vector((.37,.10,.06)),O@Vector((.36,.16,-.02)),O@Vector((.38,.19,-.11))],.007,6); [rura(bm,[O@Vector((-.374,-.10+.20*i/9+.004*math.sin(i*3),.02*math.sin(i*2.1))) for i in range(10)],.006,6)]; kon(bm,'Wiązanie worka',m_['lina'])
    for sg in (-1,1): q=napis('25 KG',(0,0,0),(0,0,0),.105,m_['wyp'],.0004,ANT); q.matrix_world=O@Matrix.Translation((-.07,sg*.02,.162))@Matrix.Rotation(0 if sg<0 else 0,4,'Z') if sg<0 else O@Matrix.Translation((-.07,0,-2))
def bale():
    wspolne(52,-39,8,'NOSZENIE BALI\nI WORKÓW','ziemia')
    for dy in (-.19,.19): bele((50,-41.64+dy,.86),(54,-41.64+dy,.86),.165,.15,ma=m_['kora'],seg=22); [wiazanie((x,-41.64+dy,.86),(1,0,0),.165,4) for x in (50.8,53.2)]
    for x in (50.7,53.3): [bele((x+s*.03,-41.64-s*.42,.0),(x+s*.03,-41.64+s*.36,1.04),.055) for s in (-1,1)]; wiazanie((x,-41.64,.55),(1,0,0),.075,5)
    for x in (50.8,51.55,53.05,53.8): worek((x,-36.45+.1*math.sin(x*9),.20),x*3)
    worek((51.18,-36.45,.44),1.2,.92); [opona((48.95,-39.8,.22+.31*i),.52,.15) for i in range(3)]; opona((54.9,-39.6,.24),.76,.21)
    for x in (48.2,55.8): bele((x,-37.5,-.1),(x,-37.5,1.45),.05,.042); bm=bmesh.new(); G=[[bm.verts.new((x+.04+.42*i/8,-37.5+.03*math.sin(i*.9),1.38-.26*j*(1-.35*i/8)-.05*i/8)) for j in (0,1)] for i in range(9)]; [setattr(bm.faces.new((G[i][0],G[i+1][0],G[i+1][1],G[i][1])),'smooth',True) for i in range(8)]; kon(bm,'Chorągiewka',m_['bordo'],True)
def przeciaganie():
    wspolne(52,-48,9,'PRZECIĄGANIE\nLINY','piasek'); bm=bmesh.new(); P=[Vector((47.6+8.8*t,-48+.10*math.sin(t*9)*(1-abs(2*t-1))+.05*math.sin(t*21),.10)) for t in np.linspace(0,1,120)]
    for q in range(3): rura(bm,[p+Vector((0,.017*math.cos(i*.8+q*2.094),.017*math.sin(i*.8+q*2.094))) for i,p in enumerate(P)],.019,6)
    kon(bm,'Lina do przeciągania',m_['lina'],True); [kulka((x,-48,.12),.07,m_['lina'],(1.2,1,1),16) for x in (47.6,56.4)]; bm=bmesh.new(); [deska(bm,(52+.02*s,-48+s*.17,.13),(.10,.30,.012),Matrix.Rotation(.2*s,4,'Z'),.003) for s in (-1,1)]; rura(bm,okrag((52,-48,.105),.05,14,(Vector((0,1,0)),Vector((0,0,1)))),.022,8,True); kon(bm,'Czerwona chusta',mat('chusta','#8C1216',.95,szum=.7,skala=220,sheen=.5))
    [bele((x,-51.0,.04),(x,-45.0,.04),.07,ma=m_['jasny']) for x in (50.5,53.5)]; [opona((54.9,-45.55,.22+.31*i),.52,.15) for i in range(2)]
    for x in (48.4,49.6,54.4,55.6):
        for y in (-48.5,-47.5): bm=bmesh.new(); ciosana(bm,(x,y,.06),(.12,.34,.09),None,.02,.006); kon(bm,'Zaparcie stóp',m_['sied'])
def tarcze():
    plac(3.62,28.38,-61.38,-46.62,'ziemia'); szyld((2.75,-54),-math.pi/2,6,'TARCZE I ŁAPY\nZ TRENEREM')
    for i,(x,y) in enumerate(((8.6,-57.7),(8.6,-50.3),(16,-54),(23.4,-57.7),(23.4,-50.3))):
        bm=bmesh.new(); [deska(bm,(x+a*3.08,y,.10),(.16,6.32,.16),None,.02) for a in (-1,1)]; [deska(bm,(x,y+a*3.08,.10),(6.0,.16,.16),None,.02) for a in (-1,1)]; kon(bm,'Rama maty',m_['des']); bm=bmesh.new(); [deska(bm,(x-2.25+1.5*a,y-2.25+1.5*b,.125),(1.485,1.485,.12),None,.02,seg=3,mi=(a+b)%2) for a in range(4) for b in range(4)]; kon(bm,'Mata z płótna',[mat('mata bordo','#5A1719',.9,szum=.6,skala=260,plamy=.2,plskala=2),mat('mata grafit','#2C2A28',.9,szum=.6,skala=260,plamy=.2,plskala=2)]); znak_byka((x,y,.193),0,1.5,mat('nadruk maty','#C9BFA6',.9)).matrix_world=Matrix.Translation((x,y,.194))@Matrix.Scale(1.5,4)@Matrix.Rotation(-math.pi/2,4,'Z')
    for y in (-55.3,-52.7): bele((27.5,y,0),(27.5,y,1.85),.085)
    [bele((27.5,-55.55,z),(27.5,-52.45,z),.05,ma=m_['jasny']) for z in (1.0,1.7)]
    for i,y in enumerate((-55.0,-54.5,-54.0,-53.5,-53.0)): bm=bmesh.new(); vs=deska(bm,(27.36,y,1.38 if i%2 else 1.37),(.11,.24 if i%2 else .30,.42 if i%2 else .34),None,.05,seg=5); kon(bm,'Tarcza skórzana',(m_['skc'],m_['skz'])[i%2],True); bm=bmesh.new(); rura(bm,[(27.40,y,1.50),(27.44,y,1.60),(27.5,y,1.765),(27.56,y,1.70),(27.46,y,1.55),(27.40,y,1.50)],.008,6); kon(bm,'Rzemień',m_['lina'])
    lawka(26.6,-59.9); beczka(27.6,-59.9); [maszt(q,(16,-54),5.4,1300,.6,2,1.0,94) for q in ((4.6,-46.0),(27.6,-46.0),(16,-62.1))]
# ---- stanowiska sprzętowe ----
def sprz(cx,cy,sx,sy,txt,rodz='zrębki'):
    plac(cx-sx/2+.05,cx+sx/2-.05,cy-sy/2+.05,cy+sy/2-.05,rodz); szyld((cx,cy+sy/2-.02),0,None,txt); maszt((cx+sx/2+.5,cy+sy/2-1.2),(cx,cy),5.0,700,.7,2,.9,98)
def drazki():
    sprz(35,34,12,10,'DRĄŻKI')
    for x,h in ((31,1.25),(33.6,1.85),(36.2,2.30)): [bele((x+s*.85,34,0),(x+s*.85,34,h+.28),.10) for s in (-1,1)]; bm=bmesh.new(); walec(bm,(x-.95,34,h),(x+.95,34,h),.024,18); [walec(bm,(x+s*.85,33.88,h),(x+s*.85,34.12,h),.05,14) for s in (-1,1)]; kon(bm,'Drążek stalowy',mat('stal drążka','#8E8C88',.34,1,szum=.25,skala=120)); [slup_kam(x+s*.85,34,.20) for s in (-1,1)]
    [bele((39+a*.62,34+b*1.15,0),(39+a*.62,34+b*1.15,2.72),.095) for a in (-1,1) for b in (-1,1)]; [bele((39+a*.62,32.55,2.60),(39+a*.62,35.45,2.60),.08) for a in (-1,1)]; [bele((38.38,32.85+.38*i,2.60),(39.62,32.85+.38*i,2.60),.026,ma=m_['jasny']) for i in range(7)]; [bele((38.38,35.15,.35+.36*i),(39.62,35.15,.35+.36*i),.028,ma=m_['jasny']) for i in range(6)]; lawka(31.4,30.2); beczka(29.9,30.3)
def porecze():
    sprz(35,19,12,10,'PORĘCZE')
    for x,h in ((32,1.42),(38,1.30)):
        for s in (-1,1): [bele((x+s*.30,19+t,0),(x+s*.30,19+t,h),.075) for t in (-1.15,1.15)]; bele((x+s*.30,17.45,h+.03),(x+s*.30,20.55,h+.03),.034,ma=[drewno('poręcz gładka',(.95,.70,.46)),przekroj()]); [wiazanie((x+s*.30,19+t,h+.03),(0,1,0),.036,4) for t in (-1.15,1.15)]
        [bele((x-.42,19+t,.42),(x+.42,19+t,.42),.045) for t in (-1.15,1.15)]
    lawka(31.4,15.2); beczka(29.9,15.3); [pilka((35+.4*i,15.1,.07+r),r) for i,r in enumerate((.17,.14))]
def stopnie():
    sprz(35,4,12,10,'STOPNIE\nTRENINGOWE')
    for x,h,t in ((31.8,.30,'30'),(35,.45,'45'),(38.2,.60,'60')): skrzynia((x,6.4),1.08,.80,h,t)
    for x in (31.8,35,38.2): bm=bmesh.new(); ciosana(bm,(x,4,.18),(.42,1.0,.22),None,.03,.01); kon(bm,'Stopień ciosany',m_['sied'])
    for i in range(7): x=30.6+1.45*i; h=(.16,.28,.40,.52,.40,.28,.16)[i]; bele((x,1.4,-.05),(x,1.4,.06+h),.21,seg=24,ma=m_['kora'])
def san(x,y):
    for s in (-1,1):
        bm=bmesh.new(); P=[(x+s*.26,y-.66,.12)]+[(x+s*.26,y-.6+1.1*t,.12) for t in np.linspace(0,1,6)]+[(x+s*.26,y+.62,.17),(x+s*.26,y+.72,.28)]; [deska(bm,(Vector(a)+Vector(b))/2,(.075,(Vector(b)-Vector(a)).length+.02,.10),(Vector(b)-Vector(a)).to_track_quat('Y','Z').to_matrix().to_4x4(),.01) for a,b in zip(P,P[1:]) if (Vector(b)-Vector(a)).length>.01]; kon(bm,'Płoza',m_['des']); bm=bmesh.new(); rura(bm,[Vector(p)-Vector((0,0,.058)) for p in P],.016,7); kon(bm,'Okucie płozy',m_['zel']); bele((x+s*.24,y-.42,.15),(x+s*.27,y-.52,1.24),.042,.036); wiazanie((x+s*.255,y-.47,.72),(0,0,1),.040,4); bele((x+s*.24,y+.35,.15),(x+s*.255,y-.46,.80),.032)
    bm=bmesh.new(); [deska(bm,(x,y-.45+.155*i,.195),(.66,.148,.04),None,.008) for i in range(7)]; kon(bm,'Pokład sań',m_['jas']); bele((x-.34,y-.515,1.12),(x+.34,y-.515,1.12),.034,ma=m_['jasny'])
    for i in range(3): bm=bmesh.new(); ciosana(bm,(x+random.uniform(-.03,.03),y+.12,.30+.17*i),(.50-.05*i,.52-.05*i,.16),Matrix.Rotation(random.uniform(-.2,.2),4,'Z'),.05,.02); kon(bm,'Kamień obciążenia',m_['kam'][i%2])
    bm=bmesh.new(); [rura(bm,[(x-.33,y+t,.20),(x-.27,y+t,.60),(x,y+t,.80),(x+.27,y+t,.60),(x+.33,y+t,.20)],.012,6) for t in (.0,.24)]; kon(bm,'Pas mocujący',m_['lina'])
def sanie():
    sprz(35,-18,12,26,'PCHANIE SAŃ','ziemia'); [san(x,-25.6) for x in (32.5,37.5)]
    for x in (30,35,40):
        [bele((x,-29.4+4.6*i,.035),(x,-24.9+4.6*i,.035),.055,ma=m_['jasny']) for i in range(5)]
    for i,y in enumerate((-23,-18,-13,-8)):
        for x in (29.7,40.3): bele((x,y,-.1),(x,y,.85),.055,ma=m_['jasny']); bm=bmesh.new(); deska(bm,(x,y-.065,.62),(.34,.03,.24),None,.008); kon(bm,'Tabliczka dystansu',m_['jas']); napis(f'{5*(i+1)} M',(x,y-.082,.62),ROT,.17,m_['wyp'],.0015,ANT)
def opony():
    sprz(35,-45,12,10,'OPONY DO\nPRZEWRACANIA','ziemia'); [opona((x,-45,.46),1.0,.36,kloc=22) for x in (32.5,37.5)]; opona((39.9,-41.2,.62),.60,.17,(.35,-1,.28)); [opona((30.2,-41.3,.22+.31*i),.52,.15) for i in range(2)]; lawka(31.4,-48.8); beczka(29.9,-48.7)
def rozgrzewka():
    sprz(-12,30,14,8,'ROZGRZEWKA\nI MOBILNOŚĆ')
    for i in range(7):
        x=-17+2*i
        if i>=6: x=-5.75
        q=T+f'mata_{i%3}.png'
        if not os.path.exists(q):
            from PIL import Image,ImageDraw
            t=((92,22,24),(48,60,42),(120,96,60))[i%3]; a=np.zeros((1024,448,3),np.float32)+np.array(t,np.float32); a*=(.86+.14*((np.add.outer(np.arange(1024)//5,np.arange(448)//5))%2))[...,None]; a*=np.random.uniform(.9,1.08,a.shape[:2]+(1,)); im=Image.fromarray(a.clip(0,255).astype('uint8')); d=ImageDraw.Draw(im); [d.rectangle((0,y,448,y+w),fill=(196,176,132)) for y,w in ((60,16),(92,6),(916,6),(948,16))]; [d.polygon([(224+56*k,512-44),(224+56*k+28,512),(224+56*k,512+44),(224+56*k-28,512)],outline=(196,176,132),width=4) for k in (-2,-1,0,1,2)]; im.save(q)
        bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); G=[[bm.verts.new((x+.42*(a/4-1),30+.95*(b/10-1),.098+.006*noise.noise(Vector((x+a,b*.7,1))))) for b in range(21)] for a in range(9)]
        for a in range(8):
            for b in range(20): f=bm.faces.new((G[a][b],G[a+1][b],G[a+1][b+1],G[a][b+1])); f.smooth=True; [setattr(l[uv],'uv',u) for l,u in zip(f.loops,((a/8,b/20),((a+1)/8,b/20),((a+1)/8,(b+1)/20),(a/8,(b+1)/20)))]
        o=kon(bm,'Mata tkana',mat(f'mata tkana {i%3}',r=.97,img=q,szum=1,skala=240),True); md=o.modifiers.new('g','SOLIDIFY'); md.thickness=.014; bm=bmesh.new(); [walec(bm,(x-.41+.82*k/22,30+s*.95,.095),(x-.41+.82*k/22+random.uniform(-.01,.01),30+s*1.02,.082),.004,5) for k in range(23) for s in (-1,1)]; kon(bm,'Frędzle',m_['lina'])
    for a in (-1,1): [bele((-7.9+a*.62,32.55+b,0),(-7.9+a*.62,32.7,1.35),.05) for b in (-.32,.32)]
    for j,z in enumerate((.35,.72,1.08)): [bele((-8.70,32.70+(-.15 if b<0 else 0)*0+b*(.27-.21*z),z),(-7.10,32.70+b*(.27-.21*z),z),.03,ma=m_['jasny']) for b in (-1,1)]; [pilka((-8.35+.45*i,32.70,z+.03+r*.75),r,random.choice((m_['sk'],m_['skz'],m_['sk']))) for i in range(3) for r in ((.17,.155,.135)[j],)]
def liny():
    sprz(12,28,12,10,'LINY\nTRENINGOWE','piasek')
    for x in (9,15):
        bele((x,31.4,-.2),(x,31.4,.95),.16,seg=22); slup_kam(x,31.4,.27); wiazanie((x,31.4,.52),(0,0,1),.16,4)
        for s in (-1,1):
            bm=bmesh.new(); P=[Vector((x+s*(.17+.33*t)+.02*math.sin(t*13),31.4-6.4*t,.52*(1-t)**6+.095+(.16*abs(math.sin(t*16+s))*(1-t)*t*2.2))) for t in np.linspace(0,1,120)]
            for q in range(3): rura(bm,[p+Vector((.013*math.cos(i*.7+q*2.094),0,.013*math.sin(i*.7+q*2.094))) for i,p in enumerate(P)],.016,6)
            kon(bm,'Lina treningowa',m_['lina'],True); e=P[-1]; bele(e+Vector((0,.30,0)),e-Vector((0,.05,0)),.028,ma=[m_['skz'],m_['skz']])
    lawka(8.4,24.2); beczka(6.9,24.3)
ST=dict(skoki=(skoki,52,24),drabinka=(drabinka,52,15),skakanka=(skakanka,52,6),wahadlo=(wahadlo,52,-3),gruszki=(gruszki,52,-12),lina=(lina,52,-30),bale=(bale,52,-39),przeciaganie=(przeciaganie,52,-48),tarcze=(tarcze,16,-54),drazki=(drazki,35,34),porecze=(porecze,35,19),stopnie=(stopnie,35,4),sanie=(sanie,35,-18),opony=(opony,35,-45),rozgrzewka=(rozgrzewka,-12,30),liny=(liny,12,28))
def buduj(ktore=None):
    print('latarnia przed wejściem do hali',przesun_obozowe('światła dojścia',(43.6,-49.0),1.1,(-2.5,-2.8,0)))
    materialy(); print('stare',usun(lambda p:'OBÓZ NOWE · zadania' in p or '/Stanowisko · ' in p or 'OBÓZ NOWE · szyldy' in p)); 
    for o in [o for o in bpy.data.objects if o.name.startswith('Napis · ') and any(abs(o.matrix_world.translation.x-a)<w and abs(o.matrix_world.translation.y-b)<h for a,b,w,h in ((46,-13,2,45),(35,-1,3,44),(12,33,3,1.5),(-12,34,3,1.5),(3,-54,2,3)))]: bpy.data.objects.remove(o)
    for k in (ktore or ST): t=time.time(); random.seed(hash(k)%999 if False else sum(map(ord,k))); ST[k][0](); print(' ',k,round(time.time()-t,1),'s',flush=True)
    P=[(47.1,56.9,yc-3.9,yc+3.9) for yc in (24,15,6,-3,-12,-30,-39,-48)]+[(3.6,28.4,-61.4,-46.6),(29,41,29,39),(29,41,14,24),(29,41,-1,9),(29,41,-31,-5),(29,41,-50,-40),(-19,-5,26,34),(6,18,23,33)]
    def sz(x,y):
        kr=min(max(a-x,x-b,c-y,y-d) for a,b,c,d in P)
        if kr<.14: return 0
        g=noise.noise(Vector((x*.23,y*.23,77)))*.5+.5; return min(1,.8*math.exp(-kr/.45)+max(0,(g-.36)*1.9)*max(0,1-kr/9))
    print('trawa',trawnik(70000,(-24,62,-66,42),sz,(.12,.28)),flush=True); maska(lambda x,y,k:(k[0],max(k[1],min(.8,1.4*max(0,noise.noise(Vector((x*.23,y*.23,77)))*.5+.14))),k[2]) if -26<x<64 and -68<y<44 else None)
if __name__=='__main__':
    szer,spp=int(sys.argv[1]),int(sys.argv[2]); widoki=sys.argv[3].split(',') if sys.argv[3]!='wszystkie' else list(ST); pora=sys.argv[4] if len(sys.argv)>4 else 'dzien'; t0=time.time(); sc=otworz(BAZA+'oboz.blend','PREMIUM · stanowiska'); buduj(); print('budowa',round(time.time()-t0),'s',flush=True); bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_stanowiska.blend',compress=True)
    if pora=='noc': noc(1.0); e=.8
    else: slonce(-125,34,3.6,(1,.87,.70)); e=-.25
    for w in widoki:
        cx,cy=ST[w][1:]
        if cx==52: K=((44.0,cy-3.5,2.15),(51.4,cy-.2,1.30 if w!='lina' else 2.9),66 if w!='lina' else 80)
        elif w=='tarcze': K=((-1.5,-60.5,2.7),(13,-54.5,.9),58)
        else: h={'sanie':13}.get(w,0); K=((cx-5.0,cy-(9.6 if not h else 14.5),2.5),(cx+.4,cy+(.6 if not h else -4),1.2),60)
        render(BAZA+f"v/ns_{w}{'_noc' if pora=='noc' else ''}.jpg",*K,szer,spp,.54,e)
