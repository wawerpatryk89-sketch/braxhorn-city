"""Składa wszystkie przebudowane miejsca w jeden obóz: bierze różnicę każdego pliku względem oryginału."""
import bpy,sys,os,time,re
import numpy as np
from mathutils import Matrix,Vector
B='/home/claude/blend/'; CZ=['premium_oktagon','premium_sauna','premium_laznia','premium_arena_lesna','premium_tablica','premium_arena_glowna','premium_stanowiska','premium_stolowka','premium_budynki','premium_wiaty','premium_silownia','premium_brama','premium_kadra','premium_domek']
def spis():
    bpy.context.view_layer.update(); return {o['unity_id']:np.array(o.matrix_world) for o in bpy.data.objects if 'unity_id' in o}
def kolory():
    g=next(o for o in bpy.data.objects if 'Podłoże — trawnik' in o.get('unity_sciezka','')); a=g.data.color_attributes['Kolor']; k=np.empty(len(g.data.vertices)*4,np.float32); a.data.foreach_get('color',k); return g,a,k.reshape(-1,4)
t0=time.time(); bpy.ops.wm.open_mainfile(filepath=B+'oboz.blend'); baza=spis(); _,_,K0=kolory(); plan={}
for c in CZ:
    if not os.path.exists(B+c+'.blend'): print('BRAK',c); continue
    bpy.ops.wm.open_mainfile(filepath=B+c+'.blend'); s=spis(); us=set(baza)-set(s); ru={i:m for i,m in s.items() if i in baza and np.abs(m-baza[i]).max()>1e-4}; _,_,K=kolory()
    ko=[k.name for k in bpy.data.collections if k.name.startswith(('PREMIUM','PRÓBKA'))]; nap={o.name for o in bpy.data.objects if o.name.startswith('Napis · ')}; plan[c]=dict(us=us,ru=ru,K=K if np.abs(K-K0).max()>1e-3 else None,ko=ko,nap=nap,cal=[o.name for o in bpy.data.objects if '/Domek 3/' in o.get('unity_sciezka','')] if 'domek' in c else []); print(c,'usunięte',len(us),'ruszone',len(ru),ko,flush=True)
bpy.ops.wm.open_mainfile(filepath=B+'oboz.blend'); sc=bpy.context.scene; ob={o['unity_id']:o for o in bpy.data.objects if 'unity_id' in o}; N0={o.name for o in bpy.data.objects if o.name.startswith('Napis · ')}; g,a,K=kolory()
for c,p in plan.items():
    for i in p['us']:
        if i in ob: bpy.data.objects.remove(ob.pop(i))
    for i,m in p['ru'].items():
        if i in ob: ob[i].matrix_world=Matrix(m)
    for n in N0-p['nap']:
        if n in bpy.data.objects: bpy.data.objects.remove(bpy.data.objects[n])
    if p['K'] is not None: K=np.maximum(K,p['K'])
a.data.foreach_set('color',K.astype(np.float32).ravel()); baz=lambda n:re.sub(r'\.\d{3}$','',n)
for c,p in plan.items():
    mat0={m.name:m for m in bpy.data.materials}; ima0={}; [ima0.setdefault(bpy.path.abspath(i.filepath),i) for i in bpy.data.images if i.filepath]; ng0={n.name:n for n in bpy.data.node_groups}
    with bpy.data.libraries.load(B+c+'.blend',link=False) as (z,do): do.collections=[k for k in z.collections if k in p['ko']]; do.objects=[o for o in z.objects if o in p['cal']]
    for k in do.collections: sc.collection.children.link(k); [bpy.data.objects.remove(o) for o in list(k.all_objects) if o.type=='CAMERA']
    if p['cal']:
        kd=bpy.data.collections.new('PREMIUM · domek 3 oryginalne części'); sc.collection.children.link(kd)
        for o in do.objects:
            i=o.get('unity_id'); 
            if i in ob: bpy.data.objects.remove(ob.pop(i))
            kd.objects.link(o); ob[i]=o
    for m in list(bpy.data.materials):
        if m.name not in mat0 and baz(m.name) in mat0: m.user_remap(mat0[baz(m.name)]); bpy.data.materials.remove(m)
    for i in list(bpy.data.images):
        f=bpy.path.abspath(i.filepath) if i.filepath else ''
        if f in ima0 and i!=ima0[f]: i.user_remap(ima0[f]); bpy.data.images.remove(i)
    print('dołączone',c,len(bpy.data.objects),'obiektów',len(bpy.data.materials),'mat.',len(bpy.data.images),'obrazów',round(time.time()-t0),'s',flush=True)
# pięć jednakowych domków: kopia trójki na miejsca 1, 2, 4 i 5
if 'premium_domek' in plan:
    src=[o for k in bpy.data.collections if 'domek 3 oryginalne' in k.name or k.name.startswith('PRÓBKA') for o in k.all_objects]; mn=Vector((-43.0,-18.0,0)); gr=[o for o in src if -48.9<o.matrix_world.translation.x<-37 and -22.2<o.matrix_world.translation.y<-13.8]; print('części domku',len(gr))
    for nr,(cx,cy,r) in {1:(-59.0,-18.0,3.14159265),2:(-59.0,-36.0,3.14159265),4:(-43.0,-36.0,0),5:(-43.0,-53.0,0)}.items():
        st=[o for o in list(bpy.data.objects) if f'/Domek {nr}/' in o.get('unity_sciezka','')]; tab=[o for o in st if 'numerem' in o['unity_sciezka'] or 'Listwa tablicy' in o['unity_sciezka']]; [bpy.data.objects.remove(o) for o in st if o not in tab]; k=bpy.data.collections.new(f'PREMIUM · domek {nr}'); sc.collection.children.link(k); T=Matrix.Translation((cx,cy,0))@Matrix.Rotation(r,4,'Z')@Matrix.Translation(-mn)
        for o in gr:
            if 'numer' in o.name.lower() or 'numerem' in o.get('unity_sciezka','') or 'Listwa tablicy' in o.get('unity_sciezka',''): continue
            q=o.copy(); k.objects.link(q); q.matrix_world=T@o.matrix_world
bpy.ops.outliner.orphans_purge(do_recursive=True) if False else None
bpy.ops.wm.save_as_mainfile(filepath=B+'oboz_premium.blend',compress=True); print('GOTOWE',round(time.time()-t0),'s, obiektów',len(bpy.data.objects))
