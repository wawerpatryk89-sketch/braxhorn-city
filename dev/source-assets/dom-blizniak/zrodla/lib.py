import bpy, bmesh, math, random, os
import numpy as np
from mathutils import Matrix, Vector, Euler
TEX='/home/claude/work/tex/'
RNG=random.Random(5)
M={}           # materiały
GRAIN=set()    # materiały z kierunkiem słojów
def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
def col(name,parent=None):
    c=bpy.data.collections.get(name)
    if not c:
        c=bpy.data.collections.new(name); (parent or bpy.context.scene.collection).children.link(c)
    return c
# ---------- materiały
def img(f,nc=False):
    i=bpy.data.images.load(TEX+f,check_existing=True)
    if nc: i.colorspace_settings.name='Non-Color'
    return i
def _base(name):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree
    return m,nt,nt.nodes['Principled BSDF']
def simple(name,c,rough=.5,metal=0,coat=0,emit=0,ec=None,bump=0,bscale=400,spec=.5,sss=0,trans=0,alpha=1):
    m,nt,b=_base(name); b.inputs['Base Color'].default_value=(*c,1); b.inputs['Roughness'].default_value=rough
    b.inputs['Metallic'].default_value=metal; b.inputs['Coat Weight'].default_value=coat; b.inputs['Coat Roughness'].default_value=.08
    b.inputs['Specular IOR Level'].default_value=spec; b.inputs['Subsurface Weight'].default_value=sss; b.inputs['Transmission Weight'].default_value=trans
    if emit: b.inputs['Emission Color'].default_value=(*(ec or c),1); b.inputs['Emission Strength'].default_value=emit
    if bump:
        t=nt.nodes.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value=bscale; t.inputs['Detail'].default_value=3
        tc=nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(tc.outputs['Object'],t.inputs['Vector'])
        bp=nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=bump; bp.inputs['Distance'].default_value=.002
        nt.links.new(t.outputs[0],bp.inputs['Height']); nt.links.new(bp.outputs[0],b.inputs['Normal'])
    M[name]=m; m.diffuse_color=(*c,1); return m
def pbr(name,tex,size,tint=None,sat=1,val=1,nstr=1,rmul=1,radd=0,rot=0,grain=False,island=0,macro=0,mscale=.35,metal=0,coat=0,sheen=0,exts=('diff','nor','rough'),gamma=1,tintmode='MULTIPLY'):
    """Materiał PBR z tekstur 4K. size = rozmiar kafla w metrach; UV siatek są w metrach."""
    m,nt,b=_base(name); N=nt.nodes; L=nt.links
    tc=N.new('ShaderNodeTexCoord'); mp=N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(1/size,1/size,1); mp.inputs['Rotation'].default_value=(0,0,rot)
    L.new(tc.outputs['UV'],mp.inputs['Vector'])
    def im(s,nc):
        n=N.new('ShaderNodeTexImage'); n.image=img(f'{tex}_{s}_4k.jpg',nc); L.new(mp.outputs[0],n.inputs['Vector']); n.label=s; return n
    c=im('diff',False).outputs['Color']
    if sat!=1 or val!=1:
        h=N.new('ShaderNodeHueSaturation'); h.inputs['Saturation'].default_value=sat; h.inputs['Value'].default_value=val; L.new(c,h.inputs['Color']); c=h.outputs[0]
    if gamma!=1:
        g=N.new('ShaderNodeGamma'); g.inputs[1].default_value=gamma; L.new(c,g.inputs[0]); c=g.outputs[0]
    def mix(mode,fac,a,bc):
        x=N.new('ShaderNodeMix'); x.data_type='RGBA'; x.blend_type=mode; x.inputs[0].default_value=fac if not hasattr(fac,'links') else 1
        if hasattr(fac,'links'): L.new(fac,x.inputs[0])
        L.new(a,x.inputs[6]); 
        if isinstance(bc,tuple): x.inputs[7].default_value=(*bc,1)
        else: L.new(bc,x.inputs[7])
        return x.outputs[2]
    if tint: c=mix(tintmode,1,c,tint)
    if island:
        g=N.new('ShaderNodeNewGeometry'); r=N.new('ShaderNodeMapRange'); r.inputs[3].default_value=1-island; r.inputs[4].default_value=1+island
        L.new(g.outputs['Random Per Island'],r.inputs[0]); hv=N.new('ShaderNodeHueSaturation'); L.new(c,hv.inputs['Color']); L.new(r.outputs[0],hv.inputs['Value']); c=hv.outputs[0]
    if macro:
        t=N.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value=mscale; t.inputs['Detail'].default_value=5; L.new(tc.outputs['UV'],t.inputs['Vector'])
        r=N.new('ShaderNodeMapRange'); r.inputs[1].default_value=.3; r.inputs[2].default_value=.7; r.inputs[3].default_value=1-macro; r.inputs[4].default_value=1+macro
        L.new(t.outputs[0],r.inputs[0]); hv=N.new('ShaderNodeHueSaturation'); L.new(c,hv.inputs['Color']); L.new(r.outputs[0],hv.inputs['Value']); c=hv.outputs[0]
    L.new(c,b.inputs['Base Color'])
    if 'rough' in exts:
        o=im('rough',True).outputs['Color']
        if rmul!=1 or radd:
            a=N.new('ShaderNodeMath'); a.operation='MULTIPLY_ADD'; a.use_clamp=True; a.inputs[1].default_value=rmul; a.inputs[2].default_value=radd; L.new(o,a.inputs[0]); o=a.outputs[0]
        L.new(o,b.inputs['Roughness'])
    if 'nor' in exts:
        n=im('nor',True); nm=N.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value=nstr; L.new(n.outputs['Color'],nm.inputs['Color']); L.new(nm.outputs[0],b.inputs['Normal'])
    b.inputs['Metallic'].default_value=metal; b.inputs['Coat Weight'].default_value=coat; b.inputs['Coat Roughness'].default_value=.1
    if sheen: b.inputs['Sheen Weight'].default_value=sheen; b.inputs['Sheen Roughness'].default_value=.4
    if grain: GRAIN.add(name)
    M[name]=m; return m
def picture(name,f,rough=.6):
    m,nt,b=_base(name); n=nt.nodes.new('ShaderNodeTexImage'); n.image=img(f); nt.links.new(n.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; M[name]=m; return m
def glass(name,tint=(.93,.97,.96),refl=1.0,rough=0.0):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; N=nt.nodes; L=nt.links; N.clear()
    o=N.new('ShaderNodeOutputMaterial'); t=N.new('ShaderNodeBsdfTransparent'); t.inputs[0].default_value=(*tint,1); g=N.new('ShaderNodeBsdfGlossy'); g.inputs['Roughness'].default_value=rough
    lw=N.new('ShaderNodeLayerWeight'); lw.inputs['Blend'].default_value=.5; pw=N.new('ShaderNodeMath'); pw.operation='POWER'; pw.inputs[1].default_value=5; L.new(lw.outputs['Facing'],pw.inputs[0])
    f=N.new('ShaderNodeMath'); f.operation='MULTIPLY_ADD'; f.inputs[1].default_value=.957; f.inputs[2].default_value=.043; L.new(pw.outputs[0],f.inputs[0])
    a=N.new('ShaderNodeMath'); a.operation='MULTIPLY'; a.use_clamp=True; a.inputs[1].default_value=refl
    x=N.new('ShaderNodeMixShader'); L.new(f.outputs[0],a.inputs[0]); L.new(a.outputs[0],x.inputs[0]); L.new(t.outputs[0],x.inputs[1]); L.new(g.outputs[0],x.inputs[2]); L.new(x.outputs[0],o.inputs[0])
    M[name]=m; return m
def leafmat(name,c1,c2,trans=.45,rough=.5):
    """Liść: kolor losowy na instancję + prześwit."""
    m,nt,b=_base(name); N=nt.nodes;L=nt.links
    oi=N.new('ShaderNodeObjectInfo'); g=N.new('ShaderNodeNewGeometry'); ad=N.new('ShaderNodeMath'); ad.operation='ADD'; fr=N.new('ShaderNodeMath'); fr.operation='FRACT'
    L.new(oi.outputs['Random'],ad.inputs[0]); L.new(g.outputs['Random Per Island'],ad.inputs[1]); L.new(ad.outputs[0],fr.inputs[0])
    r=N.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color=(*c1,1); r.color_ramp.elements[1].color=(*c2,1); L.new(fr.outputs[0],r.inputs[0])
    L.new(r.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; b.inputs['Specular IOR Level'].default_value=.35
    t=N.new('ShaderNodeBsdfTranslucent'); hs=N.new('ShaderNodeHueSaturation'); hs.inputs['Hue'].default_value=.485; hs.inputs['Value'].default_value=1.5; hs.inputs['Saturation'].default_value=1.1; L.new(r.outputs[0],hs.inputs['Color']); L.new(hs.outputs[0],t.inputs[0])
    x=N.new('ShaderNodeMixShader'); x.inputs[0].default_value=trans; out=N['Material Output']; L.new(b.outputs[0],x.inputs[1]); L.new(t.outputs[0],x.inputs[2]); L.new(x.outputs[0],out.inputs[0])
    M[name]=m; return m
# ---------- budowanie siatek
class MB:
    def __init__(s,name,c): s.name=name;s.c=c;s.v=[];s.f=[];s.mi=[];s.uv=[];s.sm=[];s.mats=[];s.n=0
    def _mi(s,mat):
        if mat not in s.mats: s.mats.append(mat)
        return s.mats.index(mat)
    def add(s,v,f,mat,uv=None,smooth=False,xf=None,grain=None,off=None):
        v=np.asarray(v,float); mi=s._mi(mat)
        if uv is None:
            g=mat in GRAIN if grain is None else grain
            ext=v.max(0)-v.min(0); la=int(np.argmax(ext))
            o=off if off is not None else ((RNG.random()*3,RNG.random()*3) if g else (0,0))
            for q in f:
                p=v[list(q)]; n=np.cross(p[1]-p[0],p[2]-p[0]) if len(q)==3 else np.cross(p[2]-p[0],p[3]-p[1]); a=int(np.argmax(np.abs(n)))
                ax=[i for i in (0,1,2) if i!=a]
                if g:
                    if la in ax: ax=[i for i in ax if i!=la]+[la]
                    elif ext[ax[0]]>ext[ax[1]]: ax=ax[::-1]
                s.uv.extend((p[k][ax[0]]+o[0],p[k][ax[1]]+o[1]) for k in range(len(q)))
        else:
            for q in uv: s.uv.extend(q)
        if xf is not None: v=(np.c_[v,np.ones(len(v))]@np.array(xf).T)[:,:3]
        s.v.append(v); s.f.extend(tuple(i+s.n for i in q) for q in f); s.mi.extend([mi]*len(f)); s.sm.extend([smooth]*len(f)); s.n+=len(v); return s
    def box(s,x0,x1,y0,y1,z0,z1,mat,bev=0,xf=None,grain=None,off=None):
        x0,x1=sorted((x0,x1));y0,y1=sorted((y0,y1));z0,z1=sorted((z0,z1))
        b=min(bev,(x1-x0)*.45,(y1-y0)*.45,(z1-z0)*.45)
        if b<=0:
            v=[(x,y,z) for z in (z0,z1) for y in (y0,y1) for x in (x0,x1)]
            f=[(0,2,3,1),(4,5,7,6),(0,1,5,4),(2,6,7,3),(0,4,6,2),(1,3,7,5)]
        else:
            v,f=cbox(x0,x1,y0,y1,z0,z1,b)
        return s.add(v,f,mat,xf=xf,grain=grain,off=off)
    def cyl(s,p0,p1,r0,r1=None,mat=None,seg=16,caps=True,xf=None,smooth=True):
        r1=r0 if r1 is None else r1; p0=np.array(p0,float);p1=np.array(p1,float); d=p1-p0; L=np.linalg.norm(d); d/=L
        a=np.array((0,0,1.)) if abs(d[2])<.9 else np.array((1.,0,0)); u=np.cross(d,a);u/=np.linalg.norm(u);w=np.cross(d,u)
        t=np.linspace(0,2*np.pi,seg,endpoint=False); ring=np.cos(t)[:,None]*u+np.sin(t)[:,None]*w
        v=np.r_[p0+ring*r0,p1+ring*r1]; f=[];uv=[]
        for i in range(seg):
            j=(i+1)%seg; f.append((i,i+seg,j+seg,j)); a0=i/seg*2*np.pi*r0;a1=(i+1)/seg*2*np.pi*r0; uv.append([(a0,0),(a0,L),(a1,L),(a1,0)])
        s.add(v,f,mat,uv=uv,smooth=smooth,xf=xf)
        if caps:
            for k,(r,o) in enumerate(((r0,0),(r1,seg))):
                if r<=1e-6: continue
                vv=v[o:o+seg]; q=tuple(range(seg)); q=q if k==0 else q[::-1]
                s.add(vv,[q],mat,uv=[[(ring[i]@u*r,ring[i]@w*r) for i in q]],xf=xf)
        return s
    def tube(s,pts,r,mat,seg=8,xf=None,caps=True):
        P=np.array(pts,float); n=len(P); R=np.full(n,r) if np.isscalar(r) else np.array(r,float); T=np.gradient(P,axis=0); T/=np.linalg.norm(T,axis=1)[:,None]+1e-9
        a=np.array((0,0,1.)) if abs(T[0][2])<.9 else np.array((1.,0,0)); u=np.cross(T[0],a);u/=np.linalg.norm(u); V=[];t=np.linspace(0,2*np.pi,seg,endpoint=False)
        for i in range(n):
            u=u-T[i]*(u@T[i]);u/=np.linalg.norm(u)+1e-9;w=np.cross(T[i],u); V.append(P[i]+R[i]*(np.cos(t)[:,None]*u+np.sin(t)[:,None]*w))
        v=np.concatenate(V); cl=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=1))]; f=[];uv=[]; c=2*np.pi*R.max()
        for i in range(n-1):
            for k in range(seg):
                j=(k+1)%seg; f.append((i*seg+k,i*seg+j,(i+1)*seg+j,(i+1)*seg+k)); uv.append([(k/seg*c,cl[i]),((k+1)/seg*c,cl[i]),((k+1)/seg*c,cl[i+1]),(k/seg*c,cl[i+1])])
        s.add(v,f,mat,uv=uv,smooth=True,xf=xf)
        if caps:
            s.add(V[0],[tuple(range(seg))[::-1]],mat,uv=[[(0,0)]*seg],xf=xf); s.add(V[-1],[tuple(range(seg))],mat,uv=[[(0,0)]*seg],xf=xf)
        return s
    def lathe(s,prof,mat,seg=32,xf=None,smooth=True):
        prof=np.array(prof,float); t=np.linspace(0,2*np.pi,seg,endpoint=False); n=len(prof); v=np.array([(r*np.cos(a),r*np.sin(a),z) for r,z in prof for a in t])
        f=[];uv=[]; cl=np.r_[0,np.cumsum(np.linalg.norm(np.diff(prof,axis=0),axis=1))]; rm=prof[:,0].max()
        for i in range(n-1):
            for k in range(seg):
                j=(k+1)%seg; f.append((i*seg+k,i*seg+j,(i+1)*seg+j,(i+1)*seg+k)); uv.append([(k/seg*6.28*rm,cl[i]),((k+1)/seg*6.28*rm,cl[i]),((k+1)/seg*6.28*rm,cl[i+1]),(k/seg*6.28*rm,cl[i+1])])
        return s.add(v,f,mat,uv=uv,smooth=smooth,xf=xf)
    def grid(s,P,mat,uv=None,smooth=True,xf=None,wrap=False):
        h,w=P.shape[:2]; v=P.reshape(-1,3); f=[];U=[]
        du=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P[0],axis=0),axis=1))]; dv=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P[:,0],axis=0),axis=1))]
        for i in range(h-1):
            for j in range(w-1):
                f.append((i*w+j,i*w+j+1,(i+1)*w+j+1,(i+1)*w+j)); U.append([(du[j],dv[i]),(du[j+1],dv[i]),(du[j+1],dv[i+1]),(du[j],dv[i+1])] if uv is None else [uv[i][j],uv[i][j+1],uv[i+1][j+1],uv[i+1][j]])
        return s.add(v,f,mat,uv=U,smooth=smooth,xf=xf)
    def cushion(s,cx,cy,cz,sx,sy,sz,mat,r=.05,puff=.02,n=14,xf=None,noise=.004,seam=None):
        """Miękka poduszka: zaokrąglony prostopadłościan z wybrzuszeniem."""
        h=np.array((sx,sy,sz))/2; r=min(r,*(h*.98)); ph=[RNG.random()*9 for _ in range(6)]
        for ax in range(3):
            for sg in (-1,1):
                a,b=[i for i in range(3) if i!=ax]; t=np.sin(np.linspace(-np.pi/2,np.pi/2,n)); A,B=np.meshgrid(t,t); P=np.zeros((n,n,3)); P[...,ax]=sg; P[...,a]=A; P[...,b]=B
                q=P*h; inner=np.clip(q,-(h-r),h-r); d=q-inner; q=inner+d/(np.linalg.norm(d,axis=-1,keepdims=True)+1e-9)*r
                w=(1-A**2)*(1-B**2); k=puff if h[ax]==h.min() else puff*.35; q[...,ax]+=sg*k*w
                q+=noise*np.stack([np.sin(q[...,1]*19+ph[0])*np.sin(q[...,2]*23+ph[1]),np.sin(q[...,0]*17+ph[2])*np.sin(q[...,2]*21+ph[3]),np.sin(q[...,0]*16+ph[4])*np.sin(q[...,1]*22+ph[5])],-1)
                q+=np.array((cx,cy,cz)); flip=(sg>0)==(ax==1)
                if flip: q=q[:,::-1]
                uv=[[(q[i,j,a]+ph[0],q[i,j,b]+ph[1]) for j in range(n)] for i in range(n)]
                s.grid(q,mat,uv=uv,xf=xf)
        return s
    def pillow(s,w,h,t,mat,xf=None,n=26,seed=None):
        """Poduszka dekoracyjna/do spania: cienkie brzegi, wyciągnięte rogi, zmarszczki."""
        r=np.random.default_rng(seed if seed is not None else RNG.randrange(9999)); u=np.sin(np.linspace(-np.pi/2,np.pi/2,n)); U,V=np.meshgrid(u,u); ph=r.uniform(0,6.28,8)
        X=w/2*U*(1-.085*(1-V**2)*np.abs(U)**2.5); Z=h/2*V*(1-.085*(1-U**2)*np.abs(V)**2.5)
        prof=(np.clip((1-np.abs(U)**3.2)*(1-np.abs(V)**3.2),0,1))**.62; R=np.sqrt(U**2+V**2); A=np.arctan2(V,U)
        for sg in (-1,1):
            wr=.012*np.sin(A*9+ph[0]+sg)*np.clip(R-.35,0,1)*(R<1.5)+.006*np.sin(A*17+ph[1]+sg*2)*np.clip(R-.5,0,1)+.006*np.sin(U*5+ph[2])*np.sin(V*4+ph[3]+sg)
            Y=sg*(t/2*prof+wr*np.clip(prof*3,0,1)); P=np.stack([X,Y,Z],-1); uv=[[(X[i,j]+ph[4],Z[i,j]+ph[5]) for j in range(n)] for i in range(n)]
            if sg>0: P=P[:,::-1]; uv=[q[::-1] for q in uv]
            s.grid(P,mat,uv=uv,xf=xf)
        return s
    def done(s,origin='base',parent=None,hide=False):
        if not s.v: return None
        v=np.concatenate(s.v); lo,hi=v.min(0),v.max(0); o=np.array(((lo[0]+hi[0])/2,(lo[1]+hi[1])/2,lo[2])) if origin=='base' else np.array(origin,float)
        me=bpy.data.meshes.new(s.name); me.from_pydata((v-o).tolist(),[],s.f)
        for m in s.mats: me.materials.append(M[m])
        me.polygons.foreach_set('material_index',s.mi); me.polygons.foreach_set('use_smooth',s.sm)
        ul=me.uv_layers.new(name='UVMap'); ul.data.foreach_set('uv',np.array(s.uv,np.float32).ravel())
        # spaw wierzchołki poduszek/gładkich
        me.validate(); me.update(); ob=bpy.data.objects.new(s.name,me); ob.location=o; s.c.objects.link(ob); return ob
def weld(ob,d=.0004):
    bm=bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=d); bm.to_mesh(ob.data); bm.free(); return ob
def cbox(x0,x1,y0,y1,z0,z1,b):
    X=(x0,x1);Y=(y0,y1);Z=(z0,z1); v=[];idx={}
    for i in (0,1):
        for j in (0,1):
            for k in (0,1):
                si,sj,sk=(1-2*i),(1-2*j),(1-2*k); c=(X[i],Y[j],Z[k])
                idx[(i,j,k,0)]=len(v);v.append((c[0],c[1]+sj*b,c[2]+sk*b))
                idx[(i,j,k,1)]=len(v);v.append((c[0]+si*b,c[1],c[2]+sk*b))
                idx[(i,j,k,2)]=len(v);v.append((c[0]+si*b,c[1]+sj*b,c[2]))
    f=[]; I=lambda *a: idx[a]
    f+=[(I(0,0,0,0),I(0,0,1,0),I(0,1,1,0),I(0,1,0,0)),(I(1,0,0,0),I(1,1,0,0),I(1,1,1,0),I(1,0,1,0)),
        (I(0,0,0,1),I(1,0,0,1),I(1,0,1,1),I(0,0,1,1)),(I(0,1,0,1),I(0,1,1,1),I(1,1,1,1),I(1,1,0,1)),
        (I(0,0,0,2),I(0,1,0,2),I(1,1,0,2),I(1,0,0,2)),(I(0,0,1,2),I(1,0,1,2),I(1,1,1,2),I(0,1,1,2))]
    for i in (0,1):
        for j in (0,1): f.append((I(i,j,0,0),I(i,j,0,1),I(i,j,1,1),I(i,j,1,0)))
        for k in (0,1): f.append((I(i,0,k,0),I(i,0,k,2),I(i,1,k,2),I(i,1,k,0)))
    for j in (0,1):
        for k in (0,1): f.append((I(0,j,k,1),I(0,j,k,2),I(1,j,k,2),I(1,j,k,1)))
    for i in (0,1):
        for j in (0,1):
            for k in (0,1): f.append((I(i,j,k,0),I(i,j,k,1),I(i,j,k,2)))
    V=np.array(v); c=V.mean(0); g=[]
    for q in f:
        p=V[list(q)]; n=np.cross(p[1]-p[0],p[2]-p[0]); g.append(q if n@(p.mean(0)-c)>0 else q[::-1])
    return v,g
# ---------- układ ścian: s wzdłuż, d w głąb
class W:
    def __init__(s,kind,p): s.k=kind;s.p=p
    def rng(s,s0,s1,d0,d1,z0,z1):
        p=s.p
        if s.k=='front': return (s0,s1,p+d0,p+d1,z0,z1)
        if s.k=='back': return (s0,s1,p-d0,p-d1,z0,z1)
        if s.k=='left': return (p+d0,p+d1,s0,s1,z0,z1)
        if s.k=='right': return (p-d0,p-d1,s0,s1,z0,z1)
    def pt(s,a,d,z):
        r=s.rng(a,a,d,d,z,z); return (r[0],r[2],z)
    def box(s,mb,s0,s1,d0,d1,z0,z1,mat,bev=0,**k): mb.box(*s.rng(s0,s1,d0,d1,z0,z1),mat,bev,**k)
def wall(mb,w,s0,s1,z0,z1,d0,d1,ops,mo,mi=None,mr=None):
    mi=mi or mo; mr=mr or mo
    S=sorted({s0,s1,*[max(s0,min(s1,q)) for o in ops for q in o[:2]]}); Z=sorted({z0,z1,*[max(z0,min(z1,q)) for o in ops for q in o[2:4]]})
    def solid(i,j):
        if i<0 or j<0 or i>=len(S)-1 or j>=len(Z)-1: return False
        a=(S[i]+S[i+1])/2;b=(Z[j]+Z[j+1])/2; return not any(o[0]<a<o[1] and o[2]<b<o[3] for o in ops)
    c=np.array(w.pt((s0+s1)/2,(d0+d1)/2,(z0+z1)/2))
    def quad(pts,mat,out):
        P=np.array([w.pt(*p) for p in pts]); n=np.cross(P[1]-P[0],P[2]-P[0]); o=np.array(w.pt(*[a+b for a,b in zip(pts[0],out)]))-P[0]
        mb.add(P if n@o>0 else P[::-1],[(0,1,2,3)],mat)
    for i in range(len(S)-1):
        for j in range(len(Z)-1):
            if not solid(i,j): continue
            a,b,l,h=S[i],S[i+1],Z[j],Z[j+1]
            quad([(a,d0,l),(b,d0,l),(b,d0,h),(a,d0,h)],mo,(0,-1,0)); quad([(a,d1,l),(b,d1,l),(b,d1,h),(a,d1,h)],mi,(0,1,0))
            e=lambda i2,j2: mr
            if not solid(i-1,j): quad([(a,d0,l),(a,d1,l),(a,d1,h),(a,d0,h)],mr,(-1,0,0))
            if not solid(i+1,j): quad([(b,d0,l),(b,d1,l),(b,d1,h),(b,d0,h)],mr,(1,0,0))
            if not solid(i,j-1): quad([(a,d0,l),(b,d0,l),(b,d1,l),(a,d1,l)],mr,(0,0,-1))
            if not solid(i,j+1): quad([(a,d0,h),(b,d0,h),(b,d1,h),(a,d1,h)],mr,(0,0,1))
def T(x=0,y=0,z=0,rz=0,rx=0,ry=0,s=1):
    return Matrix.Translation((x,y,z))@Euler((rx,ry,rz)).to_matrix().to_4x4()@Matrix.Scale(s,4)
# ---------- rozsiewanie instancji (Geometry Nodes)
def scatter_group():
    g=bpy.data.node_groups.get('Rozsiew')
    if g: return g
    g=bpy.data.node_groups.new('Rozsiew','GeometryNodeTree'); I=g.interface
    I.new_socket('Geometry',in_out='INPUT',socket_type='NodeSocketGeometry'); I.new_socket('Kolekcja',in_out='INPUT',socket_type='NodeSocketCollection')
    dn=I.new_socket('Gestosc',in_out='INPUT',socket_type='NodeSocketFloat'); dn.default_value=1; dn.min_value=0;dn.max_value=1
    I.new_socket('Geometry',in_out='OUTPUT',socket_type='NodeSocketGeometry')
    N=g.nodes;L=g.links; i=N.new('NodeGroupInput');o=N.new('NodeGroupOutput')
    ci=N.new('GeometryNodeCollectionInfo'); ci.inputs['Separate Children'].default_value=True; ci.inputs['Reset Children'].default_value=True; ci.transform_space='ORIGINAL'
    mp=N.new('GeometryNodeMeshToPoints'); ip=N.new('GeometryNodeInstanceOnPoints'); ip.inputs['Pick Instance'].default_value=True
    def attr(n,t):
        a=N.new('GeometryNodeInputNamedAttribute'); a.data_type=t; a.inputs['Name'].default_value=n; return a.outputs[0]
    e2r=N.new('FunctionNodeEulerToRotation'); L.new(attr('rot','FLOAT_VECTOR'),e2r.inputs[0])
    rv=N.new('FunctionNodeRandomValue'); rv.data_type='BOOLEAN'
    L.new(i.outputs['Gestosc'],[q for q in rv.inputs if q.name=='Probability'][0]); L.new([q for q in rv.outputs if q.type=='BOOLEAN'][0],ip.inputs['Selection'])
    L.new(i.outputs[0],mp.inputs['Mesh']); L.new(mp.outputs[0],ip.inputs['Points']); L.new(i.outputs['Kolekcja'],ci.inputs[0]); L.new(ci.outputs[0],ip.inputs['Instance'])
    L.new(attr('idx','INT'),ip.inputs['Instance Index']); L.new(e2r.outputs[0],ip.inputs['Rotation']); L.new(attr('scl','FLOAT'),ip.inputs['Scale']); L.new(ip.outputs[0],o.inputs[0])
    for k,n in enumerate(N): n.location=((k%4)*220,-(k//4)*220)
    return g
def scatter(name,c,P,R,S,I,coll,loc=(0,0,0),density=1):
    me=bpy.data.meshes.new(name); P=np.asarray(P,np.float32); n=len(P); me.vertices.add(n); me.vertices.foreach_set('co',P.ravel())
    for nm,t,a,k in (('rot','FLOAT_VECTOR',R,'vector'),('scl','FLOAT',S,'value'),('idx','INT',I,'value')):
        at=me.attributes.new(nm,t,'POINT'); at.data.foreach_set(k,np.asarray(a,np.int32 if t=='INT' else np.float32).ravel())
    me.update(); ob=bpy.data.objects.new(name,me); ob.location=loc; c.objects.link(ob); md=ob.modifiers.new('Rozsiew','NODES'); md.node_group=scatter_group(); set_in(md,'Kolekcja',coll); set_in(md,'Gestosc',density); return ob
def set_in(md,name,val):
    for it in md.node_group.interface.items_tree:
        if it.name==name and it.in_out=='INPUT':
            try: md[it.identifier]=val
            except Exception: getattr(md.properties.inputs,it.identifier).value=val
def euler_from_normal(N,spin,tilt=0):
    """Eulery obracające oś Z na kierunek N z obrotem spin wokół osi."""
    N=np.asarray(N,float); N=N/(np.linalg.norm(N,axis=1)[:,None]+1e-9); out=np.zeros((len(N),3))
    for i,(n,s) in enumerate(zip(N,spin)):
        out[i]=(Vector(n).to_track_quat('Z','Y')@Euler((0,0,s)).to_quaternion()).to_euler()
    return out
