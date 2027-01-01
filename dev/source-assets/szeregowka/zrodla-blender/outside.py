from furn import *
import house, plants
from plants import PL, scatter, hidden
SY=-9.3; RW=6.0   # krawędź jezdni, szerokość jezdni
def emats():
    g=house.G
    g['kostka']=pbr('Kostka betonowa szara','concrete_wall_008',tint='#a9a49b',mono=True,contrast=1.3,scale=.45,attr=True,bump=1.2,rough=1.0,rough_add=.12)
    g['piasek']=pbr('Fuga piaskowa','concrete_wall_008',tint='#6e675c',mono=True,scale=.3,rough=1,rough_add=.2)
    g['asfalt']=pbr('Asfalt','asphalt_04',tint='#625e58',mono=True,contrast=1.25,bump=1.3,vary=.16,rough=1)
    g['kraw']=pbr('Beton krawężnikowy','concrete_wall_008',tint='#aaa59c',mono=True,scale=.5,rough=1,rough_add=.1)
    g['bet']=pbr('Beton gładki jasny','concrete_wall_008',tint='#b9b5ad',mono=True,contrast=.7,scale=.8,rough=.9,rough_add=.1)
    g['kora']=pbr('Ściółka korowa','yellow_flower_mulch',hsv=(.5,.8,.75),scale=.6,bump=1.5)
    g['ziemia']=pbr('Ziemia trawnika','grass_ground',hsv=(.56,1.25,.62))
    g['lam']=pbr('Lamele drewniane zewnętrzne','oak_wood_planks',tint='#a37d55',mono=True,contrast=1.2,rough=1.15,bump=1)
    g['deska']=pbr('Deska tarasowa','oak_wood_planks',tint='#8a7158',mono=True,contrast=1.2,rough=1.2,bump=1.2)
    g['szpl']=pbr('Płyty tarasowe','concrete_wall_008',tint='#a6a29a',mono=True,contrast=.9,scale=.9,rough=1,rough_add=.05,attr=True)
    g['woda']=plain('Woda','#9fd3dc',.02,trans=1,ior=1.33,bump=.25,bscale=6)
    return g
def pavers(mb,rects,z=-.04,row=.20,seed=1):
    g=house.G; rr=random.Random(seed); cols=['#b4aea4','#aaa49a','#a09a91','#b0aaa0','#9a948b','#bbb5ab']
    for x0,y0,x1,y1 in rects:
        mb.raw([(x0,y0,z-.012),(x1,y0,z-.012),(x1,y1,z-.012),(x0,y1,z-.012)],range(4),[4],[(x0,y0),(x1,y0),(x1,y1),(x0,y1)],g['piasek']); n=int((y1-y0)/row+.5); h=(y1-y0)/n
        for r in range(n):
            x=x0-rr.choice([0,.05,.1,.15])
            while x<x1-.005:
                L=rr.choice([.2,.3,.3,.4]); a=max(x,x0); b=min(x+L,x1)
                if b-a>.03: c=np.array(hexc(rr.choice(cols))[:3])*rr.uniform(.92,1.1)*1.75; dz=rr.uniform(-.0015,.0015); mb.box(a+.002,y0+r*h+.002,z-.05,b-.002,y0+(r+1)*h-.002,z+dz,g['kostka'],c=.005,grain=0,col=c)
                x+=L
def border(mb,x0,y0,x1,y1,z=-.03,w=.06): mb.box(min(x0,x1)-(w/2 if x0==x1 else 0),min(y0,y1)-(w/2 if y0==y1 else 0),-.25,max(x0,x1)+(w/2 if x0==x1 else 0),max(y0,y1)+(w/2 if y0==y1 else 0),z,house.G['kraw'],c=.006)
def trash(mb0,x0,x1,y0,y1,z=-.04,h=1.22,parts=None):
    """osłona śmietnikowa: beton + lamele (jak na zdjęciu)"""
    g=house.G; t=.12; b=g['bet']; mb=mb0
    mb.box(x0,y0,z-.2,x0+t,y1,z+h,b,c=.008); mb.box(x1-t,y0,z-.2,x1,y1,z+h,b,c=.008); mb.box(x0+t,y1-t,z-.2,x1-t,y1,z+h,b,c=.008)
    n=11; hh=(h-.10)/n; xa,xb=x0+t+.01,x1-t-.01; xm=(xa+xb)/2
    for k,(p0,p1,hx,kt) in enumerate(((xa,xm-.006,xa,-105.),(xm+.006,xb,xb,105.))):
        mb=part(f'Furtka osłony śmietnika {k+1}',(hx,y0+.05,z+.05),'zawias',os=(0.,0.,1.),kat=kt,nazwa='furtkę',czas=.9); parts.append(mb)
        for i in range(n): mb.box(p0,y0+.03,z+.05+i*hh,p1,y0+.055,z+.05+(i+1)*hh-.014,g['lam'],c=.003,grain=0)
        for x in(p0+.03,p1-.03): mb.box(x-.02,y0+.055,z+.05,x+.02,y0+.085,z+h-.06,g['al'])
        x=p1-.05 if k==0 else p0+.05; mb.rod((x,y0-.005,z+.62),(x,y0-.005,z+.82),.008,g['czarny']); [mb.rod((x,y0+.03,q),(x,y0-.005,q),.006,g['czarny']) for q in(z+.64,z+.80)]
    for k,(c,nz) in enumerate((('#d9a90f','żółty (plastik)'),('#1f5fa8','niebieski (papier)'),('#2f7d3a','zielony (szkło)'),('#2a2c2e','czarny (zmieszane)'))):
        cx=x0+t+.28+k*(x1-x0-2*t-.56)/3; cy=(y0+y1)/2-.01; w,d,hk=.44,.50,.92; m=plain('Kosz '+c,c,.45,bump=.1,bscale=400); mb=mb0
        P_=[(w*.40,d*.38,0),(w*.42,d*.40,.02),(w*.5,d*.5,hk)]; loft(mb,[(cx,cy,z+q[2],q[0],q[1],7) for q in P_]+[(cx,cy,z+hk,w*.47,d*.47,7),(cx,cy,z+.05,w*.38,d*.37,7)],m,40)
        for sx in(-1,1): mb.cyl(0,0,-.025,.025,.09,g['uszcz'],20,X=M4((cx+sx*w*.34,cy+d*.38,z+.09),(0,pi/2,0)))
        mb=part(f'Kosz {nz} – klapa',(cx,cy+d*.5,z+hk+.01),'zawias',os=(1.,0.,0.),kat=-100.,nazwa='kosz',czas=.5); parts.append(mb); loft(mb,[(cx,cy,z+hk+.002,w*.52,d*.52,7),(cx,cy,z+hk+.02,w*.53,d*.53,7),(cx,cy,z+hk+.045,w*.44,d*.44,5)],m,40); mb.rod((cx-.10,cy-d*.54,z+hk+.02),(cx+.10,cy-d*.54,z+hk+.02),.012,m)
    mb=mb0
    mb.box(x0+t,y0+.0,z-.2,x1-t,y1-t,z+.002,g['bet'],c=.004)
def front_unit(C):
    """zagospodarowanie frontu jednego segmentu (typ A, lokalnie)"""
    g=house.G; mb=MB()
    pavers(mb,[(3.05,SY+.12,6.15,0.0),(1.35,-2.4,2.99,0.0)],seed=3)
    for a in((3.02,SY+.1,3.02,-2.43),(6.18,SY+.1,6.18,YU0()),(1.32,-2.43,1.32,-.02),(1.32,-2.43,3.02,-2.43)): border(mb,*a)
    PP=[]; trash(mb,.42,2.72,SY+.35,SY+1.25,parts=PP); D={'Podjazd, ścieżka i osłona śmietnika':(mb.data('Podjazd, ścieżka i osłona śmietnika'),(0,0,0),{})}
    for p in PP: n,pv,pr=p.meta; me=p.data(n); me.transform(Matrix.Translation(-Vector(pv))); D[n]=(me,pv,pr)
    return D
def YU0(): return -1.25
def place(C,key,x,y,z=-.05,r=None,s=1,name=None):
    o=bpy.data.objects.new(name or PL[key].name,PL[key]); C.objects.link(o); o.location=(x,y,z); o.rotation_euler=(0,0,R.uniform(0,6.28) if r is None else r); o.scale=(s,)*3; return o
def hedgerow(C,x0,y0,x1,y1,high=False,s=1.0,z=-.06):
    L=math.hypot(x1-x0,y1-y0); n=max(1,round(L)); a=math.atan2(y1-y0,x1-x0)
    for i in range(n): t=(i+.5)/n; o=place(C,f'zyww{R.randint(0,1)}' if high else f'zyw{R.randint(0,2)}',x0+(x1-x0)*t,y0+(y1-y0)*t,z,a+pi*R.randint(0,1)); o.scale=(L/n*1.01,1,s)
def lawnmesh(name,rects,C,holes=(),res=1.0,dens=75,z=-.055,clumps=None,sc=(.8,1.35)):
    g=house.G; mb=MB()
    for x0,y0,x1,y1 in rects: floor(mb,x0,y0,x1,y1,z,g['ziemia'],holes)
    o=mb.obj(name,C); import json as _j; o['trawa']=_j.dumps(dict(r=[list(map(float,q)) for q in rects],h=[list(map(float,q)) for q in holes],g=float(dens),s=list(sc),z=float(z))); scatter(o,clumps,dens,*sc,seed=len(name),name='Trawa '+name); return o
def bed(mb,x0,y0,x1,y1,z=-.045): floor(mb,x0,y0,x1,y1,z,house.G['kora'])
def front_common(C,Ct,clumps,n=4,cars=True):
    """rabaty, trawa, żywopłoty, auta dla całego budynku (świat)"""
    g=house.G; mb=MB(); L=26.0
    # typy: A,A,B,B -> podjazdy: [3.05..6.15],[9.55..12.65],[13.35..16.45],[19.85..22.95]
    beds=[(12.71,SY+.15,13.29,-1.4),(0.02,-2.38,1.29,-.02),(6.52,-2.38,7.79,-.02),(18.21,-2.38,19.48,-.02),(24.71,-2.38,25.98,-.02),(6.22,-2.4,6.49,-.1),(19.51,-2.4,19.78,-.1)]
    for b in beds: bed(mb,*b)
    border(mb,12.68,SY+.1,12.68,-1.3); border(mb,13.32,SY+.1,13.32,-1.3); mb.obj('Rabaty',C)
    lawnmesh('Trawnik front',[(-1.0,SY+.15,2.99,-2.46),(6.21,SY+.15,9.49,-2.46),(16.51,SY+.15,19.79,-2.46),(23.01,SY+.15,27.0,-2.46)],C,clumps=clumps,dens=85)
    # środkowa rabata: hortensje + lawenda (jak na zdjęciu)
    y=-1.9; k=0
    while y>SY+.5:
        if y>-6.0: place(Ct,['hort','hort','hort2'][k%3],13.0+R.uniform(-.05,.05),y,s=R.uniform(.85,1.02)); y-=.72
        elif y>-8.0: place(Ct,['lawenda','lawenda2'][k%2],13.0+(-.14 if k%2 else .14),y,s=R.uniform(.9,1.1)); y-=.24
        else: place(Ct,'bukszpan' if k%2 else 'lawenda',13.0,y,s=.62 if k%2 else 1.0); y-=.42
        k+=1
    place(Ct,'klon_z',13.0,-1.65,s=.62)
    hedgerow(Ct,-.45,SY+.6,-.45,-2.0); hedgerow(Ct,26.45,SY+.6,26.45,-2.0)
    for x in(6.38,19.62): hedgerow(Ct,x,SY+1.6,x,-2.6,s=.72)
    for x,m in((0,1),(6.5,1),(19.5,-1),(26,-1)):
        for dx,dy,kx,s in((.45,-.55,'tuja',1.0),(.95,-.95,'bukszpan',.8),(.42,-1.45,'hort',.85),(.95,-1.9,'lawenda',1.0),(.55,-2.15,'lawenda2',1.0)): place(Ct,kx,x+m*dx,dy,s=s)
        place(Ct,'klon' if x in(6.5,19.5) else 'klon_z',x+m*1.55,-5.6,s=.50 if x in(6.5,19.5) else .58); place(Ct,'trawaoz',x+m*.75,SY+1.9,s=.85); place(Ct,'trawaoz2',x+m*1.55,SY+1.75,s=.95); place(Ct,'lawenda',x+m*2.2,SY+1.65,s=1); place(Ct,'bukszpan',x+m*2.55,-3.0,s=.75); place(Ct,'krzew',x+m*.8,-3.4,s=.75)
    if cars:
        from car import car
        for nm,c,kd,x,y,r in(('SUV grafitowy','#34373c','suv',11.1,-4.55,0),('SUV czarny','#17191c','suv',14.9,-4.75,.02),('Hatchback niebieski','#1f4a86','hatch',21.4,-5.6,pi-.03)): o=bpy.data.objects.new(nm,car(nm,c,kd)); C.objects.link(o); o.location=(x,y,-.04); o.rotation_euler=(0,0,r)
def street(C,x0=-70,x1=110):
    g=house.G; mb=MB(); ya,yb=SY-RW,SY
    nx=90; xs=np.linspace(x0,x1,nx); ys=np.linspace(ya,yb,13); X_,Y_=np.meshgrid(xs,ys,indexing='ij'); Z=-.085+.045*(1-((Y_-(ya+yb)/2)/(RW/2))**2)-.0+.004*np.sin(X_*.7+Y_); mb.grid(np.stack([X_,Y_,Z],-1),g['asfalt'],uv=np.stack([X_,Y_],-1))
    n=int((x1-x0)/1.0)
    for i in range(n):
        x=x0+i; low=True
        mb.box(x+.003,yb,-.3,x+.997,yb+.12,-.045,g['kraw'],c=.012); mb.box(x+.003,ya-.12,-.3,x+.997,ya,.03,g['kraw'],c=.012)
    mb.obj('Jezdnia i krawężniki',C)
    for x,y in((9.0,SY-2.1),(30.0,SY-3.2)): put('water_manhole_cover',C,(x,y,-.047),.3,1.05)
    # latarnie
    for x,y in((28.7,SY+.75),(-9,SY+.75)):
        mb=MB(); m=g['al']; mb.tube([(x,y,-.1),(x,y,3),(x,y,6.2)],[.062,.05,.04],m,18); mb.cyl(x,y,-.1,.35,.085,m)
        for s in(-1,1): mb.tube([(x,y,6.1),(x+s*.5,y,6.28),(x+s*1.0,y,6.32)],.025,m,10); mb.rbox(x+s*1.25,y,6.27,.62,.24,.07,.03,m); mb.box(x+s*.98,y-.09,6.265,x+s*1.52,y+.09,6.272,plain('Klosz latarni','#e9ebec',.2))
        mb.obj('Latarnia uliczna',C)
        for s_ in(-1,1): l=light('SPOT','Latarnia – światło',C,(x+s_*1.25,y,6.2),0.0,color=(1,.86,.68),size=.15,spot=130); l['grupa']='latarnie'; l['moc']=260.0; l['start']=0
def garden(C,Ct,clumps,i,ms):
    """ogród za segmentem i: taras, ogrodzenia, wyposażenie"""
    g=house.G; x0,x1=i*6.5+.05,(i+1)*6.5-.05; cx=(x0+x1)/2; Y0,Y1=11.5,22.5; mb=MB(); rm=Room(C,None); S=STY[i]; mir=i>=2; mx=lambda x:(x1+x0-x) if mir else x
    # taras
    if i%2==0:
        y=Y0+.01; k=0
        while y<14.9:
            a=x0+.12
            for L in([2.1,2.1,2.0] if k%2 else [1.05,2.1,2.1,.95]): b=min(a+L,x1-.12); mb.box(a+.002,y,-.075,b-.002,y+.14,-.035,g['deska'],c=.003,grain=0); a=b
            y+=.146; k+=1
        mb.box(x0+.10,14.91,-.3,x1-.10,14.94,-.03,g['deska'],grain=0)
    else:
        for a in range(7):
            for b in range(4): c=R.uniform(.9,1.12); w=(x1-x0-.24)/7; mb.box(x0+.12+a*w+.003,Y0+.02+b*.84+.003,-.09,x0+.12+(a+1)*w-.003,Y0+.02+(b+1)*.84-.003,-.035,g['szpl'],c=.004,col=(c,c,c))
    # ogrodzenia boczne: panele lamelowe przy tarasie, dalej żywopłot
    def panel(xa,ya,xb,yb_,h=1.8):
        n=int((h-.1)/.10); hz=(h-.1)/n; d='x' if ya==yb_ else 'y'
        for p in((xa,ya),(xb,yb_)): mb.box(p[0]-.04,p[1]-.04,-.3,p[0]+.04,p[1]+.04,h+.04,g['al'])
        for k in range(n): z=.02+k*hz; (mb.box(xa-.011,ya+.045,z,xb+.011,yb_-.045,z+hz-.016,g['lam'],c=.003,grain=1) if d=='y' else mb.box(xa+.045,ya-.011,z,xb-.045,yb_+.011,z+hz-.016,g['lam'],c=.003,grain=0))
    side=[i*6.5] + ([26.0] if i==3 else [])
    for x in side:
        for k in range(2): panel(x,11.58+k*1.72,x,11.58+(k+1)*1.72)
    for k in range(3): panel(i*6.5+k*6.5/3,22.55,i*6.5+(k+1)*6.5/3,22.55)
    mb.obj(f'Taras i ogrodzenie {i+1}',C)
    for x in side: hedgerow(Ct,x,15.1,x,22.4,s=1.15)
    hedgerow(Ct,x0+.3,22.05,x1-.3,22.05,high=True)
    hole=(x0+.35,16.3,x0+1.25,21.4)
    mb=MB(); bed(mb,*hole); 
    for a in((hole[0],hole[1],hole[2],hole[1]),(hole[2],hole[1],hole[2],hole[3]),(hole[0],hole[3],hole[2],hole[3]),(hole[0],hole[1],hole[0],hole[3])): border(mb,*a,z=-.03,w=.05)
    mb.obj(f'Rabata {i+1}',C); lawnmesh(f'Trawnik ogród {i+1}',[(x0+.0,14.96 if i%2==0 else 14.90,x1,22.4)],C,holes=[hole],clumps=clumps,dens=80)
    seq=[['hort','lawenda','trawaoz','hort2','lawenda2','bukszpan','trawaoz2'],['bukszpan','lawenda','lawenda2','hort','trawaoz','hort','lawenda'],['trawaoz','hort2','bukszpan','lawenda','hort','trawaoz2','lawenda2'],['lawenda','hort2','hort','bukszpan','trawaoz','lawenda','hort']][i]
    for k,q in enumerate(seq): place(Ct,q,x0+.8+R.uniform(-.1,.1),16.75+k*.72,s=R.uniform(.85,1.0))
    place(Ct,['klon','grab','klon_z','klon'][i],x1-.95,[21.3,20.9,19.9,20.6][i],s=[.62,.55,.72,.6][i]); place(Ct,'tuja',x1-.55,15.5,s=.9); place(Ct,'krzew',x0+1.9,21.3,s=.9)
    zt=-.035
    if i==0:   # lounge + palenisko
        sofa_out(rm,(cx-1.2,13.1,zt),pi/2,S); sofa_out(rm,(cx+1.15,13.1,zt),-pi/2,S,1.35); rug(rm,cx-.85,12.2,cx+.65,14.1,zt,'#b5aea0','Dywan zewnętrzny'); mb=MB(); mb.rbox(cx-.05,13.1,zt+.0,.95,.62,.34,.02,g['bet']); rm.add(mb,'Stolik betonowy'); latarenka(rm,(cx-.25,13.15,zt+.34),.4,.9); rm.put('tea_set_01',(cx+.2,13.05,zt+.34),.3,1,['tea_set_01_cup_small_01','tea_set_01_saucer_circular_04'],True); rm.put('stone_fire_pit',(cx+.7,17.6,.05),.4,.8,pr=dict(typ='ognisko',nazwa='ognisko')); umbrella(rm,(x1-.9,14.3,zt),S)
        for a in(.6,2.4,4.4): rm.put('wooden_stool_01',(cx+.7+1.15*math.cos(a),17.6+1.15*math.sin(a),-.05),a,1,pr=dict(typ='siad',h=.44,nazwa='usiądź'))
        rm.put('potted_plant_01',(x0+.55,12.0,zt),1,1.05); latarenka(rm,(x0+.5,14.55,zt),1.2,1.2)
    if i==1:   # jadalnia pod pergolą + grill
        pergola(rm,x0+.35,11.62,x0+4.2,14.75,zt); tbl(rm,cx-.95,13.15,zt,S); grill(rm,(x1-.75,12.2,zt),-pi/2); rm.put('potted_plant_02',(x1-.5,14.4,zt),1,1.05); rm.put('garden_hose_wall_mounted_01',(x1-.32,11.5,1.0),pi); rm.put('watering_can_metal_01',(x1-.9,14.5,zt),.8,1.3,pr=dict(typ='rekwizyt',masa=1.2)); 
    if i==2:   # dzieci: huśtawka, piaskownica, piłka
        rm.put('outdoor_table_chair_set_01',(cx+.9,13.2,zt),.5,1.0,part='outdoor_table_chair_set_01_table'); [rm.put('outdoor_table_chair_set_01',(cx+.9,13.2,zt),.5,1.0,part=f'outdoor_table_chair_set_01_chair_0{q}',pr=dict(typ='siad',h=.46,nazwa='usiądź',sr=1)) for q in(1,2)]; swing(rm,(cx+.6,18.6,-.05)); sandbox(rm,(cx-.1,16.2,-.05)); rm.put('football',(cx+2,16.0,-.02),0,1,'football_inflated',True,pr=dict(typ='rekwizyt',masa=.42,kula=1)); rm.put('potted_plant_01',(x0+.6,12.1,zt),2,1.0); rm.put('planter_box_01',(x1-.7,14.4,zt),0,1.1); ph(Ct,x1-.7,14.4,zt+.42)
        lounger(rm,(cx-1.5,13.1,zt),.12,S)
    if i==3:   # jacuzzi + warzywnik
        hottub(rm,(x1-1.45,13.05,zt)); lounger(rm,(x0+1.1,13.0,zt),-.05,S); lounger(rm,(x0+2.25,13.0,zt),.05,S); 
        for k in range(3): rm.put('planter_box_02',(x1-2.3+.0,16.0+k*1.3,-.05),pi/2*0,1.15); 
        for k in range(3):
            for j in range(3): place(Ct,['lawenda','trawaoz2','lawenda2'][(k+j)%3] if k!=1 else 'bukszpan',x1-2.3+(j-1)*.42,16.0+k*1.3,.42,s=.62 if k!=1 else .45)
        rm.put('watering_can_metal_01',(x1-1.3,16.1,-.05),2,1.3,pr=dict(typ='rekwizyt',masa=1.2)); rm.put('potted_plant_02',(x0+.5,14.5,zt),.3,1)
def ph(Ct,x,y,z):
    for j in(-.26,0,.26): place(Ct,['lawenda','lawenda2','trawaoz2'][int(j*4)+1],x+j,y,z-.06,s=.6)
def sofa_out(rm,loc,rot,S,L=2.0):
    g=house.G; r=rm.grp('Sofa ogrodowa',loc,rot); mb=MB(); m=g['al']; w=.05; f=fab('len','#d5cfc3'); D=.82
    for z in(.26,): mb.box(-L/2,-D/2,z,L/2,D/2,z+.04,m)
    for sx in(-1,1):
        for sy in(-1,1): mb.box(sx*L/2-(w if sx>0 else 0),sy*D/2-(w if sy>0 else 0),0,sx*L/2+(0 if sx>0 else w),sy*D/2+(0 if sy>0 else w),.60 if sy<0 else .74,m)
        mb.box(sx*L/2-(w if sx>0 else 0)-.005,-D/2,.58,sx*L/2+(0 if sx>0 else w)+.005,D/2,.615,g['lam'],grain=1)
    for k in range(5): mb.box(-L/2+w,D/2-.045,.36+k*.08,L/2-w,D/2-.02,.41+k*.08,g['lam'],grain=0)
    apply_props(r.add(mb,'Sofa ogrodowa'),dict(typ='siad',h=.46,nazwa='usiądź')); n=2; ww=(L-2*w)/n
    for i in range(n): x=-L/2+w+ww*(i+.5); r.soft('Seat_80x80',f,(x,-.03,.375),(0,0,0),(ww/.8*.99,.90,.62),'Poduszka ogrodowa'); r.soft('Back_80x45',f,(x,.24,.62),(math.radians(73),0,0),(ww/.8*.97,.95,.6),'Poduszka ogrodowa')
    r.soft('Pillow_50',fab('len',S['pill'][0]),(-L/2+.34,.05,.64),(math.radians(64),0,.3),.9,'Poduszka'); r.soft('Throw_arm',fab('boucle',S['pill'][1]),(L/2-.03,-.06,-.0),(0,0,pi/2),(.9,.35,1.0),'Pled') if L>1.5 else None
def latarenka(rm,loc,rot,sc):
    gr=f'lampka{R.randint(0,10**9)}'; rm.put('wooden_lantern_01',loc,rot,sc,pr=dict(typ='lampa',grupa=gr,nazwa='latarenkę')); l=rm.light('POINT','Latarenka – światło',(loc[0],loc[1],loc[2]+.16*sc),2.5,size=.03); l['grupa']=gr; l['start']=0
def umbrella(rm,loc,S):
    g=house.G; x,y,z=loc; mb=MB(); mb.cyl(x,y,z,z+.07,.28,g['bet'],40); mb.rod((x,y,z+.05),(x,y,z+2.55),.022,g['al'],16); N=8; R_=1.45; c=fab('len','#e6e0d4'); P=[]
    for rr_ in np.linspace(0,1,9): P.append([(x+math.cos(a)*R_*rr_*(1-.05*abs(math.sin(a*N/2))),y+math.sin(a)*R_*rr_*(1-.05*abs(math.sin(a*N/2))),z+2.52-.42*rr_**1.25-.03*abs(math.sin(a*N/2))*rr_) for a in np.linspace(0,2*pi,N*8+1)])
    P=np.array(P); tc=pbr('Parasol tkanina','rough_linen',tint='#e6e0d4',mono=True,translucent=.35,scale=2); rm.add(mb,'Parasol – stojak'); mb=rm.part('Parasol – czasza',(x,y,z+2.5),'parasol',nazwa='parasol'); mb.grid(P,tc,flip=True)
    for k in range(N): a=k*2*pi/N; mb.rod((x,y,z+2.49),(x+math.cos(a)*R_,y+math.sin(a)*R_,z+2.08),.007,g['al'],6)
    rm.done(mb)
def pergola(rm,x0,y0,x1,y1,z,h=2.55):
    g=house.G; m=g['al']; mb=MB(); w=.11
    for x in(x0,x1):
        for y in(y0+.05,y1): mb.box(x-w/2,y-w/2,z,x+w/2,y+w/2,z+h,m)
    for y in(y0+.05,y1): mb.box(x0-w/2,y-w/2,z+h-.16,x1+w/2,y+w/2,z+h+.02,m,grain=0)
    for x in(x0,x1): mb.box(x-w/2,y0,z+h-.16,x+w/2,y1+w/2,z+h+.02,m,grain=1)
    n=17
    gr=f'pergola{R.randint(0,10**8)}'; mb0=mb
    for k in range(n): y=y0+.16+k*(y1-y0-.2)/n; q=rm.part('Lamela pergoli',(x0+w/2,y,z+h-.05),'zawias',os=(1.,0.,0.),kat=100.,nazwa='lamele pergoli',czas=2.5,zespol=gr); q.box(x0+w/2,y-.075,z+h-.059,x1-w/2,y+.075,z+h-.041,m,grain=0); rm.done(q)
    q=rm.part('Sterownik pergoli',(x1-w/2-.001,y1,1.15),'sterownik',zespol=gr,nazwa='lamele pergoli'); q.box(x1-w/2-.014,y1-.03,1.10,x1-w/2,y1+.03,1.20,g['bialy']); rm.done(q)
    for y in np.linspace(y0+.5,y1-.5,3): mb.box(x0+w/2+.0,y-.004,z+h-.145,x1-w/2,y+.004,z+h-.14,g['led'],c=0)
    rm.add(mb,'Pergola')
def tbl(rm,cx,cy,z,S):
    g=house.G; mb=MB(); l,w=2.0,.95
    for k in range(7): a=cy-w/2+k*w/7; mb.box(cx-l/2,a+.004,z+.72,cx+l/2,a+w/7-.004,z+.75,g['lam'],c=.003,grain=0)
    for sx in(-1,1):
        for sy in(-1,1): mb.box(cx+sx*(l/2-.08)-.03,cy+sy*(w/2-.08)-.03,z,cx+sx*(l/2-.08)+.03,cy+sy*(w/2-.08)+.03,z+.72,g['al'])
    mb.box(cx-l/2+.05,cy-w/2+.05,z+.68,cx+l/2-.05,cy+w/2-.05,z+.72,g['al']); vase(mb,cx,cy,z+.75,.2,.09,g['cerm'],0); branches(mb,cx,cy,z+.9,9,.4,plain('Gałązki','#6b5a45',.8),leafmat('Eukaliptus',color='#7f9484',transl=.25))
    for sx in(-.5,.5):
        for sy in(-.27,.27): mb.lathe([(0,0),(.09,0),(.135,.016),(.132,.019),(.088,.005),(0,.005)],g['cer'],40,(cx+sx,cy+sy,z+.75))
    rm.add(mb,'Stół ogrodowy')
    for sx in(-.5,.5):
        for sy in(-1,1): chair(rm,'Krzesło ogrodowe',(cx+sx,cy+sy*.72,z),(0 if sy>0 else pi)+R.uniform(-.1,.1),dict(S,chair='#8c8a84',met='czarny'))
def grill(rm,loc,rot):
    g=house.G; r=rm.grp('Grill gazowy',loc,rot); mb=MB(); b=g['czarny']; i=g['inox']; mb.box(-.42,-.26,.08,.42,.26,.82,b,c=.01); mb.box(-.44,-.28,.82,.44,.28,.95,i,c=.008); n=12; mb0=mb; mb=r.part('Pokrywa grilla',(0,.28,.95),'zawias',os=(1.,0.,0.),kat=-82.,nazwa='grilla',czas=.7); P=np.array([[(x,-.28+.56*(1-math.cos(a))/2,.95+.26*math.sin(a)) for x in(-.44,.44)] for a in np.linspace(0,pi,n)]); mb.grid(P,i,flip=False); mb.grid(P*[.99,.97,1]+[0,0,-.012],b,flip=True)
    for sx in(-.44,.44): q=[(sx,-.28+.56*(1-math.cos(a))/2,.95+.26*math.sin(a)) for a in np.linspace(0,pi,n)]; mb.raw(q if sx<0 else q[::-1],range(n),[n],np.zeros((n,2)),i)
    mb.rod((-.34,-.33,1.02),(.34,-.33,1.02),.012,i,12); [mb.rod((s_*.33,-.28,1.02),(s_*.33,-.33,1.02),.008,i) for s_ in(-1,1)]; r.done(mb); mb=mb0
    for k in range(22): mb.rod((-.40+k*.038,-.24,.952),(-.40+k*.038,.24,.952),.004,b,6)
    pg=r.part('Ruszt grilla – żar',(0,0,.945),'pole',nazwa='palnik grilla'); pg.box(-.42,-.25,.930,.42,.25,.944,plain('Pole grzejne','#2a0a06',.25),c=.001); r.done(pg)
    for s in(-1,1): mb.box(s*.44,-.25,.90,s*.80,.25,.93,i,c=.006); mb.cyl(0,-.03,0,.06,.07,g['uszcz'],20,X=M4((s*.36,0,.07),(pi/2,0,0)))
    for k in range(4): mb.cyl(0,0,0,.03,.026,b,20,X=M4((-.27+k*.18,-.28,.885),(pi/2,0,0)))
    mb.rod((-.03,-.275,.35),(-.03,-.275,.65),.008,i); r.add(mb,'Grill gazowy')
def lounger(rm,loc,rot,S):
    g=house.G; r=rm.grp('Leżak',loc,rot); mb=MB(); m=g['lam']; w=.66
    for s in(-1,1): mb.box(s*w/2-.02,-.98,.24,s*w/2+.02,.98,.30,m,grain=1); [mb.box(s*w/2-.02,y-.03,0,s*w/2+.02,y+.03,.24,m) for y in(-.85,.55)]
    for k in range(14): y=-.94+k*.09; mb.box(-w/2+.02,y,.27,w/2-.02,y+.07,.29,m,grain=0)
    f=fab('len','#dcd6ca'); mb.rbox(0,-.33,.30,w-.02,1.28,.075,.03,f); X=M4((0,.31,.30),(math.radians(38),0,0)); mb.rbox(0,.36,.0,w-.02,.74,.075,.03,f,X=X); mb.rbox(0,.60,.075,w*.7,.20,.07,.03,fab('len',S['pill'][0]),X=X); apply_props(r.add(mb,'Leżak'),dict(typ='lez',h=.38,nazwa='połóż się')); r.soft('Towel',fab('frotte',S['pill'][0]),(0,-.70,-.62),(0,0,0),(.8,1.6,1),'Ręcznik') if False else None
def swing(rm,loc):
    g=house.G; x,y,z=loc; mb=MB(); m=g['lam']
    for sx in(-1,1):
        for sy in(-1,1): mb.tube([(x+sx*1.35,y+sy*.75,z),(x+sx*1.2,y,z+2.2)],.05,m,12)
        mb.rod((x+sx*1.29,y-.38,z+1.1),(x+sx*1.29,y+.38,z+1.1),.03,m)
    mb.rod((x-1.45,y,z+2.2),(x+1.45,y,z+2.2),.055,m,14); rp=plain('Lina','#c9b68f',.9)
    mb0=mb
    for dx,a in((-.55,.0),(.50,.0)):
        mb=rm.part('Siedzisko huśtawki',(x+dx,y,z+2.15),'hustawka',os=(1.,0.,0.),nazwa='pobujaj się',h=1.69)
        for s in(-1,1): mb.rod((x+dx+s*.20,y,z+2.15),(x+dx+s*.20,y+math.sin(a)*1.7,z+2.15-math.cos(a)*1.7),.008,rp,8)
        mb.box(x+dx-.25,y+math.sin(a)*1.7-.09,z+.43,x+dx+.25,y+math.sin(a)*1.7+.09,z+.46,plain('Siedzisko huśtawki','#c96f55' if dx<0 else '#5f8fa0',.5),c=.01); rm.done(mb)
    mb=mb0
    rm.add(mb,'Huśtawka')
def sandbox(rm,loc):
    g=house.G; x,y,z=loc; mb=MB(); m=g['lam']; w=.75
    for a in((x-w,y-w,x+w,y-w+.04),(x-w,y+w-.04,x+w,y+w),(x-w,y-w+.04,x-w+.04,y+w-.04),(x+w-.04,y-w+.04,x+w,y+w-.04)): mb.box(a[0],a[1],z,a[2],a[3],z+.26,m)
    for a in((x-w-.03,y-w-.03,x+w+.03,y-w+.15),(x-w-.03,y+w-.15,x+w+.03,y+w+.03)): mb.box(a[0],a[1],z+.26,a[2],a[3],z+.285,m,grain=0)
    u=np.linspace(-1,1,30); X_,Y_=np.meshgrid(u,u,indexing='ij'); Z=.17+.03*np.sin(X_*4+1)*np.cos(Y_*3)+.06*np.exp(-((X_-.3)**2+(Y_+.2)**2)*9)+np.random.default_rng(3).normal(0,.004,X_.shape); mb.grid(np.stack([x+X_*(w-.04),y+Y_*(w-.04),z+Z],-1),plain('Piasek','#d8c49a',1,bump=.8,bscale=250))
    for dx,dy,c in((-.35,.25,'#c96f55'),(.4,.35,'#5f8fa0')): mb.lathe([(0,.0),(.055,0),(.08,.13),(.085,.13),(.083,.135),(.075,.13),(.05,.01),(0,.01)],plain('Wiaderko '+c,c,.4),28,(x+dx,y+dy,z+.18))
    rm.add(mb,'Piaskownica')
def hottub(rm,loc):
    g=house.G; x,y,z=loc; mb=MB(); w=1.02; h=.88; rr_=.16
    n=34
    for sd in range(4):
        X=M4((x,y,z),(0,0,sd*pi/2)); 
        for k in range(n//2): a=-w+.06+k*(2*w-.12)/(n//2); mb.box(a,-w,0.02,a+(2*w-.12)/(n//2)-.012,-w+.025,h-.05,g['lam'],c=.003,grain=2,X=X)
        mb.box(-w,-w,0,-w+.06,-w+.06,h-.04,g['al'],X=X)
    ak=plain('Akryl jacuzzi','#e9ecec',.2,coat=.5); loft(mb,[(x,y,z+h-.07,w,w,8),(x,y,z+h-.01,w+.015,w+.015,8),(x,y,z+h,w-.01,w-.01,8),(x,y,z+h,w-.17,w-.17,6),(x,y,z+h-.03,w-.20,w-.20,6),(x,y,z+h-.40,w-.28,w-.28,5),(x,y,z+h-.42,w-.50,w-.50,5),(x,y,z+h-.75,w-.55,w-.55,4)],ak,80,cap0=False)
    mb.box(x-w+.03,y-w+.03,z,x+w-.03,y+w-.03,z+h-.08,g['czarny']) if False else None
    rm.add(mb,'Jacuzzi'); mb=part('x',(0,0,0),'jacuzzi'); p=sup(w-.205,w-.205,6,80); rr=np.random.default_rng(1); mb.raw(np.c_[p[:,0]+x,p[:,1]+y,np.full(80,z+h-.11)],np.arange(80),[80],p,plain('Woda jacuzzi','#4fa6b5',.03,trans=.75,ior=1.33,bump=.5,bscale=7)); mb.meta=('Jacuzzi – woda',(x,y,z+h-.11),dict(typ='jacuzzi',nazwa='bąbelki')); rm.done(mb); mb=MB(); mb.box(x-w-.52,y-.45,z,x-w-.02,y+.45,z+.22,g['deska'],grain=1); mb.box(x-w-.26,y-.45,z+.22,x-w-.02,y+.45,z+.44,g['deska'],grain=1); rm.add(mb,'Schodki jacuzzi')
def surround(C,Ct,clumps):
    """teren, tło, drzewa, żywopłoty w oddali"""
    g=house.G; mb=MB(); far=pbr('Łąka','grass_ground',tint='#56642f',mono=True,contrast=1.3,scale=1.6,vary=.35)
    def gp(x0,y0,x1,y1,n=30): mb.grid(np.stack(list(np.meshgrid(np.linspace(x0,x1,n),np.linspace(y0,y1,n),indexing='ij'))+[np.full((n,n),-.075)],-1),far)
    gp(-150,22.62,180,220); gp(-150,-150,180,SY-RW-.12); gp(-150,SY+.12,-.98,22.62); gp(27.0,SY+.12,180,22.62); mb.obj('Teren',C)
    mb=MB(); mb.raw([(-1.2,SY+.1,-.10),(27.2,SY+.1,-.10),(27.2,22.7,-.10),(-1.2,22.7,-.10)],range(4),[4],[(-1.2,SY),(27.2,SY),(27.2,22.7),(-1.2,22.7)],g['ziemia']); mb.obj('Grunt działki',C)
    lawnmesh('Trawnik pas',[(-14,SY+.15,-1.0,9),(27.0,SY+.15,32.9,14),(-16,SY-RW-3.2,40,SY-RW-.13)],C,clumps=clumps,dens=48,sc=(1.0,1.7))
    rr=random.Random(5)
    for x,y,k,s in((2.9,-17.3,'lipa',.95),(-4.6,-3.6,'lipa',.82),(-8.5,1.5,'lipa',1.0),(-7.0,9.0,'grab',1.1),(-3.6,13,'grab',.95),(29.3,-4.2,'klon_z',.9),(30.4,4,'grab',.85),(29.2,10,'klon',1.0),(-13,-5,'grab',1.1),(-12,6,'lipa',1.1)): o=place(Ct,k,x,y,s=s); 
    for i in range(46): x=-60+i*3.4+rr.uniform(-1.2,1.2); place(Ct,rr.choice(['lipa','grab','grab','lipa','klon']),x,rr.uniform(33,46),s=rr.uniform(.9,1.45))
    for i in range(26): place(Ct,rr.choice(['grab','klon','lipa','klon_z']),-22+i*2.7+rr.uniform(-.8,.8),rr.uniform(25.5,31) if not 18<-22+i*2.7<34 else rr.uniform(38,44),s=rr.uniform(.6,1.0))
    for i in range(34): place(Ct,rr.choice(['krzew','trawaoz','hort','krzew']),-14+i*1.45,23.6+rr.uniform(-.4,.9),s=rr.uniform(.8,1.3))
    for i in range(30): x=-50+i*4.6; place(Ct,rr.choice(['lipa','grab']),x,rr.uniform(-47,-40),s=rr.uniform(.9,1.4))
    for i in range(14): place(Ct,rr.choice(['lipa','grab','klon']),rr.uniform(-60,-16),rr.uniform(-4,28),s=rr.uniform(.9,1.3))
    for k,(x,y) in enumerate(((-3.0,-4.9),(-5.6,-6.5),(-6.5,-2.4),(-2.2,-7.8),(28.2,-7.3),(28.4,-1.6),(31.2,-2.7))): place(Ct,['krzew','hort','trawaoz','lawenda','hort2'][k%5],x,y,s=1.1)
