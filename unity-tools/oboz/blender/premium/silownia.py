"""Siłownia pod dachem: słupy z bali, gont, sprzęt siłaczy z żeliwa, dębu i skóry — bez prądu i wyświetlaczy."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from chata import *
import arena_glowna as A, wiaty as W
ZP=.21
def zeliwo(): return mat('żeliwo','#1B1A1A',.42,.8,szum=.4,skala=80)
def stal(): return mat('stal drążka','#8E8C88',.34,1,szum=.25,skala=120)
def talerz(p,r,g,os_=(0,1,0)):
    O=Matrix.Translation(p)@Vector(os_).to_track_quat('Z','Y').to_matrix().to_4x4(); S.tocz((0,0,0),[(.028,-g/2),(r*.94,-g/2),(r,-g*.36),(r,g*.36),(r*.94,g/2),(r*.86,g/2),(r*.80,g*.30),(r*.34,g*.30),(r*.28,g*.62),(.028,g*.62)],zeliwo(),40,O=O,n='Talerz żeliwny')
def sztanga(p,L,talerze,os_=(0,1,0)):
    p,e=Vector(p),Vector(os_).normalized(); bm=bmesh.new(); walec(bm,p-e*L/2,p+e*L/2,.0145,14); [walec(bm,p+e*s*(L/2-.24),p+e*s*L/2,.025,16) for s in (-1,1)]; [walec(bm,p+e*s*(L/2-.25),p+e*s*(L/2-.235),.036,16) for s in (-1,1)]; kon(bm,'Gryf',stal(),True); [talerz(p+e*s*(L/2-.21+sum(g for _,g in talerze[:i])+.02),r,g*.92,e*s) for s in (-1,1) for i,(r,g) in enumerate(talerze)]
def hantla(p,r,kat=0,L=.20):
    p=Vector(p); e=Vector((math.sin(kat),math.cos(kat),0)); [kulka(p+e*s*(L/2+r*.55),r,zeliwo(),seg=22) for s in (-1,1)]; bm=bmesh.new(); walec(bm,p-e*(L/2),p+e*(L/2),.017,14); kon(bm,'Uchwyt hantli',S.m_['sk'],True)
def kettle(x,y,r,z=ZP): S.tocz((x,y,z),[(r*.62,0),(r*.80,.012),(r*.99,r*.62),(r*.98,r*1.05),(r*.80,r*1.52),(r*.40,r*1.80),(.004,r*1.84)],zeliwo(),30); bm=bmesh.new(); h=z+r*1.55; rura(bm,[(x,y-r*.60,h),(x,y-r*.72,h+r*.55),(x,y-r*.55,h+r*.98),(x,y,h+r*1.08),(x,y+r*.55,h+r*.98),(x,y+r*.72,h+r*.55),(x,y+r*.60,h)],.0165,10); kon(bm,'Uchwyt odważnika',zeliwo(),True); bm=bmesh.new(); walec(bm,(x,y,z+r*.80),(x,y,z+r*.95),r*1.005,32); kon(bm,'Pasek odważnika',S.m_['skc'])
def lawka_t(x,y,kat,L=1.3,oparcie=0):
    m=S.m_; O=Matrix.Translation((x,y,ZP))@Matrix.Rotation(kat,4,'Z'); R3=O.to_3x3().to_4x4(); bm=bmesh.new(); deska(bm,O@Vector((0,0,.40)),(.34,L,.07),R3,.012); kon(bm,'Deska ławki',m['des']); bm=bmesh.new(); deska(bm,O@Vector((0,0,.465)),(.31,L-.02,.075),R3,.032,seg=5); kon(bm,'Obicie ławki',m['sk'],True); [bele(O@Vector((s*.26,t*(L/2-.18),0)),O@Vector((s*.09,t*(L/2-.24),.38)),.038) for s in (-1,1) for t in (-1,1)]
    bm=bmesh.new(); [kulka(O@Vector((s*.148,-L/2+.06+t*(L-.12),.485)),.009,m['mosi'],seg=8) for s in (-1,1) for t in np.linspace(0,1,9)]; bm.free()
def buduj(noc_=False):
    S.materialy(); m=S.m_; W.czysc(lambda p:p[16:].startswith('BRAXHORN · SIŁOWNIA') and 'Oryginalny mural' not in p and 'treadmill' not in p and 'exercise_bike' not in p,-55,-24,22,46); X0,X1,Y0,Y1=-53.4,-26.6,24.4,43.6
    st=set(bibl.kol.objects); W.podl(X0,X1,Y0,Y1); [setattr(o,'matrix_world',Matrix.Translation((0,0,.09))@o.matrix_world) for o in bibl.kol.objects if o not in st]
    xs=(-52.4,-46.2,-40,-33.8,-27.6)
    for y in (26.1,41.9):
        for x in xs:
            bele((x,y,0),(x,y,4.95),.215,.195,seg=24); cegly_kamienne((x,y,0),.37,.37,.62,m['kam'],.2,.3); wiazanie((x,y,4.72),(0,0,1),.20,7)
            for s in (-1,1): (X0+.4<x+s*1.4<X1-.2) and bele((x+s*.05,y,3.75),(x+s*1.3,y,4.95),.085)
        bele((X0-.2,y,5.14),(-40.03,y,5.14),.20); bele((-39.97,y,5.14),(X1+.2,y,5.14),.20); wiazanie((-40,y,5.14),(1,0,0),.205,12)
    for x in (-52.4,-49.3,-46.2,-43.1,-40,-36.9,-33.8,-30.7,-27.6): bele((x,25.6,5.30),(x,42.4,5.30),.15); bele((x,34,5.3),(x,34,6.95),.105); [bele((x,34+s*7.6,5.42),(x,34+s*.1,7.0),.115) for s in (-1,1)]; [bele((x,34+s*3.8,5.35),(x,34+s*.15,6.45),.075) for s in (-1,1)]
    dach(X0-.6,X1+.6,24.9,43.1,5.40,7.35,'gont',.5,os='x')
    bm=bmesh.new(); [deska(bm,(-26.42,29.4+.26*i,2.72),(.07,.252,5.0),None,.010) for i in range(36)]; kon(bm,'Ściana pod muralem',m['des']); [bele((-26.58,y,0),(-26.58,y,5.2),.12) for y in (29.3,34,38.7)]
    for o in bpy.data.objects:
        if 'SIŁOWNIA' in o.get('unity_sciezka','') and 'mural' in o['unity_sciezka']: o.matrix_world=Matrix.Translation((-.40 if False else 0,0,0))@o.matrix_world
    bm=bmesh.new(); [deska(bm,(-40,25.83,4.12+.262*i),(11.6-.05*(i%2),.08,.255),None,.012) for i in range(3)]; kon(bm,'Szyld siłowni',m['des']); bm=bmesh.new(); [deska(bm,(-40+s*4.6,25.78,4.38),(.09,.014,.80),None,.004) for s in (-1,1)]; kon(bm,'Okucie szyldu',m['zel']); napis('BRAXHORN GYM · OBÓZ',(-40,25.78,4.37),ROT,.70,mat('litery szyldu','#D8C79C',.8,szum=.3,skala=90),.012,ANT); [klosz((x,24.6,4.72),(x,25.7,4.35),44,112,.55) for x in (-43.4,-40,-36.6)]; bm=bmesh.new(); [rura(bm,[(x,25.92,4.85),(x,25.0,5.0),(x,24.6,4.86)],.014,8) for x in (-43.4,-40,-36.6)]; kon(bm,'Wysięgnik lampy',m['zel']); glowa_byka((-40,25.36,3.35),(0,-1,-.05),1.0)
    # odważniki i hantle siłaczy na dębowych podestach
    for x0,x1 in ((-46.55,-40.45),(-38.1,-33.9)): bm=bmesh.new(); [deska(bm,((x0+x1)/2,27.5-.24+.16*i,ZP+.02),(x1-x0,.152,.045),None,.008) for i in range(4)]; kon(bm,'Podest odważników',m['jas2'])
    [kettle(x,27.5,r,ZP+.043) for x,r in zip((-46,-45,-44,-43,-42,-41),(.085,.092,.10,.106,.114,.122))]; [hantla((x,27.5,ZP+.043+r),r,.12*i) for i,(x,r) in enumerate(((-37.5,.078),(-36,.090),(-34.5,.104)))]
    # stojak z obciążeniem
    x,y=-40.0,30.5; [bele((x-.05+a*.42,y+b*.86,ZP),(x-.05+a*.22,y+b*.86,1.55),.05) for a in (-1,1) for b in (-1,1)]
    for z,a in ((.62,.145),(1.01,.11)): [bele((x-.05+s*a,y-1.0,z-.16),(x-.05+s*a,y+1.0,z-.16),.03,ma=m['jasny']) for s in (-1,1)]
    [talerz((x-.05,y-.62+.17*i,.49+(.24,.24,.22,.22,.19,.19,.17,.17)[i]*.72),(.24,.24,.22,.22,.19,.19,.17,.17)[i],.05) for i in range(8)]; [talerz((x-.05,y-.60+.15*i,.88+(.17,.17,.15,.15,.13,.13,.12,.12,.12)[i]*.74),(.17,.17,.15,.15,.13,.13,.12,.12,.12)[i],.04) for i in range(9)]; bm=bmesh.new(); [deska(bm,(x-.05+(i-1)*.14,y,1.42),(.13,2.0,.035),None,.007) for i in range(3)]; kon(bm,'Półka hantli',m['jas']); [hantla((x-.05,y-.78+.26*i,1.44+r),r,math.pi/2,.13) for i,r in enumerate((.050,.055,.058,.062,.066,.070,.074))]
    # wyciskanie, ławka, brzuszki
    lawka_t(-47.75,30.5,math.pi/2,1.35); [bele((-46.86,30.5+s*.62,0+ZP),(-46.86,30.5+s*.62,1.52),.062) for s in (-1,1)]; bele((-46.86,30.5-.62,.42),(-46.86,30.5+.62,.42),.045); bm=bmesh.new(); [rura(bm,[(-46.78,30.5+s*.62,1.19),(-46.70,30.5+s*.62,1.155),(-46.72,30.5+s*.62,1.26)] if False else [(-46.92,30.5+s*.62,1.24),(-46.90,30.5+s*.62,1.158),(-46.82,30.5+s*.62,1.158),(-46.79,30.5+s*.62,1.24)],.013,8) for s in (-1,1)]; kon(bm,'Widełki',m['zel']); [bele((-46.86,30.5+s*.62,1.02),(-46.98,30.5+s*.62,1.02),.02) for s in (-1,1)]; sztanga((-46.86,30.5,1.19),2.05,((.225,.055),(.19,.045),(.15,.035)))
    lawka_t(-40,37.5,0,1.7); st=set(bibl.kol.objects); lawka_t(0,0,math.pi/2,1.35); n=[o for o in bibl.kol.objects if o not in st]; bpy.context.view_layer.update(); Rm=Matrix.Translation((-47.5,37.5,.13))@Matrix.Rotation(-.30,4,'Y')
    for o in n: o.matrix_world=Rm@o.matrix_world
    [bele((-46.75,37.5+s*.2,ZP),(-46.80,37.5+s*.2,1.06),.042) for s in (-1,1)]; bele((-46.80,37.18,.92),(-46.80,37.82,.92),.055,ma=[m['sk'],m['sk']]); bele((-46.72,37.18,.70),(-46.72,37.82,.70),.05,ma=[m['sk'],m['sk']])
    # drążek
    for s in (-1,1): bele((-50.5+s*1.45,34,ZP-.1),(-50.5+s*1.45,34,2.95),.115); slup=cegly_kamienne((-50.5+s*1.45,34,ZP),.22,.22,.30,m['kam'],.15,.24); bele((-50.5+s*1.45,34-.9,ZP),(-50.5+s*1.45,34,1.5),.06); bele((-50.5+s*1.45,34+.9,ZP),(-50.5+s*1.45,34,1.5),.06)
    bm=bmesh.new(); walec(bm,(-52.05,34,2.45),(-48.95,34,2.45),.021,18); kon(bm,'Drążek',stal(),True); [wiazanie((-50.5+s*1.45,34,2.45),(1,0,0),.03,4) for s in (-1,1)]
    # bieżnia i rower właściciela zostają oryginalne, nowoczesne (decyzja 22.12): świecący ekran jak w grze
    def ekran(q,plik,moc=1.5):
        a=bpy.data.materials.new('ekran '+plik); a.use_nodes=True; b=bsdf(a); t=a.node_tree.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(BAZA+'premium/'+plik); a.node_tree.links.new(t.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=moc; b.inputs['Base Color'].default_value=(0,0,0,1); b.inputs['Roughness'].default_value=.12; q.materials.clear(); q.materials.append(a)
    bi=next(o for o in bpy.data.objects if 'treadmill' in o.get('unity_sciezka','') and o.name.startswith('Bieżnia')); sr=bi.matrix_world.translation+Vector((0,.86,1.445)); up=Vector((0,.4472,.8944)); no=Vector((0,-.8944,.4472)); bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); f=bm.faces.new([bm.verts.new(sr+no*.004+Vector((a*.222,0,0))+up*c*.1665) for a,c in ((-1,-1),(1,-1),(1,1),(-1,1))]); [setattr(l[uv],'uv',u) for l,u in zip(f.loops,((0,0),(1,0),(1,1),(0,1)))]; o=kon(bm,'Ekran bieżni',m['zel']); ekran(o.data,'ekran_biezni.png')
    lc=next(o for o in bpy.data.objects if 'licznik obrotów' in o.name); q=[lc.matrix_world@v.co for v in lc.data.vertices]; sr=sum(q,Vector())/len(q); w=(max(v.x for v in q)-min(v.x for v in q))/2; print('ekran roweru',sr,w); bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); f=bm.faces.new([bm.verts.new(sr+no*.012+Vector((a*w,0,0))+up*c*w*.75) for a,c in ((-1,-1),(1,-1),(1,1),(-1,1))]); [setattr(l[uv],'uv',u) for l,u in zip(f.loops,((0,0),(1,0),(1,1),(0,1)))]; o=kon(bm,'Ekran roweru',m['zel']); ekran(o.data,'ekran_roweru.png')
    # dodatki: worki z łańcuchów, piłki, beczki, ławy, magnezja
    W.lawa(-30.2,42.6,0,3.0); W.lawa(-49.8,42.6,0,3.0); S.beczka(-28.2,42.4); S.beczka(-28.2,25.6); [S.pilka((-43.6+.44*i,42.3,ZP+.17),.17) for i in range(5)]; [S.worek((-36.4+.70*i,42.35,ZP+.113),.15*i,.9) for i in range(3)]; S.worek((-36.02,42.35,ZP+.352),.1,.85)
    S.tocz((-44.6,33.2,ZP),[(.10,0),(.12,.02),(.05,.08),(.045,.62),(.16,.70),(.20,.76),(.19,.78)],m['bal'][0],28); bm=bmesh.new(); walec(bm,(-44.6,33.2,ZP+.755),(-44.6,33.2,ZP+.775),.17,26); kon(bm,'Magnezja',mat('mąka','#D9C6A0',.95))
    for x,y,mo in ((-49.3,29.8,1),(-43.1,29.8,1),(-36.9,29.8,1),(-30.7,29.8,1),(-49.3,38.2,1),(-43.1,38.2,1),(-36.9,38.2,1),(-30.7,38.2,1)): bm=bmesh.new(); rura(bm,[(x,y,5.6),(x,y,4.32)],.009,6); kon(bm,'Zawieszenie',m['zel']); klosz((x,y,4.20),(x,y,.6),320 if noc_ else 170,116,.78)
    [choragiew((x,25.90,3.92),0,.82,1.9,liny=4.95) for x in (-49.3,-30.7)]; trawa_wokol([(X0-.35,X1+.55,Y0-.3,Y1+.3)],16000,(-60,-20,18,50),311)
if __name__=='__main__':
    szer,spp,widoki=int(sys.argv[1]),int(sys.argv[2]),sys.argv[3].split(','); pora=sys.argv[4] if len(sys.argv)>4 else 'dzien'; t0=time.time(); otworz(BAZA+'oboz.blend','PREMIUM · siłownia'); buduj(pora=='noc'); print('budowa',round(time.time()-t0),'s',flush=True); bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_silownia.blend',compress=True)
    KAM={'zewn':((-32.5,15.2,2.2),(-41.2,30,2.9),64),'srodek':((-51.6,26.2,2.15),(-39.5,35,1.0),68),'sprzet':((-36.2,33.9,1.75),(-32.2,34.2,.85),92),'wyciskanie':((-44.2,32.9,1.6),(-47.3,30.4,.9),56)}
    if pora=='noc': noc(1.0); e=.9
    else: slonce(-125,32,3.6,(1,.87,.70)); e=-.05
    for w in widoki: render(BAZA+f"v/si_{w}{'_noc' if pora=='noc' else ''}.jpg",*KAM[w],szer,spp,.56,e+(1.0 if w!='zewn' and pora!='noc' else 0))
