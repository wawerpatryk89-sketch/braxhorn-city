"""Kafle powierzchni do gry: rodzina → kolor względny (średnia 0.5) i mapa normalnych, bez szwów."""
import bpy,numpy as np,cv2,math,random
B='/home/claude/blend/'; T=B+'gra/tex/'; N=1024
def bezszwu(a,p=.22):
    """Miękkie przejście na brzegach: obraz sklejony ze swoim przesunięciem o pół kafla."""
    n=a.shape[0]; b=np.roll(a,(n//2,n//2),(0,1)); x=np.minimum(np.arange(n),n-1-np.arange(n))/n; w=np.clip(x/p,0,1); w=w*w*(3-2*w); W=np.minimum.outer(w,w)[...,None]; return a*W+b*(1-W)
def zapisz(nazwa,kol,nor):
    k=np.clip(kol,0,None); m=k.reshape(-1,3).mean(0); g=(k@np.float32([.3,.55,.15]))[...,None]; g/=g.mean(); r=.75*g+.25*k/m; r=np.where(r>1.35,1.35+.5*np.tanh((r-1.35)/.5),r); r=np.clip(r/r.mean()*.5,0,1); cv2.imwrite(T+nazwa+'_k.png',(np.clip(np.where(r<.0031308,r*12.92,1.055*r**(1/2.4)-.055),0,1)[...,::-1]*255+.5).astype(np.uint8))
    n=nor/np.maximum(1e-6,np.linalg.norm(nor,axis=2,keepdims=True)); cv2.imwrite(T+nazwa+'_n.png',((n[...,::-1]*.5+.5)*255+.5).clip(0,255).astype(np.uint8)); print(nazwa,m.round(3),'odch',float((k.mean(2)/k.mean()).std().round(3)),'nachylenie',float(np.abs(n[...,:2]).mean().round(3)),flush=True)
def lin(p):
    a=cv2.imread(p,1)[...,::-1].astype(np.float32)/255; a=cv2.resize(a,(N,N),interpolation=cv2.INTER_AREA); return np.where(a<.04045,a/12.92,((a+.055)/1.055)**2.4)
def nrm(p): a=cv2.resize(cv2.imread(p,1)[...,::-1].astype(np.float32)/255,(N,N),interpolation=cv2.INTER_AREA)*2-1; return a
E=B+'exp/tekstury/'; G=B+'tex_grunt/'
zapisz('deska',lin(E+'t0063.jpg'),nrm(E+'t0064.jpg')); zapisz('kora',lin(E+'t0090.jpg'),nrm(E+'t0091.jpg'))
for n,p in (('ziemia','ziemia'),('piasek','piasek')): zapisz(n,lin(G+p+'_kolor.jpg'),nrm(G+p+'_normal.jpg'))
# gont: rzędy klepek co 17 cm, kafel 2.04 m
rg=np.random.default_rng(7); L=2.04; H=np.zeros((N,N),np.float32); C=np.ones((N,N,3),np.float32); px=N/L
sl=cv2.resize(rg.normal(0,1,(N//2,24)).astype(np.float32),(N,N),interpolation=cv2.INTER_LINEAR); sl=bezszwu(np.repeat(cv2.GaussianBlur(rg.normal(0,1,(N,N)).astype(np.float32),(0,0),14,sigmaY=.7)[...,None],3,2))[...,0]; sl/=sl.std()
for r in range(12):
    x0=r*.17; w=[]
    while sum(w)<L-.17: w.append(rg.uniform(.085,.16))
    w.append(L-sum(w)); y=rg.uniform(0,L)
    for d in w:
        u=rg.random(); a=int(x0*px); b=int((x0+.17)*px); c=(np.arange(int(y*px),int((y+d-.006)*px)))%N; s=np.linspace(0,1,b-a)[None]; H[np.ix_(c,np.arange(a,b)%N)]=.004+s*.016+rg.uniform(0,.006)
        br=np.array([1,.93,.84])*(.62+.75*u) if rg.random()<.8 else np.array([.95,.98,.9])*(.8+.5*u); C[np.ix_(c,np.arange(a,b)%N)]=br*(1-.35*(1-s[...,None])**6); y+=d
H+=sl*.0008; C*=(1+sl*.10)[...,None]; C[H<=.002]*=.25; Hs=cv2.GaussianBlur(np.tile(H,(3,3)),(0,0),.8)[N:2*N,N:2*N]; gx=(np.roll(Hs,-1,1)-np.roll(Hs,1,1))*px/2; gy=(np.roll(Hs,-1,0)-np.roll(Hs,1,0))*px/2; zapisz('gont',C.clip(.02),np.dstack([-gx,gy,np.ones_like(gx)]))
# pozostałe: prawdziwe materiały z Blendera na płaskiej próbce
def kafel(nazwa,plik,material,sx,sy,uv=None,extra=None):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc=bpy.context.scene
    with bpy.data.libraries.load(B+f'lekkie/premium_{plik}.blend') as (a,b): b.materials=[material]
    m=b.materials[0]; nt=m.node_tree; me=bpy.data.meshes.new('p'); me.from_pydata([(0,0,0),(sx,0,0),(sx,sy,0),(0,sy,0)],[],[(0,1,2,3)]); l=me.uv_layers.new(name='UVMap'); q=uv or (sx,sy); [setattr(l.data[k],'uv',v) for k,v in enumerate(((0,0),(q[0],0),(q[0],q[1]),(0,q[1])))]; me.materials.append(m); o=bpy.data.objects.new('p',me); sc.collection.objects.link(o)
    b=next(x for x in nt.nodes if x.type=='BSDF_PRINCIPLED'); out=next(x for x in nt.nodes if x.type=='OUTPUT_MATERIAL'); em=nt.nodes.new('ShaderNodeEmission'); kol=b.inputs['Base Color'].links[0].from_socket if b.inputs['Base Color'].is_linked else None; nor=b.inputs['Normal'].links[0].from_socket if b.inputs['Normal'].is_linked else None; R=[]
    cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.ortho_scale=max(sx,sy); c=bpy.data.objects.new('c',cam); c.location=(sx/2,sy/2,3); sc.collection.objects.link(c); sc.camera=c; r=sc.render; r.engine='CYCLES'; sc.cycles.samples=16; sc.cycles.use_denoising=False; r.resolution_x=int(N*sx/max(sx,sy)); r.resolution_y=int(N*sy/max(sx,sy)); sc.view_settings.view_transform='Raw'; r.image_settings.file_format='OPEN_EXR'; r.image_settings.color_depth='32'; nt.links.new(em.outputs[0],out.inputs[0])
    for w,s in (('k',kol),('n',nor)):
        for lk in list(em.inputs[0].links): nt.links.remove(lk)
        if s is None: em.inputs[0].default_value=(1,1,1,1) if w=='k' else (0,0,1,1); 
        elif w=='n': 
            a=nt.nodes.new('ShaderNodeVectorMath'); a.operation='MULTIPLY_ADD'; a.inputs[1].default_value=(.5,.5,.5); a.inputs[2].default_value=(.5,.5,.5); nt.links.new(s,a.inputs[0]); nt.links.new(a.outputs[0],em.inputs[0])
        else: nt.links.new(s,em.inputs[0])
        r.filepath=B+f'gra/tex/_{w}.exr'; bpy.ops.render.render(write_still=True); im=bpy.data.images.load(r.filepath); im.colorspace_settings.name='Non-Color'; p=np.array(im.pixels[:],np.float32).reshape(im.size[1],im.size[0],4)[::-1,:,:3]; bpy.data.images.remove(im); R.append(cv2.resize(p,(N,N),interpolation=cv2.INTER_AREA))
    k,n=R; n=n*2-1 if nor else np.dstack([np.zeros((N,N,2)),np.ones((N,N))]); zapisz(nazwa,bezszwu(k),bezszwu(n))
kafel('bal','stanowiska','bal jasny',3.0,1.5); kafel('kamien','sauna','głaz jasny',1.2,1.2); kafel('tkanina','stanowiska','płótno workowe',.5,.5); kafel('skora','domek','skóra',.5,.5); kafel('metal','oktagon','kute żelazo',.6,.6)
