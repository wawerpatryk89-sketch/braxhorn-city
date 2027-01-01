import bpy, bmesh, os, json, math, random
import numpy as np
from mathutils import Matrix, Vector, Euler
A='/home/claude/assets'; W='/home/claude/work'
TEXINFO=json.load(open(A+'/textures.json'))
rng=np.random.default_rng(7); R=random.Random(7)
pi=math.pi
# ---------------------------------------------------------------- materials
GRAIN_U={'rosewood_veneer_02','oak_wood_planks','wooden_floor_01','wood_floor_deck'}   # ziarno wzdłuż U
_img={}
def image(path,noncolor=False):
    k=(path,noncolor)
    if k not in _img:
        im=bpy.data.images.load(path,check_existing=True)
        im.colorspace_settings.name='Non-Color' if noncolor else 'sRGB'
        _img[k]=im
    return _img[k]
def hexc(h,a=1.0):
    if isinstance(h,(tuple,list)): return (*h[:3],a)
    h=h.lstrip('#'); c=[int(h[i:i+2],16)/255 for i in (0,2,4)]
    return tuple((x/12.92 if x<=.04045 else ((x+.055)/1.055)**2.4) for x in c)+(a,)
_lum={}
def meanlum(path):
    if path not in _lum:
        from PIL import Image
        a=np.asarray(Image.open(path).convert('RGB').resize((256,256))).astype(float)/255
        a=np.where(a<=.04045,a/12.92,((a+.055)/1.055)**2.4); _lum[path]=(float((a@[.2126,.7152,.0722]).mean()),a.reshape(-1,3).mean(0))
    return _lum[path]
class NT:
    def __init__(s,nt): s.nt=nt; s.x=0
    def n(s,t,**k):
        n=s.nt.nodes.new(t); s.x+=180; n.location=(s.x,0)
        inp=k.pop('inp',{})
        for a,v in k.items(): setattr(n,a,v)
        for a,v in inp.items():
            if hasattr(v,'is_output'): s.nt.links.new(v,n.inputs[a])
            else: n.inputs[a].default_value=v
        return n
    def l(s,a,b): s.nt.links.new(a,b)
def newmat(name):
    m=bpy.data.materials.new(name); m.use_nodes=True; m.node_tree.nodes.clear()
    t=NT(m.node_tree); out=t.n('ShaderNodeOutputMaterial'); return m,t,out
def mixc(t,a,b,f=1.0,mode='MULTIPLY'):
    n=t.n('ShaderNodeMix',data_type='RGBA',blend_type=mode)
    for i,v in ((0,f),(6,a),(7,b)):
        if hasattr(v,'is_output'): t.l(v,n.inputs[i])
        else: n.inputs[i].default_value=v
    return n.outputs[2]
def math_(t,op,a,b=None,clamp=False):
    n=t.n('ShaderNodeMath',operation=op,use_clamp=clamp)
    for i,v in enumerate((a,b)):
        if v is None: continue
        if hasattr(v,'is_output'): t.l(v,n.inputs[i])
        else: n.inputs[i].default_value=v
    return n.outputs[0]
M={}; MI={}
def _reg(kind):
    def d(f):
        import inspect, functools; sg=inspect.signature(f)
        @functools.wraps(f)
        def w(*a,**k):
            b=sg.bind(*a,**k); b.apply_defaults(); q=dict(b.arguments); n=q.get('name')
            if n not in MI: MI[n]=dict(q,kind=kind)
            return f(*a,**k)
        return w
    return d
@_reg('pbr')
def pbr(name,tex,tint=None,mono=False,contrast=1.0,hsv=(0.5,1,1),rough=1.0,rough_add=0.0,bump=1.0,scale=1.0,metal=0,sheen=0,coat=0,spec=.5,vary=0.0,attr=None,translucent=0,dirt=0.0):
    """Materiał PBR ze skanu. UV w metrach; tint + mono = przebarwienie z zachowaniem struktury."""
    if name in M: return M[name]
    m,t,out=newmat(name); d=f'{A}/texs/{tex}'
    dim=TEXINFO[tex]['dimensions']; s=1000/dim[0]/scale
    uv=t.n('ShaderNodeUVMap'); uv.uv_map='UV'
    mp=t.n('ShaderNodeMapping',inp={'Vector':uv.outputs[0],'Scale':(s,s,s),'Rotation':(0,0,pi/2 if tex in GRAIN_U else 0)})
    def T(f,nc):
        n=t.n('ShaderNodeTexImage'); n.image=image(f'{d}/{f}.jpg',nc); t.l(mp.outputs[0],n.inputs[0]); return n
    di=T('diff',False); col=di.outputs[0]
    if mono:
        bw=t.n('ShaderNodeRGBToBW',inp={'Color':col}); l,_=meanlum(f'{d}/diff.jpg')
        v=math_(t,'DIVIDE',bw.outputs[0],l)
        if contrast!=1: v=math_(t,'POWER',v,contrast)
        cc=t.n('ShaderNodeCombineColor',inp={0:v,1:v,2:v}); col=mixc(t,cc.outputs[0],hexc(tint))
    elif tint: col=mixc(t,col,hexc(tint))
    if hsv!=(0.5,1,1):
        h=t.n('ShaderNodeHueSaturation',inp={'Hue':hsv[0],'Saturation':hsv[1],'Value':hsv[2],'Color':col}); col=h.outputs[0]
    if attr:
        at=t.n('ShaderNodeAttribute',attribute_name='Col'); col=mixc(t,col,at.outputs[0])
    if vary:
        g=t.n('ShaderNodeTexCoord'); no=t.n('ShaderNodeTexNoise',inp={'Vector':g.outputs['Object'],'Scale':.55,'Detail':5,'Roughness':.6})
        r=t.n('ShaderNodeMapRange',inp={0:no.outputs[0],1:.3,2:.7,3:1-vary,4:1+vary*.3}); c=t.n('ShaderNodeCombineColor',inp={0:r.outputs[0],1:r.outputs[0],2:r.outputs[0]}); col=mixc(t,col,c.outputs[0])
    p=t.n('ShaderNodeBsdfPrincipled'); t.l(col,p.inputs['Base Color'])
    ro=T('rough',True); rv=math_(t,'MULTIPLY',ro.outputs[0],rough)
    if rough_add: rv=math_(t,'ADD',rv,rough_add,True)
    t.l(rv,p.inputs['Roughness'])
    if bump:
        nm=t.n('ShaderNodeNormalMap',inp={'Strength':bump,'Color':T('nor',True).outputs[0]}); nm.uv_map='UV'; t.l(nm.outputs[0],p.inputs['Normal'])
    p.inputs['Metallic'].default_value=metal; p.inputs['Specular IOR Level'].default_value=spec
    if sheen: p.inputs['Sheen Weight'].default_value=sheen; p.inputs['Sheen Roughness'].default_value=.4
    if coat: p.inputs['Coat Weight'].default_value=coat; p.inputs['Coat Roughness'].default_value=.08
    sh=p.outputs[0]
    if translucent:
        tr=t.n('ShaderNodeBsdfTranslucent'); t.l(col,tr.inputs[0]); mx=t.n('ShaderNodeMixShader',inp={0:translucent}); t.l(sh,mx.inputs[1]); t.l(tr.outputs[0],mx.inputs[2]); sh=mx.outputs[0]
    t.l(sh,out.inputs[0]); M[name]=m; return m
@_reg('plain')
def plain(name,color,rough=.5,metal=0,coat=0,spec=.5,bump=0,bscale=200,emit=0,ecol=None,trans=0,ior=1.45,sheen=0,attr=False,rvar=0,sss=0,aniso=0):
    if name in M: return M[name]
    m,t,out=newmat(name)
    p=t.n('ShaderNodeBsdfPrincipled',inp={'Base Color':hexc(color),'Roughness':rough,'Metallic':metal,'Coat Weight':coat,'Coat Roughness':.05,'Specular IOR Level':spec,'Transmission Weight':trans,'IOR':ior,'Sheen Weight':sheen})
    if aniso: p.inputs['Anisotropic'].default_value=aniso
    if sss: p.inputs['Subsurface Weight'].default_value=sss; p.inputs['Subsurface Radius'].default_value=(.02,.015,.01)
    if attr:
        at=t.n('ShaderNodeAttribute',attribute_name='Col'); t.l(mixc(t,hexc(color),at.outputs[0]),p.inputs['Base Color'])
    if emit: p.inputs['Emission Color'].default_value=hexc(ecol or color); p.inputs['Emission Strength'].default_value=emit
    if bump or rvar:
        g=t.n('ShaderNodeTexCoord')
        no=t.n('ShaderNodeTexNoise',inp={'Vector':g.outputs['Object'],'Scale':bscale,'Detail':3})
        if bump: b=t.n('ShaderNodeBump',inp={'Strength':bump,'Distance':.002,'Height':no.outputs[0]}); t.l(b.outputs[0],p.inputs['Normal'])
        if rvar:
            n2=t.n('ShaderNodeTexNoise',inp={'Vector':g.outputs['Object'],'Scale':6,'Detail':6}); r=t.n('ShaderNodeMapRange',inp={0:n2.outputs[0],1:.3,2:.7,3:max(rough-rvar,0),4:min(rough+rvar,1)}); t.l(r.outputs[0],p.inputs['Roughness'])
    t.l(p.outputs[0],out.inputs[0]); M[name]=m; return m
@_reg('glass')
def glass(name='Szkło okienne',tint=(.90,.94,.92),refl=1.6,wobble=.03,opac=0):
    if name in M: return M[name]
    m,t,out=newmat(name)
    lw=t.n('ShaderNodeLayerWeight',inp={'Blend':.5}); f=math_(t,'POWER',lw.outputs['Facing'],5); f=math_(t,'MULTIPLY',f,.96); f=math_(t,'ADD',f,.04); f=math_(t,'MULTIPLY',f,refl,True)
    tr=t.n('ShaderNodeBsdfTransparent',inp={0:(*tint,1)}); gl=t.n('ShaderNodeBsdfAnisotropic',inp={'Roughness':0.0})
    if wobble:
        g=t.n('ShaderNodeTexCoord'); no=t.n('ShaderNodeTexNoise',inp={'Vector':g.outputs['Object'],'Scale':.9,'Detail':1}); b=t.n('ShaderNodeBump',inp={'Strength':wobble,'Distance':.05,'Height':no.outputs[0]}); t.l(b.outputs[0],gl.inputs['Normal'])
    mx=t.n('ShaderNodeMixShader',inp={0:f}); t.l(tr.outputs[0],mx.inputs[1]); t.l(gl.outputs[0],mx.inputs[2]); t.l(mx.outputs[0],out.inputs[0]); M[name]=m; return m
@_reg('emis')
def emission(name,color,strength):
    if name in M: return M[name]
    m,t,out=newmat(name); e=t.n('ShaderNodeEmission',inp={0:hexc(color),1:strength}); t.l(e.outputs[0],out.inputs[0]); M[name]=m; return m
@_reg('sheer')
def sheer(name,color='#f4f1ea',transp=.45):
    if name in M: return M[name]
    m,t,out=newmat(name)
    d=t.n('ShaderNodeBsdfDiffuse',inp={0:hexc(color)}); tl=t.n('ShaderNodeBsdfTranslucent',inp={0:hexc(color)}); tr=t.n('ShaderNodeBsdfTransparent')
    a=t.n('ShaderNodeMixShader',inp={0:.55}); t.l(d.outputs[0],a.inputs[1]); t.l(tl.outputs[0],a.inputs[2])
    b=t.n('ShaderNodeMixShader',inp={0:transp}); t.l(a.outputs[0],b.inputs[1]); t.l(tr.outputs[0],b.inputs[2]); t.l(b.outputs[0],out.inputs[0]); M[name]=m; return m
@_reg('leaf')
def leafmat(name,img=None,color=None,hue=.5,sat=1,val=1,transl=.35,rough=.45):
    """liście; atrybut Col (połowiony) tylko gdy val>=1.05"""
    if name in M: return M[name]
    m,t,out=newmat(name)
    if img:
        uv=t.n('ShaderNodeUVMap'); uv.uv_map='UV'; i=t.n('ShaderNodeTexImage',inp={0:uv.outputs[0]}); i.image=image(img); col=i.outputs[0]
    else:
        c=t.n('ShaderNodeRGB'); c.outputs[0].default_value=hexc(color); col=c.outputs[0]
    if val>1.04 or 'Kwiat' in name: at=t.n('ShaderNodeAttribute',attribute_name='Col'); col=mixc(t,col,at.outputs[0])
    h=t.n('ShaderNodeHueSaturation',inp={'Hue':hue,'Saturation':sat,'Value':val,'Color':col}); col=h.outputs[0]
    p=t.n('ShaderNodeBsdfPrincipled',inp={'Base Color':col,'Roughness':rough,'Specular IOR Level':.35})
    tl=t.n('ShaderNodeBsdfTranslucent',inp={0:mixc(t,col,(1.25,1.3,.55,1))})
    mx=t.n('ShaderNodeMixShader',inp={0:transl}); t.l(p.outputs[0],mx.inputs[1]); t.l(tl.outputs[0],mx.inputs[2]); t.l(mx.outputs[0],out.inputs[0]); M[name]=m; return m
@_reg('marble')
def marble(name,base='#f2f0ec',vein='#8d8a86',scale=1.0,rough=.12,strength=1.0):
    if name in M: return M[name]
    m,t,out=newmat(name); g=t.n('ShaderNodeTexCoord')
    w=t.n('ShaderNodeTexNoise',inp={'Vector':g.outputs['Object'],'Scale':1.3*scale,'Detail':8,'Roughness':.62,'Distortion':.8})
    v=math_(t,'ABSOLUTE',math_(t,'SUBTRACT',w.outputs[0],.5)); r=t.n('ShaderNodeMapRange',inp={0:v,1:0,2:.035,3:strength*.75,4:0}); r.interpolation_type='SMOOTHSTEP'
    n2=t.n('ShaderNodeTexNoise',inp={'Vector':g.outputs['Object'],'Scale':.9*scale,'Detail':3}); r2=t.n('ShaderNodeMapRange',inp={0:n2.outputs[0],1:.45,2:.65,3:0,4:1}); k=math_(t,'MULTIPLY',r.outputs[0],r2.outputs[0])
    n3=t.n('ShaderNodeTexNoise',inp={'Vector':g.outputs['Object'],'Scale':3*scale,'Detail':10,'Roughness':.7}); r3=t.n('ShaderNodeMapRange',inp={0:n3.outputs[0],1:.45,2:.8,3:0,4:.28*strength}); k=math_(t,'ADD',k,r3.outputs[0],True)
    col=mixc(t,hexc(base),hexc(vein),k,'MIX')
    p=t.n('ShaderNodeBsdfPrincipled',inp={'Base Color':col,'Roughness':rough,'Coat Weight':.3,'Coat Roughness':.05}); t.l(p.outputs[0],out.inputs[0]); M[name]=m; return m
@_reg('tiles')
def tiles(name,base,grout='#8c8882',w=.6,h=1.2,g=.003,rough=.25,tex=None,offset=.0,coat=0,vary=.06,bump=.5,swap=False,strength=0):
    """Płytki proceduralne w metrach (UV)."""
    if name in M: return M[name]
    m,t,out=newmat(name); uv=t.n('ShaderNodeUVMap'); uv.uv_map='UV'
    mp=t.n('ShaderNodeMapping',inp={'Vector':uv.outputs[0],'Rotation':(0,0,pi/2 if swap else 0)})
    b=t.n('ShaderNodeTexBrick',inp={'Vector':mp.outputs[0],'Color1':(1,1,1,1),'Color2':(1-vary*2,)*3+(1,),'Mortar':(0,0,0,1),'Scale':1,'Mortar Size':g/2,'Mortar Smooth':.1,'Bias':0,'Brick Width':w,'Row Height':h}); b.offset=offset; b.squash=1
    if tex:
        d=f'{A}/texs/{tex}'; s=1000/TEXINFO[tex]['dimensions'][0]; m2=t.n('ShaderNodeMapping',inp={'Vector':uv.outputs[0],'Scale':(s,s,s)}); i=t.n('ShaderNodeTexImage',inp={0:m2.outputs[0]}); i.image=image(d+'/diff.jpg'); l,_=meanlum(d+'/diff.jpg')
        bw=t.n('ShaderNodeRGBToBW',inp={0:i.outputs[0]}); v=math_(t,'DIVIDE',bw.outputs[0],l); c=t.n('ShaderNodeCombineColor',inp={0:v,1:v,2:v}); col=mixc(t,c.outputs[0],hexc(base))
    else:
        g3=t.n('ShaderNodeTexNoise',inp={'Vector':uv.outputs[0],'Scale':2.2,'Detail':8,'Roughness':.65}); r=t.n('ShaderNodeMapRange',inp={0:g3.outputs[0],1:.3,2:.7,3:1-vary,4:1+vary}); c=t.n('ShaderNodeCombineColor',inp={0:r.outputs[0],1:r.outputs[0],2:r.outputs[0]}); col=mixc(t,c.outputs[0],hexc(base))
    col=mixc(t,col,b.outputs[0]); col=mixc(t,col,hexc(grout),b.outputs[1],'MIX')
    ro=t.n('ShaderNodeMapRange',inp={0:b.outputs[1],1:0,2:1,3:rough,4:.8})
    bp=t.n('ShaderNodeBump',inp={'Strength':bump,'Distance':.002,'Height':b.outputs[1]}); bp.invert=True
    p=t.n('ShaderNodeBsdfPrincipled',inp={'Base Color':col,'Roughness':ro.outputs[0],'Normal':bp.outputs[0],'Coat Weight':coat}); t.l(p.outputs[0],out.inputs[0]); M[name]=m; return m
@_reg('pic')
def picmat(name,path,rough=.5):
    if name in M: return M[name]
    m,t,out=newmat(name); uv=t.n('ShaderNodeUVMap'); uv.uv_map='UV'; i=t.n('ShaderNodeTexImage',inp={0:uv.outputs[0]}); i.image=image(path); i.extension='EXTEND'
    p=t.n('ShaderNodeBsdfPrincipled',inp={'Base Color':i.outputs[0],'Roughness':rough}); t.l(p.outputs[0],out.inputs[0]); M[name]=m; return m
# ---------------------------------------------------------------- mesh builder
def _chtemplate():
    S=[(a,b,c) for a in(-1,1) for b in(-1,1) for c in(-1,1)]; idx={}
    k=0
    for s in S:
        for ax in range(3): idx[(s,ax)]=k; k+=1
    F=[]
    for ax in range(3):
        o=[i for i in range(3) if i!=ax]
        for sg in(-1,1):
            q=[]
            for (p,r) in((-1,-1),(1,-1),(1,1),(-1,1)):
                s=[0,0,0]; s[ax]=sg; s[o[0]]=p; s[o[1]]=r; q.append(idx[(tuple(s),ax)])
            F.append((q,ax,[sg if i==ax else 0 for i in range(3)]))
    for ax in range(3):
        o=[i for i in range(3) if i!=ax]
        for p in(-1,1):
            for r in(-1,1):
                s1=[0]*3; s1[ax]=-1; s1[o[0]]=p; s1[o[1]]=r; s2=list(s1); s2[ax]=1; s1=tuple(s1); s2=tuple(s2)
                n=[0]*3; n[o[0]]=p; n[o[1]]=r
                F.append(([idx[(s1,o[0])],idx[(s2,o[0])],idx[(s2,o[1])],idx[(s1,o[1])]],o[0],n))
    for s in S: F.append(([idx[(s,0)],idx[(s,1)],idx[(s,2)]],0,list(s)))
    sg=np.zeros((24,3)); ins=np.zeros((24,3))
    for (s,ax),i in idx.items():
        sg[i]=s; ins[i]=[0 if j==ax else 1 for j in range(3)]
    P=sg*(1-.2*ins); G=[]
    for q,ax,n in F:
        a,b,c=P[q[0]],P[q[1]],P[q[2]]
        if np.dot(np.cross(b-a,c-a),n)<0: q=q[::-1]
        G.append((q,ax))
    return sg,ins,G
_SG,_IN,_CF=_chtemplate()
_CL=np.array([i for q,_ in _CF for i in q]); _CS=np.array([len(q) for q,_ in _CF]); _CAX=np.array([ax for q,ax in _CF for i in q])
def M4(loc=(0,0,0),rot=(0,0,0),s=1):
    if not hasattr(s,'__len__'): s=(s,s,s)
    return np.array(Matrix.LocRotScale(Vector(loc),Euler(rot),Vector(s)))
class MB:
    def __init__(s): s.v=[];s.l=[];s.fs=[];s.uv=[];s.m=[];s.sm=[];s.col=[];s.nv=0;s.mats=[];s.mi={};s.X=np.eye(4);s.hascol=False
    def mat(s,m):
        if m.name not in s.mi: s.mi[m.name]=len(s.mats); s.mats.append(m)
        return s.mi[m.name]
    def raw(s,V,L,FS,UV,mat,smooth=False,col=None,X=None):
        V=np.asarray(V,float); X=s.X if X is None else s.X@X
        V=V@X[:3,:3].T+X[:3,3]; L=np.asarray(L); FS=np.asarray(FS)
        if np.linalg.det(X[:3,:3])<0:
            st=np.concatenate([[0],np.cumsum(FS)[:-1]]); rep=np.repeat(st,FS); pos=np.arange(len(L))-rep; ix=rep+np.repeat(FS,FS)-1-pos; L=L[ix]; UV=np.asarray(UV)[ix]
        s.v.append(V); s.l.append(L+s.nv); s.nv+=len(V); s.fs.append(FS); s.uv.append(np.asarray(UV,float)); s.m.append(np.full(len(FS),s.mat(mat))); s.sm.append(np.full(len(FS),smooth))
        if col is not None: s.hascol=True
        c=np.ones((len(L),4)); 
        if col is not None: c[:]=(list(col)+[1])[:4] if np.ndim(col)==1 else col
        s.col.append(c)
    def box(s,x0,y0,z0,x1,y1,z1,mat,c=.003,grain=None,jit=True,col=None,X=None):
        lo=np.minimum((x0,y0,z0),(x1,y1,z1)); hi=np.maximum((x0,y0,z0),(x1,y1,z1)); h=(hi-lo)/2; ce=(hi+lo)/2; c=min(c,h.min()*.49)
        V=ce+_SG*(h-_IN*c)
        if grain is None: grain=int(np.argmax(h))
        P=V[_CL]; UV=np.empty((len(_CL),2))
        for ax in range(3):
            k=_CAX==ax; a,b=[i for i in range(3) if i!=ax]
            if grain==a: u,v=b,a
            else: u,v=a,b
            UV[k,0]=P[k,u]; UV[k,1]=P[k,v]
        if jit: UV+=rng.random(2)*7
        s.raw(V,_CL,_CS,UV,mat,False,col,X)
    def cbox(s,cx,cy,z0,w,d,h,mat,**k): s.box(cx-w/2,cy-d/2,z0,cx+w/2,cy+d/2,z0+h,mat,**k)
    def poly(s,pts,mat,uv=None,col=None,X=None,smooth=False):
        P=np.asarray(pts,float)
        if uv is None:
            n=np.cross(P[1]-P[0],P[2]-P[0]); ax=int(np.argmax(abs(n))); a,b=[i for i in range(3) if i!=ax]; uv=P[:,[a,b]]
        s.raw(P,np.arange(len(P)),[len(P)],uv,mat,smooth,col,X)
    def prism(s,pts2,y0,y1,mat,plane='xz',sidemat=None,c=0):
        """wielokąt (x,z) wyciągnięty po y"""
        P=np.asarray(pts2,float); n=len(P); ar=np.sum(P[:,0]*np.roll(P[:,1],-1)-np.roll(P[:,0],-1)*P[:,1])
        if ar<0: P=P[::-1]
        mk={'xz':lambda p,t:np.c_[p[:,0],np.full(len(p),t),p[:,1]],'xy':lambda p,t:np.c_[p[:,0],p[:,1],np.full(len(p),t)],'yz':lambda p,t:np.c_[np.full(len(p),t),p[:,0],p[:,1]]}[plane]
        a,b=mk(P,y0),mk(P,y1); fl={'xz':1,'xy':0,'yz':0}[plane]
        s.raw(a,np.arange(n) if fl else np.arange(n)[::-1],[n],P if fl else P[::-1],mat); s.raw(b,np.arange(n)[::-1] if fl else np.arange(n),[n],P[::-1] if fl else P,mat)
        sm=sidemat or mat
        for i in range(n):
            j=(i+1)%n; q=[a[i],b[i],b[j],a[j]] if fl else [a[i],a[j],b[j],b[i]]; L=np.linalg.norm(P[j]-P[i]); uv=[(0,y0),(0,y1),(L,y1),(L,y0)] if fl else [(0,y0),(L,y0),(L,y1),(0,y1)]
            s.raw(q,range(4),[4],uv,sm)
    def grid(s,P,mat,uv=None,smooth=True,col=None,closeu=False,closev=False,X=None,flip=False):
        P=np.asarray(P,float); nu,nv=P.shape[:2]; I=np.arange(nu*nv).reshape(nu,nv)
        if uv is None:
            du=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=0),axis=2).mean(1))]; dv=np.r_[0,np.cumsum(np.linalg.norm(np.diff(P,axis=1),axis=2).mean(0))]; uv=np.stack(np.meshgrid(du,dv,indexing='ij'),-1)
        ui=np.arange(nu if closeu else nu-1); vi=np.arange(nv if closev else nv-1); a,b=np.meshgrid(ui,vi,indexing='ij'); a=a.ravel(); b=b.ravel(); a1=(a+1)%nu; b1=(b+1)%nv
        q=np.stack([I[a,b],I[a1,b],I[a1,b1],I[a,b1]],1)
        U=np.stack([uv[a,b],uv[np.minimum(a+1,nu-1) if not closeu else a1,b],uv[np.minimum(a+1,nu-1) if not closeu else a1,np.minimum(b+1,nv-1) if not closev else b1],uv[a,np.minimum(b+1,nv-1) if not closev else b1]],1)
        if flip: q=q[:,::-1]; U=U[:,::-1]
        s.raw(P.reshape(-1,3),q.ravel(),np.full(len(q),4),U.reshape(-1,2),mat,smooth,col,X)
    def lathe(s,prof,mat,seg=32,loc=(0,0,0),X=None,smooth=True,col=None):
        pr=np.asarray(prof,float); a=np.linspace(0,2*pi,seg+1); ca,sa=np.cos(a),np.sin(a)
        P=np.stack([pr[:,0][:,None]*ca,pr[:,0][:,None]*sa,np.repeat(pr[:,1][:,None],seg+1,1)],-1)+np.array(loc)
        L=np.r_[0,np.cumsum(np.linalg.norm(np.diff(pr,axis=0),axis=1))]; uv=np.stack(np.meshgrid(L,a*max(pr[:,0].max(),.01),indexing='ij'),-1)[...,::-1]
        s.grid(P,mat,uv,smooth,col,X=X,flip=True)
    def cyl(s,x,y,z0,z1,r,mat,seg=24,c=.002,X=None,r2=None,col=None):
        r2=r if r2 is None else r2; c=min(c,r*.4,abs(z1-z0)*.3)
        s.lathe([(0,z0),(r-c,z0),(r,z0+c),(r2,z1-c),(r2-c,z1),(0,z1)],mat,seg,(x,y,0),X,col=col)
    def tube(s,pts,r,mat,seg=10,caps=True,X=None,col=None):
        P=np.asarray(pts,float); n=len(P); T=np.gradient(P,axis=0); T/=np.linalg.norm(T,axis=1)[:,None]+1e-12
        u=np.array([0,0,1.]) if abs(T[0][2])<.9 else np.array([1.,0,0]); N=[]
        for i in range(n):
            u=u-T[i]*np.dot(u,T[i]); u/=np.linalg.norm(u)+1e-12; N.append(u)
        N=np.array(N); B=np.cross(T,N); a=np.linspace(0,2*pi,seg+1); r=np.broadcast_to(r,(n,))
        G=P[:,None]+(N[:,None]*np.cos(a)[None,:,None]+B[:,None]*np.sin(a)[None,:,None])*r[:,None,None]
        s.grid(G,mat,X=X,col=col,flip=True)
        if caps:
            for i,fl in((0,1),(n-1,0)):
                q=G[i][:-1]; s.raw(q if not fl else q[::-1],np.arange(seg),[seg],np.zeros((seg,2)),mat,False,col,X)
    def rod(s,a,b,r,mat,seg=10,**k): s.tube([a,np.add(a,b)/2,b],r,mat,seg,**k)
    def mesh(s,me,mats=None,X=None,smooth=True,uvname=None):
        """dołącz istniejącą siatkę"""
        V=np.empty(len(me.vertices)*3); me.vertices.foreach_get('co',V); L=np.empty(len(me.loops),int); me.loops.foreach_get('vertex_index',L); F=np.empty(len(me.polygons),int); me.polygons.foreach_get('loop_total',F)
        uv=np.zeros(len(L)*2)
        if me.uv_layers: me.uv_layers[0].uv.foreach_get('vector',uv)
        s.raw(V.reshape(-1,3),L,F,uv.reshape(-1,2),mats,smooth,None,X)
    def rbox(s,cx,cy,z0,w,d,h,r,mat,seg=4,X=None,jit=True,puff=0,col=None):
        """zaokrąglony blok (superelipsa narożna)"""
        bm=bmesh.new(); bmesh.ops.create_cube(bm,size=1); bmesh.ops.scale(bm,vec=(w,d,h),verts=bm.verts)
        bmesh.ops.bevel(bm,geom=bm.edges[:],offset=min(r,w*.49,d*.49,h*.49),segments=seg,profile=.5,affect='EDGES')
        if puff:
            bmesh.ops.subdivide_edges(bm,edges=[e for e in bm.edges if e.calc_length()>.06],cuts=6,use_grid_fill=True)
        bm.normal_update(); V=np.array([v.co for v in bm.verts])
        if puff:
            e=(1-(2*V[:,0]/w)**2).clip(0)*(1-(2*V[:,1]/d)**2).clip(0); V[:,2]+=np.sign(V[:,2])*puff*e
        L=[];FS=[];UV=[]; o=rng.random(2)*5 if jit else 0
        for f in bm.faces:
            n=f.normal; ax=max(range(3),key=lambda i:abs(n[i])); a,b=[i for i in range(3) if i!=ax]
            for v in f.verts: L.append(v.index); UV.append((v.co[a],v.co[b]))
            FS.append(len(f.verts))
        bm.free(); s.raw(V+np.array((cx,cy,z0+h/2)),L,FS,np.array(UV)+o,mat,True,col,X)
    def data(s,name,sharp=35):
        me=bpy.data.meshes.new(name)
        V=np.concatenate(s.v); L=np.concatenate(s.l); F=np.concatenate(s.fs); U=np.concatenate(s.uv)
        me.vertices.add(len(V)); me.vertices.foreach_set('co',V.ravel().astype(np.float32)); me.loops.add(len(L)); me.loops.foreach_set('vertex_index',L.astype(np.int32))
        me.polygons.add(len(F)); st=np.concatenate([[0],np.cumsum(F)[:-1]]); me.polygons.foreach_set('loop_start',st.astype(np.int32))
        for m in s.mats: me.materials.append(m)
        me.polygons.foreach_set('material_index',np.concatenate(s.m).astype(np.int32))
        uv=me.uv_layers.new(name='UV'); uv.uv.foreach_set('vector',U.ravel().astype(np.float32))
        if s.hascol:
            c=me.color_attributes.new('Col','BYTE_COLOR','CORNER'); c.data.foreach_set('color',np.concatenate(s.col).ravel().astype(np.float32))
        me.update(calc_edges=True)
        sm=np.concatenate(s.sm); me.polygons.foreach_set('use_smooth',sm)
        if sm.any() and sharp: me.set_sharp_from_angle(angle=math.radians(sharp))
        return me
    def emit(s,C,parent=None):
        """element ruchomy/interaktywny: origin w osi zawiasu + właściwości"""
        name,pv,pr=s.meta; me=s.data(name); me.transform(Matrix.Translation(-Vector(pv))); o=bpy.data.objects.new(name,me); C.objects.link(o); o.parent=parent; o.location=pv; apply_props(o,pr); return o
    def obj(s,name,coll,parent=None,loc=(0,0,0),rot=(0,0,0),sharp=35):
        o=bpy.data.objects.new(name,s.data(name,sharp)); coll.objects.link(o); o.parent=parent; o.location=loc; o.rotation_euler=rot; return o
def part(name,pivot,typ,**pr):
    p=MB(); p.meta=(name,tuple(float(v) for v in pivot),dict(typ=typ,**pr)); return p
def apply_props(o,pr):
    for k,v in pr.items(): o[k]=v
    if pr.get('start') and pr['typ']=='zawias': o.rotation_mode='AXIS_ANGLE'; o.rotation_axis_angle=(math.radians(pr['kat']),*pr['os'])
# ---------------------------------------------------------------- collections / assets
def coll(name,parent=None):
    c=bpy.data.collections.get(name)
    if not c: c=bpy.data.collections.new(name); (parent or bpy.context.scene.collection).children.link(c)
    return c
LIB=json.load(open(W+'/lib.json')); _am={}
def asset_mesh(asset,part=None):
    """zwraca listę siatek modelu z biblioteki (wczytywane raz)"""
    keys=[a for a in LIB[asset] if part is None or any(p==a[0].split('|')[1] or (p.endswith('*') and a[0].split('|')[1].startswith(p[:-1])) for p in ([part] if isinstance(part,str) else part))]
    need=[a[0] for a in keys if a[0] not in _am]
    if need:
        with bpy.data.libraries.load(W+'/lib.blend',link=False) as (src,dst): dst.meshes=[n for n in src.meshes if n in need]
        for n,me in zip([n for n in dst.meshes],dst.meshes): pass
        for me in dst.meshes: _am[me.name]=me; me.use_fake_user=False
    return [_am[k[0]] for k in keys],keys
def put(asset,coll_,loc=(0,0,0),rot=0,s=1,parent=None,part=None,name=None,center=False,rx=0,ry=0):
    ms,keys=asset_mesh(asset,part); out=[]
    X=Matrix.LocRotScale(Vector(loc),Euler((rx,ry,rot)),Vector((s,s,s) if not hasattr(s,'__len__') else s))
    off=Vector((0,0,0))
    if center:
        lo=np.min([k[1] for k in keys],0); hi=np.max([k[2] for k in keys],0); off=Vector((-(lo[0]+hi[0])/2,-(lo[1]+hi[1])/2,-lo[2]))
    for me in ms:
        o=bpy.data.objects.new(name or asset,me); coll_.objects.link(o); o.parent=parent; o.matrix_local=X@Matrix.Translation(off); out.append(o)
    return out
def light(kind,name,coll_,loc,energy,color=(1,.88,.74),size=.1,parent=None,rot=(0,0,0),sizey=None,spot=None):
    d=bpy.data.lights.new(name,kind); d.energy=energy; d.color=color
    if kind=='AREA':
        d.size=size
        if sizey: d.shape='RECTANGLE'; d.size_y=sizey
    elif kind=='SPOT': d.spot_size=math.radians(spot or 70); d.spot_blend=.6; d.shadow_soft_size=size
    else: d.shadow_soft_size=size
    o=bpy.data.objects.new(name,d); coll_.objects.link(o); o.parent=parent; o.location=loc; o.rotation_euler=rot; return o
