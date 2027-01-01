import sys; sys.path.insert(0,'/home/claude/dom/src')
import bpy,shot,time
bpy.ops.wm.open_mainfile(filepath='/home/claude/dom/out/Dom.blend'); sc=bpy.context.scene
shot.world('/home/claude/dom/hdri/sky_8k.hdr',104)
for c in sc.collection.children: c.hide_render=c.name[:2] in ('23','25','26','31','32','35','90')

for im in bpy.data.images:
    if im.packed_file and not any(k in im.name for k in ('pine','fir','searsia')): 
        if im.size[0]>=1024: im.scale(512,512)
sc.frame_set(1); shot.setup(32,(3840,2160),ev=sc.view_settings.exposure); sc.cycles.adaptive_threshold=.03
sc.render.use_texture_cache=True; sc.render.use_auto_generate_texture_cache=True; bpy.context.preferences.filepaths.texture_cache_directory='/home/claude/dom/txcache/'
r=sc.render; r.use_border=True; r.use_crop_to_border=True; N=3; ov=48/3840
for i in range(N):
    r.border_min_x=max(0,i/N-ov); r.border_max_x=min(1,(i+1)/N+ov); r.border_min_y=0; r.border_max_y=1
    shot.render('Kamera_01_front',f'/home/claude/dom/out/h{i}.png')
from PIL import Image
import numpy as np
W,H=3840,2160; acc=np.zeros((H,W,3)); wt=np.zeros((1,W,1))
for i in range(N):
    a=np.asarray(Image.open(f'/home/claude/dom/out/h{i}.png').convert('RGB')).astype(float); x0=int(round(max(0,i/N-ov)*W)); w=a.shape[1]; x1=min(W,x0+w); w=x1-x0
    m=np.ones(w); k=96
    if i>0: m[:k]=np.linspace(0.001,1,k)
    if i<N-1: m[-k:]=np.linspace(1,0.001,k)
    acc[:,x0:x1]+=a[:H,:w]*m[None,:,None]; wt[:,x0:x1]+=m[None,:,None]
Image.fromarray((acc/wt).clip(0,255).round().astype('uint8')).save('/home/claude/dom/out/rendery/Kamera_01_front_4K.png')
