import sys; sys.path.insert(0,'/home/claude/scripts')
from lib import *; import mats,shell,scene,interior,garden,time,cams,shutil
out='/home/claude/deliver/Dom_blizniak'; reset(); t=time.time(); mats.make(); s=bpy.context.scene; s.name='1_Dzien_zewnatrz'
dom=col('DOM'); a=col('Bryla_lewa',dom); b=col('Bryla_prawa',dom); r=col('Dach',dom); shell.unit(a); shell.chimney(a); shell.mirror(a,b); shell.roof(r)
L=col('WNETRZE_LEWE'); P=col('WNETRZE_PRAWE'); interior.build(L)
for ch in list(L.children): shell.mirror(ch,col(ch.name.replace('L_','P_',1),P))
garden.build(col('OGROD'),r)
w=bpy.data.collections.get('_wzorce')
if w: bpy.data.collections.remove(w)
for m in list(bpy.data.meshes):
    if m.users==0: bpy.data.meshes.remove(m)
K=col('KAMERY'); kz=col('Kamery_zewnatrz',K); kw=col('Kamery_wnetrza',K); pi=math.pi
X={'Zew_1_front_jak_na_zdjeciu':dict(loc=(-2,-20.3,3.55),rot=(pi/2,0,-math.radians(6.2)),lens=23.5,shift=(0,-.065)),'Zew_2_naroznik':dict(loc=(-14.0,-9.4,2.1),target=(-3.6,1.5,2.75),lens=22),'Zew_3_patio':dict(loc=(-8.8,-3.2,1.9),target=(-12.2,6.5,1.1),lens=24),'Zew_4_ogrod_tyl':dict(loc=(-11.5,23.0,2.6),target=(-2.5,12.5,2.7),lens=22),'Zew_5_furtka':dict(loc=(-5.4,-14.9,1.65),target=(-2.3,-5,2.1),lens=24),'Zew_6_z_lotu_ptaka':dict(loc=(-21,-15.5,14),target=(-1.5,3.5,.8),lens=25)}
for k,v in X.items(): scene.cam(k,c=kz,**v)
for k,(p,tg,l,e) in cams.CAMS.items(): scene.cam('Wn_'+k,p,target=tg,lens=l,c=kw)
day=scene.world(math.radians(93),name='Niebo_dzien'); dusk=scene.world(math.radians(200),strength=.06,f='sky_dusk_4k.hdr',name='Niebo_wieczor')
def conf(q,wd,cam,exp,w,h,spp):
    q.world=wd; q.camera=bpy.data.objects[cam]; scene.setup(q,w,h,spp,exp=exp); q.render.use_texture_cache=True; q.render.use_auto_generate_texture_cache=True; q.cycles.adaptive_threshold=.02; q.render.filepath='//render_'
conf(s,day,'Zew_1_front_jak_na_zdjeciu',.6,3840,2880,128)
for n,wd,cm,e in (('2_Wnetrza',day,'Wn_salon',1.6),('3_Wieczor',dusk,'Zew_2_naroznik',2.7)):
    q=bpy.data.scenes.new(n); [q.collection.children.link(c) for c in s.collection.children]; conf(q,wd,cm,e,3840,2560 if '2' in n else 2880,256)
tx=bpy.data.texts.new('CZYTAJ'); tx.write(open('/home/claude/scripts/czytaj.txt').read())
os.makedirs(out+'/textures',exist_ok=True); 
for i in list(bpy.data.images):
    if i.users==0 or not i.filepath: 
        bpy.data.images.remove(i); continue
    src_=os.path.normpath(bpy.path.abspath(i.filepath)); d=f'{out}/textures/{os.path.basename(src_)}'
    if not os.path.exists(d): shutil.copy(src_,d)
    i.filepath=d
bpy.ops.wm.save_as_mainfile(filepath=out+'/Dom_blizniak.blend',compress=True); bpy.ops.file.make_paths_relative(); bpy.ops.wm.save_as_mainfile(filepath=out+'/Dom_blizniak.blend',compress=True)
print('build',round(time.time()-t),'obiekty',len(bpy.data.objects),'siatki',len(bpy.data.meshes),'wielokaty',sum(len(m.polygons) for m in bpy.data.meshes),'obrazy',len(bpy.data.images))

exec(open('/home/claude/scripts/patch.py').read())
