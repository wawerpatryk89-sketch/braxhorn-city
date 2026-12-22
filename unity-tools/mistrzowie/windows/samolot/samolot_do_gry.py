# Samolot i baner właściciela → pliki do gry: bez wnętrza (nie widać go z ziemi), części połączone materiałami, wentylatory osobno, obrazy jako osobne pliki.
import bpy, sys, json, shutil, os; from mathutils import Matrix, Vector
from pathlib import Path      # obrazy z .glb wyjmuje potem tekstury_glb_osobno.osobno
JET,BAN,OUT=sys.argv[-3:]; OUT=Path(OUT)
WN=('Cabin_Floor','Cabin_Wall','Cabin_Lighting','Cabin_Trim','Cabin_Ceiling','VIP_','Rear_','Galley','Cockpit__','Cockpit_Bulkhead','Pilot_','Instrument_','Avionics_','Center_Console','Flight_Controls')
def czysto(): bpy.ops.wm.read_factory_settings(use_empty=True)
def eksport(f): bpy.ops.object.select_all(action='SELECT'); bpy.ops.export_scene.gltf(filepath=str(f),export_format='GLB',export_yup=True,export_apply=True,export_animations=False,export_tangents=True,export_image_format='AUTO',use_selection=True)
czysto(); bpy.ops.import_scene.gltf(filepath=JET); S=bpy.context.scene
for a in list(bpy.data.actions): bpy.data.actions.remove(a)
for o in bpy.data.objects: o.animation_data_clear()
S.frame_set(0); bpy.context.view_layer.update()
R=Matrix(((-1,0,0,0),(0,-1,0,0),(0,0,1,0),(0,0,0,1)))      # dziób do przodu (glTF +Z), góra do góry
czesci={'Kadlub':[],'Wentylator_L':[],'Wentylator_P':[]}; os_={}
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    n=o.name; p=o.parent.name if o.parent else ''
    if n.startswith(WN): continue
    k='Wentylator_L' if n.startswith('Fan_L_') else 'Wentylator_P' if n.startswith('Fan_R_') else 'Kadlub'
    M=R@o.matrix_world; os_.setdefault(k,M.translation.copy()); me=o.data.copy(); me.transform(M if k=='Kadlub' else Matrix.Translation(-os_[k])@M)
    if M.determinant()<0: me.flip_normals()
    q=bpy.data.objects.new(n,me); czesci[k].append(q)
for o in list(bpy.data.objects):
    if o not in [q for l in czesci.values() for q in l]: bpy.data.objects.remove(o)
wyn={}
for k,l in czesci.items():
    for q in l: S.collection.objects.link(q)
    bpy.ops.object.select_all(action='DESELECT'); [q.select_set(True) for q in l]; bpy.context.view_layer.objects.active=l[0]; bpy.ops.object.join(); o=bpy.context.object; o.name=o.data.name=k; o.location=os_[k] if k!='Kadlub' else (0,0,0); wyn[k]=o
bpy.context.view_layer.update()
for k,o in wyn.items():
    b=[o.matrix_world@Vector(v) for v in o.bound_box]; print(k,'trójkąty',sum(len(p.vertices)-2 for p in o.data.polygons),'od',[round(min(v[i] for v in b),2) for i in range(3)],'do',[round(max(v[i] for v in b),2) for i in range(3)],[m.name for m in o.data.materials])
eksport(OUT/'Samolot.glb')
czysto(); bpy.ops.import_scene.gltf(filepath=BAN)
for o in [o for o in bpy.data.objects if o.type=='MESH']:
    M=o.matrix_world.copy(); o.parent=None; o.data=o.data.copy(); o.data.transform(M); o.matrix_world=Matrix()
for o in [o for o in bpy.data.objects if o.type!='MESH']: bpy.data.objects.remove(o)
eksport(OUT/'Baner.glb')
