import bpy,bmesh,math,random,os,json
from mathutils import Vector,Matrix,noise
R='/home/claude/dom'
RNG=random.Random(7)
pi=math.pi
# ---------- kolekcje ----------
def coll(name,parent=None):
    c=bpy.data.collections.get(name)
    if c: return c
    c=bpy.data.collections.new(name)
    (bpy.data.collections[parent] if parent else bpy.context.scene.collection).children.link(c)
    return c
CUR=[None]
def use(name,parent=None): CUR[0]=coll(name,parent); return CUR[0]
def link(o): CUR[0].objects.link(o); return o
# ---------- materiały ----------
M={}
def _img(p,nc=False):
    im=bpy.data.images.load(p,check_existing=True)
    if nc: im.colorspace_settings.name='Non-Color'
    return im
def _mean(tex):
    from PIL import Image
    import numpy as np
    im=Image.open(f'{R}/tex4k/{tex}_diff.jpg'); im.draft('RGB',(256,256)); a=np.asarray(im.convert('RGB').resize((64,64)))/255.
    a=np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4); return float((a@[.2126,.7152,.0722]).mean())
def newmat(name):
    m=bpy.data.materials.new(name); m.use_nodes=True
    nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); M[name]=m
    return m,nt,b
def plain(name,col,rough=.5,metal=0,spec=.5,coat=0,sheen=0,emit=None,estr=0,alpha=None,trans=0,bump=0,bscale=200,sss=0):
    m,nt,b=newmat(name)
    b.inputs['Base Color'].default_value=(*col,1); b.inputs['Roughness'].default_value=rough; b.inputs['Metallic'].default_value=metal
    b.inputs['Specular IOR Level'].default_value=spec; b.inputs['Coat Weight'].default_value=coat; b.inputs['Coat Roughness'].default_value=.08
    b.inputs['Sheen Weight'].default_value=sheen; b.inputs['Transmission Weight'].default_value=trans
    if sss: b.inputs['Subsurface Weight'].default_value=sss; b.inputs['Subsurface Scale'].default_value=.02
    if emit: b.inputs['Emission Color'].default_value=(*emit,1); b.inputs['Emission Strength'].default_value=estr
    if bump:
        t=nt.nodes.new('ShaderNodeTexNoise'); t.inputs['Scale'].default_value=bscale; t.inputs['Detail'].default_value=3
        c=nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(c.outputs['Object'],t.inputs['Vector'])
        bp=nt.nodes.new('ShaderNodeBump'); bp.inputs['Strength'].default_value=bump; bp.inputs['Distance'].default_value=.002
        nt.links.new(t.outputs['Fac' if 'Fac' in t.outputs else 0],bp.inputs['Height']); nt.links.new(bp.outputs[0],b.inputs['Normal'])
    m.diffuse_color=(*col,1); return m
def pbr(name,tex,size,recolor=None,hsv=None,tint=None,rough=(1,0),nor=1,spec=.5,coat=0,sheen=0,rnd=None,tiles=None,rot=0,contrast=1):
    """tex: zestaw 4K; size: wymiar tekstury w metrach; rnd: rampa kolorów na wyspę siatki; tiles=(w,h,fuga,kolor fugi)"""
    m,nt,b=newmat(name); N=nt.nodes; L=nt.links
    tc=N.new('ShaderNodeTexCoord'); mp=N.new('ShaderNodeMapping'); s=size if isinstance(size,tuple) else (size,size)
    mp.inputs['Scale'].default_value=(1/s[0],1/s[1],1); mp.inputs['Rotation'].default_value=(0,0,rot); L.new(tc.outputs['UV'],mp.inputs['Vector'])
    def im(k,nc):
        n=N.new('ShaderNodeTexImage'); n.image=_img(f'{R}/tex4k/{tex}_{k}.jpg',nc); L.new(mp.outputs[0],n.inputs[0]); return n.outputs[0]
    c=im('diff',False)
    if recolor or rnd:
        bw=N.new('ShaderNodeRGBToBW'); L.new(c,bw.inputs[0]); q=N.new('ShaderNodeMath'); q.operation='MULTIPLY'; q.inputs[1].default_value=1/_mean(tex); L.new(bw.outputs[0],q.inputs[0])
        src=q.outputs[0]
        if contrast!=1:
            p=N.new('ShaderNodeMath'); p.operation='POWER'; p.inputs[1].default_value=contrast; L.new(src,p.inputs[0]); src=p.outputs[0]
        mx=N.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1
        ca=[i for i in mx.inputs if i.type=='RGBA']; L.new(src,ca[0])
        if rnd:
            g=N.new('ShaderNodeNewGeometry'); r=N.new('ShaderNodeValToRGB'); L.new(g.outputs['Random Per Island'],r.inputs[0]); e=r.color_ramp.elements
            for i,(p_,col) in enumerate(rnd):
                el=e[i] if i<2 else e.new(p_); el.position=p_; el.color=(*col,1)
            L.new(r.outputs[0],ca[1])
        else: ca[1].default_value=(*recolor,1)
        c=next(o for o in mx.outputs if o.type=='RGBA')
    if hsv:
        h=N.new('ShaderNodeHueSaturation'); h.inputs['Hue'].default_value=hsv[0]; h.inputs['Saturation'].default_value=hsv[1]; h.inputs['Value'].default_value=hsv[2]; L.new(c,h.inputs['Color']); c=h.outputs[0]
    if tint:
        mx=N.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=1
        ca=[i for i in mx.inputs if i.type=='RGBA']; L.new(c,ca[0]); ca[1].default_value=(*tint,1); c=next(o for o in mx.outputs if o.type=='RGBA')
    ro=im('rough',True); ma=N.new('ShaderNodeMath'); ma.operation='MULTIPLY_ADD'; ma.use_clamp=True; ma.inputs[1].default_value=rough[0]; ma.inputs[2].default_value=rough[1]; L.new(ro,ma.inputs[0]); ro=ma.outputs[0]
    nm=N.new('ShaderNodeNormalMap'); nm.inputs['Strength'].default_value=nor; L.new(im('nor',True),nm.inputs['Color']); nout=nm.outputs[0]
    if tiles:
        w,h,f,fc=tiles[:4]; bk=N.new('ShaderNodeTexBrick'); bk.offset=.5 if len(tiles)<5 else tiles[4]; bk.inputs['Scale'].default_value=1
        bk.inputs['Brick Width'].default_value=w; bk.inputs['Row Height'].default_value=h; bk.inputs['Mortar Size'].default_value=f; bk.inputs['Mortar Smooth'].default_value=.1
        L.new(tc.outputs['UV'],bk.inputs['Vector'])
        mx=N.new('ShaderNodeMix'); mx.data_type='RGBA'; ca=[i for i in mx.inputs if i.type=='RGBA']; L.new(bk.outputs['Fac'],mx.inputs['Factor']); L.new(c,ca[0]); ca[1].default_value=(*fc,1); c=next(o for o in mx.outputs if o.type=='RGBA')
        bp=N.new('ShaderNodeBump'); bp.invert=True; bp.inputs['Distance'].default_value=.002; bp.inputs['Strength'].default_value=.6; L.new(bk.outputs['Fac'],bp.inputs['Height']); L.new(nout,bp.inputs['Normal']); nout=bp.outputs[0]
    L.new(c,b.inputs['Base Color']); L.new(ro,b.inputs['Roughness']); L.new(nout,b.inputs['Normal'])
    b.inputs['Specular IOR Level'].default_value=spec; b.inputs['Coat Weight'].default_value=coat; b.inputs['Coat Roughness'].default_value=.05; b.inputs['Sheen Weight'].default_value=sheen
    return m
def glass(name,tint=(.97,.99,.98),refl=1.0,rough=0):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; N=nt.nodes; L=nt.links; N.clear(); M[name]=m
    o=N.new('ShaderNodeOutputMaterial'); t=N.new('ShaderNodeBsdfTransparent'); t.inputs[0].default_value=(*tint,1); g=N.new('ShaderNodeBsdfGlossy' if hasattr(bpy.types,'ShaderNodeBsdfGlossy') else 'ShaderNodeBsdfAnisotropic'); g.inputs['Roughness'].default_value=rough
    fr=N.new('ShaderNodeLayerWeight'); fr.inputs[0].default_value=.5; p5=N.new('ShaderNodeMath'); p5.operation='POWER'; p5.inputs[1].default_value=5; L.new(fr.outputs['Facing'],p5.inputs[0]); mu=N.new('ShaderNodeMath'); mu.operation='MULTIPLY_ADD'; mu.inputs[1].default_value=.90*refl; mu.inputs[2].default_value=.075*refl; mu.use_clamp=True; L.new(p5.outputs[0],mu.inputs[0])
    lp=N.new('ShaderNodeLightPath'); sb=N.new('ShaderNodeMath'); sb.operation='SUBTRACT'; sb.inputs[0].default_value=1; L.new(lp.outputs['Is Shadow Ray'],sb.inputs[1]); mm=N.new('ShaderNodeMath'); mm.operation='MULTIPLY'; L.new(mu.outputs[0],mm.inputs[0]); L.new(sb.outputs[0],mm.inputs[1])
    mx=N.new('ShaderNodeMixShader'); L.new(mm.outputs[0],mx.inputs[0]); L.new(t.outputs[0],mx.inputs[1]); L.new(g.outputs[0],mx.inputs[2]); L.new(mx.outputs[0],o.inputs[0]); return m
def sheer(name,col,op=.45):
    m=bpy.data.materials.new(name); m.use_nodes=True; nt=m.node_tree; N=nt.nodes; L=nt.links; N.clear(); M[name]=m
    o=N.new('ShaderNodeOutputMaterial'); d=N.new('ShaderNodeBsdfDiffuse'); d.inputs[0].default_value=(*col,1); t=N.new('ShaderNodeBsdfTranslucent'); t.inputs[0].default_value=(*col,1); a=N.new('ShaderNodeMixShader'); a.inputs[0].default_value=.5; L.new(d.outputs[0],a.inputs[1]); L.new(t.outputs[0],a.inputs[2])
    tr=N.new('ShaderNodeBsdfTransparent'); mx=N.new('ShaderNodeMixShader'); mx.inputs[0].default_value=op; L.new(tr.outputs[0],mx.inputs[1]); L.new(a.outputs[0],mx.inputs[2]); L.new(mx.outputs[0],o.inputs[0]); return m
def leaf(name,c1,c2,trans=.35,rough=.45):
    m,nt,b=newmat(name); N=nt.nodes; L=nt.links
    g=N.new('ShaderNodeNewGeometry'); r=N.new('ShaderNodeValToRGB'); oi=N.new('ShaderNodeObjectInfo'); ad=N.new('ShaderNodeMath'); ad.operation='MULTIPLY_ADD'; ad.inputs[1].default_value=.65; L.new(g.outputs['Random Per Island'],ad.inputs[0]); mu=N.new('ShaderNodeMath'); mu.operation='MULTIPLY'; mu.inputs[1].default_value=.35; L.new(oi.outputs['Random'],mu.inputs[0]); L.new(mu.outputs[0],ad.inputs[2]); L.new(ad.outputs[0],r.inputs[0])
    r.color_ramp.elements[0].color=(*c1,1); r.color_ramp.elements[1].color=(*c2,1); L.new(r.outputs[0],b.inputs['Base Color']); b.inputs['Roughness'].default_value=rough; b.inputs['Specular IOR Level'].default_value=.3
    t=N.new('ShaderNodeBsdfTranslucent'); L.new(r.outputs[0],t.inputs[0]); mx=N.new('ShaderNodeMixShader'); mx.inputs[0].default_value=trans; o=next(n for n in N if n.type=='OUTPUT_MATERIAL'); L.new(b.outputs[0],mx.inputs[1]); L.new(t.outputs[0],mx.inputs[2]); L.new(mx.outputs[0],o.inputs[0]); return m
# ---------- siatki ----------
def _uvaxes(n,grain=None):
    a=max(range(3),key=lambda i:abs(n[i])); ax=[(1,2),(0,2),(0,1)][a]
    if grain is not None and grain in ax and ax[1]!=grain: ax=(ax[1],ax[0])
    return ax
class MB:
    def __init__(s): s.v=[];s.f=[];s.uv=[];s.m=[];s.mats=[];s.sm=[]
    def mi(s,m):
        if m not in s.mats: s.mats.append(m)
        return s.mats.index(m)
    def poly(s,pts,mat,uv=None,smooth=False,grain=None,off=(0,0)):
        i=len(s.v); s.v.extend(pts); s.f.append(list(range(i,i+len(pts)))); s.m.append(s.mi(mat)); s.sm.append(smooth)
        if uv is None:
            n=Vector((0,0,0)); P=[Vector(p) for p in pts]
            for k in range(len(P)): n+=(P[k]-P[0]).cross(P[(k+1)%len(P)]-P[0])
            a,b=_uvaxes(n,grain); uv=[(p[a]+off[0],p[b]+off[1]) for p in pts]
        s.uv.append(uv)
    def mesh(s,verts,faces,mat,uvs=None,smooth=True,grain=None,off=(0,0)):
        i=len(s.v); s.v.extend(verts); mi=s.mi(mat)
        for k,f in enumerate(faces):
            s.f.append([i+j for j in f]); s.m.append(mi); s.sm.append(smooth)
            if uvs: s.uv.append([uvs[j] for j in f])
            else:
                P=[Vector(verts[j]) for j in f]; n=(P[1]-P[0]).cross(P[2]-P[0]); a,b=_uvaxes(n,grain); s.uv.append([(p[a]+off[0],p[b]+off[1]) for p in P])
    def box(s,x0,x1,y0,y1,z0,z1,mat,grain=None,off=(0,0),skip=''):
        a,b,c,d=(x0,y0),(x1,y0),(x1,y1),(x0,y1)
        q=lambda p,z:(p[0],p[1],z)
        F={'b':[q(d,z0),q(c,z0),q(b,z0),q(a,z0)],'t':[q(a,z1),q(b,z1),q(c,z1),q(d,z1)],'f':[q(a,z0),q(b,z0),q(b,z1),q(a,z1)],'k':[q(c,z0),q(d,z0),q(d,z1),q(c,z1)],'l':[q(d,z0),q(a,z0),q(a,z1),q(d,z1)],'r':[q(b,z0),q(c,z0),q(c,z1),q(b,z1)]}
        for k,p in F.items():
            if k not in skip: s.poly(p,mat,grain=grain,off=off)
    def obj(s,name,origin=None,merge=False):
        if not s.v: return None
        if origin is None:
            xs=[p[0] for p in s.v]; ys=[p[1] for p in s.v]; zs=[p[2] for p in s.v]; origin=((min(xs)+max(xs))/2,(min(ys)+max(ys))/2,min(zs))
        o0=Vector(origin); me=bpy.data.meshes.new(name); me.from_pydata([tuple(Vector(p)-o0) for p in s.v],[],s.f)
        for m in s.mats: me.materials.append(M[m] if isinstance(m,str) else m)
        me.polygons.foreach_set('material_index',s.m); me.polygons.foreach_set('use_smooth',s.sm)
        ul=me.uv_layers.new(name='UVMap'); flat=[c for f in s.uv for u in f for c in u]; ul.data.foreach_set('uv',flat)
        if merge:
            bm=bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm,verts=bm.verts,dist=1e-5); bm.to_mesh(me); bm.free()
        me.update(); ob=bpy.data.objects.new(name,me); ob.location=o0; return link(ob)
def box(name,x0,x1,y0,y1,z0,z1,mat,bev=.003,seg=2,grain=None,rnd=True,rot=0):
    """zaokrąglony prostopadłościan, UV w metrach"""
    x0,x1=sorted((x0,x1)); y0,y1=sorted((y0,y1)); z0,z1=sorted((z0,z1))
    sx,sy,sz=x1-x0,y1-y0,z1-z0; bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); bmesh.ops.scale(bm,vec=(sx,sy,sz),verts=bm.verts)
    bv=min(bev,.45*min(sx,sy,sz))
    if bv>0: bmesh.ops.bevel(bm,geom=bm.edges[:],offset=bv,segments=seg,profile=.5,affect='EDGES')
    ul=bm.loops.layers.uv.new('UVMap'); ox,oy=(RNG.random()*3,RNG.random()*3) if rnd else ((x0+x1)/2,(y0+y1)/2)
    for f in bm.faces:
        a,b=_uvaxes(f.normal,grain)
        for l in f.loops: l[ul].uv=(l.vert.co[a]+ox,l.vert.co[b]+oy)
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(M[mat]); o=bpy.data.objects.new(name,me); o.location=((x0+x1)/2,(y0+y1)/2,(z0+z1)/2); o.rotation_euler[2]=rot; return link(o)
def soft(name,sx,sy,sz,loc,mat,r=.06,puff=.03,n=14,rot=(0,0,0),wr=.004,seed=0,top_only=False):
    """miękka poducha / materac"""
    hx,hy,hz=sx/2,sy/2,sz/2; r=min(r,hx,hy,hz); V={};vs=[];fs=[]
    nx=max(6,min(40,int(sx/.06)));ny=max(6,min(40,int(sy/.06)));nz=max(4,min(20,int(sz/.05)))
    def vid(i,j,k):
        key=(i,j,k)
        if key in V: return V[key]
        def sp(t,h,N):  # zagęszczenie przy krawędziach
            a=-1+2*t/N; return a
        p=Vector((sp(i,hx,nx)*hx,sp(j,hy,ny)*hy,sp(k,hz,nz)*hz)); q=Vector((max(-hx+r,min(hx-r,p.x)),max(-hy+r,min(hy-r,p.y)),max(-hz+r,min(hz-r,p.z)))); d=p-q
        p=q+d.normalized()*r if d.length>1e-9 else p
        u,v,w=p.x/hx,p.y/hy,p.z/hz
        b=max(0,(1-u*u))*max(0,(1-v*v)); p.z+=puff*b**.6*(w if not top_only else max(0,w)); 
        b2=max(0,1-v*v)*max(0,1-w*w); p.x+=puff*.5*b2*u; b3=max(0,1-u*u)*max(0,1-w*w); p.y+=puff*.5*b3*v
        if wr:
            nn=noise.noise(Vector((p.x*5+seed*3.1,p.y*5+seed,p.z*5)))*wr*2+noise.noise(Vector((p.x*14+seed,p.y*9,p.z*12+seed)))*wr
            p+=Vector((u,v,w)).normalized()*nn
        V[key]=len(vs); vs.append(p); return V[key]
    for i in range(nx):
        for j in range(ny):
            fs.append((vid(i,j,nz),vid(i+1,j,nz),vid(i+1,j+1,nz),vid(i,j+1,nz))); fs.append((vid(i,j+1,0),vid(i+1,j+1,0),vid(i+1,j,0),vid(i,j,0)))
    for i in range(nx):
        for k in range(nz):
            fs.append((vid(i,0,k),vid(i+1,0,k),vid(i+1,0,k+1),vid(i,0,k+1))); fs.append((vid(i+1,ny,k),vid(i,ny,k),vid(i,ny,k+1),vid(i+1,ny,k+1)))
    for j in range(ny):
        for k in range(nz):
            fs.append((vid(0,j+1,k),vid(0,j,k),vid(0,j,k+1),vid(0,j+1,k+1))); fs.append((vid(nx,j,k),vid(nx,j+1,k),vid(nx,j+1,k+1),vid(nx,j,k+1)))
    b=MB(); b.mesh(vs,fs,mat,off=(RNG.random(),RNG.random())); o=b.obj(name,(0,0,0)); o.location=loc; o.rotation_euler=rot; return o
def pillow(name,w,h,t,loc,mat,rot=(0,0,0),seed=0,n=22):
    vs=[];fs=[]
    for side in (1,-1):
        base=len(vs)
        for i in range(n+1):
            for j in range(n+1):
                u=-1+2*i/n; v=-1+2*j/n
                T=(max(0,1-u**4)*max(0,1-v**4))**.55
                x=w/2*u*(1-.09*(1-v*v)*abs(u)**2); y=h/2*v*(1-.09*(1-u*u)*abs(v)**2)
                ang=math.atan2(v,u); rr=min(1,math.hypot(u,v))
                wr=noise.noise(Vector((u*2.2+seed*7,v*2.2,side+seed)))*.16+noise.noise(Vector((math.cos(ang)*3+seed,math.sin(ang)*3,rr*1.2)))*.13*rr
                vs.append(Vector((x,y,side*t/2*T*(1+wr))))
        for i in range(n):
            for j in range(n):
                a=base+i*(n+1)+j; q=(a,a+n+1,a+n+2,a+1); fs.append(q if side==1 else q[::-1])
    uv=[(p.x+seed*.37,p.y+.2*seed) for p in vs]
    b=MB(); b.mesh(vs,fs,mat,uvs=uv); o=b.obj(name,(0,0,0),merge=True); o.location=loc; o.rotation_euler=rot; return o
def lathe(name,prof,loc,mat,n=32,smooth=True,rot=(0,0,0),cap=True):
    vs=[];fs=[];uv=[]
    for k,(r,z) in enumerate(prof):
        for i in range(n): a=2*pi*i/n; vs.append((r*math.cos(a),r*math.sin(a),z))
    for k in range(len(prof)-1):
        for i in range(n): j=(i+1)%n; fs.append((k*n+i,k*n+j,(k+1)*n+j,(k+1)*n+i))
    b=MB(); b.mesh(vs,fs,mat,smooth=smooth)
    if cap:
        if prof[0][0]>1e-4: b.poly([vs[i] for i in range(n)][::-1],mat)
        if prof[-1][0]>1e-4: b.poly([vs[(len(prof)-1)*n+i] for i in range(n)],mat)
    o=b.obj(name,(0,0,0),merge=True); o.location=loc; o.rotation_euler=rot
    return o
def cyl(name,r,z0,z1,x,y,mat,n=28,bev=.002,r2=None):
    r2=r if r2 is None else r2; h=z1-z0; bv=min(bev,h*.3,r*.3)
    o=lathe(name,[(r-bv,0),(r,bv),(r2,h-bv),(r2-bv,h)],(x,y,z0),mat,n); shade(o); return o
def shade(o,ang=35):
    me=o.data
    bm=bmesh.new(); bm.from_mesh(me)
    for e in bm.edges: e.smooth=not(len(e.link_faces)==2 and e.calc_face_angle(0)>math.radians(ang))
    for f in bm.faces: f.smooth=True
    bm.to_mesh(me); bm.free(); return o
def tube(name,pts,r,mat,n=12,closed=False):
    P=[Vector(p) for p in pts]; vs=[];fs=[]; prev=None; m=len(P)
    for k,p in enumerate(P):
        if closed: t=(P[(k+1)%m]-P[k-1]).normalized()
        else: t=((P[min(k+1,m-1)]-P[k]).normalized()+(P[k]-P[max(k-1,0)]).normalized()).normalized()
        if prev is None: a=t.cross(Vector((0,0,1)) if abs(t.z)<.9 else Vector((1,0,0))).normalized()
        else: a=(prev-t*prev.dot(t)).normalized()
        prev=a; c=t.cross(a); sc=1
        if not closed and 0<k<m-1: sc=1/max(.5,abs(t.dot((P[k+1]-P[k]).normalized())))
        for i in range(n): w=2*pi*i/n; vs.append(p+(a*math.cos(w)+c*math.sin(w))*r)
    K=m if closed else m-1
    for k in range(K):
        for i in range(n): j=(i+1)%n; q=(k+1)%m; fs.append((k*n+i,k*n+j,q*n+j,q*n+i))
    b=MB(); b.mesh(vs,fs,mat)
    if not closed: b.poly(vs[:n][::-1],mat); b.poly(vs[-n:],mat)
    return b.obj(name)
def sphere(name,r,loc,mat,n=32,sq=(1,1,1)):
    o=lathe(name,[(max(1e-5,r*math.sin(pi*k/(n//2))),-r*math.cos(pi*k/(n//2))) for k in range(n//2+1)],loc,mat,n,cap=False); o.scale=sq; return o
def rrect(cx,cy,w,h,r,n=6):
    pts=[]
    for (sx,sy,a0) in ((1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)):
        for k in range(n+1): a=math.radians(a0+90*k/n); pts.append((cx+sx*(w/2-r)+r*math.cos(a),cy+sy*(h/2-r)+r*math.sin(a)))
    return pts
def prism(name,pts,z0,z1,mat,loc=(0,0,0),rot=(0,0,0),bev=.002,seg=2,ang=50):
    bm=bmesh.new(); vs=[bm.verts.new((p[0],p[1],z0)) for p in pts]; f=bm.faces.new(vs); 
    r=bmesh.ops.extrude_face_region(bm,geom=[f]); top=[v for v in r['geom'] if isinstance(v,bmesh.types.BMVert)]; bmesh.ops.translate(bm,vec=(0,0,z1-z0),verts=top); bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    if bev:
        es=[e for e in bm.edges if len(e.link_faces)==2 and abs(e.verts[0].co.z-e.verts[1].co.z)<1e-6]; bmesh.ops.bevel(bm,geom=es,offset=bev,segments=seg,profile=.5,affect='EDGES')
    ul=bm.loops.layers.uv.new('UVMap')
    for f in bm.faces:
        a,b=_uvaxes(f.normal)
        for l in f.loops: l[ul].uv=(l.vert.co[a],l.vert.co[b])
    me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free(); me.materials.append(M[mat]); o=bpy.data.objects.new(name,me); o.location=loc; o.rotation_euler=rot; link(o); return shade(o,ang)
# ---------- gotowe modele CC0 ----------
TPL={}
def asset(name,join=True):
    if name in TPL: return TPL[name]
    before=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=f'{R}/models/{name}/{name}.gltf'); new=[o for o in bpy.data.objects if o not in before]
    ms=[o for o in new if o.type=='MESH']; bpy.context.view_layer.update()
    parts={}
    for o in ms:
        me=o.data.copy() if o.data.users>1 else o.data; me.transform((Matrix.Scale(.1,4) if name=='steel_frame_shelves_01' else Matrix())@o.matrix_world); parts[o.name.split('.')[0]]=me
    if join and len(parts)>1:
        bm=bmesh.new(); mats=[]; 
        for me in parts.values():
            idx=[]
            for mt in me.materials:
                if mt not in mats: mats.append(mt)
                idx.append(mats.index(mt))
            n0=len(bm.faces); bm.from_mesh(me); bm.faces.ensure_lookup_table()
            for f in bm.faces[n0:]: f.material_index=idx[f.material_index] if idx else 0
        me=bpy.data.meshes.new(name); bm.to_mesh(me); bm.free()
        for mt in mats: me.materials.append(mt)
        parts={name:me}
    for o in new: bpy.data.objects.remove(o)
    for k,me in parts.items():
        cs=[v.co for v in me.vertices]; lo=Vector([min(c[i] for c in cs) for i in range(3)]); hi=Vector([max(c[i] for c in cs) for i in range(3)])
        me.transform(Matrix.Translation(-Vector(((lo.x+hi.x)/2,(lo.y+hi.y)/2,lo.z)))); me['dim']=list(hi-lo); me.name=k
        for mt in me.materials:
            if mt: 
                mt.use_backface_culling=False
    TPL[name]=parts; return parts
def place(name,loc,rot=0,scale=1,part=None,join=True,label=None,tilt=(0,0)):
    p=asset(name,join); me=p[part] if part else next(iter(p.values())); o=bpy.data.objects.new(label or me.name,me); o.location=loc; o.rotation_euler=(tilt[0],tilt[1],math.radians(rot)); o.scale=(scale,)*3 if not isinstance(scale,tuple) else scale; return link(o)
def copy(o,loc,rot=None,name=None):
    n=bpy.data.objects.new(name or o.name,o.data); n.location=loc; n.rotation_euler=o.rotation_euler.copy(); n.scale=o.scale
    if rot is not None: n.rotation_euler[2]=rot
    for c in o.users_collection[:1]: c.objects.link(n)
    return n
class Group:
    """zapamiętuje obiekty utworzone w bloku i pozwala je ustawić / powielić jako zestaw"""
    def __init__(s,name): s.name=name
    def __enter__(s): s.b=set(CUR[0].objects); return s
    def __exit__(s,*a): s.o=[o for o in CUR[0].objects if o not in s.b]
    def at(s,x,y,z,rot=0,scale=1):
        e=bpy.data.objects.new(s.name,None); e.empty_display_size=.2; link(e)
        for o in s.o:
            if o.parent is None: o.parent=e
        e.location=(x,y,z); e.rotation_euler[2]=math.radians(rot); e.scale=(scale,)*3; s.e=e; return s
    def dup(s,x,y,z,rot=0):
        e=bpy.data.objects.new(s.name,None); e.empty_display_size=.2; link(e)
        for o in s.o:
            n=bpy.data.objects.new(o.name,o.data); n.location=o.location; n.rotation_euler=o.rotation_euler; n.scale=o.scale; n.parent=e; link(n)
        e.location=(x,y,z); e.rotation_euler[2]=math.radians(rot); return e
def light(name,kind,loc,power,size=.1,col=(1,.86,.7),rot=(0,0,0),spot=None,blend=.6,size_y=None):
    l=bpy.data.lights.new(name,kind); l.energy=power; l.color=col
    if kind=='AREA':
        l.size=size
        if size_y: l.shape='RECTANGLE'; l.size_y=size_y
    elif kind=='SPOT': l.spot_size=math.radians(spot or 90); l.spot_blend=blend; l.shadow_soft_size=size
    else: l.shadow_soft_size=size
    o=bpy.data.objects.new(name,l); o.location=loc; o.rotation_euler=rot; return link(o)
