"""Karty roślin, żwir i dywan: rendery ortogonalne z prawdziwej geometrii sceny (kolor z alfą + normalna)."""
import sys; sys.path.insert(0,'/home/claude/dom/src')
import bpy,math,random,numpy as np
from mathutils import Vector,Matrix
from PIL import Image
bpy.ops.wm.read_factory_settings(use_empty=True)
import lib,garden,mats
from lib import *
mats.make(); OUT='/home/claude/game/tex'; sc=bpy.context.scene; use('X')
def flat(mat,mode,ao=.02,c2=None):
    """materiał do wypalania: kolor*AO albo normalna jako emisja"""
    m=M[mat].copy(); nt=m.node_tree; N=nt.nodes; L=nt.links; o=next(n for n in N if n.type=='OUTPUT_MATERIAL'); b=next((n for n in N if n.type=='BSDF_PRINCIPLED'),None); e=N.new('ShaderNodeEmission')
    if mode=='col':
        s=b.inputs['Base Color']; a=N.new('ShaderNodeAmbientOcclusion'); a.inputs['Distance'].default_value=ao; a.samples=4
        mx=N.new('ShaderNodeMix'); mx.data_type='RGBA'; mx.blend_type='MULTIPLY'; mx.inputs['Factor'].default_value=.85; ca=[i for i in mx.inputs if i.type=='RGBA']
        if s.links: L.new(s.links[0].from_socket,ca[0])
        else: ca[0].default_value=s.default_value
        L.new(a.outputs['AO'],ca[1]); L.new(next(x for x in mx.outputs if x.type=='RGBA'),e.inputs[0])
    else:
        g=N.new('ShaderNodeNewGeometry'); v=N.new('ShaderNodeVectorMath'); v.operation='MULTIPLY_ADD'; v.inputs[1].default_value=(.5,.5,.5); v.inputs[2].default_value=(.5,.5,.5); L.new(g.outputs['Normal'],v.inputs[0]); L.new(v.outputs[0],e.inputs[0])
    L.new(e.outputs[0],o.inputs[0]); return m
def bake(objs,cx,cy,w,h,px,name,alpha,ao=.02,smp=24,gain=1):
    cam=bpy.data.cameras.new('c'); cam.type='ORTHO'; cam.ortho_scale=max(w,h); co=bpy.data.objects.new('c',cam); co.location=(cx,cy,5); sc.collection.objects.link(co); sc.camera=co
    sc.render.engine='CYCLES'; sc.cycles.device='CPU'; sc.cycles.samples=smp; sc.cycles.use_denoising=False; sc.cycles.use_adaptive_sampling=False; sc.cycles.pixel_filter_type='BLACKMAN_HARRIS'; sc.cycles.filter_width=1.2; sc.render.film_transparent=True; sc.view_settings.view_transform='Raw'; sc.render.image_settings.file_format='OPEN_EXR'; sc.render.image_settings.color_mode='RGBA'; sc.render.image_settings.color_depth='32'
    sc.render.resolution_x=int(px*w/max(w,h)); sc.render.resolution_y=int(px*h/max(w,h)); res={}
    orig={o:list(o.data.materials) for o in objs}
    for mode in ('col','nor'):
        ms={}
        for o in objs:
            for i,m in enumerate(orig[o]):
                if (m.name) not in ms: ms[m.name]=flat(m.name,mode,ao)
                o.data.materials[i]=ms[m.name]
        sc.render.filepath=f'/tmp/b_{mode}.exr'; bpy.ops.render.render(write_still=True)
        im=bpy.data.images.load(sc.render.filepath); im.colorspace_settings.name='Non-Color'; a=np.empty(im.size[0]*im.size[1]*4,np.float32); im.pixels.foreach_get(a); res[mode]=a.reshape(im.size[1],im.size[0],4)[::-1]; bpy.data.images.remove(im)
    for o in objs:
        for i,m in enumerate(orig[o]): o.data.materials[i]=m
    bpy.data.objects.remove(co); c,n=res['col'],res['nor']; al=c[...,3]; A=np.maximum(al,1e-4)[...,None]; col=c[...,:3]/A*gain; nn=n[...,:3]/A
    if alpha:   # rozlej kolor pod przezroczystość, żeby krawędzie nie ciemniały w oddali
        mk=al>.35; C=np.where(mk[...,None],col,0); Wt=mk.astype(np.float32); acc=C.copy(); ww=Wt.copy(); lv=[]
        cc,cw=C,Wt
        while min(cw.shape)>1 and cw.shape[0]%2==0 and cw.shape[1]%2==0:
            cc=(cc[::2,::2]+cc[1::2,::2]+cc[::2,1::2]+cc[1::2,1::2]); cw=(cw[::2,::2]+cw[1::2,::2]+cw[::2,1::2]+cw[1::2,1::2]); lv.append((cc,cw))
        fill=C
        filled=mk.copy(); outc=C.copy()
        for k,(cc,cw) in enumerate(lv,1):
            f=2**k; v=np.repeat(np.repeat(np.where(cw[...,None]>0,cc/np.maximum(cw[...,None],1e-6),0),f,0),f,1); h_=np.repeat(np.repeat(cw>0,f,0),f,1)&~filled; outc[h_]=v[h_]; filled|=h_
        col=outc; nn=np.where(mk[...,None],nn,np.array([.5,.5,1]))
    s=lambda a:np.where(a<=.0031308,a*12.92,1.055*np.clip(a,0,1)**(1/2.4)-.055); rgb=(np.clip(s(np.clip(col,0,1)),0,1)*255+.5).astype('uint8')
    if alpha: Image.fromarray(np.dstack([rgb,(np.clip(al,0,1)*255).astype('uint8')])).save(f'{OUT}/{name}_BaseColor.png',optimize=True)
    else: Image.fromarray(rgb).save(f'{OUT}/{name}_BaseColor.jpg',quality=86,optimize=True)
    Image.fromarray((np.clip(nn,0,1)*255+.5).astype('uint8')).save(f'{OUT}/{name}_Normal.jpg',quality=88,subsampling=0); print(name,rgb.shape,'sr. kolor lin',col.reshape(-1,3).mean(0).round(3),flush=True)
def clear():
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
import sys as _s
if 'karty' in _s.argv:
    # --- gałązki tui: 4 kępy w atlasie 2x2, każda 0.30 x 0.30 m, nasada na dole
    def sprays(cx,cy,mat,seed,kind):
        rg=random.Random(seed); vs=[];fs=[]
        if kind=='tuja':
            for k in range(150):
                t=rg.random(); y=-.135+.25*t; hw=.105*(1-.65*t)*(.55+.45*min(1,t*5)); x=rg.uniform(-1,1)*hw; c=Vector((x,y,rg.uniform(0,.05))); out=Vector((x*3.2+rg.uniform(-.25,.25),1,rg.uniform(-.1,.5))).normalized(); side=out.cross(Vector((rg.uniform(-.25,.25),rg.uniform(-.25,.25),1))).normalized(); L=rg.uniform(.045,.085)
                for j in range(9):
                    s=-1 if j%2 else 1; b=c+out*L*(j/9-.3); e=b+out*L*.34+side*s*L*.36*(1-.5*j/9) if j<8 else b+out*L*.4; w=(e-b).cross(Vector((0,0,1))).normalized()*.0028; i=len(vs); m=(b+e)/2; vs+=[b,m+w,e,m-w]; fs.append((i,i+1,i+2,i+3))
        elif kind=='bukszpan':
            for k in range(520):
                a=rg.uniform(0,6.28); r=.125*math.sqrt(rg.random())*(1+.12*math.sin(5*a+seed)); c=Vector((r*math.cos(a),r*math.sin(a),rg.uniform(0,.05)*(1-r/.16))); n=Vector((rg.uniform(-.7,.7)+c.x*4,rg.uniform(-.7,.7)+c.y*4,1)).normalized(); u=n.cross(Vector((rg.uniform(-1,1),rg.uniform(-1,1),rg.uniform(-1,1)))).normalized(); w=n.cross(u); l=rg.uniform(.016,.026); i=len(vs); vs+=[c-u*l*.5,c+w*l*.27,c+u*l*.5,c-w*l*.27]; fs.append((i,i+1,i+2,i+3))
        else:   # liście drzewa
            for k in range(230):
                a=rg.uniform(0,6.28); r=.135*math.sqrt(rg.random())*(1+.18*math.sin(4*a+seed)); c=Vector((r*math.cos(a),r*math.sin(a),rg.uniform(0,.08))); n=Vector((rg.uniform(-.8,.8),rg.uniform(-.8,.8),1)).normalized(); u=n.cross(Vector((rg.uniform(-1,1),rg.uniform(-1,1),rg.uniform(-1,1)))).normalized(); w=n.cross(u); l=rg.uniform(.030,.046); i=len(vs); q=[c+u*l*.5*math.cos(t)+w*l*.29*math.sin(t) for t in (0,1.05,2.1,3.14,4.19,5.24)]; vs+=q; fs.append(tuple(range(i,i+6)))
        mb=MB(); mb.mesh(vs,fs,mat,uvs=[(0,0)]*len(vs)); o=mb.obj('k',(0,0,0)); o.location=(cx,cy,0); return o
    for nm,mt,kd,px in (('Tuja','tuja','tuja',2048),('Bukszpan','bukszpan','bukszpan',1024),('Berberys','berberys','bukszpan',1024),('Lisc','lisc_b','lisc',1024)):
        ob=[sprays((i%2-.5)*.30,(i//2-.5)*.30,mt,i*7+3,kd) for i in range(4)]; bpy.context.view_layer.update(); bake(ob,0,0,.6,.6,px,nm,True,.03,48); clear()
    # --- kępki trawy: pas 0.5 x 0.0625... rysowany z boku
    rg=random.Random(4); vs=[];fs=[]
    for k in range(150):
        x=rg.uniform(-.245,.245); h=rg.uniform(.030,.056); w=rg.uniform(.0011,.0019); ln=rg.uniform(-.55,.55)*h; z=rg.uniform(0,.03); i=len(vs); P=[(x-w,-.03125,z),(x+w,-.03125,z),(x+ln*.3+w*.85,-.03125+h*.55,z),(x+ln*.3-w*.85,-.03125+h*.55,z),(x+ln,-.03125+h,z)]; vs+=[Vector(p) for p in P]; fs+=[(i,i+1,i+2,i+3),(i+3,i+2,i+4)]
    mb=MB(); mb.mesh(vs,fs,'zdzblo',uvs=[(0,0)]*len(vs)); o=mb.obj('t',(0,0,0)); bake([o],0,0,.5,.0625,2048,'Trawa',True,.004,48); clear()

# --- żwir 1 x 1 m, kafelkowalny
pb=[garden.pebbles(f'z{i}',.5,1150,i) for i in range(3)]; ob=[]; pat=[(0,0),(1,1),(2,2),(0,3)]
for a in range(-1,2):
    for b in range(-1,2):
        for q in range(4): k,r=pat[q]; n=copy(pb[k],(a+(q%2)*.5-.25,b+(q//2)*.5-.25,0),r*pi/2); ob.append(n)
for p in pb: bpy.data.objects.remove(p)
ob.append(box('spod',-2,2,-2,2,-.05,0,'zwir',bev=0)); bpy.context.view_layer.update(); bake(ob,0,0,1,1,2048,'Zwir',False,.02,12); clear()
# --- runo dywanu 0.5 x 0.5 m
import interior
interior.fur_rug(0,0,1.5,1.5,0,'krem'); ob=[o for o in bpy.data.objects if o.type=='MESH']; M['wlos_krem'].name; 
for o in ob: 
    for m in o.data.materials: M[m.name]=m
bake(ob,0,0,.5,.5,1024,'Runo',False,.012,16); clear()
