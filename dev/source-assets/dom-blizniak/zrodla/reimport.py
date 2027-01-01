import sys; sys.path.insert(0,'/home/claude/scripts'); import bpy,math,json,scene
from mathutils import Vector
R='/home/claude/braxhorn-city/dev/source-assets/dom-blizniak/'; bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; U=lambda v:(-v.x,v.z,-v.y)
def bb(obs):
    p=[U(o.matrix_world@Vector(c)) for o in obs for c in o.bound_box]; return [[round(f(q[i] for q in p),3) for f in (min,max)] for i in range(3)]
res={}
for m in ('Dom_01_Bryla','Dom_02_Wnetrze','Dom_03_Podworko'):
    b=set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=R+m+'.gltf'); n=[o for o in bpy.data.objects if o not in b and o.type=='MESH']; bpy.context.view_layer.update(); res[m]=bb(n); print('OK',m,len(n),res[m],flush=True)
g=lambda k:[o for o in bpy.data.objects if o.type=='MESH' and o.name.startswith(k)]
for k in ('Sciana_front_gora','Sciana_bok','Brama_garazowa','Drzwi_wejsciowe','Brama_skrzydlo','Furtka_L','Furtka_P','Dzialka_trawa','Podbitka','Komin','Slupki_murowane','Dachowki','Gasiory','Strop_parter','Strop_pietro','Drzwi_garaz','Taras_tyl_L','Patio','Podest'): print('OK',k,bb(g(k)) if g(k) else None)
for im in bpy.data.images:
    if im.packed_file and im.filepath: im.unpack(method='REMOVE')
    f=im.filepath.replace('\\','/'); 
import os
for im in bpy.data.images:
    if im.filepath and not os.path.exists(bpy.path.abspath(im.filepath)): print('OK BRAK',im.name,im.filepath)
s.world=scene.world(math.radians(93+180)); scene.setup(s,900,600,16,exp=.6); s.render.use_texture_cache=True; s.render.use_auto_generate_texture_cache=True; s.cycles.adaptive_threshold=.05; bpy.context.preferences.filepaths.texture_cache_directory='/tmp/txc'
F=lambda x,y,z:(-x,-(y+11),z)
for nm,a,b,l,e in (('u_front',(-2,-19,3.3),(.3,0,2.8),23,.6),('u_syp',(-3.25,11.75,4.65),(-6.6,8.5,3.85),19,3.4),('u_tyl',(-11.5,23,2.6),(-2.5,12.5,2.7),22,.6)):
    s.view_settings.exposure=e; s.camera=scene.cam(nm,F(*a),target=F(*b),lens=l); s.render.filepath=f'/home/claude/out/{nm}.png'; bpy.ops.render.render(write_still=True); print('OK',nm,flush=True)
