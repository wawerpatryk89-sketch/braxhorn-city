import bpy,os,sys,json
import numpy as np
from mathutils import Matrix
bpy.ops.wm.read_factory_settings(use_empty=True)
R='/home/claude/assets/models'; SKIP={'jacaranda_tree'}
info={}
for n in sorted(os.listdir(R)):
    p=f'{R}/{n}/{n}.gltf'
    if not os.path.exists(p) or n in SKIP: continue
    before=set(bpy.data.objects)
    try: bpy.ops.import_scene.gltf(filepath=p)
    except Exception as e: print('ERR',n,e); continue
    new=[o for o in bpy.data.objects if o not in before]
    ms=[o for o in new if o.type=='MESH']
    bpy.context.view_layer.update()
    lst=[]
    for o in ms:
        me=o.data
        mw=o.matrix_world.copy()
        if me.users>1: me=me.copy(); o.data=me
        me.transform(mw)
        if mw.determinant()<0: me.flip_normals()
        o.parent=None; o.matrix_world=Matrix.Identity(4)
        co=np.empty(len(me.vertices)*3,np.float32); me.vertices.foreach_get('co',co); co=co.reshape(-1,3)
        mn,mx=co.min(0),co.max(0)
        o.name=f'{n}|{o.name}'; me.name=o.name; me.use_fake_user=True
        lst.append((o.name,[round(float(x),2) for x in mn],[round(float(x),2) for x in mx],len(me.polygons)))
    for o in new:
        if o.type!='MESH': bpy.data.objects.remove(o)
    info[n]=lst
json.dump(info,open('/home/claude/work/lib.json','w'),indent=0)
for im in bpy.data.images:
    if im.source=='FILE': im.pack()
bpy.ops.wm.save_as_mainfile(filepath='/home/claude/work/lib.blend',compress=True)
for n,l in info.items():
    print(n); 
    for a in l[:9]: print('   ',a[0].split('|')[1],a[1],a[2],a[3])
    if len(l)>9: print('   ...',len(l))
