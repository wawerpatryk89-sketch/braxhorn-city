import bpy,math,os
bpy.ops.wm.open_mainfile(filepath='/home/claude/boisko2/out/model_raw.blend')
from scene import *
sc=bpy.context.scene; sc.name='DZIEN'; context(); mannequin('REF_Osoba_1_80_m',(-2.35,0,-29.2),0,GRY); staff(-29.2,-1.75); lamps(True); rain(False)
mods=[c for c in sc.collection.children if c.name[:2].isdigit()]; sub=[]
for c in mods:
    L=[o for o in c.objects if o.type=='LIGHT' or 'Klosz' in o.name]
    if L:
        s=bpy.data.collections.new(c.name+'_SWIATLA'); c.children.link(s); sub.append(s.name)
        for o in L: s.objects.link(o); c.objects.unlink(o)
sub.append('10_Deszcz')
cams=dict(Ulica=((-20,1.75,53),(-3,2.6,0),24),Poziom_czlowieka=((9.5,1.7,-7.5),(-4.2,1.75,-28),22),Skala_1_80=((-7.2,1.6,-22.8),(-2.6,1.5,-31),27),Z_lotu=((-54,44,74),(0,-3,-1),30),Trybuna=((9.5,1.9,28.0),(-.5,1.0,33),26),Bramka=((-27.0,1.6,9.6),(-32.4,.8,4.4),26),Szatnia=((-5.35,1.62,-36.35),(-8.9,1.0,-31.9),15),Lawka=((-8.2,1.4,-18.3),(-12.0,.45,-21.0),28)); C={k:cam(*v,'KAM_'+k) for k,v in cams.items()}
sky('DZIEN'); s1=sun('DZIEN'); engine(1600,900,64,-.1); sc.camera=C['Z_lotu']; wd=sc.world; n=bpy.data.scenes.new('NOC')
for c in sc.collection.children: n.collection.children.link(c)
n.render.engine='CYCLES'; n.cycles.samples=64; n.cycles.use_denoising=True; n.render.resolution_x=1600; n.render.resolution_y=900; n.view_settings.view_transform='AgX'; n.view_settings.exposure=1.75; n.camera=C['Poziom_czlowieka']; n.render.fps=30; n.unit_settings.system='METRIC'; n.cycles.transparent_max_bounces=24
w=wd.copy(); w.name='Swiat_NOC'; n.world=w; nt=w.node_tree; e=next(x for x in nt.nodes if x.type=='VALTORGB').color_ramp.elements
for i,h in enumerate(('1b2230','101623','070a12')): e[i].color=(*lin(h),1)
next(x for x in nt.nodes if x.type=='BACKGROUND').inputs[1].default_value=.2
def excl(vl,name):
    def rec(l):
        for c in l.children:
            if c.name==name: c.exclude=True; return True
            if rec(c): return True
    return rec(vl.layer_collection)
for s in sub: assert excl(sc.view_layers[0],s)
for w_ in bpy.context.window_manager.windows: w_.scene=n
n.view_layers.update() if n.view_layers[0].layer_collection is None else None
vl=n.view_layers[0]
if vl.layer_collection is None or not len(vl.layer_collection.children): vl.update()
print('NOC bez deszczu:',vl.layer_collection is not None and excl(vl,'10_Deszcz'))
for w_ in bpy.context.window_manager.windows: w_.scene=sc
sd=bpy.data.collections.new('REF_Slonce_dzien'); ref_collection().objects.unlink(s1); sc.collection.children.link(sd); sd.objects.link(s1)
if n.view_layers[0].layer_collection is not None: rain(True)
for s in(sc,n): s.frame_start=1; s.frame_end=75; s.frame_set(1)
fn='/home/claude/boisko2/out/Boisko_Osiedlowe.blend'; bpy.ops.wm.save_as_mainfile(filepath=fn,compress=True)
for im in bpy.data.images:
    if im.name.startswith('BO_'): im.filepath='//glb/tekstury/'+im.name
bpy.ops.wm.save_as_mainfile(filepath=fn,compress=True,relative_remap=False); print('BLEND',os.path.getsize(fn)/1e6,[s.name for s in bpy.data.scenes],{im.filepath[:15] for im in bpy.data.images if im.name.startswith('BO_')})
