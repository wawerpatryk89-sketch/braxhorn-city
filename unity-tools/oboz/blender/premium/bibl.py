import os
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
SCIEZKI=('Ciągłe dojścia','Leśne dojścia','BIEZNIA','Dojazd i plac','Plac apelowy')
sbvh=None
def na_sciezce(x,y):
    """Czy nad gruntem leży tu istniejąca ścieżka, bieżnia albo plac (tam trawa nie rośnie)."""
    global sbvh
    if sbvh is None:
        V,Fc=[],[]
        for o in bpy.data.objects:
            if o.type=='MESH' and any(('/'+k) in o.get('unity_sciezka','') for k in SCIEZKI): n=len(V); V+=[o.matrix_world@v.co for v in o.data.vertices]; Fc+=[tuple(n+i for i in f.vertices) for f in o.data.polygons]
        sbvh=BVHTree.FromPolygons(V,Fc)
    h=sbvh.ray_cast(Vector((x,y,1.2)),Vector((0,0,-1)),1.5)[0]; return bool(h) and h.z>ziemia(x,y)-.03
def usun(warunek):
    n=0
    for o in list(ob.values()):
        if warunek(o['unity_sciezka']): ob.pop(o['unity_id']); bpy.data.objects.remove(o); n+=1
    return n
def dodaj(n,me): licz[0]+=1; o=bpy.data.objects.new(f'{n} {licz[0]:05d}',me); kol.objects.link(o); ('bali' in n) and (setattr(o,'shadow_terminator_geometry_offset',0),setattr(o,'shadow_terminator_shading_offset',0)); return o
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
def kloda(n,ton):
    """Prawdziwy bal zamiast gładkiej rury: słoje wzdłuż, pęknięcia, sęki, poszarzałe miejsca i resztki kory. UV: x wzdłuż bala, y po obwodzie (w metrach)."""
    if n in M: return M[n]
    P={'ciemny':('#47372a','#705a46','#867b6d','#2b2018',.50),'jasny':('#8d6a45','#c09a6c','#b7a68c','#6b4e33',.14),'miodowy':('#80552e','#b07f4b','#a08a6b','#5a3c23',.22)}[next((k for k in ('jasny','miodowy') if k in n),'ciemny')]
    a=bpy.data.materials.new(n); a.use_nodes=True; b=bsdf(a); nt=a.node_tree; N=nt.nodes.new; L=nt.links.new; uv=N('ShaderNodeUVMap').outputs[0]
    def szu(sx,sy,det=5,ro=.6,zn=0):
        m=N('ShaderNodeMapping'); L(uv,m.inputs[0]); m.inputs['Scale'].default_value=(sx,sy,1); m.inputs['Location'].default_value=(zn*3.7,zn*1.3,0); q=N('ShaderNodeTexNoise'); L(m.outputs[0],q.inputs['Vector']); q.inputs['Scale'].default_value=1; q.inputs['Detail'].default_value=det; q.inputs['Roughness'].default_value=ro; return q.outputs[0]
    def mr(v,x,y,c=0,d=1): q=N('ShaderNodeMapRange'); q.interpolation_type='SMOOTHSTEP'; L(v,q.inputs[0]); [setattr(q.inputs[i+1],'default_value',w) for i,w in enumerate((x,y,c,d))]; return q.outputs[0]
    def mx(f,x,y):
        q=N('ShaderNodeMix'); q.data_type='RGBA'; L(f,q.inputs[0]); [L(v,q.inputs[i]) if hasattr(v,'is_output') else setattr(q.inputs[i],'default_value',(*lin(v),1)) for i,v in ((6,x),(7,y))]; return q.outputs[2]
    def ma(op,x,y): q=N('ShaderNodeMath'); q.operation=op; [L(v,q.inputs[i]) if hasattr(v,'is_output') else setattr(q.inputs[i],'default_value',v) for i,v in enumerate((x,y))]; return q.outputs[0]
    gr=szu(2.2,46,6,.65); wl=szu(9,210,3,.5,1); du=szu(.8,3.2,4,.6,2); sz=szu(.55,2.0,3,.5,3); c=mx(mr(gr,.30,.70),P[0],P[1]); c=mx(ma('MULTIPLY',mr(sz,.50,.72),.55),c,P[2]); pe=ma('MULTIPLY',mr(ma('ABSOLUTE',ma('SUBTRACT',szu(1.1,30,3,.45,4),.5),0),.012,.0),mr(szu(.7,5,2,.5,5),.46,.60))   # pęknięcia wzdłuż
    vm=N('ShaderNodeMapping'); L(uv,vm.inputs[0]); vm.inputs['Scale'].default_value=(2.3,4.4,1); vo=N('ShaderNodeTexVoronoi'); L(vm.outputs[0],vo.inputs['Vector']); vo.inputs['Scale'].default_value=1; se=mr(vo.outputs['Distance'],.115,.055); c=mx(ma('MULTIPLY',se,.85),c,P[3]); ko=mr(szu(1.5,7.5,6,.7,6),.5+.22*(1-P[4]),.56+.22*(1-P[4])); c=mx(ma('MULTIPLY',ko,.9),c,P[3]); c=mx(ma('MULTIPLY',mr(du,.35,.62),.30),c,P[0]); c=mx(ma('MULTIPLY',pe,.92),c,'#150d08'); L(c,b.inputs['Base Color'])
    b.inputs['Roughness'].default_value=.86; b.inputs['Specular IOR Level'].default_value=.22; h=ma('ADD',ma('ADD',ma('MULTIPLY',gr,.0045),ma('MULTIPLY',wl,.0012)),ma('SUBTRACT',ma('MULTIPLY',ko,.0045),ma('ADD',ma('MULTIPLY',pe,.010),ma('MULTIPLY',se,-.004)))); bu=N('ShaderNodeBump'); bu.inputs['Strength'].default_value=1; bu.inputs['Distance'].default_value=1; L(h,bu.inputs['Height']); L(bu.outputs[0],b.inputs['Normal']); M[n]=a; return a
drewno=lambda n,mn: kloda(n,mn) if n.startswith('bal ') else z_obozu('Obóz / wood',n,mn)
def pien(bm,p,q,r,r2=None,seg=18,mi=0):
    """Nierówny pień: lekko krzywy, zgrubienia przy sękach, zwężenie."""
    p,q=Vector(p),Vector(q); r2=r if r2 is None else r2; d=q-p; L_=d.length
    if L_<.05: return walec(bm,p,q,r,seg,r2,mi)
    uv=bm.loops.layers.uv.verify(); d.normalize(); u=d.orthogonal().normalized(); v=d.cross(u); n=max(2,min(28,int(L_/max(.16,r*2.2)))); o1=random.uniform(0,99); am=.055 if r>.045 else .03; wy=min(.10*r,.010*L_)*random.uniform(.4,1); du=random.uniform(0,40); dv=random.uniform(0,20); R=[]
    for i in range(n+1):
        t=i/n; c=p+d*L_*t+u*wy*math.sin(t*math.pi)+v*wy*.5*math.sin(t*math.pi*2+o1); ra=(r+(r2-r)*t)*(.965 if i in (0,n) else 1)
        R.append([bm.verts.new(c+(u*math.cos(a)+v*math.sin(a))*ra*(1+am*noise.noise((math.cos(a)*1.1+o1,math.sin(a)*1.1,t*L_*1.5))+am*.9*max(0,noise.noise((math.cos(a)*2.3,math.sin(a)*2.3+o1,t*L_*2.6))-.25))) for a in (2*math.pi*j/seg for j in range(seg))])
    for i in range(n):
        for j in range(seg):
            f=bm.faces.new((R[i][j],R[i][(j+1)%seg],R[i+1][(j+1)%seg],R[i+1][j])); f.smooth=True; f.material_index=mi
            for l,(jj,ii) in zip(f.loops,((j,i),(j+1,i),(j+1,i+1),(j,i+1))): l[uv].uv=(ii*L_/n*.8+du,jj/seg*2*math.pi*r*1.2+dv)
    for K in (R[0][::-1],R[-1]): f=bm.faces.new(K); f.material_index=mi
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
def ogien_mat(n,barwa,sila,ost):
    """Miękki język ognia: przezroczysty na brzegach i u góry, bez ostrej krawędzi."""
    if n in M: return M[n]
    a=bpy.data.materials.new(n); a.use_nodes=True; nt=a.node_tree; nt.nodes.clear(); L=nt.links.new; N=nt.nodes.new; o=N('ShaderNodeOutputMaterial'); mx=N('ShaderNodeMixShader'); tr=N('ShaderNodeBsdfTransparent'); em=N('ShaderNodeEmission'); em.inputs[0].default_value=(*barwa,1); em.inputs[1].default_value=sila
    lw=N('ShaderNodeLayerWeight'); lw.inputs[0].default_value=.5; m1=N('ShaderNodeMath'); m1.operation='SUBTRACT'; m1.inputs[0].default_value=1; L(lw.outputs['Facing'],m1.inputs[1]); m2=N('ShaderNodeMath'); m2.operation='POWER'; m2.inputs[1].default_value=ost; L(m1.outputs[0],m2.inputs[0])
    at=N('ShaderNodeAttribute'); at.attribute_name='wys'; m3=N('ShaderNodeMath'); m3.operation='SUBTRACT'; m3.inputs[0].default_value=1; L(at.outputs['Fac'],m3.inputs[1]); m4=N('ShaderNodeMath'); m4.operation='POWER'; m4.inputs[1].default_value=.75; L(m3.outputs[0],m4.inputs[0])
    tc=N('ShaderNodeTexCoord'); mp=N('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(16,16,5); nz=N('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=1; nz.inputs['Detail'].default_value=3; L(tc.outputs['Object'],mp.inputs[0]); L(mp.outputs[0],nz.inputs['Vector']); mr=N('ShaderNodeMapRange'); mr.inputs[1].default_value=.34; mr.inputs[2].default_value=.60; mr.inputs[3].default_value=.25; L(nz.outputs[0],mr.inputs[0])
    m5=N('ShaderNodeMath'); m5.operation='MULTIPLY'; L(m2.outputs[0],m5.inputs[0]); L(m4.outputs[0],m5.inputs[1]); m6=N('ShaderNodeMath'); m6.operation='MULTIPLY'; m6.use_clamp=True; L(m5.outputs[0],m6.inputs[0]); L(mr.outputs[0],m6.inputs[1])
    L(m6.outputs[0],mx.inputs[0]); L(tr.outputs[0],mx.inputs[1]); L(em.outputs[0],mx.inputs[2]); L(mx.outputs[0],o.inputs[0]); M[n]=a; return a
def plomien(p,h,moc=60):
    """Ogień: poskręcane, miękkie języki (pomarańcz → żółty środek) i ciepłe światło."""
    f0=random.random()*9
    for i,(c,s,ost,k,n) in enumerate((((1,.20,.012),1.5,1.1,1.0,9),((1,.36,.03),2.6,1.2,.76,7),((1,.62,.16),4.5,1.4,.48,5))):
        bm=bmesh.new(); wy=bm.verts.layers.float.new('wys')
        for j in range(n):
            a=j*2.4+i+f0; ro=.15*h*k*math.sqrt(j/n); hh=h*k*random.uniform(.6,1.05)*(1.25 if j==0 else .9-.35*j/n); w0=h*k*random.uniform(.075,.115); q=Vector(p)+Vector((ro*math.cos(a),ro*math.sin(a),0)); f1,f2=random.random()*6,random.random()*6; R=[]
            for t in np.linspace(0,1,15):
                w=w0*(math.sin(math.pi*min(1,(t*.92+.08)**.55))**.9)*(1-.35*t)+.0015; cx=q.x*(1-.0)-(q.x-p[0])*.75*t+.075*h*k*math.sin(t*5.2+f1)*t; cy=q.y-(q.y-p[1])*.75*t+.075*h*k*math.cos(t*4.6+f2)*t
                ring=[bm.verts.new((cx+w*math.cos(u*math.pi/6),cy+w*math.sin(u*math.pi/6),q.z+t*hh)) for u in range(12)]
                for v in ring: v[wy]=float(t)
                R.append(ring)
            for A,B in zip(R,R[1:]):
                for u in range(12): bm.faces.new((A[u],A[(u+1)%12],B[(u+1)%12],B[u]))
        o=kon(bm,'Płomień',ogien_mat(f'język ognia {i}',c,s,ost),True); o.visible_shadow=False
    swiatlo(Vector(p)+Vector((0,0,h*.75)),moc,(1,.52,.2),.12*h/.4)
def przekroj(n='przekrój pnia',jasny=(.52,.33,.16),ciemny=(.24,.13,.06)):
    """Ścięte czoło bala ze słojami i pęknięciami (UV: środek pnia = 0,0; brzeg = 1)."""
    if n in M: return M[n]
    a=bpy.data.materials.new(n); a.use_nodes=True; b=bsdf(a); nt=a.node_tree; L=nt.links.new; N=nt.nodes.new; uv=N('ShaderNodeUVMap'); nz=N('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=2.2; nz.inputs['Detail'].default_value=4; L(uv.outputs[0],nz.inputs['Vector']); vl=N('ShaderNodeVectorMath'); vl.operation='LENGTH'; L(uv.outputs[0],vl.inputs[0]); ad=N('ShaderNodeMath'); ad.operation='MULTIPLY_ADD'; ad.inputs[1].default_value=.22; L(nz.outputs[0],ad.inputs[0]); L(vl.outputs['Value'],ad.inputs[2]); mu=N('ShaderNodeMath'); mu.operation='MULTIPLY'; mu.inputs[1].default_value=74; L(ad.outputs[0],mu.inputs[0]); si=N('ShaderNodeMath'); si.operation='SINE'; L(mu.outputs[0],si.inputs[0])
    cr=N('ShaderNodeValToRGB'); e=cr.color_ramp.elements; e[0].position=0; e[1].position=.85; e[0].color=(*ciemny,1); e[1].color=(*jasny,1); mr=N('ShaderNodeMapRange'); mr.inputs[1].default_value=-1; L(si.outputs[0],mr.inputs[0]); L(mr.outputs[0],cr.inputs[0])
    c2=N('ShaderNodeValToRGB'); e=c2.color_ramp.elements; e[0].position=.80; e[1].position=1.0; e[0].color=(1,1,1,1); e[1].color=(.35,.27,.22,1); L(vl.outputs['Value'],c2.inputs[0]); mx=N('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1; L(cr.outputs[0],mx.inputs[6]); L(c2.outputs[0],mx.inputs[7]); L(mx.outputs[2],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.86; bu=N('ShaderNodeBump'); bu.inputs['Strength'].default_value=.5; bu.inputs['Distance'].default_value=.004; L(si.outputs[0],bu.inputs['Height']); L(bu.outputs[0],b.inputs['Normal']); M[n]=a; return a
def czola(bm,mi=1):
    """Czoła bali: numer materiału + UV od środka, żeby słoje układały się w kręgi."""
    uv=bm.loops.layers.uv.verify(); bm.normal_update()
    for f in bm.faces:
        if len(f.verts)<=4: continue
        f.material_index=mi; f.smooth=False; c=f.calc_center_median(); a=f.normal.orthogonal().normalized(); b=f.normal.cross(a); r=max((v.co-c).length for v in f.verts) or 1
        for l in f.loops: d=l.vert.co-c; l[uv].uv=(d.dot(a)/r,d.dot(b)/r)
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
        if random.random()<szansa(x,y) and not na_sciezce(x,y): o=dodaj('Trawa',random.choice(K[:4] if random.random()<.8 else K[4:])); s=random.uniform(.65,1.25); o.location=(x,y,ziemia(x,y)-.01); o.rotation_euler=(random.uniform(-.1,.1),random.uniform(-.1,.1),random.uniform(0,6.28)); o.scale=(s,s,s*random.uniform(.8,1.15)); n+=1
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
    r=sc.render; r.engine='CYCLES'; cy=sc.cycles; cy.samples=spp; cy.use_denoising=True; cy.max_bounces=6; cy.transparent_max_bounces=12; r.use_persistent_data=not getattr(bpy,'_bez_pamieci',False); r.resolution_x=szer; r.resolution_y=round(szer*prop); r.image_settings.file_format='JPEG'; r.image_settings.quality=93; r.filepath=plik; t=time.time(); bpy.ops.render.render(write_still=True); print('KADR',plik.split('/')[-1],round(time.time()-t,1),'s',flush=True)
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
        bm=bmesh.new(); deska(bm,Vector((s*peln/2,0,.004)),(peln-.02,dl-.02,.008),None,.001); o=kon(bm,'Papa pod dachem',mat('papa','#17130F',.95)); o.matrix_world=P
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
            # gont: tysiące klepek jako gotowe pudełka (bez operacji bmesh, które przy dużej siatce stają)
            V,Fc,U=[],[],[]; rz=int(peln/.17)
            for i in range(rz):
                x=peln-.10-i*(peln-.1)/rz; y=-dl/2-.03
                while y<dl/2+.02:
                    w=random.uniform(.085,.16); m=Matrix.Translation((s*x,y+w/2,.026+random.uniform(0,.007)))@Matrix.Rotation(s*-.055+random.uniform(-.012,.012),4,'Y'); n=len(V); u=random.random()
                    for dx in (-.15,.15):
                        for dy in (-w/2+.003,w/2-.003):
                            for dz in (-.008,.008): V.append(m@Vector((dx,dy+random.uniform(-.002,.002),dz)))
                    Fc+=[tuple(n+k for k in q) for q in ((0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3))]; y+=w
            me=bpy.data.meshes.new('Gont'); me.from_pydata(V,[],Fc); me.materials.append(mat('gont',**GONT)); me.update(); o=dodaj('Gont',me); o.matrix_world=P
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
def cegly_kamienne(c,rx,ry,h,ma,wys=.19,rozm=.34,nier=.02,bez=()):
    """Blok muru z kamieni polnych (komin, piec, podmurówka). bez: (x0,x1,y0,y1) — przerwy na drzwi."""
    bm=bmesh.new(); z=0; w=0
    while z<h-.02:
        hh=min(wys*random.uniform(.85,1.15),h-z)
        for (ax,L,odl) in (((1,0),rx*2,ry),((-1,0),rx*2,ry),((0,1),ry*2,rx),((0,-1),ry*2,rx)):
            n=max(1,round(L/rozm)); s=-L/2
            for i in range(n):
                d=L/n; t=s+d*(i+.5)+(random.uniform(-.03,.03) if 0<i<n-1 else 0); v=Vector((ax[0],ax[1],0)); no=Vector((ax[1],-ax[0],0)); ka=[(t*(1 if w%2 else .98)-d/2,t*(1 if w%2 else .98)+d/2)]
                for x0_,x1_,y0_,y1_ in bez:
                    q=Vector(c)+no*odl; i_=0 if ax[0] else 1
                    if (y0_<q.y<y1_) if i_==0 else (x0_<q.x<x1_): g_=sorted(((lo-c[i_])*ax[i_]) for lo in ((x0_,x1_) if i_==0 else (y0_,y1_))); ka=[k_ for a_,b_ in ka for k_ in ((a_,min(b_,g_[0])),(max(a_,g_[1]),b_)) if k_[1]-k_[0]>.07]
                for a_,b_ in ka: ciosana(bm,Vector(c)+v*(a_+b_)/2+no*(odl-.07+random.uniform(-.012,.012))+Vector((0,0,z+hh/2)),(b_-a_-.014,.18,hh-.014),Matrix.Rotation(math.atan2(v.y,v.x),4,'Z'),.035,nier)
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
def klosz(q,cel,moc,kat=78,sk=1.0):
    """Czarna emaliowana lampa warsztatowa świecąca z q w stronę celu."""
    q,cel=Vector(q),Vector(cel); O=Matrix.Translation(q)@(cel-q).normalized().to_track_quat('-Z','Y').to_matrix().to_4x4()@Matrix.Scale(sk,4); b=bmesh.new(); prof=((.05,.20),(.075,.17),(.10,.10),(.19,.05),(.29,-.04),(.325,-.13),(.33,-.15)); G=[[b.verts.new(O@Vector((r*math.cos(t*2*math.pi/28),r*math.sin(t*2*math.pi/28),zz))) for t in range(28)] for r,zz in prof]
    for a_,c_ in zip(G,G[1:]):
        for t in range(28): f=b.faces.new((a_[t],a_[(t+1)%28],c_[(t+1)%28],c_[t])); f.smooth=True
    o=kon(b,'Klosz blaszany',mat('emalia czarna','#1D211E',.35,.2,szum=.15,skala=40)); md=o.modifiers.new('g','SOLIDIFY'); md.thickness=.008; b=bmesh.new(); bmesh.ops.create_uvsphere(b,u_segments=16,v_segments=10,radius=.085,matrix=O@Matrix.Translation((0,0,-.06))); kon(b,'Szkło lampy',mat('szkło lampy','#000000',1,0,'#FFD9A0',9),True)
    l=bpy.data.lights.new('lampa','SPOT'); l.energy=moc; l.color=(1,.80,.56); l.spot_size=math.radians(kat); l.spot_blend=.45; l.shadow_soft_size=.16*sk; lo=bpy.data.objects.new('lampa',l); lo.matrix_world=(O@Matrix.Translation((0,0,-.18))).normalized(); kol.objects.link(lo)
def maszt(p,cel,h=5.0,moc=900,wys_celu=.6,lampy=1,rozst=.9,kat=78):
    """Maszt z bala z dużą blaszaną lampą skierowaną na matę/ring — światło do wieczornych sparingów."""
    p,cel=Vector((p[0],p[1],0)),Vector((cel[0],cel[1],0)); z=ziemia(p.x,p.y); d=(cel-p).normalized(); bok=Vector((-d.y,d.x,0)); bal=[drewno('bal ciemny',(.40,.29,.21)),przekroj()]; zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70)
    bm=bmesh.new(); walec(bm,p+Vector((0,0,z-.2)),p+Vector((0,0,z+h)),.145,18,.115); ko=p+d*1.55+Vector((0,0,z+h-.28)); walec(bm,p-d*.35+Vector((0,0,z+h-.32)),ko,.075,14); walec(bm,p+Vector((0,0,z+h-1.25)),p+d*.95+Vector((0,0,z+h-.36)),.055,12)
    if lampy>1: walec(bm,ko-bok*rozst*.8,ko+bok*rozst*.8,.06,14)
    czola(bm); kon(bm,'Maszt z bala',bal); bm=bmesh.new()
    for i in range(5): rura(bm,okrag(p+Vector((0,0,z+h-.36+i*.026)),.128,16),.014,6,True)
    kon(bm,'Wiązanie liną',mat('lina','#A98A5A',.9,szum=.8,skala=120)); bm=bmesh.new(); cegla=kamienie(4); 
    for i in range(7): a=i*.9; o=dodaj('Kamień masztu',random.choice(cegla)); o.location=p+Vector((.24*math.cos(a),.24*math.sin(a),z+.06)); s=random.uniform(.24,.36); o.scale=(s,s,s*.8); o.rotation_euler=(0,0,a*3)
    for i in range(lampy):
        q=ko+bok*(0 if lampy==1 else (i/(lampy-1)*2-1)*rozst*.7)-Vector((0,0,.34)); klosz(q,cel+Vector((0,0,wys_celu)),moc,kat); b=bmesh.new(); rura(b,[q+Vector((0,0,.33)),q+(q-cel-Vector((0,0,wys_celu))).normalized()*.20],.012,8); kon(b,'Zawieszenie',zel)
def bele(p,q,r,r2=None,ma=None,seg=18):
    bm=bmesh.new(); pien(bm,p,q,r,r2,seg); czola(bm); return kon(bm,'Bal',ma or [drewno('bal ciemny',(.40,.29,.21)),przekroj()])
def wiazanie(p,os,r,n=6):
    """Oplot liną na balu: os — kierunek bala."""
    os=Vector(os).normalized(); a=os.orthogonal().normalized(); b=os.cross(a); bm=bmesh.new()
    for i in range(n): rura(bm,okrag(Vector(p)+os*(i-(n-1)/2)*.028,r+.012,16,(a,b)),.015,6,True)
    kon(bm,'Wiązanie liną',mat('lina','#A98A5A',.9,szum=.8,skala=120))
def misa(q,s=1.0,moc=150):
    """Żelazna misa z ogniem na czapie filaru lub głazie."""
    q=Vector(q); zel=mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70); bm=bmesh.new(); [rura(bm,okrag(q+Vector((0,0,z_*s)),r_*s,22),.014,6,True) for z_,r_ in ((.05,.17),(.17,.25),(.29,.29))]
    for j in range(12): t=j*math.pi/6; d=Vector((math.cos(t),math.sin(t),0)); rura(bm,[q+d*.15*s,q+d*.24*s+Vector((0,0,.14*s)),q+d*.30*s+Vector((0,0,.33*s))],.010,5)
    kon(bm,'Misa ogniowa',zel); b2=bmesh.new()
    for j in range(7): t=j*2.4; v=q+Vector((.10*math.cos(t),.10*math.sin(t),.07+.02*j))*1; v=q+(v-q)*s; walec(b2,v-Vector((.12*math.cos(t+1),.12*math.sin(t+1),0))*s,v+Vector((.12*math.cos(t+1),.12*math.sin(t+1),.03))*s,.03*s,8)
    kon(b2,'Żar',mat('polano w ogniu','#1E120B',.95,0,'#FF7000',.07)); plomien(q+Vector((0,0,.1*s)),.62*s,moc)
def czaszka_byka(p,kier,s=1.0):
    """Rzeźbiona głowa byka (kość i rogi) — godło na bramie."""
    k=Vector(kier).normalized(); O=Matrix.Translation(p)@k.to_track_quat('-Y','Z').to_matrix().to_4x4()@Matrix.Scale(s,4); kosc=mat('kość','#CFC4A8',.75,plamy=.35,plskala=7,szum=.6,skala=30); rog=mat('róg','#3A2E24',.4,plamy=.6,plskala=6)
    bm=bmesh.new(); bmesh.ops.create_icosphere(bm,subdivisions=4,radius=1)
    for v in bm.verts:
        c=v.co.copy(); t=(1-c.z)/2; w=.23*(1-.62*t**1.1)+.05*math.exp(-((t-.28)/.12)**2); v.co=Vector((c.x*w,c.y*(.15-.05*t)-.02*t,.20-t*.62)); 
        for sx in (-1,1): d=(v.co-Vector((sx*.135,-.11,.02))).length; v.co.y+=.075*math.exp(-(d/.055)**2); d=(v.co-Vector((sx*.03,-.10,-.33))).length; v.co.y+=.05*math.exp(-(d/.028)**2)
        v.co.y-=.018*math.exp(-(v.co.x/.05)**2)*(t<.8)
    o=kon(bm,'Czaszka byka',kosc,True); o.matrix_world=O; bm=bmesh.new()
    for sx in (-1,1):
        P=[Vector((sx*(.17+.50*math.sin(t*1.5)),-.02-.10*t,.10+.02*math.sin(t*3)+.42*t**2.1)) for t in np.linspace(0,1,16)]
        for i in range(15): walec(bm,P[i],P[i+1],.062*(1-i/16)**.8+.006,12,.062*(1-(i+1)/16)**.8+.006)
        bmesh.ops.create_uvsphere(bm,u_segments=12,v_segments=8,radius=.036,matrix=Matrix.Translation((sx*.135,-.055,.02)))
    o=kon(bm,'Rogi',rog,True); o.matrix_world=O
def choragiew(p,kat,szer_,dl,plik=None,liny=None):
    O=Matrix.Rotation(kat,4,'Z').to_3x3(); p=Vector(p); bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); f0=random.random()*6; G=[[bm.verts.new(p+O@Vector((szer_*(i/10-.5),-.02-.03*math.sin(t*5+f0)*t-.012*math.sin(i*1.2+t*4),0))+Vector((0,0,-dl*t-(0 if t<1 else .16*(1-abs(i/5-1)))))) for i in range(11)] for t in np.linspace(0,1,26)]
    for j in range(25):
        for i in range(10):
            f=bm.faces.new((G[j][i],G[j][i+1],G[j+1][i+1],G[j+1][i])); f.smooth=True
            for l,(jj,ii) in zip(f.loops,((j,i),(j,i+1),(j+1,i+1),(j+1,i))): l[uv].uv=(ii/10,1-jj/25)
    kon(bm,'Chorągiew',mat('chorągiew',r=.9,img=plik or T+'choragiew.png',szum=.7,skala=240,sheen=.3),True); bm=bmesh.new(); walec(bm,p-O@Vector((szer_/2+.07,0,0)),p+O@Vector((szer_/2+.07,0,0)),.016,8); [walec(bm,p+O@Vector((s*(szer_/2+.03),0,0)),p+O@Vector((s*(szer_/2+.03),.16,.0)),.011,7) for s in (-1,1)] if not liny else None; kon(bm,'Drążek',mat('kute żelazo','#141415',.48,.85,szum=.45,skala=70))
    if liny: bm=bmesh.new(); [rura(bm,[p+O@Vector((s*(szer_/2-.02),0,.01)),p+O@Vector((s*(szer_/2-.02),0,liny-p.z))],.009,6) for s in (-1,1)]; kon(bm,'Lina chorągwi',mat('lina','#A98A5A',.9,szum=.8,skala=120))
def noc(eks=1.0):
    sc=bpy.context.scene; slonce(-150,20,.10,(.55,.70,1.0),1.8); niebo(.012); nt=sc.world.node_tree; bg=next(n for n in nt.nodes if n.type=='BACKGROUND'); mx=nt.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1; mx.inputs[7].default_value=(.30,.48,1.0,1); nt.links.new(bg.inputs['Color'].links[0].from_socket,mx.inputs[6]); nt.links.new(mx.outputs[2],bg.inputs['Color']); return eks

def przestaw(nowe,p,kat):
    """Obrót i przesunięcie wszystkiego, co powstało wokół (0,0,0)."""
    bpy.context.view_layer.update(); W_=Matrix.Translation(p)@Matrix.Rotation(kat,4,'Z')
    for o in nowe: o.matrix_world=W_@o.matrix_world
def przesun_obozowe(frag,xy,prom,wek):
    """Przesuwa gotowy przedmiot z obozu (np. całą latarnię) i zapisuje ruch dla Unity."""
    bpy.context.view_layer.update(); n=0
    for o in bpy.data.objects:
        if frag in o.get('unity_sciezka','') or (o.type=='LIGHT' and o.data.type!='SUN' and frag=='światła dojścia'):
            c=o.matrix_world.translation if o.type!='MESH' else sum((o.matrix_world@Vector(c) for c in o.bound_box),Vector())/8
            if math.hypot(c.x-xy[0],c.y-xy[1])<prom: o.matrix_world=Matrix.Translation(wek)@o.matrix_world; n+=1
    import json as js; f=BAZA+'premium/przesuniecia.json'; d=js.load(open(f)) if os.path.exists(f) else {}; d[f'{frag} @ {xy[0]},{xy[1]}']=dict(prom=prom,o=list(wek)); js.dump(d,open(f,'w'),ensure_ascii=False,indent=1); return n
def futro(nazwa,V,F_,N_,kolor,gest,dl,ile,L0,plyw,ma,lok=None,seg=6,los=7):
    """Krótka sierść jako krzywe: układa się po skórze w kierunku plyw(P)."""
    rg=np.random.default_rng(los); a,b,c=(V[F_[:,i]] for i in range(3)); pole=np.linalg.norm(np.cross(b-a,c-a),axis=1)*np.maximum(gest[F_].mean(1),0); f=F_[rg.choice(len(F_),ile,p=pole/pole.sum())]; r1,r2=np.sqrt(rg.random(ile)),rg.random(ile); w=np.c_[1-r1,r1*(1-r2),r1*r2]; mx=lambda A:(A[f]*w[...,None]).sum(1); P=mx(V); N=mx(N_); N/=np.linalg.norm(N,axis=1,keepdims=True)+1e-9; K_=mx(kolor); D=(dl[f]*w).sum(1); lk=lok(P) if lok else np.zeros(ile)
    t=plyw(P,N)+rg.normal(0,.16,(ile,3)); t-=N*(t*N).sum(1,keepdims=True); t/=np.linalg.norm(t,axis=1,keepdims=True)+1e-9; bk=np.cross(N,t); L=(L0*D*rg.uniform(.6,1.15,ile))[:,None]; fz=(np.floor(P*55)*[12.9,78.2,37.7]).sum(1)%6.283; Q=np.zeros((ile,seg,3),np.float32)
    for i in range(seg):
        u=i/(seg-1); kr=lk[:,None]*L*.40*u**.8; Q[:,i]=P-N*.0008+t*L*u*(1-.35*lk[:,None])+N*L*(.42*u-.30*u*u+.35*lk[:,None]*u)+bk*(kr*np.sin(fz+u*5.5)[:,None])+N*(kr*.6*np.cos(fz+u*5.5)[:,None])
    from scipy.spatial import cKDTree   # kosmyki: końce włosów zbiegają się do sąsiada
    ce=rg.choice(ile,max(20,ile//26),replace=False); ix=ce[cKDTree(P[ce]).query(P)[1]]; roz=Q[ix]-Q; dal=np.linalg.norm(P[ix]-P,axis=1)<.03
    for i in range(seg): Q[:,i]+=roz[:,i]*(.72*(i/(seg-1))**1.4*dal)[:,None]
    K_=K_*rg.uniform(.65,1.6,(ile,1))[ix]; h=bpy.data.hair_curves.new(nazwa); h.add_curves([seg]*ile); h.attributes['position'].data.foreach_set('vector',Q.ravel()); ra=h.attributes.get('radius') or h.attributes.new('radius','FLOAT','POINT'); ra.data.foreach_set('value',np.tile(np.linspace(1,.25,seg)*.0009,ile).astype(np.float32)); at=h.attributes.new('sierść','FLOAT_COLOR','CURVE'); at.data.foreach_set('color',np.c_[np.clip(K_*rg.uniform(.7,1.5,(ile,1)),0,1),np.ones(ile)].astype(np.float32).ravel()); h.materials.append(ma); return h
def glowa_byka(p,kier,s=1.0,tarcza=True,wlosy=120000):
    """Prawdziwa głowa byka na dębowej tarczy: sierść, rogi, wilgotny nos. kier — dokąd patrzy."""
    d=np.load(BAZA+'premium/byk_glowa.npz'); k=Vector(kier).normalized(); O=Matrix.Translation(p)@k.to_track_quat('-Y','Z').to_matrix().to_4x4()@Matrix.Scale(s,4); V,Fc=d['V'],d['F']; nowe=[]
    if 'byk skóra' in bpy.data.meshes: me=bpy.data.meshes['byk skóra']
    else:
        me=bpy.data.meshes.new('byk skóra'); me.from_pydata(V.tolist(),[],Fc.tolist()); me.polygons.foreach_set('use_smooth',[True]*len(Fc)); x,y,z=np.abs(V[:,0]),V[:,1],V[:,2]
        st=lambda a,b,t:np.clip((t-a)/(b-a),0,1)**2*(3-2*np.clip((t-a)/(b-a),0,1)); el=lambda c,r:np.sqrt(((x-c[0])/r[0])**2+((y-c[1])/r[1])**2+((z-c[2])/r[2])**2)
        nos=1-st(.86,1.12,el((0,-.385,-.325),(.105,.050,.062))); pier=(1-st(.95,1.45,el((0,-.315,-.345),(.125,.10,.10))))*(1-nos); oko=1-st(.9,1.5,el((.137,-.113,-.034),(.032,.046,.040))); czolo=1-st(.6,1.25,el((0,-.05,.09),(.125,.13,.13)))
        sz=np.array([noise.noise(Vector(v)*5.5) for v in V[::1]])*.5+.5; c=np.array([.019,.0125,.0095])*(.75+.6*sz[:,None]); br=np.array([.085,.040,.019]); c=c*(1-.55*czolo[:,None])+br*.55*czolo[:,None]; sio=st(.10,.42,y)[:,None]*.35; c=c*(1-sio)+br*.5*sio; ja=np.array([.30,.225,.155]); c=c*(1-pier[:,None]*.85)+ja*pier[:,None]*.85; cz=np.array([.010,.009,.009]); c=c*(1-nos[:,None])+cz*nos[:,None]; c=c*(1-oko[:,None]*.8)+cz*oko[:,None]*.8
        a=me.color_attributes.new('sierść','FLOAT_COLOR','POINT'); a.data.foreach_set('color',np.c_[c,np.ones(len(c))].astype(np.float32).ravel()); a=me.attributes.new('nos','FLOAT','POINT'); a.data.foreach_set('value',nos.astype(np.float32)); me['maski']=1; gl=np.clip(1-nos*1.6-oko*1.4,0,1)*(1-.0*pier); gl[y>.493]=0; dl=np.clip(.50+1.15*czolo+.70*st(.02,.35,y)-.32*pier-.25*st(-.15,-.30,y)*(z<-.02),.22,1.7); bpy.app.driver_namespace['byk']=(gl,dl)
    sk=bpy.data.materials.get('byk · skóra')
    if not sk:
        sk=bpy.data.materials.new('byk · skóra'); sk.use_nodes=True; nt=sk.node_tree; b=bsdf(sk); L=nt.links.new; N=nt.nodes.new; at=N('ShaderNodeAttribute'); at.attribute_name='sierść'; L(at.outputs[0],b.inputs['Base Color']); an=N('ShaderNodeAttribute'); an.attribute_name='nos'; mr=N('ShaderNodeMapRange'); mr.inputs[3].default_value=.72; mr.inputs[4].default_value=.20; L(an.outputs['Fac'],mr.inputs[0]); L(mr.outputs[0],b.inputs['Roughness']); tc=N('ShaderNodeTexCoord'); vo=N('ShaderNodeTexVoronoi'); vo.inputs['Scale'].default_value=150; L(tc.outputs['Object'],vo.inputs['Vector']); bu=N('ShaderNodeBump'); bu.inputs['Distance'].default_value=.0016; bu.inputs['Strength'].default_value=.55; L(vo.outputs['Distance'],bu.inputs['Height']); L(bu.outputs[0],b.inputs['Normal'])
        wl=bpy.data.materials.new('byk · włos'); wl.use_nodes=True; nt=wl.node_tree; b=bsdf(wl); at=nt.nodes.new('ShaderNodeAttribute'); at.attribute_name='sierść'; g=nt.nodes.new('ShaderNodeMix'); g.data_type='RGBA'; g.blend_type='MULTIPLY'; g.inputs['Factor'].default_value=1; hi=nt.nodes.new('ShaderNodeHairInfo'); cr=nt.nodes.new('ShaderNodeMapRange'); cr.inputs[3].default_value=.75; cr.inputs[4].default_value=1.9; nt.links.new(hi.outputs['Random'],cr.inputs[0]); nt.links.new(at.outputs[0],g.inputs[6]); nt.links.new(cr.outputs[0],g.inputs[7]); nt.links.new(g.outputs[2],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.42; b.inputs['Specular IOR Level'].default_value=.45
    wl=bpy.data.materials['byk · włos']
    if not me.materials: me.materials.append(sk); me.materials.append(wl)
    o=bpy.data.objects.new(f'Głowa byka {licz[0]}',me); licz[0]+=1; kol.objects.link(o); o.matrix_world=O
    if wlosy:
        if 'byk futro' not in bpy.data.hair_curves:
            gl,dl=bpy.app.driver_namespace['byk']; kc=np.zeros(len(V)*4,np.float32); me.color_attributes['sierść'].data.foreach_get('color',kc); kc=kc.reshape(-1,4)[:,:3]; Nn=np.zeros(len(V)*3,np.float32); me.vertices.foreach_get('normal',Nn); Nn=Nn.reshape(-1,3)
            def plyw(P,N_):
                x,y,z=P.T; st=lambda a,b,t:np.clip((t-a)/(b-a),0,1); twarz=(1-st(-.06,.05,y))[:,None]; gora=(st(-.01,.05,z)*(1-st(.02,.12,y)))[:,None]; f=np.c_[x*1.5,np.full(len(x),-.6),np.full(len(x),-.75)]*twarz+np.c_[x*.4,np.full(len(x),.62),np.full(len(x),-.62)]*(1-twarz); g=np.c_[x*7+.25*np.sin(z*60),-.2+0*x,.7+.3*np.sin(x*50)]; return f*(1-gora)+g*gora
            futro('byk futro',V,Fc,Nn,kc,gl,dl,wlosy,.030,plyw,wl,lok=lambda P:np.clip(1-np.linalg.norm((P-[0,-.05,.09])/[.13,.14,.12],axis=1),0,1)**.5)
        h=bpy.data.objects.new(f'Sierść byka {licz[0]}',bpy.data.hair_curves['byk futro']); licz[0]+=1; kol.objects.link(h); h.matrix_world=O; nowe.append(h)
    # oczy
    for sx in (-1,1):
        b=bmesh.new(); bmesh.ops.create_uvsphere(b,u_segments=28,v_segments=18,radius=.0325,matrix=Matrix.Translation((sx*.1185,-.110,-.034))); e=kon(b,'Oko byka',mat('oko byka','#120A06',.04,0,plamy=.0),True); bsdf(M['oko byka']).inputs['Coat Weight'].default_value=1; e.matrix_world=O; nowe.append(e)
    # uszy: liść z wgłębieniem
    for sx in (-1,1):
        b=bmesh.new(); A=Vector((sx*.150,.045,.040)); osi=Vector((sx*.93,-.10,-.30)).normalized(); przod=Vector((sx*.10,-.93,.10)); przod=(przod-osi*przod.dot(osi)).normalized(); gora=osi.cross(przod); G=[]
        for i in range(15):
            t=i/14; w=.064*math.sin(math.pi*min(1,.18+.82*t)**.82)*(1-.10*t)+.002; G.append([b.verts.new(A+osi*(.205*t)+gora*(w*math.sin(a)*1.0)+przod*(.030*math.cos(a)*(1 if math.cos(a)<0 else -.55)*(w/.064))-Vector((0,0,.02*t*t))) for a in np.linspace(0,2*math.pi,21)[:-1]])
        for A_,B_ in zip(G,G[1:]):
            for u in range(20): b.faces.new((A_[u],A_[(u+1)%20],B_[(u+1)%20],B_[u]))
        b.faces.new(G[-1]); bmesh.ops.recalc_face_normals(b,faces=b.faces); e=kon(b,'Ucho byka',[mat('ucho byka','#3A251A',.85,plamy=.5,plskala=12,szum=.8,skala=160)],True); e.matrix_world=O; nowe.append(e)
        if wlosy:
            nm=f'byk futro ucha {sx}'
            if nm not in bpy.data.hair_curves:
                m=e.data; m.calc_loop_triangles(); Vu=np.array([v.co for v in m.vertices]); Fu=np.array([t.vertices for t in m.loop_triangles]); Nu=np.array([v.normal for v in m.vertices]); futro(nm,Vu,Fu,Nu,np.tile([.040,.024,.015],(len(Vu),1)),np.ones(len(Vu)),np.ones(len(Vu)),wlosy//9,.036,lambda P,N_:np.tile([sx*.8,-.05,-.55],(len(P),1)),wl)
            h=bpy.data.objects.new(f'Sierść ucha {licz[0]}',bpy.data.hair_curves[nm]); licz[0]+=1; kol.objects.link(h); h.matrix_world=O; nowe.append(h)
    # rogi: grube, wygięte do przodu i w górę, z pierścieniami i ciemnym czubem
    rg=bpy.data.materials.get('róg byka')
    if not rg:
        rg=bpy.data.materials.new('róg byka'); rg.use_nodes=True; nt=rg.node_tree; b=bsdf(rg); L=nt.links.new; N=nt.nodes.new; at=N('ShaderNodeAttribute'); at.attribute_name='t'; cr=N('ShaderNodeValToRGB'); e=cr.color_ramp.elements; e[0].position=0; e[0].color=(.12,.085,.055,1); e[1].position=1; e[1].color=(.012,.010,.009,1); q=cr.color_ramp.elements.new(.16); q.color=(.42,.33,.21,1); q=cr.color_ramp.elements.new(.55); q.color=(.33,.25,.155,1); q=cr.color_ramp.elements.new(.80); q.color=(.035,.027,.02,1); nz=N('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value=9; nz.inputs['Detail'].default_value=8; tc=N('ShaderNodeTexCoord'); L(tc.outputs['Object'],nz.inputs['Vector']); ad=N('ShaderNodeMath'); ad.operation='MULTIPLY_ADD'; ad.inputs[1].default_value=.16; L(nz.outputs[0],ad.inputs[0]); su=N('ShaderNodeMath'); su.operation='SUBTRACT'; su.inputs[1].default_value=.08; L(at.outputs['Fac'],su.inputs[0]); L(su.outputs[0],ad.inputs[2]); L(ad.outputs[0],cr.inputs[0]); L(cr.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=.34; bu=N('ShaderNodeBump'); bu.inputs['Strength'].default_value=.35; bu.inputs['Distance'].default_value=.003; n2=N('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value=60; L(tc.outputs['Object'],n2.inputs['Vector']); L(n2.outputs[0],bu.inputs['Height']); L(bu.outputs[0],b.inputs['Normal'])
    for sx in (-1,1):
        K=[Vector(v) for v in ((.090,.010,.120),(.190,.000,.140),(.300,-.035,.150),(.385,-.095,.195),(.420,-.150,.285),(.410,-.185,.385),(.375,-.200,.455))]; b=bmesh.new(); ly=b.verts.layers.float.new('t'); G=[]; nn=72
        def kr(t):
            u=t*(len(K)-1); i=min(int(u),len(K)-2); f=u-i; p0,p1,p2,p3=K[max(i-1,0)],K[i],K[i+1],K[min(i+2,len(K)-1)]; return .5*((2*p1)+(p2-p0)*f+(2*p0-5*p1+4*p2-p3)*f*f+(3*p1-p0-3*p2+p3)*f**3)
        ref=Vector((0,0,1))
        for i in range(nn+1):
            t=i/nn; c=kr(t); ta=(kr(min(1,t+.01))-kr(max(0,t-.01))).normalized(); u=(ref-ta*ref.dot(ta)).normalized(); ref=u; w=ta.cross(u); r=.067*(1-t)**.74+.0025; r*=1+.045*math.sin(i*1.55+math.sin(i*.7))*max(0,1-t/.42)*(t>.03)+(.10*max(0,1-t/.05)); R=[]
            for j in range(24): a=j*math.pi/12; v=c+u*r*math.cos(a)+w*r*1.08*math.sin(a); vv=b.verts.new((sx*v.x,v.y,v.z)); vv[ly]=t; R.append(vv)
            G.append(R)
        for A_,B_ in zip(G,G[1:]):
            for j in range(24): b.faces.new((A_[j],A_[(j+1)%24],B_[(j+1)%24],B_[j]))
        b.faces.new(G[-1]); bmesh.ops.recalc_face_normals(b,faces=b.faces); e=kon(b,'Róg byka',rg,True); e.matrix_world=O; nowe.append(e)
    if tarcza:   # dębowa tarcza trofeum
        obr=[(0,.40),(.16,.36),(.30,.40),(.40,.30),(.41,.05),(.36,-.22),(.22,-.47),(0,-.66)]; PK=[]
        L_=obr+[(-x,z) for x,z in obr[-2:0:-1]]; m_=len(L_)
        for i in range(m_):
            for f in np.linspace(0,1,7)[:-1]: p0,p1,p2,p3=[np.array(L_[(i+q)%m_],float) for q in (-1,0,1,2)]; PK.append(tuple(.5*((2*p1)+(p2-p0)*f+(2*p0-5*p1+4*p2-p3)*f*f+(3*p1-p0-3*p2+p3)*f**3)))
        for sk_,y0,gr_,ma_ in ((1.10,.535,.04,drewno('tarcza dąb',(.50,.33,.21))),(.98,.500,.04,drewno('tarcza dąb jasna',(.74,.52,.34)))):
            b=bmesh.new(); uv=b.loops.layers.uv.verify(); f=b.faces.new([b.verts.new((x*sk_,y0+gr_,z*sk_-.06)) for x,z in PK]); e=bmesh.ops.extrude_face_region(b,geom=[f]); [setattr(v.co,'y',y0) for v in e['geom'] if isinstance(v,bmesh.types.BMVert)]; bmesh.ops.recalc_face_normals(b,faces=b.faces); bmesh.ops.bevel(b,geom=[q for q in b.edges if all(abs(v.co.y-y0)<1e-5 for v in q.verts)],offset=.014,segments=3,affect='EDGES')
            for f in b.faces:
                for l in f.loops: l[uv].uv=(l.vert.co.z*.8,l.vert.co.x*.8+l.vert.co.y)
            e=kon(b,'Tarcza trofeum',ma_); e.matrix_world=O; nowe.append(e)
    return [o]+nowe
