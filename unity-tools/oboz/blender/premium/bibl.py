"""Wspólne klocki do przebudowy obozu w Blenderze: materiały, deski, walce, kamienie, trawa, światła, kamera."""
import bpy,bmesh,math,random,time
import numpy as np
from mathutils import Vector,Matrix,noise
from mathutils.bvhtree import BVHTree
BAZA='/home/claude/blend/'; T=BAZA+'tex_'; F='/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'
M={}; ob={}; kol=None; licz=[0]; bvh=None; gr=None
def otworz(plik,nazwa,ziarno=5):
    global kol,gr,bvh
    random.seed(ziarno); np.random.seed(ziarno); bpy.ops.wm.open_mainfile(filepath=plik)
    ob.clear(); ob.update({o['unity_id']:o for o in bpy.data.objects if 'unity_id' in o})
    kol=bpy.data.collections.new(nazwa); bpy.context.scene.collection.children.link(kol)
    gr=next(o for o in bpy.data.objects if 'Podłoże — trawnik' in o.get('unity_sciezka','')); bvh=BVHTree.FromPolygons([gr.matrix_world@v.co for v in gr.data.vertices],[tuple(p.vertices) for p in gr.data.polygons])
    return bpy.context.scene
def ziemia(x,y): h=bvh.ray_cast(Vector((x,y,20)),Vector((0,0,-1)))[0]; return h.z if h else 0
def usun(warunek):
    n=0
    for o in list(ob.values()):
        if warunek(o['unity_sciezka']): ob.pop(o['unity_id']); bpy.data.objects.remove(o); n+=1
    return n
def dodaj(n,me): licz[0]+=1; o=bpy.data.objects.new(f'{n} {licz[0]:05d}',me); kol.objects.link(o); return o
def kan(v): v/=255; return v/12.92 if v<=.04045 else ((v+.055)/1.055)**2.4
def lin(h): h=h.lstrip('#'); return [kan(int(h[i:i+2],16)) for i in (0,2,4)]
def bsdf(a): return next(x for x in a.node_tree.nodes if x.type=='BSDF_PRINCIPLED')
def mat(n,h='#808080',r=.7,m=0,e=None,moc=0,img=None,szum=0,skala=60,sheen=0,plamy=0,plskala=3,glebia=.004):
    """plamy: 0–1 zmienność koloru (kamień, beton, metal); szum: siła wypukłości."""
    if n in M: return M[n]
    a=bpy.data.materials.new(n); a.use_nodes=True; b=bsdf(a); nt=a.node_tree; c=lin(h); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=r; b.inputs['Metallic'].default_value=m
    if e: b.inputs['Emission Color'].default_value=(*lin(e),1); b.inputs['Emission Strength'].default_value=moc
    tc=nt.nodes.new('ShaderNodeTexCoord') if szum or plamy else None
    if img: t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(img,check_existing=True); nt.links.new(t.outputs[0],b.inputs['Base Color'])
    if plamy and not img:
        nz=nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=plskala; nz.inputs['Detail'].default_value=9; nz.inputs['Roughness'].default_value=.68; nt.links.new(tc.outputs['Object'],nz.inputs['Vector']); cr=nt.nodes.new('ShaderNodeValToRGB'); cr.color_ramp.elements[0].position=.3; cr.color_ramp.elements[1].position=.72; cr.color_ramp.elements[0].color=(*[x*(1-.75*plamy) for x in c],1); cr.color_ramp.elements[1].color=(*[min(1,x*(1+.8*plamy)) for x in c],1); nt.links.new(nz.outputs[0],cr.inputs[0]); nt.links.new(cr.outputs[0],b.inputs['Base Color'])
    if szum:
        nz=nt.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=skala; nz.inputs['Detail'].default_value=6; nt.links.new(tc.outputs['Object'],nz.inputs['Vector']); bu=nt.nodes.new('ShaderNodeBump'); bu.inputs['Strength'].default_value=szum; bu.inputs['Distance'].default_value=glebia; nt.links.new(nz.outputs[0],bu.inputs['Height']); nt.links.new(bu.outputs[0],b.inputs['Normal'])
    if sheen: b.inputs['Sheen Weight'].default_value=sheen
    M[n]=a; return a
def z_obozu(nazwa,n,mn):
    """Kopia materiału z obozu (Wood049, floor, bark…) z własną bejcą."""
    if n in M: return M[n]
    zr=bpy.data.materials[nazwa]; a=zr.copy(); a.name=n; b=bsdf(a); nt=a.node_tree; w=b.inputs['Base Color']; mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1; mx.inputs[7].default_value=(*mn,1)
    if w.is_linked: nt.links.new(w.links[0].from_socket,mx.inputs[6])
    else: mx.inputs[6].default_value=w.default_value
    nt.links.new(mx.outputs[2],w); M[n]=a; return a
drewno=lambda n,mn: z_obozu('Obóz / wood',n,mn)
def kon(bm,n,ma,gladko=False):
    me=bpy.data.meshes.new(n); bm.normal_update(); bm.to_mesh(me); bm.free()
    for x in (ma if isinstance(ma,(list,tuple)) else [ma]): me.materials.append(x)
    if gladko: me.polygons.foreach_set('use_smooth',[True]*len(me.polygons))
    return dodaj(n,me)
def deska(bm,c,r,obr=None,faz=.008,skala=.8,mi=0,seg=2):
    uv=bm.loops.layers.uv.verify(); r=Vector(r); g=bmesh.ops.create_cube(bm,size=1,matrix=Matrix.Diagonal((*r,1))); vs=g['verts']
    wy=bmesh.ops.bevel(bm,geom=list({e for v in vs for e in v.link_edges}),offset=min(faz,min(r)*.3),segments=seg,affect='EDGES',profile=.6)
    fs={f for v in vs if v.is_valid for f in v.link_faces}|set(wy['faces']); du,dv=random.random(),random.random(); os=sorted(range(3),key=lambda i:-r[i]); m=Matrix.Translation(c)@(obr or Matrix())
    for f in fs:
        f.normal_update(); n=f.normal; k=max(range(3),key=lambda i:abs(n[i])); osie=[i for i in os if i!=k]; f.material_index=mi
        for l in f.loops: l[uv].uv=(l.vert.co[osie[0]]*skala+du,l.vert.co[osie[1]]*skala+dv)
    vs={v for f in fs for v in f.verts}
    for v in vs: v.co=m@v.co
    return vs
def ciosana(bm,c,r,obr=None,faz=.02,nier=.008):
    """Blok kamienny z obitymi krawędziami i nierównym licem."""
    vs=deska(bm,c,r,obr,faz,1); s=random.uniform(0,99)
    for v in vs: v.co+=noise.noise_vector(v.co*5+Vector((s,0,0)))*nier
def walec(bm,p,q,r,seg=14,r2=None,mi=0):
    uv=bm.loops.layers.uv.verify(); p,q=Vector(p),Vector(q); d=q-p; g=bmesh.ops.create_cone(bm,cap_ends=True,segments=seg,radius1=r,radius2=r if r2 is None else r2,depth=d.length); du=random.random(); fs={f for v in g['verts'] for f in v.link_faces}
    for f in fs:
        f.material_index=mi
        for l in f.loops: c=l.vert.co; l[uv].uv=(c.z*.8+du,math.atan2(c.y,c.x)*r*1.2) if len(f.verts)==4 else (c.x+du,c.y)
        f.smooth=len(f.verts)==4
    m=Matrix.Translation((p+q)/2)@d.to_track_quat('Z','Y').to_matrix().to_4x4()
    for v in g['verts']: v.co=m@v.co
def rura(bm,pkt,r,seg=8,zamk=False,mi=0):
    """Gładka rura/pręt przez listę punktów."""
    uv=bm.loops.layers.uv.verify(); P=[Vector(p) for p in pkt]; n=len(P); pop=None; pier=None; ref=None
    for i,p in enumerate(P):
        a=P[(i-1)%n] if (i or zamk) else p; b=P[(i+1)%n] if (i<n-1 or zamk) else p; d=(b-a).normalized()
        if ref is None: ref=d.orthogonal().normalized()
        ref=(ref-d*ref.dot(d)).normalized(); w=d.cross(ref); k=[bm.verts.new(p+(ref*math.cos(2*math.pi*j/seg)+w*math.sin(2*math.pi*j/seg))*r) for j in range(seg)]
        if pop:
            for j in range(seg): f=bm.faces.new((pop[j],pop[(j+1)%seg],k[(j+1)%seg],k[j])); f.smooth=True; f.material_index=mi
        else: pier=k
        pop=k
    if zamk:
        o=min(range(seg),key=lambda s:(pop[0].co-pier[s].co).length)
        for j in range(seg): f=bm.faces.new((pop[j],pop[(j+1)%seg],pier[(j+1+o)%seg],pier[(j+o)%seg])); f.smooth=True; f.material_index=mi
    else: bm.faces.new(pier[::-1]).material_index=mi; bm.faces.new(pop).material_index=mi
def okrag(c,r,n=32,os=(Vector((1,0,0)),Vector((0,1,0))),a0=0,a1=2*math.pi): return [Vector(c)+os[0]*r*math.cos(a0+(a1-a0)*i/n)+os[1]*r*math.sin(a0+(a1-a0)*i/n) for i in range(n+(0 if abs(a1-a0-2*math.pi)<1e-6 else 1))]
def kulka(p,r,ma,sk=(1,1,1),seg=18):
    bm=bmesh.new(); bmesh.ops.create_uvsphere(bm,u_segments=seg,v_segments=max(6,seg*2//3),radius=r,matrix=Matrix.Translation(p)@Matrix.Diagonal((*sk,1))); return kon(bm,'kulka',ma,True)
def swiatlo(p,moc,barwa=(1,.72,.45),r=.06):
    l=bpy.data.lights.new('światło premium','POINT'); l.energy=moc; l.color=barwa; l.shadow_soft_size=r; o=bpy.data.objects.new('światło premium',l); o.location=p; kol.objects.link(o); return o
def plomien(p,h,moc=60):
    """Ogień: kilka warstw języków z emisją + światło."""
    for i,(c,s,k) in enumerate((('#FF7C00',.16,1.0),('#FFAE00',.42,.74),('#FFDD60',1.1,.42))):
        bm=bmesh.new()
        for j in range(7):
            a=j*2.4+i; ro=.16*h*k*(j>0); g=bmesh.ops.create_uvsphere(bm,u_segments=12,v_segments=12,radius=1); hh=h*k*random.uniform(.55,1.0)*(1.15 if j==0 else .8); q=Vector((ro*math.cos(a),ro*math.sin(a),0))
            for v in g['verts']: z=(v.co.z+1)/2; w=.17*h*k*math.sin(math.pi*min(1,z**.62))*(1-.25*z); v.co=q*(1-.6*z)+Vector((v.co.x*w+.05*h*math.sin(z*5+j)*z,v.co.y*w+.05*h*math.cos(z*4+j)*z,z*hh))+Vector(p)
        ma=mat(f'płomień {i}','#000000',1,0,c,s); bsdf(ma).inputs['Specular IOR Level'].default_value=0; kon(bm,'Płomień',ma,True)
    swiatlo(Vector(p)+Vector((0,0,h*.75)),moc,(1,.52,.2),.12*h/.4)
def napis(t,p,rot,wys,ma,gr=.0015,font=F):
    c=bpy.data.curves.new('napis','FONT'); c.body=t; c.font=bpy.data.fonts.load(font,check_existing=True); c.size=wys; c.align_x='CENTER'; c.align_y='CENTER'; c.extrude=gr; c.materials.append(ma); o=bpy.data.objects.new('napis',c); o.location=p; o.rotation_euler=rot; kol.objects.link(o); return o
def kamienie(n=8,kolory=('#7B7A74','#8C877C','#6A6B69','#97907F')):
    S=[]
    for i in range(n):
        bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=3,radius=.5); sf=Vector((random.uniform(0,50),i*7,3))
        for v in bm.verts: d=v.co.normalized(); v.co=d*(.42+.13*noise.noise(d*1.4+sf)+.04*noise.noise(d*4+sf)); v.co=Vector((max(-.36,min(.36,v.co.x)),max(-.33,min(.33,v.co.y)),max(-.3,min(.3,v.co.z))))
        me=bpy.data.meshes.new(f'kamień {i}'); bm.to_mesh(me); bm.free(); me.materials.append(mat('głaz '+kolory[i%len(kolory)],kolory[i%len(kolory)],.88,plamy=.6,plskala=7,szum=.6,skala=12,glebia=.03)); me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); S.append(me)
    return S
def trawnik(ile,obszar,szansa,wys=(.17,.33),kolory=('#7D9A45','#5F8236','#8FA552','#55742F','#B0AE66','#A79C62')):
    """Kępki trawy: szansa(x,y) 0–1 decyduje, gdzie rośnie."""
    if 'trawa premium' not in M:
        a=bpy.data.materials.new('trawa premium'); a.use_nodes=True; nt=a.node_tree; vc=nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name='Kolor'; nt.links.new(vc.outputs[0],bsdf(a).inputs['Base Color']); bsdf(a).inputs['Roughness'].default_value=.62; M['trawa premium']=a
    Z=[lin(c) for c in kolory]
    def kepka(n,h0,roz,sz):
        bm=bmesh.new(); cl=bm.loops.layers.color.new('Kolor')
        for _ in range(n):
            a=random.uniform(0,6.283); r=roz*math.sqrt(random.random())*.5; h=h0*random.uniform(.55,1.1); prz=h*random.uniform(.18,.62); b=Vector((math.cos(a)*r,math.sin(a)*r,0)); k=a+random.uniform(-.9,.9); d=Vector((math.cos(k),math.sin(k),0)); bok=Vector((-d.y,d.x,0))*sz*random.uniform(.7,1.25); c=random.choice(Z); pr=None
            for t,s in ((0,1),(.4,.85),(.75,.5),(1,.02)):
                p=b+d*(prz*t*t)+Vector((0,0,h*(t-.12*t*t))); L,R=bm.verts.new(p-bok*s),bm.verts.new(p+bok*s)
                if pr:
                    f=bm.faces.new((pr[0],pr[1],R,L)); f.smooth=True
                    for l,tt in zip(f.loops,(pr[2],pr[2],t,t)): q=.45+.75*tt; l[cl]=(c[0]*q,c[1]*q,c[2]*q,1)
                pr=(L,R,t)
        me=bpy.data.meshes.new('kępka'); bm.to_mesh(me); bm.free(); me.materials.append(M['trawa premium']); return me
    K=[kepka(38,wys[0],.36,.005) for _ in range(4)]+[kepka(22,wys[1],.3,.0055) for _ in range(3)]; n=0
    for _ in range(ile):
        x,y=random.uniform(obszar[0],obszar[1]),random.uniform(obszar[2],obszar[3])
        if random.random()<szansa(x,y): o=dodaj('Trawa',random.choice(K[:4] if random.random()<.8 else K[4:])); s=random.uniform(.65,1.25); o.location=(x,y,ziemia(x,y)-.01); o.rotation_euler=(random.uniform(-.1,.1),random.uniform(-.1,.1),random.uniform(0,6.28)); o.scale=(s,s,s*random.uniform(.8,1.15)); n+=1
    return n
def maska(f):
    """Zmiana kolorów wierzchołków podłoża: R żwir, G trawa, B błoto."""
    ca=gr.data.color_attributes['Kolor']; n=len(gr.data.vertices); k=np.empty(n*4,np.float32); ca.data.foreach_get('color',k); k=k.reshape(-1,4); mw=gr.matrix_world
    for v in gr.data.vertices:
        p=mw@v.co; w=f(p.x,p.y,k[v.index])
        if w is not None: k[v.index,:3]=w
    ca.data.foreach_set('color',k.ravel())
def slonce(kat_az,wys,moc,barwa,miekk=1.2):
    s=next(o for o in bpy.data.objects if o.type=='LIGHT' and o.data.type=='SUN'); s.data.energy=moc; s.data.color=barwa; s.data.angle=math.radians(miekk); a,h=math.radians(kat_az),math.radians(wys); s.rotation_euler=(-Vector((math.cos(a)*math.cos(h),math.sin(a)*math.cos(h),math.sin(h)))).to_track_quat('-Z','Y').to_euler()
def niebo(moc): bg=next(n for n in bpy.context.scene.world.node_tree.nodes if n.type=='BACKGROUND'); bg.inputs['Strength'].default_value*=moc
def render(plik,p,q,kat,szer,spp,prop=.5,eksp=None):
    sc=bpy.context.scene
    if eksp is not None: sc.view_settings.view_transform='AgX'; sc.view_settings.look='AgX - Medium High Contrast'; sc.view_settings.exposure=eksp
    c=bpy.data.cameras.new('k'); o=bpy.data.objects.new('k',c); sc.collection.objects.link(o); sc.camera=o; c.sensor_fit='VERTICAL'; c.clip_start=.03; c.clip_end=2500; c.angle=math.radians(kat); p,q=Vector(p),Vector(q); o.location=p; o.rotation_euler=(q-p).to_track_quat('-Z','Y').to_euler()
    r=sc.render; r.engine='CYCLES'; cy=sc.cycles; cy.samples=spp; cy.use_denoising=True; cy.max_bounces=6; cy.transparent_max_bounces=12; r.use_persistent_data=True; r.resolution_x=szer; r.resolution_y=round(szer*prop); r.image_settings.file_format='JPEG'; r.image_settings.quality=93; r.filepath=plik; t=time.time(); bpy.ops.render.render(write_still=True); print('KADR',plik.split('/')[-1],round(time.time()-t,1),'s',flush=True)
# ---- budynki z bali ----
def sciana_bali(p0,p1,z0,z1,r=.12,otwory=(),wyst=.30,faza=0,ma=None,krok=None):
    """Ściana z poziomych bali z ostatkami w narożach. otwory: (od,do,z_dół,z_góra) wzdłuż ściany. Zwraca górę ściany."""
    p0,p1=Vector((*p0,0)),Vector((*p1,0)); L=(p1-p0).length; e=(p1-p0)/L; krok=krok or r*1.78; bm=bmesh.new(); fu=bmesh.new(); z=z0+r+faza*krok/2; n=0
    while z<z1+r*.2:
        k=[(-wyst+random.uniform(-.04,.04),L+wyst+random.uniform(-.04,.04))]
        for a,b,za,zb in otwory:
            if za-r*.55<z<zb+r*.55: k=[s for x,y in k for s in ((x,min(y,a)),(max(x,b),y)) if s[1]-s[0]>.06]
        for x,y in k: rr=r*random.uniform(.97,1.04); walec(bm,p0+e*x+Vector((0,0,z)),p0+e*y+Vector((0,0,z)),rr,16,rr*random.uniform(.96,1.02))
        for x,y in k:
            x,y=max(x,0),min(y,L)
            if y-x>.1 and n: deska(fu,p0+e*(x+y)/2+Vector((0,0,z-krok/2)),(y-x,r*.95,krok*.55),Matrix.Rotation(math.atan2(e.y,e.x),4,'Z'),.004)
        z+=krok; n+=1
    for f in bm.faces: f.material_index=1 if len(f.verts)>4 else 0
    ma=ma or [drewno('bal miodowy',(.86,.58,.37)),mat('czoło bala','#B08A5C',.85,plamy=.35,plskala=9,szum=.5,skala=40)]; kon(bm,'Ściana z bali',ma); kon(fu,'Uszczelnienie mchem',mat('mech w szczelinach','#4A4A30',.98,plamy=.5,plskala=14,szum=.9,skala=50,glebia=.01)); return z-krok+r
def szczyt_bali(p0,p1,z0,zk,r=.12,otwory=(),ma=None):
    """Trójkątny szczyt z coraz krótszych bali."""
    p0,p1=Vector((*p0,0)),Vector((*p1,0)); L=(p1-p0).length; e=(p1-p0)/L; bm=bmesh.new(); fu=bmesh.new(); z=z0+r*.8
    while z<zk-r*.7:
        w=L/2*(1-(z+r*.55-z0)/(zk-z0)); k=[(L/2-w,L/2+w)]
        for a,b,za,zb in otwory:
            if za-r*.5<z<zb+r*.5: k=[s for x,y in k for s in ((x,min(y,a)),(max(x,b),y)) if s[1]-s[0]>.06]
        for x,y in k:
            if y-x>.1: walec(bm,p0+e*x+Vector((0,0,z)),p0+e*y+Vector((0,0,z)),r,16); deska(fu,p0+e*(x+y)/2+Vector((0,0,z-r*.89)),(y-x-.05,r*.9,r),Matrix.Rotation(math.atan2(e.y,e.x),4,'Z'),.004)
        z+=r*1.78
    kon(bm,'Szczyt z bali',ma or drewno('bal miodowy',(.86,.58,.37))); kon(fu,'Uszczelnienie mchem',mat('mech w szczelinach'))
def dach(x0,x1,y0,y1,eave,ridge,rodzaj='darń',okap=.45,os='y',krokwie=True):
    """Dach dwuspadowy; os='y' — kalenica wzdłuż y. rodzaj: 'darń' (trawa) albo 'gont' (drewniany)."""
    R=Matrix() if os=='y' else Matrix.Rotation(math.pi/2,4,'Z'); cx,cy=(x0+x1)/2,(y0+y1)/2; half=((x1-x0) if os=='y' else (y1-y0))/2; dl=((y1-y0) if os=='y' else (x1-x0)); wzn=ridge-eave; sl=math.hypot(half,wzn); kat=math.atan2(wzn,half); peln=sl+okap; O=Matrix.Translation((cx,cy,0))@R; deski=drewno('deska dachu',(.62,.43,.30)); ciemne=drewno('belka ciemna',(.40,.28,.20)); kepy=[]
    for s in (-1,1):
        P=O@Matrix.Translation((0,0,ridge))@Matrix.Rotation(s*kat,4,'Y'); bm=bmesh.new(); n=int(dl/.17)
        for i in range(n): deska(bm,Vector((s*peln/2,-dl/2+(i+.5)*dl/n,-.02)),(peln,dl/n-.005,.03),None,.004)
        o=kon(bm,'Deskowanie dachu',deski); o.matrix_world=P
        if krokwie:
            bm=bmesh.new(); m=max(2,int(dl/1.1))
            for i in range(m+1): deska(bm,Vector((s*peln/2,-dl/2+.08+(dl-.16)*i/m,-.105)),(peln-.05,.10,.14),None,.012)
            o=kon(bm,'Krokwie',ciemne); o.matrix_world=P
        if rodzaj=='darń':
            bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); nx,ny=26,int(dl/.25); G=[]
            for i in range(nx+1):
                t=i/nx; G.append([bm.verts.new((s*peln*t*.985,-dl/2+.06+(dl-.12)*j/ny,.03+.15*min(1,4*(1-t)+.35)*(1 if 0<j<ny else .55)+.035*noise.noise(Vector((t*9+s*5,j*.6,cx))))) for j in range(ny+1)])
            for i in range(nx):
                for j in range(ny): f=bm.faces.new((G[i][j],G[i+1][j],G[i+1][j+1],G[i][j+1])[::s]); f.smooth=True
            for j in range(ny): bm.faces.new((G[nx][j],G[nx][j+1],bm.verts.new((s*peln*.985,G[nx][j+1].co.y,0)),bm.verts.new((s*peln*.985,G[nx][j].co.y,0))))
            for j in (0,ny):
                for i in range(nx): bm.faces.new((G[i][j],G[i+1][j],bm.verts.new((G[i+1][j].co.x,G[i][j].co.y,0)),bm.verts.new((G[i][j].co.x,G[i][j].co.y,0))))
            o=kon(bm,'Darń',mat('darń','#4C5A2A',.98,plamy=.75,plskala=5,szum=1,skala=30,glebia=.02)); o.matrix_world=P
            bm=bmesh.new(); walec(bm,(s*(peln+.02),-dl/2-.1,.07),(s*(peln+.02),dl/2+.1,.07),.075,14); 
            for j in range(int(dl/1.6)+1): y=-dl/2+.3+j*(dl-.6)/max(1,int(dl/1.6)); deska(bm,Vector((s*(peln-.05),y,-.03)),(.32,.07,.09),None,.01)
            o=kon(bm,'Bal okapowy',ciemne); o.matrix_world=P; kepy.append((P,s,peln,dl))
        else:
            bm=bmesh.new(); rz=int(peln/.17)
            for i in range(rz):
                x=peln-.10-i*(peln-.1)/rz; y=-dl/2-.03
                while y<dl/2+.02: w=random.uniform(.085,.16); deska(bm,Vector((s*x,y+w/2,.026+random.uniform(0,.006))),(.30,w-.006,.016),Matrix.Rotation(s*-.055+random.uniform(-.01,.01),4,'Y'),.003); y+=w
            o=kon(bm,'Gont',mat('gont',**GONT)); o.matrix_world=P
        bm=bmesh.new()
        for y in (-dl/2-.02,dl/2+.02): deska(bm,Vector((s*peln/2,y,-.02)),(peln+.03,.045,.24),None,.01)
        o=kon(bm,'Wiatrownica',ciemne); o.matrix_world=P
    bm=bmesh.new(); walec(bm,(0,-dl/2-.05,0),(0,dl/2+.05,0),.10 if rodzaj=='darń' else .07,14); o=kon(bm,'Kalenica',ciemne); o.matrix_world=O@Matrix.Translation((0,0,ridge+(.15 if rodzaj=='darń' else .06)))
    if kepy:
        trawnik(0,(0,1,0,1),lambda x,y:0); K=[m for m in bpy.data.meshes if m.name.startswith('kępka')]
        for P,s,peln,dl in kepy:
            for _ in range(int(peln*dl*34)):
                t,y=random.random(),random.uniform(-dl/2+.08,dl/2-.08); g=noise.noise(Vector((t*4+s*9,y*.7,3)))*.5+.5
                if random.random()>g*1.5: continue
                o=dodaj('Trawa',random.choice(K)); o.location=P@Vector((s*peln*t*.98,y,.12)); k=random.uniform(.5,.95); o.scale=(k,k,k*random.uniform(.7,1.05)); o.rotation_euler=(random.uniform(-.25,.25),random.uniform(-.25,.25),random.uniform(0,6.28))
            for _ in range(int(peln*dl*1.6)):
                t,y=random.random(),random.uniform(-dl/2+.1,dl/2-.1); p=P@Vector((s*peln*t*.98,y,.12)); bm=bmesh.new(); h=random.uniform(.16,.26); walec(bm,p,p+Vector((0,0,h)),.003,5); kon(bm,'Łodyga',mat('łodyga','#5F8236',.7)); kulka(p+Vector((0,0,h)),random.uniform(.013,.02),mat(*random.choice((('kwiat żółty','#E3B23A',.6),('kwiat biały','#EDE9DC',.6)))),(1,1,.55),8)
GONT=dict(h='#6E5B48',r=.92,plamy=.6,plskala=4,szum=.7,skala=40)
def cegly_kamienne(c,rx,ry,h,ma,wys=.19,rozm=.34,nier=.02):
    """Blok muru z kamieni polnych (komin, piec, podmurówka)."""
    bm=bmesh.new(); z=0; w=0
    while z<h-.02:
        hh=min(wys*random.uniform(.85,1.15),h-z)
        for (ax,L,odl) in (((1,0),rx*2,ry),((-1,0),rx*2,ry),((0,1),ry*2,rx),((0,-1),ry*2,rx)):
            n=max(1,round(L/rozm)); s=-L/2
            for i in range(n):
                d=L/n; t=s+d*(i+.5)+(random.uniform(-.03,.03) if 0<i<n-1 else 0); v=Vector((ax[0],ax[1],0)); no=Vector((ax[1],-ax[0],0)); ciosana(bm,Vector(c)+v*t*(1 if w%2 else .98)+no*(odl-.07+random.uniform(-.012,.012))+Vector((0,0,z+hh/2)),(d-.014,.18,hh-.014),Matrix.Rotation(math.atan2(v.y,v.x),4,'Z'),.035,nier)
        z+=hh; w+=1
    for f in bm.faces: f.material_index=(int(abs(f.calc_center_median().x*7)+abs(f.calc_center_median().y*5)+f.calc_center_median().z*6))%len(ma) if isinstance(ma,list) else 0
    return kon(bm,'Mur z kamienia',ma)
def okno(p,kat,w,h,swieci=1.2,gleb=.26,podzial=(2,2)):
    O=Matrix.Translation(p)@Matrix.Rotation(kat,4,'Z'); bm=bmesh.new(); c=drewno('belka ciemna',(.40,.28,.20))
    for x in (-1,1): deska(bm,Vector((x*(w/2+.05),0,0)),(.10,gleb,h+.2))
    for z in (-1,1): deska(bm,Vector((0,0,z*(h/2+.05))),(w+.2,gleb+(.08 if z<0 else 0),.10))
    for i in range(1,podzial[0]): deska(bm,Vector((-w/2+w*i/podzial[0],0,0)),(.035,.05,h))
    for i in range(1,podzial[1]): deska(bm,Vector((0,0,-h/2+h*i/podzial[1])),(w,.05,.035))
    o=kon(bm,'Rama okna',c); o.matrix_world=O
    if swieci: bm=bmesh.new(); deska(bm,Vector((0,0,0)),(w,.012,h),None,.002); o=kon(bm,'Szyba',mat(f'szyba ciepła {swieci}','#3A2A18',.2,0,'#FFB45C',swieci)); o.matrix_world=O
def drzwi(p,kat,w,h,kolor=(.13,.24,.15),okienko=True,uchyl=0):
    O=Matrix.Translation(p)@Matrix.Rotation(kat,4,'Z'); c=drewno('belka ciemna',(.40,.28,.20)); bm=bmesh.new()
    for x in (-1,1): deska(bm,Vector((x*(w/2+.07),0,h/2+.05)),(.14,.30,h+.24))
    deska(bm,Vector((0,0,h+.10)),(w+.42,.34,.16)); o=kon(bm,'Futryna',c); o.matrix_world=O
    D=O@Matrix.Translation((-w/2,0,0))@Matrix.Rotation(uchyl,4,'Z')@Matrix.Translation((w/2,0,0)); bm=bmesh.new(); n=6
    for i in range(n): deska(bm,Vector((-w/2+(i+.5)*w/n,0,h/2)),(w/n-.006,.05,h-.02),None,.006)
    o=kon(bm,'Drzwi z desek',drewno('drzwi '+str(kolor),kolor)); o.matrix_world=D; bm=bmesh.new()
    for z in (.32,h-.32):
        deska(bm,Vector((-.06,-.032,z)),(w*.8,.014,.06),None,.005)
        for i in range(4): deska(bm,Vector((-w*.4+i*w*.22,-.045,z)),(.022,.014,.022),None,.005)
    rura(bm,[Vector((w*.36,-.03,1.0)),Vector((w*.36,-.09,1.03)),Vector((w*.36,-.09,1.2)),Vector((w*.36,-.03,1.23))],.012,8); o=kon(bm,'Okucia',mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70)); o.matrix_world=D
    if okienko:
        bm=bmesh.new(); walec(bm,(0,-.034,h*.74),(0,.034,h*.74),.13,28); o=kon(bm,'Bulaj',mat('szyba ciepła 2','#3A2A18',.2,0,'#FFB45C',2)); o.matrix_world=D; bm=bmesh.new(); rura(bm,okrag((0,-.036,h*.74),.14,28,(Vector((1,0,0)),Vector((0,0,1)))),.016,8,True); o=kon(bm,'Obręcz bulaja',mat('kute żelazo')); o.matrix_world=D
def lampa_naft(p,moc=9,hak=0):
    x,y,z=p; bm=bmesh.new(); walec(bm,(x,y,z),(x,y,z+.045),.062,20); walec(bm,(x,y,z+.045),(x,y,z+.07),.04,18); walec(bm,(x,y,z+.21),(x,y,z+.25),.052,20,.03); walec(bm,(x,y,z+.25),(x,y,z+.27),.022,12)
    for a in range(4): b=a*math.pi/2+.4; walec(bm,(x+.055*math.cos(b),y+.055*math.sin(b),z+.04),(x+.05*math.cos(b),y+.05*math.sin(b),z+.22),.0035,6)
    rura(bm,[Vector((x,y+.075*math.cos(a),z+.2+.13*math.sin(a))) for a in np.linspace(0,math.pi,13)],.0035,6)
    if hak: rura(bm,[Vector((x,y,z+.33)),Vector((x,y,z+.33+hak))],.006,6)
    kon(bm,'Lampa naftowa',mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70)); kulka(Vector((x,y,z+.125)),.024,mat('płomyk lampy','#000000',1,0,'#FFB347',14),(1,1,1.6)); swiatlo((x,y,z+.14),moc,(1,.62,.30),.03)
def para(p,szer_,wys,kam_,sila=.5,n=4):
    """Para/dym jako miękkie karty zwrócone do kamery (tak samo działa w grze)."""
    plik=T+'para.png'
    from PIL import Image,ImageFilter
    import os
    if not os.path.exists(plik):
        g=np.zeros((512,512),np.float32)
        for k in (4,8,16,32): g+=np.asarray(Image.fromarray(np.random.randint(0,255,(k,k),'uint8')).resize((512,512),Image.BICUBIC),dtype=np.float32)/255/(k/4)**.8
        g=(g-g.min())/(g.max()-g.min()); yy,xx=np.mgrid[0:512,0:512]/511.; m=np.clip(1-((xx-.5)/(.16+.30*(1-yy)))**2,0,1)*np.clip(yy*3,0,1)*np.clip((1-yy)*6,0,1); a=np.clip((g-.33)*1.9,0,1)*m; Image.fromarray(np.dstack([np.full((512,512),245,'uint8')]*3+[(a*255).astype('uint8')])).filter(ImageFilter.GaussianBlur(5)).save(plik)
    if 'para' not in M:
        a=bpy.data.materials.new('para'); a.use_nodes=True; nt=a.node_tree; b=bsdf(a); t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(plik); mu=nt.nodes.new('ShaderNodeMath'); mu.operation='MULTIPLY'; mu.inputs[1].default_value=sila; nt.links.new(t.outputs['Alpha'],mu.inputs[0]); nt.links.new(mu.outputs[0],b.inputs['Alpha']); b.inputs['Base Color'].default_value=(.9,.9,.9,1); b.inputs['Roughness'].default_value=1; M['para']=a
    d=(Vector(kam_)-Vector(p)); k=math.atan2(d.y,d.x)+math.pi/2
    for i in range(n):
        s=random.uniform(.75,1.15); bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); f=bm.faces.new([bm.verts.new(v) for v in ((-szer_/2*s,0,0),(szer_/2*s,0,0),(szer_/2*s,0,wys*s),(-szer_/2*s,0,wys*s))])
        for l,u in zip(f.loops,((0,0),(1,0),(1,1),(0,1)) if i%2 else ((1,0),(0,0),(0,1),(1,1))): l[uv].uv=u
        o=kon(bm,'Para',M['para']); o.location=Vector(p)+Vector((random.uniform(-.15,.15)*szer_,random.uniform(-.15,.15)*szer_,0)); o.rotation_euler=(0,0,k+random.uniform(-.2,.2)); o.visible_shadow=False
def sag(x,y,z,kat,dl,rzedy,gl=.42):
    O=Matrix.Translation((x,y,z))@Matrix.Rotation(kat,4,'Z'); kora=bpy.data.materials['polyhaven-bark_brown_01']; C=[mat(f'przekrój {h}',h,.85,plamy=.4,plskala=12,szum=.4,skala=50) for h in ('#A87C4E','#8F6640','#B98F61','#7C5737')]; bm=bmesh.new()
    for w in range(rzedy):
        n=int(dl/.165)-(w%2)
        for i in range(n):
            px=-dl/2+.085+i*.165+(w%2)*.082; r=random.uniform(.058,.08); c=1+random.randrange(4); a=len(bm.faces); walec(bm,O@Vector((px,-gl/2+random.uniform(-.03,.03),.085+w*.142)),O@Vector((px,gl/2+random.uniform(-.03,.03),.085+w*.142)),r,11); bm.faces.ensure_lookup_table()
            for f in bm.faces[a:]: f.material_index=c if len(f.verts)>4 else 0
    kon(bm,'Sąg drewna',[kora]+C)
def pole(p,moc,rozm=2.4,barwa=(1,.82,.63)):
    """Miękkie światło dopełniające pod sufitem (w grze: światło otoczenia wnętrza)."""
    l=bpy.data.lights.new('dopełnienie','AREA'); l.energy=moc; l.color=barwa; l.size=rozm; o=bpy.data.objects.new('dopełnienie',l); o.location=p; kol.objects.link(o)
