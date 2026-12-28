# WŁASNE RZECZY do budynków przystani: regał, koszulki, kubki, woda, ręczniki, plakaty, stojak z ulotkami, tablice, mapa, makieta wyspy
import bpy,bmesh,math,mathutils,numpy as np,os
TX='/home/claude/ph/tx/'; GR='/home/claude/ph/gr/'; V=mathutils.Vector; mats={}
def mat(n,k=None,nn=None,o=None,kol=None,sz=.7,met=0.,skn=1.):
    if n in mats: return mats[n]
    m=bpy.data.materials.new('w_'+n); m.use_nodes=True; t=m.node_tree; b=t.nodes['Principled BSDF']; b.inputs['Roughness'].default_value=sz; b.inputs['Metallic'].default_value=met
    def im(p,srgb):
        q=t.nodes.new('ShaderNodeTexImage'); q.image=bpy.data.images.load(p,check_existing=True); q.image.colorspace_settings.name='sRGB' if srgb else 'Non-Color'; return q
    if k: 
        q=im(k,True); 
        if kol: mx=t.nodes.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs[0].default_value=1.; t.links.new(q.outputs[0],mx.inputs[6]); mx.inputs[7].default_value=(*kol,1); t.links.new(mx.outputs[2],b.inputs['Base Color'])
        else: t.links.new(q.outputs[0],b.inputs['Base Color'])
    elif kol: b.inputs['Base Color'].default_value=(*kol,1)
    if nn: q=im(nn,False); nm=t.nodes.new('ShaderNodeNormalMap'); nm.inputs[0].default_value=skn; t.links.new(q.outputs[0],nm.inputs[1]); t.links.new(nm.outputs[0],b.inputs['Normal'])
    if o: q=im(o,False); sp=t.nodes.new('ShaderNodeSeparateColor'); t.links.new(q.outputs[0],sp.inputs[0]); t.links.new(sp.outputs[1],b.inputs['Roughness'])
    mats[n]=m; return m
def drewno(): return mat('deb',TX+'oak_wood_planks_k.jpg',TX+'oak_wood_planks_n.jpg',TX+'oak_wood_planks_o.jpg',(.62,.44,.30))
def ciemne(): return mat('ciemne_drewno',TX+'weathered_brown_planks_k.jpg',TX+'weathered_brown_planks_n.jpg',TX+'weathered_brown_planks_o.jpg')
class B:
    def __init__(s,n): s.n=n; s.v=[]; s.f=[]; s.u=[]; s.m=[]; s.ms=[]; s.gl=[]
    def _m(s,m):
        if m not in s.ms: s.ms.append(m)
        return s.ms.index(m)
    def sciana(s,q,uv,m,gl=False):
        i=len(s.v); s.v+=[tuple(x) for x in q]; s.f.append(list(range(i,i+len(q)))); s.u.append(uv); s.m.append(s._m(m)); s.gl.append(gl)
    def klocek(s,c,r,m,kaf=1.,los=0.,faz=.004,obr=None):
        # deska z fazowaną krawędzią; słoje biegną wzdłuż najdłuższego boku
        bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1.); 
        for x in bm.verts: x.co=V((x.co.x*r[0],x.co.y*r[1],x.co.z*r[2]))
        if faz>0: bmesh.ops.bevel(bm,geom=bm.edges[:],offset=min(faz,min(r)*.3),segments=1,affect='EDGES')
        L=max(range(3),key=lambda k:r[k])
        for f in bm.faces:
            n=max(range(3),key=lambda k:abs(f.normal[k])); osie=[k for k in range(3) if k!=n]; a=L if L in osie else osie[0]; b=[k for k in osie if k!=a][0]; q=[]; uv=[]
            for l in f.loops: p=l.vert.co; uv.append(((p[a]*kaf+los*1.7)%1e3,(p[b]*kaf+los)%1e3)); w=(obr@p if obr else p)+V(c); q.append(w)
            s.sciana(q,uv,m)
        bm.free()
    def obrotowa(s,prof,c,m,seg=20,uv=None,gl=True,vs=None):
        # profil: lista (promień, wysokość); uv: (u0,u1,v0,v1)
        n=len(prof); d=[0]; 
        for i in range(1,n): d.append(d[-1]+math.hypot(prof[i][0]-prof[i-1][0],prof[i][1]-prof[i-1][1]))
        for i in range(n-1):
            for k in range(seg):
                q=[];t=[]
                for a,b in ((k,i),(k+1,i),(k+1,i+1),(k,i+1)):
                    al=2*math.pi*a/seg; r,h=prof[b]; q.append(V((c[0]+math.cos(al)*r,c[1]+math.sin(al)*r,c[2]+h))); w=d[b]/d[-1]; u=a/seg; t.append((u,w) if uv is None else (uv[0]+(uv[1]-uv[0])*u,uv[2]+(uv[3]-uv[2])*w))
                if prof[i][0]<1e-5: q=q[1:] if False else [q[0],q[2],q[3]]; t=[t[0],t[2],t[3]]
                elif prof[i+1][0]<1e-5: q=q[:3]; t=t[:3]
                s.sciana(q,t,m,gl)
    def zrob(s,kol):
        me=bpy.data.meshes.new(s.n); me.from_pydata(s.v,[],s.f); 
        for m in s.ms: me.materials.append(m)
        uv=me.uv_layers.new(name='UVMap'); 
        for p,u,m,g in zip(me.polygons,s.u,s.m,s.gl):
            p.material_index=m; p.use_smooth=g
            for l,t in zip(p.loop_indices,u): uv.data[l].uv=t
        bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bm.to_mesh(me); bm.free(); o=bpy.data.objects.new(s.n,me); kol.objects.link(o); return o
def wszystko(kol):
    W=[]
    # przód każdej rzeczy: −Y (w grze +Z)
    def regal(n,sz,wy,gl,polek,plecy=True,szuf=False):
        b=B(n); d=drewno(); r=.032
        for x in (-sz/2+r/2,sz/2-r/2): b.klocek((x,0,wy/2),(r,gl,wy),d,1.,x+3)
        for i in range(polek+1): z=.09+(wy-.09-r)*i/polek; b.klocek((0,0,z),(sz-2*r,gl-.004,r),d,1.,i*.37)
        b.klocek((0,-gl/2+.03,.045),(sz-2*r,.02,.09),d,1.,.6)
        if plecy:
            k=6
            for i in range(k): h=(wy-.1)/k; b.klocek((0,gl/2-.007,.09+h*(i+.5)),(sz-2*r,.012,h-.004),d,1.,i*.61+.2,.002)
        W.append(b.zrob(kol))
    regal('regal',1.92,2.08,.36,4); regal('regal_maly',.96,1.5,.34,4)
    # stół wystawowy ze skosem: dwie półki
    b=B('lada_wystawowa'); d=drewno()
    for x in (-.86,.86):
        for y in (-.36,.36): b.klocek((x,y,.40),(.06,.06,.80),d,1.,x+y)
    for i in range(6): b.klocek((0,-.375+.15*i,.815),(1.92,.146,.035),d,1.,i*.43)
    for i in range(5): b.klocek((0,-.30+.15*i,.22),(1.74,.146,.025),d,1.,i*.33+.2)
    for y in (-.36,.36): b.klocek((0,y,.75),(1.72,.03,.09),d,1.,y)
    W.append(b.zrob(kol))
    # koszulki złożone w stos i pojedyncza
    def koszulka(b,z,kolor,nadruk,rng,obr):
        sz,dl,h=.25,.31,.026; N=10; M=12; pt={}; a=math.radians(obr)
        def wierz(i,j,gora):
            u=i/N*2-1; v=j/M*2-1; rog=min(1.,(1-abs(u))*7)*min(1.,(1-abs(v))*9); hh=h*(.35+.65*rog**.5)*(1+.10*math.sin(3.1*u+rng[0])*math.cos(2.3*v+rng[1])); x=u*sz/2*(1+.012*math.sin(5*v+rng[2])); y=v*dl/2*(1+.01*math.sin(4*u+rng[3])); return V((x*math.cos(a)-y*math.sin(a)+rng[4]*.006,x*math.sin(a)+y*math.cos(a)+rng[5]*.006,z+(hh if gora else .001)))
        tk=mat('jersey_'+kolor,TX+'cotton_jersey_k.jpg',TX+'cotton_jersey_n.jpg',TX+'cotton_jersey_o.jpg',{'czarna':(.055,.058,.06),'biala':(.86,.85,.81),'oliwka':(.17,.19,.09),'piasek':(.62,.52,.34)}[kolor]); nd=mat('nadruk_'+kolor,GR+'koszulka_%s.jpg'%kolor,TX+'cotton_jersey_n.jpg',None,sz=.92)
        for i in range(N):
            for j in range(M):
                q=[wierz(i,j,1),wierz(i+1,j,1),wierz(i+1,j+1,1),wierz(i,j+1,1)]; srodek=nadruk; uv=[((i+p)/N,(j+r)/M) for p,r in ((0,0),(1,0),(1,1),(0,1))]
                b.sciana(q,uv if srodek else [(x*1.9,y*2.3) for x,y in uv],nd if srodek else tk,True)
        for i in range(N):
            for j,k in ((0,1),(M,-1)):
                q=[wierz(i,j,0),wierz(i+1,j,0),wierz(i+1,j,1),wierz(i,j,1)]; q=q if k==1 else q[::-1]; b.sciana(q,[(p.x*8,p.z*8) for p in q],tk,True)
        for j in range(M):
            for i,k in ((0,-1),(N,1)):
                q=[wierz(i,j,0),wierz(i,j+1,0),wierz(i,j+1,1),wierz(i,j,1)]; q=q if k==1 else q[::-1]; b.sciana(q,[(p.y*8,p.z*8) for p in q],tk,True)
    rg=np.random.default_rng(3)
    for kolor in ('czarna','biala','oliwka','piasek'):
        b=B('stos_koszulek_'+kolor)
        for k in range(6): koszulka(b,k*.0265,kolor,k==5,rg.uniform(-3,3,6)*[1,1,1,1,.3,.3],float(rg.normal(0,1.6)))
        W.append(b.zrob(kol))
    # kubek
    b=B('kubek'); em=mat('kubek',GR+'kubek.jpg',sz=.22); wn=mat('kubek_srodek',kol=(.80,.80,.77),sz=.25)
    b.obrotowa([(.041,.004),(.0425,.012),(.0425,.090),(.0415,.095)],(0,0,0),em,28,(0,1,0,1)); b.obrotowa([(.0415,.095),(.0385,.094),(.0378,.010),(.0,.008)],(0,0,0),wn,24); b.obrotowa([(0,0),(.038,0),(.041,.004)],(0,0,0),wn,20)
    cz=mat('kubek_ucho',kol=(.02,.022,.021),sz=.22); N=14
    for i in range(N):
        def pr(t): al=math.pi*(t/N-.5); return V((.041+.030*math.cos(al)*1.0,0,.049+.030*math.sin(al)))
        p,q=pr(i),pr(i+1)
        for k in range(8):
            a0,a1=2*math.pi*k/8,2*math.pi*(k+1)/8
            def r(c,al,t): an=math.pi*(t/N-.5); n=V((math.cos(an),0,math.sin(an))); return c+n*(.0052*math.cos(al))+V((0,.0065*math.sin(al),0))
            b.sciana([r(p,a0,i),r(q,a0,i+1),r(q,a1,i+1),r(p,a1,i)],[(0,0),(1,0),(1,1),(0,1)],cz,True)
    W.append(b.zrob(kol))
    # woda
    b=B('woda'); pl=mat('pet',kol=(.42,.62,.70),sz=.10); et=mat('etykieta_wody',GR+'woda.jpg',sz=.4); na=mat('nakretka',kol=(.10,.42,.12),sz=.4)
    b.obrotowa([(0,.004),(.026,0),(.031,.006),(.0325,.02),(.030,.035),(.0325,.05),(.0325,.062)],(0,0,0),pl,20); b.obrotowa([(.0328,.062),(.0328,.135)],(0,0,0),et,24,(0,1,0,1)); b.obrotowa([(.0325,.135),(.0325,.150),(.029,.170),(.016,.196),(.0135,.200),(.0135,.206)],(0,0,0),pl,20); b.obrotowa([(.0135,.200),(.0158,.201),(.0158,.217),(.014,.219),(0,.219)],(0,0,0),na,18); W.append(b.zrob(kol))
    # ręczniki zwinięte
    for nz,k in (('bialy',(.86,.85,.80)),('zielony',(.20,.36,.13)),('szary',(.30,.31,.30))):
        b=B('recznik_'+nz); t=mat('frotte_'+nz,TX+'terry_cloth_k.jpg',TX+'terry_cloth_n.jpg',TX+'terry_cloth_o.jpg',k); R,L=.062,.34; N=22; M=8
        def p(i,j): al=2*math.pi*i/N; r=R*(1+.05*math.sin(3*al+j*.6)+(.10 if i%N==N-3 else 0)); y=(j/M-.5)*L; f=1-.10*abs(j/M*2-1)**6; return V((y,math.cos(al)*r*f,R*.92+math.sin(al)*r*f*.92))
        for i in range(N):
            for j in range(M): b.sciana([p(i,j),p(i,j+1),p(i+1,j+1),p(i+1,j)],[(j/M*1.6,i/N*1.8),((j+1)/M*1.6,i/N*1.8),((j+1)/M*1.6,(i+1)/N*1.8),(j/M*1.6,(i+1)/N*1.8)],t,True)
        # spirala na końcach
        for s_ in (-1,1):
            c=V((s_*L*.485,0,R*.92))
            for i in range(N): q=[c,p(i,0 if s_<0 else M),p(i+1,0 if s_<0 else M)]; q=q if s_>0 else [q[0],q[2],q[1]]; b.sciana(q,[(.5,.5),(.5+.4*math.cos(i),.5+.4*math.sin(i)),(.5+.4*math.cos(i+1),.5+.4*math.sin(i+1))],t,True)
        W.append(b.zrob(kol))
    # obrazy w ramach (tył na y=0, wisi na ścianie; środek w połowie)
    def rama(n,obr,sz,wy,gr=.045,gl=.03,sw=.5,m=None):
        b=B(n); d=m or ciemne(); t=mat('druk_'+n,GR+obr,sz=sw)
        b.sciana([(-sz/2,-gl*.55,-wy/2),(sz/2,-gl*.55,-wy/2),(sz/2,-gl*.55,wy/2),(-sz/2,-gl*.55,wy/2)],[(0,0),(1,0),(1,1),(0,1)],t)
        for s_ in (-1,1): b.klocek((s_*(sz/2+gr/2-.004),-gl/2,0),(gr,gl,wy+2*gr),d,1.2,s_+.3); b.klocek((0,-gl/2,s_*(wy/2+gr/2-.004)),(sz,gl,gr),d,1.2,s_*.4+.8)
        W.append(b.zrob(kol))
    for i in range(1,7): rama('plakat_%d'%i,'plakat_%d.jpg'%i,.71,1.0)
    rama('cennik','cennik.jpg',1.30,.975,.05,.035,.55); rama('mapa_scienna','mapa_scienna.jpg',2.2,1.804,.06,.04,.55)
    # potykacze z tablicą kredową (z obu stron)
    for nz in ('kreda_program','kreda_jeepy'):
        b=B(nz); d=ciemne(); t=mat('druk_'+nz,GR+nz+'.jpg',sz=.85); wy,sz=1.12,.70
        for s_ in (-1,1):
            R=mathutils.Matrix.Rotation(s_*math.radians(14),3,'X'); C=V((0,s_*.145,wy/2*math.cos(math.radians(14))+.02))
            f=[V((-sz/2,s_*.012,-wy/2+.06)),V((sz/2,s_*.012,-wy/2+.06)),V((sz/2,s_*.012,wy/2)),V((-sz/2,s_*.012,wy/2))]; f=[C+R@x for x in f]; uv=[(0,0),(1,0),(1,1),(0,1)]
            if s_>0: f=f[::-1]; uv=[(1,1),(0,1),(0,0),(1,0)] if False else [(0,1),(1,1),(1,0),(0,0)]
            b.sciana(f,uv,t)
            g=[V((-sz/2,-s_*.006,-wy/2+.06)),V((sz/2,-s_*.006,-wy/2+.06)),V((sz/2,-s_*.006,wy/2)),V((-sz/2,-s_*.006,wy/2))]; g=[C+R@x for x in g]; b.sciana(g if s_>0 else g[::-1],[(0,0),(.7,0),(.7,1),(0,1)],d)
            for x in (-1,1): b.klocek(C+R@V((x*(sz/2+.02),0,-.01)),(.045,.03,wy+.06),d,1.,x+s_,obr=R)
            for z in (-wy/2+.06,wy/2+.01): b.klocek(C+R@V((0,0,z)),(sz,.03,.045),d,1.,z,obr=R)
        W.append(b.zrob(kol))
    # stojak na ulotki (stoi na blacie albo podłodze): 3 rzędy po 3
    b=B('stojak_ulotek'); d=drewno(); ul=mat('ulotki',GR+'ulotki.jpg',sz=.35); pap=mat('papier',kol=(.86,.84,.78),sz=.8)
    for x in (-.21,.21): b.klocek((x,0,.29),(.018,.20,.58),d,1.3,x)
    b.klocek((0,.095,.29),(.42,.010,.58),d,1.3,.5)
    for r in range(3):
        y=.06-.055*r*1.0; z=.40-.185*r; b.klocek((0,y-.055,z+.02),(.40,.010,.055),d,1.3,r*.3); b.klocek((0,y-.02,z-.004),(.40,.08,.010),d,1.3,r*.5)
        for c in range(3):
            i=(r*3+c)%6; u0=(10+(i%3)*338)/1024; u1=(330+(i%3)*338)/1024; v1=1-(8+(i//3)*510)/1024; v0=1-(508+(i//3)*510)/1024; x=(c-1)*.128; w,h=.10,.156
            for k in range(3): 
                yy=y-.012-.006*k; q=[V((x-w/2,yy-.012,z+.004)),V((x+w/2,yy-.012,z+.004)),V((x+w/2,yy+.010,z+h)),V((x-w/2,yy+.010,z+h))]; b.sciana(q,[(u0,v0),(u1,v0),(u1,v1),(u0,v1)],ul); 
            b.klocek((x,y-.008,z+.05),(w*.98,.020,.09),pap,1.,0,0)
    W.append(b.zrob(kol))
    # paczka ulotek na blacie
    b=B('ulotki_stos')
    for i in range(6):
        a=(i-2.5)*.13; u0=(10+(i%3)*338)/1024; u1=(330+(i%3)*338)/1024; v1=1-(8+(i//3)*510)/1024; v0=1-(508+(i//3)*510)/1024; R=mathutils.Matrix.Rotation(-a*.6,3,'Z'); q=[R@V((x,y,.004+.0025*i))+V((a*.55,0,0)) for x,y in ((-.05,-.078),(.05,-.078),(.05,.078),(-.05,.078))]; b.sciana(q,[(u0,v0),(u1,v0),(u1,v1),(u0,v1)],ul)
    W.append(b.zrob(kol))
    # MAKIETA WYSPY: prawdziwe wysokości, zdjęcie z góry, dębowy stół
    T=np.load('/tmp/ter_nowy.npy'); b=B('makieta'); mk=mat('makieta',GR+'makieta.jpg',sz=.6); wo=mat('makieta_woda',kol=(.02,.20,.30),sz=.06); x0,z1=-620.,470.; w,h=1296.,1063.; N,M=150,123; S=2.6/w; g=np.zeros((M+1,N+1))
    for j in range(M+1):
        for i in range(N+1): x=x0+w*i/N; z=z1-h*j/M; g[j,i]=T[int(np.clip((z+1024)*2,0,4096)),int(np.clip((x+1024)*2,0,4096))]
    from scipy.ndimage import gaussian_filter; g=gaussian_filter(np.maximum(g,-6),.55)
    P=lambda i,j: V(((i/N-.5)*w*S,(.5-j/M)*h*S,.86+max(g[j,i],-6)*S*1.55))
    # oś x wyspy rośnie w prawo gracza patrzącego na północ; w pliku x jest odwrócone, więc makietę też odwracam
    Q=lambda i,j: V((-P(i,j).x,-P(i,j).y,P(i,j).z))
    for j in range(M):
        for i in range(N): b.sciana([Q(i,j),Q(i,j+1),Q(i+1,j+1),Q(i+1,j)][::-1],[(i/N,1-j/M),(i/N,1-(j+1)/M),((i+1)/N,1-(j+1)/M),((i+1)/N,1-j/M)][::-1],mk,True)
    sx,sy=w*S/2,h*S/2; d=drewno()
    for s_ in (-1,1): b.klocek((s_*(sx+.05),0,.80),(.10,2*sy+.20,.16),d,1.,s_+.2,.008); b.klocek((0,s_*(sy+.05),.80),(2*sx,.10,.16),d,1.,s_*.3+.7,.008)
    for a in (-1,1):
        for c in (-1,1): b.klocek((a*(sx-.02),c*(sy-.02),.36),(.13,.13,.72),d,1.,a+c*.4,.008)
    b.klocek((0,0,.70),(2*sx,2*sy,.03),d,1.,.1); W.append(b.zrob(kol)); return W
if __name__=='__main__':
    import sys,json; sys.path.insert(0,'/home/claude/ph/rob'); import katalog; kol,D=katalog.zrob_katalog(); W=wszystko(kol)
    for o in W: D[o.name]=[sum(len(p.vertices)-2 for p in o.data.polygons)]+[round(x,3) for x in o.dimensions]
    json.dump(D,open('/home/claude/ph/katalog.json','w'))
    bpy.ops.export_scene.gltf(filepath='/home/claude/ph/katalog.glb',export_format='GLB',export_image_format='JPEG',export_jpeg_quality=82,export_yup=True,export_apply=False,export_tangents=False,export_animations=False); print('PLIK',os.path.getsize('/home/claude/ph/katalog.glb')/1e6)
