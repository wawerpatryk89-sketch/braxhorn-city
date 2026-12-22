# Próbka wnętrza domku 3 + torba BRAXHORN. Tylko Blender — gra bez zmian.
import bpy,bmesh,math,random,sys,time
import numpy as np
from mathutils import Vector,Matrix,noise
from PIL import Image,ImageDraw,ImageFont
tryb,spp,szer=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); widoki=sys.argv[4].split(',')
random.seed(11); np.random.seed(11)
bpy.ops.wm.open_mainfile(filepath='/home/claude/blend/oboz.blend' if tryb=='przed' else '/home/claude/blend/probka_domek.blend'); sc=bpy.context.scene
ob={o['unity_id']:o for o in bpy.data.objects if 'unity_id' in o}
kol=bpy.data.collections.new('PRÓBKA WNĘTRZE'); sc.collection.children.link(kol); licz=[0]
def dodaj(n,me): licz[0]+=1; o=bpy.data.objects.new(f'{n} {licz[0]:04d}',me); kol.objects.link(o); return o
def kan(v): v/=255; return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
def lin(h): h=h.lstrip('#'); return [kan(int(h[i:i+2],16)) for i in (0,2,4)]
def bsdf(a): return next(x for x in a.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
M={}
def mat(n,h='#808080',r=.7,m=0,e=None,moc=0,img=None,szum=0,skala=60,sheen=0):
    if n in M: return M[n]
    a=bpy.data.materials.new(n); a.use_nodes=True; b=bsdf(a); nt=a.node_tree; b.inputs['Base Color'].default_value=(*lin(h),1); b.inputs['Roughness'].default_value=r; b.inputs['Metallic'].default_value=m
    if e: b.inputs['Emission Color'].default_value=(*lin(e),1); b.inputs['Emission Strength'].default_value=moc
    if img: t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(img); nt.links.new(t.outputs[0],b.inputs['Base Color'])
    if szum:
        nz=nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=skala; nz.inputs['Detail'].default_value=5; tc=nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(tc.outputs['Object'],nz.inputs['Vector']); bu=nt.nodes.new('ShaderNodeBump'); bu.inputs['Strength'].default_value=szum; bu.inputs['Distance'].default_value=.004; nt.links.new(nz.outputs[0],bu.inputs['Height']); nt.links.new(bu.outputs[0],b.inputs['Normal'])
    if sheen: b.inputs['Sheen Weight'].default_value=sheen
    M[n]=a; return a
def drewno(n,mn,szor=0):
    # Wood049 z obozu z własną bejcą
    if n in M: return M[n]
    a=ob[2656].data.materials[0].copy(); a.name=n; b=bsdf(a); nt=a.node_tree; w=b.inputs['Base Color']; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1; mx.inputs[7].default_value=(*mn,1); nt.links.new(w.links[0].from_socket,mx.inputs[6]); nt.links.new(mx.outputs[2],w); M[n]=a; return a
def kon(bm,n,ma,gladko=False):
    me=bpy.data.meshes.new(n); bm.normal_update(); bm.to_mesh(me); bm.free()
    for x in (ma if isinstance(ma,(list,tuple)) else [ma]): me.materials.append(x)
    if gladko: me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
    return dodaj(n,me)
def deska(bm,c,r,obr=None,faz=.008,skala=.8):
    # deska z fazą; słoje zawsze wzdłuż najdłuższego boku, każda z innym wycinkiem tekstury
    uv=bm.loops.layers.uv.verify(); r=Vector(r); loc=Matrix.Diagonal((*r,1)); g=bmesh.ops.create_cube(bm,size=1,matrix=loc); vs=g['verts']
    wy=bmesh.ops.bevel(bm,geom=list({e for v in vs for e in v.link_edges}),offset=min(faz,min(r)*.3),segments=2,affect='EDGES',profile=.6)
    fs={f for v in vs if v.is_valid for f in v.link_faces}|set(wy['faces']); du,dv=random.random(),random.random(); os=sorted(range(3),key=lambda i:-r[i])
    m=Matrix.Translation(c)@(obr or Matrix())
    for f in fs:
        n=f.normal if f.normal.length>.1 else Vector((0,0,1)); f.normal_update(); n=f.normal; k=max(range(3),key=lambda i:abs(n[i])); osie=[i for i in os if i!=k]
        for l in f.loops: l[uv].uv=(l.vert.co[osie[0]]*skala+du,l.vert.co[osie[1]]*skala+dv)
    for v in {v for f in fs for v in f.verts}: v.co=m@v.co
def walec(bm,p,q,r,seg=14,r2=None):
    uv=bm.loops.layers.uv.verify(); p,q=Vector(p),Vector(q); d=q-p; g=bmesh.ops.create_cone(bm,cap_ends=True,segments=seg,radius1=r,radius2=r if r2 is None else r2,depth=d.length); du=random.random()
    fs={f for v in g['verts'] for f in v.link_faces}
    for f in fs:
        for l in f.loops: c=l.vert.co; l[uv].uv=(c.z*.8+du,math.atan2(c.y,c.x)*r*1.2) if len(f.verts)==4 else (c.x+du,c.y)
        f.smooth=len(f.verts)==4
    m=Matrix.Translation((p+q)/2)@d.to_track_quat('Z','Y').to_matrix().to_4x4()
    for v in g['verts']: v.co=m@v.co
def swiatlo(p,moc,barwa=(1,.63,.32),r=.06):
    barwa=(1,barwa[1]**.62,barwa[2]**.62)
    l=bpy.data.lights.new('ciepłe','POINT'); l.energy=moc*1.9; l.color=barwa; l.shadow_soft_size=r; o=bpy.data.objects.new('ciepłe',l); o.location=p; kol.objects.link(o)
def kulka(p,r,ma,sk=(1,1,1)):
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=18,v_segments=12,radius=r,matrix=Matrix.Translation(p)@Matrix.Diagonal((*sk,1))); return kon(bm,'kulka',ma,True)
T='/home/claude/blend/tex_'; F='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
def krata(plik,a,b,c):
    n=1024; im=np.zeros((n,n,3),np.float32); a,b,c=[np.array(Image.new('RGB',(1,1),x))[0,0].astype(np.float32) for x in (a,b,c)]
    k=n//4; pas=lambda v:((v%k)<k//2).astype(np.float32); y,x=np.mgrid[0:n,0:n]; t=(pas(x)+pas(y))/2; im=a*(1-t)[...,None]+b*t[...,None]
    for off in (k//4,k*3//4): 
        for v in (x,y): m=(np.abs((v%k)-off)<4)[...,None]; im=np.where(m,im*.45+c*.55,im)
    im*= (.86+.14*(((x+y)//3)%2))[...,None]; im+=np.random.normal(0,5,(n,n,1)); Image.fromarray(im.clip(0,255).astype('uint8')).save(plik)
def dywan(plik):
    W,H=1200,800; im=Image.new('RGB',(W,H),'#7A1F1C'); d=ImageDraw.Draw(im); czern,krem,ziel='#1B1917','#D9C7A0','#2F4A33'
    for i,(c,g) in enumerate(((czern,40),(krem,14),(ziel,34),(krem,10),(czern,20))):
        o=sum(x for _,x in ((czern,40),(krem,14),(ziel,34),(krem,10),(czern,20))[:i]); d.rectangle((o,o,W-1-o,H-1-o),outline=c,width=g)
    def romb(cx,cy,a,b,c): d.polygon([(cx-a,cy),(cx,cy-b),(cx+a,cy),(cx,cy+b)],fill=c)
    for cx in (330,600,870):
        for a,b,c in ((150,210,czern),(122,172,krem),(98,138,ziel),(62,88,'#7A1F1C'),(30,42,krem)): romb(cx,400,a,b,c)
    for cx in (195,465,735,1005):
        for cy in (215,585): romb(cx,cy,52,62,czern); romb(cx,cy,32,40,krem)
    a=np.asarray(im).astype(np.float32); y,x=np.mgrid[0:H,0:W]; a*=(.84+.16*((y//3+(x//6)%2)%2))[...,None]; a+=np.random.normal(0,7,(H,W,1)); Image.fromarray(a.clip(0,255).astype('uint8')).save(plik)
def nadruk():
    # napis z muralu właściciela „BRAXHORN TRAINING CAMP”: wycinek bez postaci, tło przycięte do czerni torby
    im=Image.open('/home/claude/blend/exp/tekstury/t0235.jpg').convert('RGB'); w,h=im.size; c=im.crop((int(w*.205),int(h*.485),int(w*.80),int(h*.795))); a=np.asarray(c).astype(np.float32); j=a.max(2); 
    t=np.clip((j-70)/70,0,1)[...,None]; tlo=np.array([20,21,22],np.float32); a=a*t+tlo*(1-t); Image.fromarray(a.astype('uint8')).resize((1024,300)).save(T+'nadruk.png')
if tryb=='po':
    krata(T+'krata_c.png','#8E1F1B','#161413','#C9A46A'); krata(T+'krata_z.png','#2E5134','#141513','#C9B27A'); dywan(T+'dywan.png'); nadruk()
    # 1. Wynoszę stare wyposażenie (łóżka IKEA, szafki, blaszane szafy, aneks kuchenny); mural z tyłu i grafika BRAXHORN zostają.
    usun=0
    for o in list(ob.values()):
        p=o['unity_sciezka']
        if '/Domek 3/' in p and any(k in p for k in ('IKEA IDANAS','ANEKS POLOWY','metal_cabinet','Szafka nocna','Blat szafki','/Front','/Uchwyt','Lampa stołowa','Belka lampy')): bpy.data.objects.remove(o); usun+=1
    print('wyniesione',usun,flush=True)
    sosna=drewno('sosna miodowa',(.95,.62,.36)); orzech=drewno('orzech',(.60,.38,.24)); ciemne=drewno('dąb wędzony',(.38,.27,.20)); szare=drewno('deska sufit',(.80,.55,.35)); podl=drewno('podłoga sosna',(.82,.58,.40))
    stal=mat('stal czarna mat','#17181A',.5,.8); mos=mat('mosiądz stary','#A9813F',.35,1); zar=mat('żarówka ciepła','#FFDCA8',.3,0,'#FFB765',30); emal=mat('emalia','#EDE7DA',.28); zemal=mat('emalia zielona','#24462F',.28); skora=mat('skóra','#6B3B20',.55,szum=.5,skala=90)
    len_=mat('len','#D8CDB8',.95,szum=.7,skala=220,sheen=.3); plotno=mat('materac','#C7BBA2',.95,szum=.5,skala=160); kC=mat('koc czerwony',r=.95,img=T+'krata_c.png',szum=.8,skala=260,sheen=.4); kZ=mat('koc zielony',r=.95,img=T+'krata_z.png',szum=.8,skala=260,sheen=.4)
    zf=.165
    # 2. podłoga z szerokich desek, sufit z desek pod blachą
    bm=bmesh.new(); y=-20.93
    while y<-15.08:
        x=-45.95-random.random()*1.5
        while x<-38.12: d=random.uniform(1.8,2.9); a,b=max(x,-45.95),min(x+d,-38.12); (b-a>.05) and deska(bm,Vector(((a+b)/2,y+.088,zf)),(b-a-.004,.172,.022),faz=.003); x+=d
        y+=.176
    kon(bm,'Podłoga z desek',podl); zf+=.012
    for zn in (-1,1):
        bm=bmesh.new(); A=Vector((0,zn*3.12,2.80)); B=Vector((0,0,3.86)); dl=(B-A).length; kat=math.atan2(B.z-A.z,-(B.y-A.y)*zn)*-zn; n=int(dl/.135)
        for i in range(n+1): c=A.lerp(B,(i+.5)/(n+1)); deska(bm,Vector((-42.02,-18+c.y,c.z)),(7.86,dl/(n+1)-.004,.02),Matrix.Rotation(kat,4,'X'),faz=.004)
        kon(bm,'Sufit z desek',szare)
    # 3. łóżka z bali: wezgłowie przy tylnej ścianie
    def lozko(yc,koc,koc2,zn):
        x0,x1=-40.42,-38.32
        bm=bmesh.new()
        for x,h in ((x1-.02,1.12),(x0+.02,.74)):
            for s in (-1,1): walec(bm,(x,yc+s*.5,zf),(x,yc+s*.5,h),.058,16); walec(bm,(x,yc+s*.5,h),(x,yc+s*.5,h+.022),.058,16,.035)
        for z in (.52,.68,.84,1.0): walec(bm,(x1-.02,yc-.5,z),(x1-.02,yc+.5,z),.05)
        for z in (.44,.6): walec(bm,(x0+.02,yc-.5,z),(x0+.02,yc+.5,z),.046)
        for s in (-1,1): walec(bm,(x0,yc+s*.5,.4),(x1,yc+s*.5,.4),.06,16)
        kon(bm,'Łóżko z bali',sosna)
        bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1,matrix=Matrix.Translation(((x0+x1)/2,yc,.5))@Matrix.Diagonal((1.94,.9,.17,1))); bmesh.ops.bevel(bm,geom=bm.edges[:],offset=.045,segments=4,affect='EDGES'); kon(bm,'Materac',plotno,True)
        # koc: siatka opadająca po bokach, lekkie fałdy
        def narzuta(xa,xb,gr,ma,opad,zz,seed):
            bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); nx,ny=54,64; sz=1.0+2*opad; V=[]
            for i in range(nx+1):
                w=[]
                for j in range(ny+1):
                    u=xa+(xb-xa)*i/nx; t=-sz/2+sz*j/ny; f=noise.noise(Vector((u*4.2,t*3.2,seed)))*.018+noise.noise(Vector((u*11,t*8,seed+4)))*.006; ab=abs(t)
                    if ab<.45: yy,z=t,zz+gr+f
                    else:
                        q=ab-.45; a=min(q/.09,1.57); yy=math.copysign(.45+.09*math.sin(a),t); z=zz+gr-.09*(1-math.cos(a))-max(0,q-.141)+f*.4; yy+=math.copysign(.014*math.sin(u*17+seed)+.012*math.sin(u*31),t)*min(1,q*5)
                    w.append(bm.verts.new((u,yc+yy,max(z,zf+.12))))
                V.append(w)
            for i in range(nx):
                for j in range(ny):
                    f=bm.faces.new((V[i][j],V[i+1][j],V[i+1][j+1],V[i][j+1])); f.smooth=True
                    for l,(a,b) in zip(f.loops,((i,j),(i+1,j),(i+1,j+1),(i,j+1))): l[uv].uv=((xb-xa)*a/nx*1.05,sz*b/ny*1.05)
            o=kon(bm,'Koc',ma,True); md=o.modifiers.new('gr','SOLIDIFY'); md.thickness=.014; return o
        narzuta(x0+.1,x1-.62,.012,koc,.24,.585,yc); 
        narzuta(x1-.76,x1-.55,.034,len_,.22,.585,yc+3)
        # poduszka
        for k,(dx,dz,rz) in enumerate(((.3,.665,.05),)):
            bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=40,v_segments=24,radius=1)
            for v in bm.verts:
                c=v.co.copy(); f=lambda t,p:math.copysign(abs(t)**p,t); v.co=Vector((f(c.x,.55)*.21,f(c.y,.5)*.34,c.z*.085*(1-.35*max(abs(c.x),abs(c.y))**4)+noise.noise(c*2.5+Vector((yc,0,0)))*.012))
            o=kon(bm,'Poduszka',len_,True); o.location=(x1-dx,yc,dz); o.rotation_euler=(0,-.16,rz*zn)
        # koc złożony w nogach
        bm=bmesh.new()
        for i in range(3): deska(bm,Vector((x0+.3,yc,.625+i*.034)),(.36,.74-.01*i,.032),faz=.012,skala=1.2)
        kon(bm,'Koc złożony',koc2,True)
    lozko(-20.33,kC,kZ,-1); lozko(-15.67,kZ,kC,1)
    # 4. pieńki z lampami naftowymi
    kora=ob[255].material_slots[0].material; prz=mat('przekrój','#A98153',.85,szum=.6,skala=40)
    def pien(x,y,r,h,z=None):
        z=zf if z is None else z; bm=bmesh.new(); walec(bm,(x,y,z),(x,y,z+h),r,26,r*.95); 
        for f in bm.faces: f.material_index=1 if len(f.verts)>4 else 0
        kon(bm,'Pień',[kora,prz])
    def lampa(x,y,z,moc=9):
        bm=bmesh.new(); walec(bm,(x,y,z),(x,y,z+.045),.062,20); walec(bm,(x,y,z+.045),(x,y,z+.07),.04,18); walec(bm,(x,y,z+.21),(x,y,z+.25),.052,20,.03); walec(bm,(x,y,z+.25),(x,y,z+.27),.022,12)
        for a in range(4): b=a*math.pi/2+.4; walec(bm,(x+.055*math.cos(b),y+.055*math.sin(b),z+.04),(x+.05*math.cos(b),y+.05*math.sin(b),z+.22),.0035,6)
        for i in range(10): a,b=[math.pi*(i+k)/10 for k in (0,1)]; walec(bm,(x,y+.075*math.cos(a),z+.2+.13*math.sin(a)),(x,y+.075*math.cos(b),z+.2+.13*math.sin(b)),.0035,6)
        kon(bm,'Lampa naftowa',stal); kulka(Vector((x,y,z+.125)),.024,mat('płomień','#FFD08A',.3,0,'#FF9F45',45),(1,1,1.6)); swiatlo((x,y,z+.14),moc,(1,.55,.24),.03)
    for y in (-19.42,-16.58): pien(-38.55,y,.2,.44); lampa(-38.52,y,zf+.44)
    # 5. komoda pod grafiką: puchar, książki, kubki
    bm=bmesh.new(); deska(bm,Vector((-38.36,-18,.82)),(.46,1.62,.04)); 
    for y in (-18.77,-17.23): deska(bm,Vector((-38.36,y,.49)),(.42,.04,.62))
    deska(bm,Vector((-38.36,-18,.235)),(.42,1.52,.035)); deska(bm,Vector((-38.16,-18,.5)),(.02,1.52,.6)); kon(bm,'Komoda',orzech)
    bm=bmesh.new()
    for y in (-18.5,-18,-17.5):
        for z in (.395,.67): deska(bm,Vector((-38.575,y,z)),(.024,.47,.245))
    kon(bm,'Szuflady',sosna)
    bm=bmesh.new()
    for y in (-18.5,-18,-17.5):
        for z in (.395,.67): walec(bm,(-38.6,y-.06,z),(-38.6,y+.06,z),.008,8)
    kon(bm,'Uchwyty',stal)
    for i,(h,g) in enumerate((('#6E1E1A',.045),('#23402B',.036),('#2B2B2E',.05),('#8A6A3A',.03))): bm=bmesh.new(); deska(bm,Vector((-38.36,-18.62+i*.052,.84+.105)),(.15,g,.21),faz=.004); kon(bm,'Książka',mat('okładka'+h,h,.7))
    def kubek(x,y,z,ma):
        bm=bmesh.new(); walec(bm,(x,y,z),(x,y,z+.085),.04,22); 
        for i in range(8): a,b=[-math.pi/2+math.pi*(i+k)/8 for k in (0,1)]; walec(bm,(x,y+.038+.03*math.cos(a),z+.045+.028*math.sin(a)),(x,y+.038+.03*math.cos(b),z+.045+.028*math.sin(b)),.005,6)
        kon(bm,'Kubek',ma)
    kubek(-38.42,-17.42,.842,emal); kubek(-38.34,-17.56,.842,zemal)
    # 6. kufry w nogach łóżek
    nap=bpy.data.fonts.load(F)
    def napis(t,p,rot,wys,ma,gr=.0015):
        c=bpy.data.curves.new('napis','FONT'); c.body=t; c.font=nap; c.size=wys; c.align_x='CENTER'; c.align_y='CENTER'; c.extrude=gr; c.materials.append(ma); o=bpy.data.objects.new('napis',c); o.location=p; o.rotation_euler=rot; kol.objects.link(o)
    biel=mat('biały szablon','#D9D2C0',.9)
    def kufer(yc):
        x=-40.86; bm=bmesh.new()
        for i in range(3): deska(bm,Vector((x,yc,zf+.09+i*.115)),(.46,.96,.11))
        deska(bm,Vector((x,yc,zf+.395)),(.49,.99,.06)); kon(bm,'Kufer',ciemne)
        bm=bmesh.new()
        for d in (-.32,.32): deska(bm,Vector((x,yc+d,zf+.2)),(.475,.05,.385),faz=.004); deska(bm,Vector((x,yc+d,zf+.397)),(.505,.05,.068),faz=.004)
        for sx in (-1,1):
            for sy in (-1,1): deska(bm,Vector((x+sx*.225,yc+sy*.475,zf+.06)),(.05,.05,.07),faz=.006); deska(bm,Vector((x+sx*.235,yc+sy*.485,zf+.395)),(.05,.05,.07),faz=.006)
        deska(bm,Vector((x-.245,yc,zf+.35)),(.02,.09,.1),faz=.005); kon(bm,'Okucia kufra',stal)
        napis('BRAXHORN',(x-.2325,yc,zf+.21),(math.pi/2,0,-math.pi/2),.105,biel)
    kufer(-20.33); kufer(-15.67)
    # 7. dywan
    bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); n=40; G=[[bm.verts.new((-43.35+2.75*i/n,-18.92+1.84*j/n,zf+.012+.004*noise.noise(Vector((i*.3,j*.3,2))))) for j in range(n+1)] for i in range(n+1)]
    for i in range(n):
        for j in range(n):
            f=bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1])); f.smooth=True
            for l,(a,b) in zip(f.loops,((i,j),(i+1,j),(i+1,j+1),(i,j+1))): l[uv].uv=(a/n,b/n)
    kon(bm,'Dywan',mat('dywan tkany',r=.97,img=T+'dywan.png',szum=1,skala=240,sheen=.2),True)
    bm=bmesh.new()
    for i in range(92):
        for x,s in ((-43.35,-1),(-40.6,1)): y=-18.9+i*.02; walec(bm,(x,y,zf+.012),(x+s*random.uniform(.05,.075),y+random.uniform(-.01,.01),zf+.006),.0035,5)
    kon(bm,'Frędzle',len_)
    # 8. stół z pieńkami pod prawym oknem
    bm=bmesh.new()
    for i in range(4): deska(bm,Vector((-42.55,-20.83+i*.155+.02,.86)),(1.5,.15,.045))
    for x in (-43.15,-41.95):
        for s in (-1,1): deska(bm,Vector((x,-20.58+s*.02,.5)),(.07,.07,.78),Matrix.Rotation(s*.5,4,'X'))
        deska(bm,Vector((x,-20.58,.8)),(.07,.56,.06))
    deska(bm,Vector((-42.55,-20.58,.46)),(1.2,.06,.06)); kon(bm,'Stół',orzech)
    pien(-42.95,-19.88,.18,.45); pien(-42.1,-19.82,.18,.45); lampa(-42.0,-20.62,.883,7); kubek(-42.75,-20.45,.883,zemal)
    bm=bmesh.new(); deska(bm,Vector((-42.4,-20.5,.8845)),(.42,.3,.002),Matrix.Rotation(.15,4,'Z'),faz=.0005); kon(bm,'Plan treningu',mat('papier','#E3D6B4',.9))
    for i,h in enumerate(('#B3261E','#E9E2D2')): 
        bm=bmesh.new(); walec(bm,(-42.62+i*.09,-20.72,.883),(-42.62+i*.09,-20.72,.935),.034,20); kon(bm,'Bandaż na dłonie',mat('bandaż'+h,h,.95,szum=.6,skala=300))
    # 9. ława z butami i torbą pod lewym oknem
    bm=bmesh.new(); deska(bm,Vector((-42.5,-15.33,.6)),(1.7,.4,.05)); 
    for x in (-43.2,-41.8): deska(bm,Vector((x,-15.33,.38)),(.06,.36,.4))
    deska(bm,Vector((-42.5,-15.33,.3)),(1.4,.05,.09)); kon(bm,'Ława',sosna)
    # 10. wieszak z rękawicami nad łóżkami
    czerw=mat('skóra czerwona','#A3171B',.36,szum=.25,skala=70); czarna=mat('skóra czarna','#1A1A1C',.38,szum=.25,skala=70); biala=mat('mankiet','#DAD4C8',.6)
    def rekawica(p,kat,ma,zn):
        bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=30,v_segments=20,radius=1)
        for v in bm.verts: c=v.co.copy(); v.co=Vector((c.x*.075*(1+.12*c.z),c.y*.085,-.02+c.z*.115)); v.co.x+=.012*math.cos(c.z*2)
        R=Matrix.Translation(p)@Matrix.Rotation(kat,4,'Z'); 
        for v in bm.verts: v.co=R@Matrix.Translation((0,0,-.2))@v.co
        kon(bm,'Rękawica',ma,True); bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=18,v_segments=12,radius=1,matrix=R@Matrix.Translation((.045,zn*.07,-.17))@Matrix.Rotation(zn*.35,4,'X')@Matrix.Diagonal((.034,.036,.072,1))); kon(bm,'Kciuk',ma,True)
        bm=bmesh.new(); walec(bm,R@Vector((0,0,-.115)),R@Vector((0,0,-.015)),.052,22,.058); kon(bm,'Mankiet',biala)
        bm=bmesh.new(); walec(bm,R@Vector((0,0,-.02)),R@Vector((0,-zn*.05,.05)),.004,6); kon(bm,'Sznurówka',biala)
    for s,ma in ((-1,czerw),(1,czarna)):
        y=-18+s*2.9; bm=bmesh.new(); deska(bm,Vector((-39.7,y,1.78)),(1.3,.03,.12)); kon(bm,'Listwa wieszaka',ciemne); bm=bmesh.new()
        for i in range(5): walec(bm,(-40.2+i*.25,y,1.78),(-40.2+i*.25,y-s*.1,1.81),.012,10)
        kon(bm,'Kołki',sosna)
        for i,zn in ((1,-1),(1,1)): rekawica(Vector((-39.95+zn*.085,y-s*.11,1.76)),-s*math.pi/2,ma,zn)
        bm=bmesh.new()
        for k in range(3):
            pr=None
            for i in range(25): a=i/24*2*math.pi; q=Vector((-39.45+(.05+.01*k)*math.sin(a),y-s*(.05+.008*k),1.62+(.19+.015*k)*math.cos(a))); pr and walec(bm,pr,q,.005,6); pr=q
        kon(bm,'Skakanka',skora)
    # 11. koza w rogu przy wejściu, drewno obok
    X,Y=-44.55,-15.72; zel=mat('żeliwo','#1C1C1D',.62,.6,szum=.35,skala=120); bm=bmesh.new(); deska(bm,Vector((X,Y,zf+.03)),(1.0,1.0,.06),faz=.015); kon(bm,'Płyta kamienna',mat('łupek','#4B4C4C',.9,szum=.8,skala=18))
    bm=bmesh.new(); walec(bm,(X,Y,zf+.24),(X,Y,zf+.86),.25,30); walec(bm,(X,Y,zf+.86),(X,Y,zf+.9),.29,30); walec(bm,(X,Y,zf+.2),(X,Y,zf+.25),.28,30); walec(bm,(X,Y,zf+.9),(X,Y,3.55),.07,20); walec(bm,(X,Y,2.2),(X,Y,2.24),.085,20)
    for i in range(3): a=i*2.094+.5; walec(bm,(X+.2*math.cos(a),Y+.2*math.sin(a),zf+.22),(X+.26*math.cos(a),Y+.26*math.sin(a),zf+.06),.025,10)
    kon(bm,'Koza',zel); d=Vector((.62,-.78,0)).normalized(); R=Matrix.Rotation(math.atan2(d.y,d.x),4,'Z'); c=Vector((X,Y,zf+.55))+d*.245
    bm=bmesh.new(); deska(bm,c,(.03,.3,.3),R,faz=.01); kon(bm,'Drzwiczki',zel); bm=bmesh.new(); deska(bm,c+d*.012,(.016,.19,.17),R,faz=.004); kon(bm,'Szybka pieca',mat('żar','#FF8A30',.4,0,'#FF6A1A',9)); swiatlo(c+d*.16,12,(1,.42,.14),.08)
    for w in range(4):
        for i in range(5-w%2): bm=bmesh.new(); yy=-15.25; xx=-45.55+i*.14+(w%2)*.07; walec(bm,(xx,yy-.22,zf+.07+w*.12),(xx,yy+.14,zf+.07+w*.12),random.uniform(.052,.066),14); [setattr(f,'material_index',1 if len(f.verts)>4 else 0) for f in bm.faces]; kon(bm,'Polano',[kora,prz])
    # 12. drewniana szafa otwarta z ręcznikami i kaskiem przy drugiej ścianie
    bm=bmesh.new(); X=-44.75; Yb=-20.68
    for x in (X-.55,X,X+.55): deska(bm,Vector((x,Yb,1.12)),(.035,.48,1.9))
    for z in (.2,2.07): deska(bm,Vector((X,Yb,z)),(1.2,.52,.04))
    for z in (.62,1.02,1.42): deska(bm,Vector((X+.275,Yb,z)),(.52,.46,.028))
    deska(bm,Vector((X,Yb-.225,1.12)),(1.1,.02,1.86)); walec(bm,(X-.54,Yb,1.86),(X-.02,Yb,1.86),.014,10); kon(bm,'Szafa',orzech)
    for i,(z,h) in enumerate(((.64,'#2E5134'),(.715,'#D8CDB8'),(1.04,'#8E1F1B'),(1.115,'#D8CDB8'),(1.44,'#2B2B2E'))): bm=bmesh.new(); deska(bm,Vector((X+.27,Yb+.02,z+.035)),(.4,.34,.068),faz=.028); kon(bm,'Ręcznik złożony',mat('frotte'+h,h,.97,szum=1,skala=260,sheen=.4),True)
    # 13. żyrandol z koła i girlanda
    X,Y,Z=-41.9,-18,2.44; bm=bmesh.new(); pr=None
    for i in range(33): a=i/32*2*math.pi; q=Vector((X+.52*math.cos(a),Y+.52*math.sin(a),Z)); pr and walec(bm,pr,q,.032,10); pr=q
    for i in range(4): a=i*math.pi/4; walec(bm,(X-.5*math.cos(a),Y-.5*math.sin(a),Z),(X+.5*math.cos(a),Y+.5*math.sin(a),Z),.018,10)
    walec(bm,(X,Y,Z-.05),(X,Y,Z+.06),.07,18); kon(bm,'Koło',ciemne); bm=bmesh.new(); walec(bm,(X,Y,Z),(X,Y,3.8),.007,8)
    for i in range(6): a=i*math.pi/3+.26; p=Vector((X+.52*math.cos(a),Y+.52*math.sin(a),Z)); walec(bm,p+Vector((0,0,.02)),p+Vector((0,0,.1)),.02,12); kulka(p+Vector((0,0,.135)),.03,zar,(1,1,1.25)); swiatlo(p+Vector((0,0,.2)),6.5,(1,.66,.36),.04)
    kon(bm,'Oprawki',stal)
    bm=bmesh.new()
    for x0,x1,s in ((-45.6,-38.3,-1),(-45.6,-38.3,1)):
        pr=None
        for i in range(61): t=i/60; k=(t*5)%1; q=Vector((x0+(x1-x0)*t,-18+s*2.86,2.62-.17*4*k*(1-k))); pr and walec(bm,pr,q,.0035,5); pr=q; (i%4==2) and kulka(q-Vector((0,0,.035)),.017,mat('girlanda','#FFE0B0',.3,0,'#FFB04A',16))
    kon(bm,'Kabel girlandy',stal)
    # 14. zasłonki
    for s,ma in ((-1,kC),(1,kZ)):
        y=-18+s*2.86
        for x0 in (-43.2,-41.2):
            bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); nx=40; G=[[bm.verts.new((x0+.4*i/nx,y-s*.025*math.sin(i/nx*2*math.pi*4.5)*(1.1-.3*j),2.13-j*1.12)) for j in (0,.33,.66,1)] for i in range(nx+1)]
            for i in range(nx):
                for j in range(3): f=bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1])); f.smooth=True; [l.__getitem__(uv).__setattr__('uv',(a/nx*.8,b*.38)) for l,(a,b) in zip(f.loops,((i,j),(i+1,j),(i+1,j+1),(i,j+1)))]
            kon(bm,'Zasłona',ma,True)
        bm=bmesh.new(); walec(bm,(-43.35,y,2.15),(-40.65,y,2.15),.014,10); kon(bm,'Karnisz',stal)
    # 15. TORBA BRAXHORN
    tk=mat('kordura czarna','#17181A',.78,szum=.9,skala=420); tk2=mat('kordura grafit','#2B2D30',.8,szum=.9,skala=420); zie=mat('lamówka zielona','#35B24A',.55); tas=mat('taśma','#0E0F10',.7,szum=.8,skala=300); suw=mat('suwak','#8E9196',.3,1); druk=mat('nadruk BRAXHORN',r=.62,img=T+'nadruk.png')
    def torba(poz,rz,pasek=True):
        L,A,H=.35,.16,.165; R=Matrix.Translation(poz)@Matrix.Rotation(rz,4,'Z')
        def pkt(t,a,od=0):
            # t −1..1 wzdłuż, a kąt: 0 przód, 90° góra; przekrój zaokrąglony, płaskie dno, lekkie wybrzuszenia tkaniny
            k=1-.10*abs(t)**6; c,s=math.cos(a),math.sin(a); p=.72; y=math.copysign(abs(c)**p,c)*(A+od)*k; z=math.copysign(abs(s)**p,s)*(H+od)*k
            f=noise.noise(Vector((t*2.6,c*1.6,s*1.6+7)))*.010; z=max(z*(1.0 if s>0 else .92)+f*(s>0)-.006*(1-abs(t))*(s>.8),-H*.92); return Vector((t*(L+od*.6),-y-math.copysign(f,y)*.6,z+H*.92))
        bm=bmesh.new(); nt_,na=44,56; G=[[bm.verts.new(R@pkt(-1+2*i/nt_,2*math.pi*j/na)) for j in range(na)] for i in range(nt_+1)]
        for i in range(nt_):
            for j in range(na): f=bm.faces.new((G[i][j],G[i+1][j],G[i+1][(j+1)%na],G[i][(j+1)%na])); f.smooth=True
        for i,s in ((0,-1),(nt_,1)):
            pop=G[i]
            for q,wy in ((.8,.018),(.5,.028),(.2,.032)):
                sr=R@Vector((s*(L+wy),0,H*.92)); ce=sum((v.co for v in G[i]),Vector())/na; n=[bm.verts.new(ce.lerp(v.co,q)+(R.to_3x3()@Vector((s*wy,0,0)))) for v in G[i]]
                for j in range(na): f=bm.faces.new((pop[j],pop[(j+1)%na],n[(j+1)%na],n[j])); f.smooth=True
                pop=n
            bm.faces.new(pop)
        bmesh.ops.recalc_face_normals(bm,faces=bm.faces[:]); kon(bm,'Torba BRAXHORN',tk)
        def pas(t0,t1,a0,a1,od,ma,n1=10,n2=24,uvm=False,naz='Panel',gr=.003):
            bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); G=[[bm.verts.new(R@pkt(t0+(t1-t0)*i/n1,a0+(a1-a0)*j/n2,od)) for j in range(n2+1)] for i in range(n1+1)]
            for i in range(n1):
                for j in range(n2):
                    f=bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1])); f.smooth=True
                    for l,(a,b) in zip(f.loops,((i,j),(i+1,j),(i+1,j+1),(i,j+1))): l[uv].uv=(a/n1,b/n2)
            o=kon(bm,naz,ma,True); 
            if gr: md=o.modifiers.new('g','SOLIDIFY'); md.thickness=gr; md.offset=1
            return o
        for s in (-1,1): pas(s*.985,s*.93,0,2*math.pi,.004,zie,2,56,naz='Lamówka'); pas(s*.70,s*.61,-2.3,math.pi+2.3-.0,.0045,tas,3,64,naz='Taśma nośna')
        for od,a in ((0,0),(math.pi,1)): pas(-.56,.56,od-.62,od+.66,.0055,druk,26,16,naz='Nadruk BRAXHORN') if od==0 else None
        # tył: ten sam nadruk czytelny z drugiej strony
        bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); G=[[bm.verts.new(R@pkt(.56-1.12*i/26,math.pi+.62-1.28*j/16,.0055)) for j in range(17)] for i in range(27)]
        for i in range(26):
            for j in range(16):
                f=bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1])); f.smooth=True
                for l,(a,b) in zip(f.loops,((i,j),(i+1,j),(i+1,j+1),(i,j+1))): l[uv].uv=(a/26,b/16)
        kon(bm,'Nadruk tył',druk,True)
        pas(-.9,.9,math.pi/2-.10,math.pi/2+.10,.005,tk2,30,4,naz='Plisa suwaka'); pas(-.88,.88,math.pi/2-.022,math.pi/2+.022,.009,suw,30,2,naz='Suwak')
        # uchwyty
        for zn in (1,-1):
            a=math.pi/2-zn*.62; p0,p1=[pkt(t,a,.006) for t in (-.655,.655)]; bm=bmesh.new(); pr=None
            for i in range(31):
                t=i/30; q=p0.lerp(p1,t); lu=math.sin(math.pi*t)**.55; q+=Vector((0,-zn*.028*lu*0,.0))+Vector((0,zn*(-.0)+(0 if True else 0),.135*lu)); q.y=q.y*(1-.78*lu)
                if pr is not None:
                    d=(q-pr); m=Matrix.Translation((q+pr)/2)@d.to_track_quat('X','Z').to_matrix().to_4x4(); g=bmesh.ops.create_cube(bm,size=1,matrix=R@m@Matrix.Diagonal((d.length*1.15,.028 if .3<t<.7 else .03,.006 if not .34<t<.66 else .02,1)))
                pr=q
            kon(bm,'Uchwyt',tas,True)
        # karabińczyki i pasek na ramię leżący z boku
        bm=bmesh.new()
        for s in (-1,1):
            pr=None
            for i in range(13): a=i/12*2*math.pi; q=R@Vector((s*(L+.012),.018*math.cos(a),H*1.62+.018*math.sin(a))); pr is not None and walec(bm,pr,q,.0035,6); pr=q
        kon(bm,'D-ring',suw)
        if pasek:
            bm=bmesh.new(); pr=None
            for i in range(41):
                t=i/40; x=-L-.01+(2*L+.02)*t; q=Vector((x,-A-.02-.16*math.sin(math.pi*t)**.8+.02*math.sin(t*9),max(.006,(H*1.6)*(abs(2*t-1)**9))))
                if pr is not None: d=q-pr; bmesh.ops.create_cube(bm,size=1,matrix=R@Matrix.Translation((q+pr)/2)@d.to_track_quat('X','Z').to_matrix().to_4x4()@Matrix.Diagonal((d.length*1.2,.034,.004,1)))
                pr=q
            kon(bm,'Pasek na ramię',tas)
    torba(Vector((-41.75,-19.25,zf+.012)),math.radians(-78)); torba(Vector((-42.55,-15.36,.627)),math.radians(180),False)
    if 'torba' in widoki: torba(Vector((-44.6,-18.05,zf+.012)),math.radians(-90+22))
    # 16. światło: ciepłe wieczorne, miękkie doświetlenie od otwartych drzwi
    sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; sc.view_settings.exposure=1.45
    for x,moc in ((-43.9,60),(-40.0,45)):
        l=bpy.data.lights.new('dopełnienie','AREA'); l.energy=moc; l.color=(1,.86,.70); l.size=2.2; o=bpy.data.objects.new('dopełnienie',l); o.location=(x,-18,2.6); kol.objects.link(o)
    # bale w środku jaśniejsze niż z zewnątrz: ta sama tekstura, mniej bejcy
    for sl in ob[1046].material_slots:
        for n in sl.material.node_tree.nodes:
            if n.type=='MIX' and n.blend_type=='MULTIPLY': n.inputs[7].default_value=(.95,.66,.44,1)
    for i in (3136,2285): ob[i].hide_render=True
    if tryb=='po' and len(sys.argv)>5: bpy.ops.wm.save_as_mainfile(filepath=sys.argv[5],compress=True)
else:
    for i in (3136,2285): ob[i].hide_render=True
    l=bpy.data.lights.new('lampa z gry','POINT'); l.energy=95; l.color=(1,.78,.55); l.shadow_soft_size=.12; o=bpy.data.objects.new('lampa z gry',l); o.location=(-40.58,-18,2.19); sc.collection.objects.link(o); sc.view_settings.exposure=.4
KAM={'wejscie':((-45.7,-18.15,1.62),(-39.0,-17.95,.98),62),'od lozka':((-38.75,-17.75,1.72),(-44.6,-18.55,.72),66),'torba':((-45.6,-18.75,.95),(-44.55,-18.03,.36),38)}
c=bpy.data.cameras.new('k'); o=bpy.data.objects.new('k',c); sc.collection.objects.link(o); sc.camera=o; c.sensor_fit='VERTICAL'; c.clip_start=.03; c.clip_end=2500
r=sc.render; r.engine='CYCLES'; cy=sc.cycles; cy.samples=spp; cy.use_denoising=True; cy.max_bounces=7; cy.diffuse_bounces=4; cy.transparent_max_bounces=10; r.use_persistent_data=True; r.resolution_x=szer; r.resolution_y=round(szer*.58); r.image_settings.file_format='JPEG'; r.image_settings.quality=93
for w in widoki:
    p,q,k=KAM[w]; p,q=Vector(p),Vector(q); c.angle=math.radians(k); o.location=p; o.rotation_euler=(q-p).to_track_quat('-Z','Y').to_euler(); r.filepath=f'/home/claude/blend/v/wn_{tryb}_{w}.jpg'; t=time.time(); bpy.ops.render.render(write_still=True); print('WNETRZE',tryb,w,round(time.time()-t,1),'s',flush=True)
