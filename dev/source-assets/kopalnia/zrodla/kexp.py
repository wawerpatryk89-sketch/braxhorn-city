"""export of the mine: KOP_<module>.fbx, KOP_Ruchome.fbx (moving parts with pivots), KOP_Kolejka.fbx, also one GLB and the working .blend"""
import sys, os, json, bpy; os.environ.setdefault('KOP_TEX','/home/claude/work/ktex2k/'); from kbuild import *
R='/home/claude/work/Assets/Kopalnia/Models/'; os.makedirs(R,exist_ok=True); ST={}; MATS=set()
def fbx(f): bpy.ops.export_scene.fbx(filepath=R+f, use_selection=False, apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y', bake_space_transform=True, object_types={'MESH','EMPTY'}, use_mesh_modifiers=False, mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
def empty(n,p,yaw=0): e=bpy.data.objects.new(n,None); e.location=p; e.rotation_euler=(0,0,yaw); bpy.context.collection.objects.link(e)
only=sys.argv[1].split(',') if len(sys.argv)>1 else None
for n,f in mine.MODULES.items():
    if only and n not in only: continue
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.scene.unit_settings.scale_length=1
    for l in range(3):
        m=M(l); f(m); mine.drop(m); m.mats=['LampYard' if q=='LampMine' and n not in mine.UNDER+['Podszybie_stal','Wysyp_stal','Przodek_wegiel'] else q for q in m.mats]; ST.setdefault(n,[]).append(sum(len(q)-2 for q in m.f))
        if m.f: obj(f'{n}_LOD{l}',m)
        if l==0: [empty(a,p,y) for a,p,y in m.anch]
    MATS|={q.name for q in bpy.data.materials}; fbx(f'KOP_{n}.fbx')
if not only or 'nodes' in only:
    for fn,D in (('Ruchome',mine.NODES),('Kolejka',{k:(v,(0,0,0)) for k,v in mine.TRAIN.items()})):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        for n,(f,pv) in D.items():
            for l in range(3):
                m=M(l); f(m); mine.drop(m); ST.setdefault(fn+':'+n,[]).append(sum(len(q)-2 for q in m.f)); o=obj(f'{n}_LOD{l}',m); o.location=pv
                if l==0: [empty(a,(p[0]+pv[0],p[1]+pv[1],p[2]+pv[2])) for a,p,y in m.anch]
        fbx(f'KOP_{fn}.fbx')
old=json.load(open('kstats.json')) if only and os.path.exists('kstats.json') else {}; old.update(ST); json.dump(old,open('kstats.json','w')); [print(k,v) for k,v in ST.items()]; json.dump(sorted({q.name for q in bpy.data.materials}|set(MATS)),open('kmats.json','w')); print('RAZEM',[sum(v[i] for v in old.values()) for i in range(3)])
