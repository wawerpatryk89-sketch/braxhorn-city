import sys,time; sys.path.insert(0,'/home/claude/dom/src'); t=time.time()
import bpy; bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.preferences.addon_enable(module='io_scene_gltf2')
import lib,mats,house,garden,interior,shot
mats.make(); house.build(); garden.build(); print('shell',time.time()-t); interior.build(); print('ALL',time.time()-t,len(bpy.data.objects))
ROT=104; shot.setup(48); shot.world('/home/claude/dom/hdri/sky_4k.hdr',ROT)
C=shot.cam
C('Kamera_01_front',(1.37,-10.7,2.27),(1.37,0,2.27),74.8)
C('Kamera_02_taras',(15.9,-4.2,1.75),(9.3,5.6,2.3),74)
C('Kamera_03_ulica',(5.2,-25.5,3.6),(.4,0,2.2),62)
C('Kamera_04_salon',(5.15,8.55,1.5),(9.7,10.35,.95),80)
C('Kamera_05_kuchnia',(6.75,4.9,1.6),(2.6,1.9,1.05),82)
C('Kamera_06_jadalnia',(2.1,8.3,1.6),(5.8,4.6,1.0),82)
C('Kamera_07_sypialnia',(8.3,8.95,4.85),(11.5,10.75,4.1),86)
C('Kamera_08_lazienka',(2.5,8.9,4.95),(1.0,11.7,4.1),88)
C('Kamera_09_pokoj_dziecka',(-2.2,6.25,4.95),(1.7,5.2,4.1),84)
C('Kamera_10_gabinet',(1.85,9.3,1.6),(3.7,11.3,.95),88)
C('Kamera_11_hol',(1.2,6.2,1.55),(-1.6,10.2,1.45),84)
C('Kamera_12_salon_TV',(11.7,7.9,1.6),(6.0,10.4,1.05),78)
C('Kamera_13_pokoj_nastolatka',(3.0,6.95,4.95),(6.6,5.0,4.15),88)
C('Kamera_14_garaz',(-3.4,5.7,1.5),(-8.2,10.4,.7),84)
C('Kamera_15_ogrod_tyl',(-1.6,16.3,2.1),(9.5,11.2,2.6),80)
C('Kamera_16_garderoba',(4.85,8.95,4.9),(3.5,11.6,4.45),88)
C('Kamera_17_WC',(1.35,10.25,1.6),(.3,11.7,1.0),88)
sc=bpy.context.scene
bpy.context.preferences.edit.keyframe_new_interpolation_type='CONSTANT'
EV={'01':.35,'02':.35,'03':.35,'15':.9,'13':1.9,'14':.9,'16':1.7}
cams=sorted(o.name for o in sc.objects if o.type=='CAMERA')
for i,c in enumerate(cams,1):
    m=sc.timeline_markers.new(c,frame=i); m.camera=bpy.data.objects[c]; sc.view_settings.exposure=EV.get(c.split('_')[1],1.55); sc.keyframe_insert('view_settings.exposure',frame=i)
sc.frame_start=1; sc.frame_end=len(cams); sc.frame_set(1); sc.camera=bpy.data.objects[cams[0]]
cc=bpy.data.collections.new('00_Kamery'); sc.collection.children.link(cc)
for c in cams: o=bpy.data.objects[c]; sc.collection.objects.unlink(o); cc.objects.link(o)
shot.setup(256,(3840,2160)); sc.render.film_transparent=False; sc.render.image_settings.file_format='PNG'; sc.render.filepath='//rendery/dom_####'
sc.unit_settings.system='METRIC'
bpy.ops.outliner.orphans_purge(do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/dom/out/Dom.blend',compress=False); print('saved',time.time()-t,len(bpy.data.objects),len(bpy.data.materials),len(bpy.data.images))
