"""Nowe trawniki, ścieżki, ziemia i błoto całego obozu. Działa na dowolnej wczytanej scenie (cały obóz albo wycinek w_*.blend).
podloze.py <widok> <szerokość> <próbki> po|przed [noc]"""
import sys; sys.path.insert(0,'/home/claude/blend/premium')
import bibl,os; from bibl import *
G=BAZA+'tex_grunt/'; X0,X1,Y0,Y1=-82,82,-160,85
class W:   # krótszy zapis węzłów materiału
    def __init__(s,nt): s.nt=nt
    def n(s,t,**k):
        q=s.nt.nodes.new(t)
        for a,v in k.items(): setattr(q,a,v)
        return q
    def l(s,a,b): s.nt.links.new(a,b)
    def w(s,q,i,v): s.l(v,q.inputs[i]) if hasattr(v,'is_output') else setattr(q.inputs[i],'default_value',v)
    def m(s,op,a,b=0,c=None,clamp=False):
        q=s.n('ShaderNodeMath',operation=op,use_clamp=clamp); s.w(q,0,a); s.w(q,1,b); c is not None and s.w(q,2,c); return q.outputs[0]
    def mr(s,v,a,b,c=0,d=1): q=s.n('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP'); s.w(q,0,v); s.w(q,1,a); s.w(q,2,b); s.w(q,3,c); s.w(q,4,d); return q.outputs[0]
    def mix(s,f,a,b,tryb='MIX'): q=s.n('ShaderNodeMix',data_type='RGBA',blend_type=tryb); s.w(q,0,f); s.w(q,6,a); s.w(q,7,b); return q.outputs[2]
    def mf(s,f,a,b): return s.m('MULTIPLY_ADD',f,s.m('SUBTRACT',b,a),a)
    def pos(s): return s.n('ShaderNodeNewGeometry').outputs['Position']
    def map(s,v,sk,ob=0,prz=(0,0,0)): q=s.n('ShaderNodeMapping'); s.l(v,q.inputs[0]); q.inputs['Scale'].default_value=(sk,sk,1); q.inputs['Rotation'].default_value=(0,0,ob); q.inputs['Location'].default_value=prz; return q.outputs[0]
    def obr(s,f,v,dane=False,ext='REPEAT'):
        q=s.n('ShaderNodeTexImage',extension=ext); q.image=s.plik(f if '/' in f else G+f,dane); s.l(v,q.inputs[0]); return q.outputs[0]
    def plik(s,f,dane):   # ta sama grafika jako kolor i jako wysokość to dwa osobne wczytania
        n=('dane · ' if dane else 'kolor · ')+f[-50:]
        if n not in bpy.data.images: i=bpy.data.images.load(f,check_existing=False); i.name=n; dane and setattr(i.colorspace_settings,'name','Non-Color'); return i
        return bpy.data.images[n]
    def szum(s,v,sk,det=4,ro=.55): q=s.n('ShaderNodeTexNoise'); s.l(v,q.inputs['Vector']); q.inputs['Scale'].default_value=sk; q.inputs['Detail'].default_value=det; q.inputs['Roughness'].default_value=ro; return q.outputs[0]
    def rozdz(s,c): q=s.n('ShaderNodeSeparateColor'); s.l(c,q.inputs[0]); return q.outputs
    def warstwa(s,p,f,h,bok,z):
        """Ta sama tekstura w dwóch obrotach i skalach, przełączana miękkim szumem — nie widać powtarzania."""
        a,b=s.map(p,1/bok,.0),s.map(p,1/(bok*1.31),2.13+z,(z*3.1,z*1.7,0)); k=s.mr(s.szum(p,.42,2),.44,.56); c=s.mix(k,s.obr(f,a),s.obr(f,b)); hh=s.mix(k,s.obr(h,a,True),s.obr(h,b,True)); return c,s.rozdz(hh)[0]
def mat_grunt():
    a=bpy.data.materials.new('grunt obozu'); a.use_nodes=True; w=W(a.node_tree); b=bsdf(a); p=w.pos(); xyz=w.n('ShaderNodeSeparateXYZ'); w.l(p,xyz.inputs[0]); cu=w.n('ShaderNodeCombineXYZ'); w.l(w.mr(xyz.outputs[0],X0,X1) if 0 else w.m('DIVIDE',w.m('SUBTRACT',xyz.outputs[0],X0),X1-X0),cu.inputs[0]); w.l(w.m('DIVIDE',w.m('SUBTRACT',xyz.outputs[1],Y0),Y1-Y0),cu.inputs[1])
    mp=w.rozdz(w.obr('mapa_a.png',cu.outputs[0],True,'EXTEND')); mk=w.rozdz(w.obr('mapa_mokre.png',cu.outputs[0],True,'EXTEND'))[0]; ru=w.rozdz(w.obr('mapa_ruch.png',cu.outputs[0],True,'EXTEND')); vc=w.n('ShaderNodeVertexColor',layer_name='Kolor'); v=w.rozdz(vc.outputs[0]); far=w.m('MAXIMUM',w.mr(w.m('ABSOLUTE',xyz.outputs[0]),X1-7,X1-1),w.m('MAXIMUM',w.mr(xyz.outputs[1],Y0+7,Y0+1),w.mr(xyz.outputs[1],Y1-6,Y1-1))); sz=w.szum(p,.9,5,.62); lk=w.mr(xyz.outputs[1],-112,-122)   # daleko: łąka na południu, ściółka na północy
    wT=w.mf(far,mp[0],w.m('MULTIPLY',lk,w.mr(w.m('ADD',v[1],w.m('MULTIPLY_ADD',sz,.5,-.25)),.25,.6))); wZ=w.mf(far,mp[1],w.m('MULTIPLY',v[2],lk)); wK=w.mf(far,mp[2],0.0)
    n1,n2,n3=w.szum(p,.11,4),w.szum(p,.5,5,.6),w.szum(p,3.2,5,.62)
    cS,hS=w.warstwa(p,BAZA+'exp/tekstury/t0321.jpg',BAZA+'exp/tekstury/t0321.jpg',2.4,.3); cS=w.mix(1.0,cS,(1.55,1.35,1.12,1),'MULTIPLY')
    cZ,hZ=w.warstwa(p,'ziemia_kolor.jpg','ziemia_wys.png',3.0,.0); cZ=w.mix(1.0,cZ,(.88,.84,.80,1),'MULTIPLY'); cZ=w.mix(w.mr(n2,.35,.72,0,.45),cZ,w.mix(1.0,cZ,(.60,.55,.50,1),'MULTIPLY'))
    cK,hK=w.warstwa(p,'zwir_kolor.jpg','zwir_wys.png',2.0,.5); cT,hT=w.warstwa(p,'trawa_kolor.jpg','trawa_wys.png',2.6,.9)
    cT=w.mix(w.mr(n1,.40,.66,0,.75),cT,w.mix(1.0,cT,(1.42,1.20,.92,1),'MULTIPLY')); cT=w.mix(w.m('MULTIPLY',ru[1],.45),cT,w.mix(1.0,cT,(1.5,1.22,1.0,1),'MULTIPLY')); cT=w.mix(w.mr(n2,.55,.80,0,.6),cT,w.mix(1.0,cT,(.66,.74,.72,1),'MULTIPLY'))
    def wch(waga,hg,hd,ostro=3.2,wp=.9): return w.m('MULTIPLY_ADD',w.m('SUBTRACT',waga,.5),ostro,w.m('ADD',.5,w.m('MULTIPLY',w.m('ADD',w.m('SUBTRACT',hg,hd),w.m('MULTIPLY_ADD',n3,1.1,-.55)),wp)),True)
    f=wch(wZ,hZ,hS); c=w.mix(f,cS,cZ); h=w.mf(f,w.m('MULTIPLY',hS,.016),w.m('MULTIPLY',hZ,.024)); hr=w.mf(f,hS,hZ)
    f=wch(wK,hK,hr,4); c=w.mix(f,c,cK); h=w.mf(f,h,w.m('MULTIPLY_ADD',hK,.018,.004)); hr=w.mf(f,hr,hK)
    f=wch(wT,hT,hr,3.6,.8); c=w.mix(f,c,cT); h=w.mf(f,h,w.m('MULTIPLY_ADD',hT,.022,.006))
    dol=w.m('SUBTRACT',1.0,w.m('MULTIPLY',f,.85)); wil=w.m('MULTIPLY',w.mr(mk,.12,.55),dol); kal=w.m('MULTIPLY',w.mr(w.m('SUBTRACT',mk,w.m('MULTIPLY',hZ,.62)),.22,.34),dol)   # wilgotna ziemia i stojąca woda w dołkach
    c=w.mix(wil,c,w.mix(1.0,c,(.40,.36,.33,1),'MULTIPLY')); c=w.mix(w.m('MULTIPLY',kal,.72),c,(.018,.014,.010,1)); h=w.mf(kal,h,.0105); w.l(c,b.inputs['Base Color']); w.l(w.mf(kal,w.mf(wil,.93,.46),.035),b.inputs['Roughness']); b.inputs['Specular IOR Level'].default_value=.35
    bu=w.n('ShaderNodeBump'); bu.inputs['Strength'].default_value=1; bu.inputs['Distance'].default_value=1; w.l(h,bu.inputs['Height']); w.l(bu.outputs[0],b.inputs['Normal']); return a
def mat_plyty():
    a=bpy.data.materials.new('ścieżka z kamienia polnego'); a.use_nodes=True; w=W(a.node_tree); b=bsdf(a); p=w.pos(); u=w.map(p,1/3.6,0,(.13,.31,0)); c=w.obr('plyty_kolor.jpg',u); h=w.rozdz(w.obr('plyty_wys.png',u,True))[0]; r=w.obr('plyty_chrop.jpg',u,True); n1,n2,n3=w.szum(p,.16,4),w.szum(p,.75,5,.62),w.szum(p,9,4)
    cZ,hZ=w.warstwa(p,'ziemia_kolor.jpg','ziemia_wys.png',3.0,.0); c=w.mix(w.mr(n1,.38,.66,0,.8),c,w.mix(1.0,c,(1.16,1.08,.96,1),'MULTIPLY')); c=w.mix(w.mr(n2,.56,.78,0,.55),c,w.mix(1.0,c,(.62,.58,.54,1),'MULTIPLY')); br=w.m('MULTIPLY_ADD',w.m('SUBTRACT',w.m('ADD',w.mr(n2,.42,.70,0,.52),w.m('MULTIPLY',n3,.16)),h),5.0,0,True)   # naniesiona ziemia w zagłębieniach
    c=w.mix(br,c,cZ); c=w.mix(1.0,c,(.86,.84,.80,1),'MULTIPLY'); hh=w.m('MAXIMUM',w.m('MULTIPLY',h,.030),w.m('MULTIPLY',br,.012)); w.l(c,b.inputs['Base Color']); w.l(w.mf(br,w.rozdz(r)[0],.93),b.inputs['Roughness']); bu=w.n('ShaderNodeBump'); bu.inputs['Strength'].default_value=1; bu.inputs['Distance'].default_value=1; w.l(hh,bu.inputs['Height']); w.l(bu.outputs[0],b.inputs['Normal']); return a
def mat_zerdz():
    a=bpy.data.materials.new('żerdź z resztkami kory'); a.use_nodes=True; w=W(a.node_tree); b=bsdf(a); u=w.n('ShaderNodeUVMap').outputs[0]; m=w.n('ShaderNodeMapping'); w.l(u,m.inputs[0]); m.inputs['Scale'].default_value=(26,2.2,1); wl=w.szum(m.outputs[0],1.0,6,.62); p=w.pos(); n1,n2=w.szum(p,2.6,5,.6),w.szum(p,.35,3); ko=w.mr(w.szum(p,4.2,5,.68),.50,.56)
    c=w.mix(w.mr(wl,.30,.70),(*lin('#4a3d2f'),1),(*lin('#95836a'),1)); c=w.mix(w.mr(n2,.38,.62,0,.6),c,(*lin('#8c8578'),1)); c=w.mix(ko,c,w.mix(w.mr(n1,.35,.65),(*lin('#2e241b'),1),(*lin('#54432f'),1))); xyz=w.n('ShaderNodeSeparateXYZ'); w.l(w.n('ShaderNodeNewGeometry').outputs['Normal'],xyz.inputs[0]); c=w.mix(w.m('MULTIPLY',w.mr(w.szum(p,1.3,4),.52,.68),w.mr(xyz.outputs[2],.1,.8,0,.7)),c,(*lin('#5a6130'),1)); w.l(c,b.inputs['Base Color']); b.inputs['Roughness'].default_value=.92; b.inputs['Specular IOR Level'].default_value=.2
    bu=w.n('ShaderNodeBump'); bu.inputs['Strength'].default_value=1; bu.inputs['Distance'].default_value=1; w.l(w.m('ADD',w.m('MULTIPLY',wl,.007),w.m('MULTIPLY',ko,.006)),bu.inputs['Height']); w.l(bu.outputs[0],b.inputs['Normal']); return a
def bez_poprzecznych(z,os,s,a,b,krok=.2):
    """Na skrzyżowaniach ścieżek żerdź nie może leżeć w poprzek przejścia: wycina odcinki, które mają chodnik po obu stronach."""
    import cv2
    if not hasattr(bez_poprzecznych,'m'):
        S=16; T=z['sciezka']; m=np.zeros((int((Y1-Y0)*S),int((X1-X0)*S)),np.uint8)
        for t in np.round(np.stack([(T[:,:,0]-X0)*S,(Y1-T[:,:,1])*S],-1)).astype(np.int32): cv2.fillConvexPoly(m,t,1)
        bez_poprzecznych.m=(m,S)
    m,S=bez_poprzecznych.m; jest=lambda x,y: 0<=int((Y1-y)*S)<m.shape[0] and 0<=int((x-X0)*S)<m.shape[1] and m[int((Y1-y)*S),int((x-X0)*S)]>0
    n=max(1,round((b-a)/krok)); W_=[]
    for i in range(n):
        p,q=a+(b-a)*i/n,a+(b-a)*(i+1)/n; c=(p+q)/2; o=all(jest(*((s+d,c) if os=='y' else (c,s+d))) for d in (-.32,.32))
        if o: continue
        if W_ and abs(W_[-1][1]-p)<1e-6: W_[-1][1]=q
        else: W_.append([p,q])
    return [tuple(k) for k in W_ if k[1]-k[0]>.35]
def obrzeza(z,gdzie=None):
    """Zamiast płaskich listewek: okorowane żerdzie wkopane do połowy, przytrzymane kołkami."""
    T=z['obrzeze']; T=T[T[:,:,2].max(1)<.075]; T=T[T[:,:,2].min(1)>.05]; pion,poz={}, {}
    for a,b in zip(T[0::2],T[1::2]):
        q=np.concatenate([a,b]); x0,y0=q[:,0].min(),q[:,1].min(); x1,y1=q[:,0].max(),q[:,1].max()
        if x1-x0<.12 and y1-y0>.2: pion.setdefault(round((x0+x1)/2,2),[]).append((y0,y1))
        elif y1-y0<.12 and x1-x0>.2: poz.setdefault(round((y0+y1)/2,2),[]).append((x0,x1))
    r=random.Random(5); od=[]
    for D,os in ((pion,'y'),(poz,'x')):
        for s,L in D.items():
            L.sort(); A,B_=L[0]; C=[]
            for a,b in L[1:]:
                if a<=B_+.12: B_=max(B_,b)
                else: C.append((A,B_)); A,B_=a,b
            C.append((A,B_)); C=[k for a,b in C for k in bez_poprzecznych(z,os,s,a,b)]
            for a,b in C:
                n=max(1,round((b-a)/2.6)); c=[a]+[a+(b-a)*(i+r.uniform(-.16,.16))/n for i in range(1,n)]+[b]; od+=[(os,s,c[i],c[i+1]) for i in range(n)]
    dr=mat_zerdz(); cz=przekroj(); bm=bmesh.new(); uv=bm.loops.layers.uv.verify(); ile=0
    def zerdz(p,q,r0,seg=10,cz_=.35):   # nierówny pień: sęki, lekkie wygięcie, zwężenie
        d=q-p; L=d.length; d.normalize(); u=d.orthogonal().normalized(); v=d.cross(u); n=max(2,int(L/cz_)); K=[]; o1,o2=r.uniform(0,99),r.uniform(-.012,.012)
        for i in range(n+1):
            t=i/n; c=p+d*L*t+u*o2*math.sin(t*3.14)+v*.006*math.sin(t*7+o1); ra=r0*(1-.10*t)*(.86 if i in (0,n) else 1); K.append([bm.verts.new(c+(u*math.cos(a)+v*math.sin(a))*ra*(1+.16*noise.noise((math.cos(a)*1.3+o1,math.sin(a)*1.3,t*L*1.6)))) for a in (6.2832*j/seg for j in range(seg))])
        for i in range(n):
            for j in range(seg):
                f=bm.faces.new((K[i][j],K[i][(j+1)%seg],K[i+1][(j+1)%seg],K[i+1][j])); f.smooth=True
                for l,(jj,ii) in zip(f.loops,((j,i),(j+1,i),(j+1,i+1),(j,i+1))): l[uv].uv=(jj/seg*.5+o1,ii*L/n+o1)
        bm.faces.new(K[0][::-1]); bm.faces.new(K[-1])
    for os,s,a,b in od:
        m=(s,(a+b)/2) if os=='y' else ((a+b)/2,s)
        if gdzie and not gdzie(*m): continue
        g=ziemia(*m); d=r.uniform(-.018,.018); f=lambda t,o,hh: Vector((s+o,t,g+hh)) if os=='y' else Vector((t,s+o,g+hh)); q=r.uniform(.060,.084); k=(f(a+.015,d,.022+r.uniform(-.012,.012)),f(b-.015,-d,.022+r.uniform(-.012,.012))); zerdz(*(k if r.random()<.5 else k[::-1]),q); ile+=1
        for t in (a+.22,b-.22):
            if b-a>1 and r.random()<.6: k=r.choice((-1,1))*.098; zerdz(f(t,k,-.05),f(t+r.uniform(-.02,.02),k*1.08,r.uniform(.075,.115)),.022,7,.1)
    import sciezki
    for a,b in sciezki.nowe_obrzeza():
        if gdzie and not gdzie(*a): continue
        zerdz(Vector((*a,ziemia(*a)+.024)),Vector((*b,ziemia(*b)+.024)),r.uniform(.062,.080)); ile+=1
    czola(bm); kon(bm,'Obrzeże z żerdzi',[dr,cz]); return ile
def mapa_px(): return np.load(BAZA+'grunt_bliska.npy')
def zajete(x,y):
    if not hasattr(zajete,'Z'): zajete.Z=np.load(BAZA+'grunt_zajete.npy')
    Z=zajete.Z; return Z[((Y1-y)*12.5).astype(int).clip(0,Z.shape[0]-1),((x-X0)*12.5).astype(int).clip(0,Z.shape[1]-1)]
def probka(I,x,y,k): i=((Y1-y)*12.5).astype(int).clip(0,I.shape[0]-1); j=((x-X0)*12.5).astype(int).clip(0,I.shape[1]-1); return I[i,j,k]/255
def siew(nazwa,P,siatki,skala,odch=.12):
    """Tysiące źdźbeł/liści jako punkty z kopiami (węzły geometrii) — lekkie dla pamięci."""
    kl=bpy.data.collections.new('wzory '+nazwa)
    for i,m in enumerate(siatki): kl.objects.link(bpy.data.objects.new(f'{nazwa} wzór {i}',m))
    me=bpy.data.meshes.new(nazwa); me.from_pydata(P,[],[]); o=dodaj(nazwa,me); n=len(P); rg=np.random.default_rng(len(P)); at=me.attributes.new('sk','FLOAT','POINT'); at.data.foreach_set('value',np.asarray(skala,np.float32)); at=me.attributes.new('ob','FLOAT_VECTOR','POINT'); q=np.column_stack([rg.normal(0,odch,n),rg.normal(0,odch,n),rg.uniform(0,6.283,n)]).astype(np.float32); at.data.foreach_set('vector',q.ravel())
    ng=bpy.data.node_groups.new('siew '+nazwa,'GeometryNodeTree'); ng.interface.new_socket('Geometria',in_out='INPUT',socket_type='NodeSocketGeometry'); ng.interface.new_socket('Geometria',in_out='OUTPUT',socket_type='NodeSocketGeometry'); N=ng.nodes.new; L=ng.links.new; gi,go=N('NodeGroupInput'),N('NodeGroupOutput'); ci=N('GeometryNodeCollectionInfo'); ci.inputs[0].default_value=kl; ci.inputs[1].default_value=True; ci.inputs[2].default_value=True; mp=N('GeometryNodeMeshToPoints'); ip=N('GeometryNodeInstanceOnPoints'); ip.inputs['Pick Instance'].default_value=True; s=N('GeometryNodeInputNamedAttribute'); s.data_type='FLOAT'; s.inputs[0].default_value='sk'; r=N('GeometryNodeInputNamedAttribute'); r.data_type='FLOAT_VECTOR'; r.inputs[0].default_value='ob'
    L(gi.outputs[0],mp.inputs[0]); L(mp.outputs[0],ip.inputs['Points']); L(ci.outputs[0],ip.inputs['Instance']); L(next(x for x in s.outputs if x.enabled),ip.inputs['Scale']); L(next(x for x in r.outputs if x.enabled),ip.inputs['Rotation']); L(ip.outputs[0],go.inputs[0]); m=o.modifiers.new('siew','NODES'); m.node_group=ng; return o
def mat_zdzbla():
    a=bpy.data.materials.new('źdźbła trawnika'); a.use_nodes=True; w=W(a.node_tree); b=bsdf(a); vc=w.n('ShaderNodeVertexColor',layer_name='Kolor'); p=w.pos(); oi=w.n('ShaderNodeObjectInfo').outputs['Random']; c=w.mix(w.mr(w.szum(p,.11,4),.40,.66,0,.75),vc.outputs[0],w.mix(1.0,vc.outputs[0],(1.42,1.20,.92,1),'MULTIPLY')); q=w.mr(oi,0,1,.78,1.2); cc=w.n('ShaderNodeCombineColor'); [w.l(q,cc.inputs[i]) for i in range(3)]; c=w.mix(1.0,c,cc.outputs[0],'MULTIPLY'); w.l(c,b.inputs['Base Color']); b.inputs['Roughness'].default_value=.55; b.inputs['Specular IOR Level'].default_value=.3; tr=w.n('ShaderNodeBsdfTranslucent'); w.l(c,tr.inputs[0]); mx=w.n('ShaderNodeMixShader'); mx.inputs[0].default_value=.32; w.l(b.outputs[0],mx.inputs[1]); w.l(tr.outputs[0],mx.inputs[2]); w.l(mx.outputs[0],next(x for x in a.node_tree.nodes if x.type=='OUTPUT_MATERIAL').inputs[0]); return a
def kepki(ma):
    Z=[lin(c) for c in ('#6c7a35','#5d6b2e','#7a8640','#52612a','#667533')]; S=[lin(c) for c in ('#a3945c','#b0a06a','#8b7e4d')]; r=random.Random(3)
    def k(n,h0,roz,sz,such=.1):
        V,Fc,C=[],[],[]
        for _ in range(n):
            a=r.uniform(0,6.283); q=roz*math.sqrt(r.random()); h=h0*r.uniform(.5,1.15); prz=h*r.uniform(.2,.75); d=(math.cos(a+r.uniform(-1.2,1.2)),math.sin(a+r.uniform(-1.2,1.2))); x,y=math.cos(a)*q,math.sin(a)*q; s=sz*r.uniform(.7,1.3); c=r.choice(S if r.random()<such else Z); i=len(V)
            for t,g in ((0,1),(.45,.85),(1,.05)): X,Y,ZZ=x+d[0]*prz*t*t,y+d[1]*prz*t*t,h*(t-.15*t*t); V+=[(X+d[1]*s*g,Y-d[0]*s*g,ZZ),(X-d[1]*s*g,Y+d[0]*s*g,ZZ)]; f=.36+.74*t; C+=[(c[0]*f,c[1]*f,c[2]*f,1)]*2
            Fc+=[(i,i+1,i+3,i+2),(i+2,i+3,i+5,i+4)]
        me=bpy.data.meshes.new('kępka'); me.from_pydata(V,[],Fc); ca=me.color_attributes.new('Kolor','FLOAT_COLOR','POINT'); ca.data.foreach_set('color',np.array(C,np.float32).ravel()); me.materials.append(ma); [setattr(f,'use_smooth',True) for f in me.polygons]; return me
    return [k(34,.062,.115,.0026) for _ in range(5)],[k(30,.17,.085,.0032,.22) for _ in range(4)]+[k(18,.27,.06,.0034,.35) for _ in range(2)]
def liscie():
    L=[]; r=random.Random(9)
    for h in ('#7d5a2c','#8f6b33','#6a4a26','#94803e'):
        a=bpy.data.materials.new('liść '+h); a.use_nodes=True; bsdf(a).inputs['Base Color'].default_value=(*lin(h),1); bsdf(a).inputs['Roughness'].default_value=.75; V=[(0,-.035,.002)]; 
        for t in (.25,.55,.8): V+=[(-.021*math.sin(t*3.1),-.035+.075*t,.006+r.uniform(0,.008)),(.021*math.sin(t*3.1),-.035+.075*t,.006+r.uniform(0,.008))]
        V.append((0,.043,r.uniform(.002,.012))); me=bpy.data.meshes.new('liść'); me.from_pydata(V,[],[(0,2,1),(1,2,4,3),(3,4,6,5),(5,6,7)]); me.materials.append(a); L.append(me)
    return L
def zasiej(kam,cel,zasieg=34,pol=50,gest=58):
    """Trawnik 3D tam, gdzie patrzy kamera; gęstość z mapy gruntu, wyższa trawa przy ścianach, słupkach i drzewach."""
    I=mapa_px(); rg=np.random.default_rng(4); a0=math.atan2(cel[1]-kam[1],cel[0]-kam[0]); K,Wy=kepki(mat_zdzbla()); dl=bibl.bvh
    n=int(math.radians(2*pol)*zasieg**2/2*gest); d=zasieg*rg.random(n)**.72; a=a0+np.radians(rg.uniform(-pol,pol,n)); x,y=kam[0]+np.cos(a)*d,kam[1]+np.sin(a)*d; w=probka(I,x,y,0); ob=(abs(x)<X1-1)&(y>Y0+1)&(y<Y1-1)
    ok=ob&(rg.random(n)<np.clip((w-.32)*1.7,0,1)*np.clip((zasieg-d)/14,0,1))&~zajete(x,y); x,y,w=x[ok],y[ok],w[ok]; Z_=np.array([ziemia(a_,b_) for a_,b_ in zip(x,y)]); siew('Trawa niska',np.column_stack([x,y,Z_]).tolist(),K,(.62+.75*w*rg.random(len(x))+.12))
    m=n//5; d=zasieg*rg.random(m)**.72; a=a0+np.radians(rg.uniform(-pol,pol,m)); x,y=kam[0]+np.cos(a)*d,kam[1]+np.sin(a)*d; w=probka(I,x,y,0); sr=sum(probka(I,x+u,y+v,0) for u,v in ((.35,0),(-.35,0),(0,.35),(0,-.35)))/4; br=np.clip(1-abs(sr-.42)*3,0,1); ok=(abs(x)<X1-1)&(y>Y0+1)&(y<Y1-1)&(rg.random(m)<np.where(w>.1,br*.36+.012,br*.05))&~zajete(x,y); x,y=x[ok],y[ok]; siew('Trawa wysoka',np.column_stack([x,y,[ziemia(a_,b_) for a_,b_ in zip(x,y)]]).tolist(),Wy,rg.uniform(.5,1.1,len(x)))
    m=int(zasieg*zasieg*1.6); d=zasieg*rg.random(m)**.6; a=a0+np.radians(rg.uniform(-pol,pol,m)); x,y=kam[0]+np.cos(a)*d,kam[1]+np.sin(a)*d; ok=rg.random(m)<.22+.6*np.array([noise.noise((u*.35,v*.35,3))>.12 for u,v in zip(x,y)]); x,y=x[ok],y[ok]; hs=[]
    dg=bpy.context.evaluated_depsgraph_get(); sciezka=[o for o in bpy.data.objects if 'owner-slab-tiles' in o.name or 'Geometria · owner-slab' in o.get('unity_sciezka','')]; sb=[BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[tuple(p.vertices) for p in o.data.polygons]) for o in sciezka]
    for u,v in zip(x,y):
        q=[t.ray_cast(Vector((u,v,2)),Vector((0,0,-1)),3)[0] for t in sb]; q=[k.z for k in q if k]; hs.append(max(q+[ziemia(u,v)+.012]) if 1 else 0)
    siew('Liście',np.column_stack([x,y,np.array(hs)+.004]).tolist(),liscie(),rg.uniform(.7,1.35,len(x)),.35); print('kępek',n,'liści',len(x),flush=True)
def nowy_grunt(kam=None,cel=None):
    import sciezki; z=dict(np.load(BAZA+'mapa.npz')); z['sciezka'],z['obrzeze']=sciezki.popraw(z); gg=[o for o in bpy.data.objects if 'Podłoże — trawnik' in o.get('unity_sciezka','')]
    for o in gg: o.data=o.data.copy(); o.data.materials.clear(); o.data.materials.append(mat_grunt())
    pl=mat_plyty(); n=0
    for o in list(bpy.data.objects):
        s=o.get('unity_sciezka','')
        if '/Leśne dojścia' in s and 'owner-slab' in s: o.data=o.data.copy(); o.data.materials.clear(); o.data.materials.append(pl); n+=1; bm=bmesh.new(); bm.from_mesh(o.data); mw=o.matrix_world; bmesh.ops.delete(bm,geom=[f for f in bm.faces if any(a<c.x<b and d<c.y<e for c in (mw@f.calc_center_median(),) for a,b,d,e in sciezki.USUN_PL)],context='FACES'); bm.to_mesh(o.data); bm.free()
        elif ('/Leśne dojścia' in s and s.endswith('wood')) or o.name.startswith(('Trawa','Paproć')): bpy.data.objects.remove(o)
    T=sciezki.nowe(); me=bpy.data.meshes.new('nowe kawałki ścieżki'); me.from_pydata(T.reshape(-1,3).tolist(),[],[(i,i+1,i+2) for i in range(0,len(T)*3,3)]); me.materials.append(pl); dodaj('Nowe kawałki ścieżki',me)
    k=obrzeza(z,(lambda x,y:math.hypot(x-kam[0],y-kam[1])<75) if kam else None); print('ścieżek',n,'żerdzi',k,flush=True)
    zd=mat_zerdz()   # stare żółte słupy latarni: to samo surowe drewno co obrzeża
    for o in bpy.data.objects:
        if '/Latarnie przy trasach' in o.get('unity_sciezka','') and 'słup z drewna' in o.name: o.data=o.data.copy(); o.data.materials.clear(); o.data.materials.append(zd)
    oswietlenie(kam)
    if kam: zasiej(kam,cel)
def oswietlenie(kam=None):
    """Wieczorem świecą też stare latarnie przy ścieżkach i bieżni; plac zawracania dostaje cztery maszty."""
    n=0
    for o in list(bpy.data.objects):
        if '/Latarnie przy trasach' not in o.get('unity_sciezka','') or not o.name.startswith('Oprawa obozowa'): continue
        c=sum((o.matrix_world@Vector(b) for b in o.bound_box),Vector())/8
        if kam and math.hypot(c.x-kam[0],c.y-kam[1])>75: continue
        l=bpy.data.lights.new('latarnia','SPOT'); l.energy=210; l.color=(1,.74,.46); l.spot_size=math.radians(138); l.spot_blend=.8; l.shadow_soft_size=.07; q=bpy.data.objects.new('latarnia',l); q.location=c-Vector((0,0,.31)); bibl.kol.objects.link(q); n+=1
        b=bmesh.new(); bmesh.ops.create_uvsphere(b,u_segments=12,v_segments=8,radius=.055,matrix=Matrix.Translation(c-Vector((0,0,.235)))); kon(b,'Żarówka latarni',mat('szkło lampy','#000000',1,0,'#FFD9A0',9),True)
    for p,cel in (((-15.8,-81.2),(-7,-89)),((-15.0,-107.3),(-7,-99.5)),((8.6,-112.9),(3.5,-103)),((21.2,-79.9),(17,-90))):
        if not kam or math.hypot(p[0]-kam[0],p[1]-kam[1])<90: maszt(p,cel,5.2,750,.4,2,1.0,92)
    print('latarni',n,flush=True)
def wczytaj(w):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    with bpy.data.libraries.load(BAZA+f'lekkie/w_{w}.blend') as (zz,do): do.objects=zz.objects; do.worlds=zz.worlds
    sc=bpy.context.scene; [sc.collection.objects.link(o) for o in bpy.data.objects if not o.library]; sc.world=next(q for q in do.worlds if q); bibl.kol=bpy.data.collections.new('PREMIUM · grunt'); sc.collection.children.link(bibl.kol); bpy.context.view_layer.update(); random.seed(5)
    if not any(o.type=='LIGHT' and o.data.type=='SUN' for o in bpy.data.objects): q=bpy.data.objects.new('Słońce',bpy.data.lights.new('Słońce','SUN')); sc.collection.objects.link(q)
    bibl.gr=next(o for o in bpy.data.objects if 'Podłoże — trawnik' in o.get('unity_sciezka','')); bibl.bvh=BVHTree.FromPolygons([bibl.gr.matrix_world@v.co for v in bibl.gr.data.vertices],[tuple(p.vertices) for p in bibl.gr.data.polygons]); return sc
if __name__=='__main__':
    from kamery import KAM; w,sz,sp,tr=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),sys.argv[4]; t0=time.time(); bpy._bez_pamieci=True; sc=wczytaj(w); print('wczytane',len(bpy.data.objects),round(time.time()-t0),'s',flush=True)
    if tr=='po': nowy_grunt(KAM[w][0],KAM[w][1]); print('grunt',round(time.time()-t0),'s',flush=True)
    sc.render.use_simplify=True; sc.cycles.texture_limit_render='1024' if os.environ.get('LEKKO') else '2048'
    if 'noc' in sys.argv: noc(1.0); niebo(1.8); e=1.35
    else: slonce(-125,34,3.8,(1,.86,.68)); e=-.1
    render(BAZA+f"v/gr_{w}_{tr}{'_noc' if 'noc' in sys.argv else ''}.jpg",*KAM[w],sz,sp,.62,e)
