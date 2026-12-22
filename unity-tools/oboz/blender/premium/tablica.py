"""Tablica wyników z drewna: 10 obracanych deszczułek, bez ekranu. Stoi obok ścieżki, lampy świecą na nią."""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
from bibl import *
from PIL import Image
ANT='/usr/share/fonts/truetype/google-fonts/ofl/anton/Anton-Regular.ttf'; ARCH='/usr/share/fonts/truetype/google-fonts/ofl/archivoblack/ArchivoBlack-Regular.ttf'
MIEJSCE=(12.2,-18.7); KAT=math.radians(-113.7); ROT=(math.pi/2,0,0)
def buduj():
    print('stare',usun(lambda p:'TABLICA OSIĄGNIĘĆ' in p)); print('latarnia',przesun_obozowe('światła dojścia',(10,-20),1.6,(-1.6,-2.15,0)))
    import bibl; k=bibl.kol; stare=set(k.objects)
    ciem=drewno('tło tablicy',(.26,.19,.14)); rama=drewno('rama tablicy',(.42,.30,.21)); jas=[drewno(f'deszczułka {i}',m) for i,m in enumerate(((1.02,.84,.60),(.88,.71,.50)))]; zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70); wyp=mat('wypalone','#1C100A',.95); krem=mat('farba kremowa','#EADFC2',.75,szum=.3,skala=90); mosi=mat('mosiądz','#B08A3C',.32,1,szum=.2,skala=60)
    med=[mat('złoto','#D6A02C',.28,1,szum=.15,skala=50),mat('srebro','#B9BBBE',.30,1,szum=.15,skala=50),mat('brąz','#A35F2C',.34,1,szum=.15,skala=50)]; kamM=[mat('głaz ciemny','#5B5954',.88,plamy=.55,plskala=6,szum=.75,skala=24,glebia=.012),mat('głaz jasny','#7D776C',.88,plamy=.5,plskala=6,szum=.7,skala=24,glebia=.012),mat('głaz z mchem','#605F52',.93,plamy=.6,plskala=6,szum=.8,skala=30,glebia=.012)]
    # słupy na głazach, zastrzały, dach z gontu
    for s in (-1,1):
        bele((s*2.78,.08,.25),(s*2.78,.08,4.62),.185,.165); cegly_kamienne((s*2.78,.08,0),.40,.40,.62,kamM,.20,.32); bele((s*2.78,.15,2.6),(s*2.78,1.35,.05),.10); wiazanie((s*2.78,.08,4.05),(0,0,1),.17,7)
        bele((s*2.78,-.80,4.30),(s*2.78,1.0,4.30),.115); bele((s*2.78,-.05,3.45),(s*2.78,-.68,4.22),.075)
    bele((-3.25,-.62,4.47),(3.25,-.62,4.47),.11); bele((-3.25,.08,4.72),(3.25,.08,4.72),.12); dach(-3.35,3.35,-.70,.86,4.50,5.12,'gont',okap=.28,os='x')
    # plecy z desek i rama
    bm=bmesh.new(); x=-2.5
    while x<2.49: w=min(random.uniform(.18,.27),2.5-x); deska(bm,(x+w/2,.06,2.28),(w-.006,.05,2.98),None,.006); x+=w
    kon(bm,'Plecy tablicy',ciem); bm=bmesh.new()
    for z in (.76,3.86): deska(bm,(0,.02,z),(5.28,.17,.17),None,.02)
    for xx in (-2.55,2.55): deska(bm,(xx,.02,2.31),(.17,.17,2.95),None,.02)
    deska(bm,(-1.02,.0,2.0),(.10,.12,2.42),None,.012); kon(bm,'Rama',rama); bm=bmesh.new(); [walec(bm,(xx,-.075,z),(xx,-.09,z),.026,12) for xx in (-2.55,-1.3,0,1.3,2.55) for z in (.76,3.86)]; kon(bm,'Gwoździe kute',zel)
    # nagłówek: gruba deska z wypukłym napisem i byk
    bm=bmesh.new(); deska(bm,(0,-.06,3.50),(4.86,.09,.50),None,.03); kon(bm,'Deska nagłówka',drewno('deska nagłówka',(.52,.36,.24)))
    n=napis('BRAXHORN',(-1.28,-.112,3.485),ROT,.55,krem,.012,ANT); n=napis('CAMP',(.98,-.112,3.485),ROT,.55,mosi,.012,ANT); glowa_byka((.14,-.415,3.63),(0,-1,0),.62,False)
    napis('TABLICA',(1.97,-.112,3.575),ROT,.125,krem,.004,ARCH); napis('WYNIKÓW',(1.97,-.112,3.415),ROT,.125,krem,.004,ARCH)
    # lewa strona: zdjęcie dyscypliny, jej nazwa, najlepszy dnia i tygodnia
    im=Image.open('/home/claude/braxhorn-city/unity-city/Assets/Resources/Oboz/TablicaPlansze/Sprint.png').convert('RGB').crop((146,604,960,1418)); im.save(T+'tablica_foto.png'); bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); f=bm.faces.new([bm.verts.new(v) for v in ((-2.36,-.045,1.93),(-1.16,-.045,1.93),(-1.16,-.045,3.13),(-2.36,-.045,3.13))])
    for l,u in zip(f.loops,((0,0),(1,0),(1,1),(0,1))): l[uv].uv=u
    kon(bm,'Zdjęcie dyscypliny',mat('zdjęcie dyscypliny',r=.6,img=T+'tablica_foto.png')); bm=bmesh.new(); [deska(bm,(-1.76,-.05,z),(1.32,.05,.07),None,.01) for z in (1.91,3.15)]; [deska(bm,(xx,-.05,2.53),(.07,.05,1.24),None,.01) for xx in (-2.38,-1.14)]; kon(bm,'Ramka zdjęcia',jas[1])
    bm=bmesh.new(); deska(bm,(-1.76,-.05,1.70),(1.34,.05,.27),None,.014); deska(bm,(-1.76,-.05,1.345),(1.34,.05,.34),None,.014); deska(bm,(-1.76,-.05,.985),(1.34,.05,.30),None,.014); kon(bm,'Deski lewe',jas[0])
    napis('SPRINT · 100 M',(-1.76,-.077,1.70),ROT,.20,wyp,.002,ANT); napis('NAJLEPSZY DNIA',(-1.76,-.077,1.448),ROT,.072,wyp,.002,ARCH); napis('KROV',(-1.76,-.077,1.305),ROT,.20,mat('farba czerwona','#7E1712',.7),.002,ANT); napis('NAJLEPSZY TYGODNIA',(-1.76,-.077,1.075),ROT,.066,wyp,.002,ARCH); napis('NYXA',(-1.76,-.077,.945),ROT,.18,mat('farba czerwona','#7E1712',.7),.002,ANT)
    # prawa strona: 10 deszczułek na osiach — obracają się, gdy zmienia się dyscyplina
    X0,X1=-.93,2.42; yk=-.075; bm=bmesh.new(); deska(bm,((X0+X1)/2,-.06,3.155),(X1-X0+.06,.04,.115),None,.006); kon(bm,'Deska kolumn',rama); napis('MIEJSCE I ZAWODNIK',(-.05,-.082,3.153),ROT,.088,krem,.002,ARCH); napis('DZIŚ',(1.28,-.082,3.153),ROT,.088,krem,.002,ARCH); napis('TYDZIEŃ',(2.02,-.082,3.153),ROT,.088,krem,.002,ARCH)
    W_=(('KROV','12,08 s','12,08 s'),('VEXA','12,21 s','12,15 s'),('NYXA','12,30 s','12,11 s'),('BOKSER','12,47 s','12,47 s'),('DANNY','12,58 s','12,52 s'),('BRAX','12,66 s','12,60 s'),('PITBULL','12,90 s','12,81 s'),('NINA','13,02 s','12,94 s'),('BULDOG','13,35 s','13,20 s'),('GORYL','13,71 s','13,64 s'))
    for i,(im_,dz,ty) in enumerate(W_):
        z=2.985-i*.2215; bm=bmesh.new(); deska(bm,((X0+X1)/2,yk,z),(X1-X0,.036,.200),None,.008); o=kon(bm,f'Deszczułka {i+1}',jas[i%2]); y=yk-.0185
        bm=bmesh.new(); [walec(bm,(X0-.03 if s<0 else X1-.004,yk,z),(X0+.004 if s<0 else X1+.05,yk,z),.014,10) for s in (-1,1)]; kon(bm,'Oś deszczułki',zel)
        if i<3: bm=bmesh.new(); walec(bm,(X0+.15,y-.012,z),(X0+.15,y+.004,z),.088,30); rura(bm,okrag((X0+.15,y-.012,z),.082,30,(Vector((1,0,0)),Vector((0,0,1)))),.0065,8,True); kon(bm,'Medal',med[i],False)
        napis(str(i+1),(X0+.15,y-(.0135 if i<3 else .0015),z-.003),ROT,.15,wyp,.0015,ANT)
        t=napis(im_,(X0+.33,y-.0015,z-.003),ROT,.195,wyp,.0015,ANT); t.data.align_x='LEFT'; napis(dz,(1.28,y-.0015,z-.003),ROT,.178,wyp,.0015,ANT); napis(ty,(2.02,y-.0015,z-.003),ROT,.178,wyp,.0015,ANT)
    bm=bmesh.new(); [deska(bm,(xx,-.055,2.0),(.035,.07,2.36),None,.006) for xx in (X0-.045,X1+.05)]; kon(bm,'Prowadnice osi',zel)
    # lampy pod okapem, świecą na deski
    for xx in (-1.7,0,1.7):
        bm=bmesh.new(); rura(bm,[(xx,-.62,4.40),(xx,-1.0,4.42),(xx,-1.18,4.30),(xx,-1.20,4.13)],.017,8); kon(bm,'Wysięgnik lampy',zel); klosz((xx,-1.20,3.98),(xx*.9,-.05,2.25),230,128,.62)
    # podest z płaskich kamieni i dojście do ścieżki
    bm=bmesh.new(); y=.55
    while y>-3.3:
        d=random.uniform(.42,.6); L=3.35-.35*max(0,-y-1.8); x=-L+random.uniform(-.1,.1)
        while x<L-.2: w=random.uniform(.45,.85); w=min(w,L-x+.1); (abs(abs(x+w/2)-2.78)>.55 or abs(y-d/2-.08)>.6) and ciosana(bm,(x+w/2,y-d/2,.012+random.uniform(-.007,.007)),(w-.05,d-.05,.09),Matrix.Rotation(random.uniform(-.04,.04),4,'Z'),.055,.02); x+=w
        y-=d
    for f in bm.faces: f.material_index=int(abs(math.floor(f.calc_center_median().x*2.3)+math.floor(f.calc_center_median().y*2.1)))%3
    kon(bm,'Podest tablicy',kamM)
    x,y=MIEJSCE; przestaw([o for o in k.objects if o not in stare],(x,y,ziemia(x,y)),KAT)
    n=Vector((math.sin(KAT),-math.cos(KAT))); t=Vector((n.y,-n.x))
    def sz(px,py):
        a=(Vector((px,py))-Vector((x,y))); u,v=a.dot(n),a.dot(t); wn=abs(v)<3.5 and -.65<u<3.5
        if wn or math.hypot(px-4,py+15)<7 and py<-11 or math.hypot(px,py+5)<8.6: return 0
        g=noise.noise(Vector((px*.3,py*.3,31)))*.5+.5; kr=min(max(abs(v)-3.4,0) if -.7<u<3.6 else 9,max(-.7-u,0) if abs(v)<3.4 else 9); return min(1,.85*math.exp(-kr/.5)+max(0,(g-.36)*2.0))
    print('trawa',trawnik(16000,(-4,22,-27,-9),sz,(.14,.30)))
if __name__=='__main__':
    tryb,szer,spp,widoki=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4].split(','); sc=otworz(BAZA+'oboz.blend','PREMIUM · tablica wyników'); buduj(); bpy.ops.wm.save_as_mainfile(filepath=BAZA+'premium_tablica.blend',compress=True)
    KAM={'calosc':((5.6,-13.4,1.75),(11.9,-18.6,2.15),52),'blisko':((8.2,-16.95,2.15),(12.2,-18.7,2.18),58)}; pora=sys.argv[5] if len(sys.argv)>5 else 'dzien'
    if pora=='noc': e=noc(.9)
    else: slonce(150,30,3.6,(1,.86,.68)); e=-.1
    for w in widoki: render(BAZA+f"v/tb_po_{w}{'_noc' if pora=='noc' else ''}.jpg",*KAM[w],szer,spp,.56,e)
